// File purpose: Group log entries with an async state machine while still processing sequentially on one logical flow.
namespace LogAnalyzerTool.Strategies;

// Async here means the method can suspend and resume without creating parallel work.
public sealed class AsyncSequentialGroupingStrategy : GroupingBase
{
    // Expose a name that clearly describes the execution model.
    public override string Name => "Async Sequential";

    // Inject the shared parser through the constructor.
    public AsyncSequentialGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - This strategy keeps the workload sequential, but the control flow is async.
        - It does not split work across multiple worker threads.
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
        // Start timing for the complete asynchronous pass.
        var sw = Stopwatch.StartNew();

        // Use a normal dictionary because the loop still runs in one logical sequence.
        var accumulator = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Walk through the preloaded lines one by one.
        for (var i = 0; i < lines.Count; i++)
        {
            // Respect cancellation between iterations.
            cancellationToken.ThrowIfCancellationRequested();

            // Give the async state machine a chance to suspend and resume periodically.
            if ((i & 0xFFF) == 0)
            {
                // This await keeps the method genuinely async without introducing parallelism.
                await Task.Yield();
            }

            // Parse the current line into a structured error entry.
            if (!Parser.TryParse(lines[i], out var entry))
            {
                // Ignore malformed lines and keep the scan moving.
                continue;
            }

            // Add the parsed entry to the accumulator.
            AddToAccumulator(accumulator, entry);
        }

        // Stop the timer once the asynchronous pass has finished.
        sw.Stop();

        // Convert the grouped map into the report model.
        var result = BuildResult(filePath, Name, sw.Elapsed, accumulator);

        // Return the full analysis result.
        return result;
    }
}
