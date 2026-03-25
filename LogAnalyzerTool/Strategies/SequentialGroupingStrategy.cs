// File purpose: Group log entries with a plain synchronous single-threaded loop for baseline comparison.
namespace LogAnalyzerTool.Strategies;

// Synchronous processing is the simplest baseline because it has no task scheduling or thread coordination cost.
public sealed class SequentialGroupingStrategy : GroupingBase
{
    // Expose a clear name for ranking output.
    public override string Name => "Sync Sequential";

    // Inject the shared parser through the base class.
    public SequentialGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    // Read and group the preloaded data line by line on one thread.
    public override Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        // Start timing inside the strategy so the measured window reflects the real work.
        var sw = Stopwatch.StartNew();

        // Use a normal dictionary because no other thread will access it.
        var accumulator = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Walk through every line in order on the current thread.
        foreach (var line in lines)
        {
            // Allow cancellation between lines so a long run can be stopped safely.
            cancellationToken.ThrowIfCancellationRequested();

            // Parse the line into a structured object.
            if (!Parser.TryParse(line, out var entry))
            {
                // Ignore malformed lines because a benchmark should continue with the rest of the file.
                continue;
            }

            // Add the item to the grouping dictionary.
            AddToAccumulator(accumulator, entry);
        }

        // Stop the timer after grouping completes.
        sw.Stop();

        // Build the final sorted result.
        var result = BuildResult(filePath, Name, sw.Elapsed, accumulator);

        // Return the completed analysis result.
        return Task.FromResult(result);
    }
}
