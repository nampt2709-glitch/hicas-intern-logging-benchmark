// File purpose: Group log entries with an async state machine on one logical flow (no parallel workers).
namespace LogAnalyzerTool.Strategies;

// Async control flow can suspend and resume; this path does not fan out work across multiple threads.
public sealed class AsyncGroupingStrategy : GroupingBase
{
    public override string Name => "Async";

    public AsyncGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - The control flow is async (await points) without splitting work across worker threads.
        - It uses await points so the runtime can suspend and resume the method.

        How it works:
        - The data is already loaded, so this strategy focuses on async orchestration rather than file I/O.
        - The loop processes one line at a time in order.
        - Periodic await points make the method an actual async state machine.

        Benefits:
        - Demonstrates async overhead and continuation behavior clearly.
        - No thread pool fan-out, no shared-memory locking, no parallel merge phase.

        Weaknesses:
        - It does not create throughput gains by itself.
        - For CPU-bound work, async can be slower than sync because it adds state-machine overhead.
        - Since the file is already preloaded, this strategy measures async control flow more than async I/O.
    */
    public override async Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        var accumulator = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < lines.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if ((i & 0xFFF) == 0)
            {
                await Task.Yield();
            }

            if (!Parser.TryParse(lines[i], out var entry))
            {
                continue;
            }

            AddToAccumulator(accumulator, entry);
        }

        sw.Stop();

        var result = BuildResult(filePath, Name, sw.Elapsed, accumulator);

        return result;
    }
}
