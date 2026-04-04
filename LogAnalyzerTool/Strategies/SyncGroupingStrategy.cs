// File purpose: Group log entries with a plain synchronous single-threaded loop for baseline comparison.
namespace LogAnalyzerTool.Strategies;

// Synchronous processing is the simplest baseline because it has no task scheduling or thread coordination cost.
public sealed class SyncGroupingStrategy : GroupingBase
{
    public override string Name => "Sync";

    public SyncGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    public override Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        var accumulator = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!Parser.TryParse(line, out var entry))
            {
                continue;
            }

            AddToAccumulator(accumulator, entry);
        }

        sw.Stop();

        var result = BuildResult(filePath, Name, sw.Elapsed, accumulator);

        return Task.FromResult(result);
    }
}
