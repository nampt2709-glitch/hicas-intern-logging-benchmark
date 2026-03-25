// File purpose: Group log entries with Parallel.ForEach and a shared concurrent dictionary for classic multi-threaded processing.
namespace LogAnalyzerTool.Strategies;

// This strategy shows the basic shared-memory parallel model with minimal orchestration code.
public sealed class ParallelForEachGroupingStrategy : GroupingBase
{
    // Provide a readable benchmark label.
    public override string Name => "Parallel.ForEach";

    // Reuse the common parser through the base class.
    public ParallelForEachGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - The input is processed by multiple worker threads.
        - All workers update one shared concurrent dictionary.
        - The runtime schedules the work across the thread pool.

        How it works:
        - Parallel.ForEach splits the workload internally.
        - Each line is parsed on whichever worker gets it.
        - A thread-safe dictionary stores the grouped counts.

        Benefits:
        - Very direct parallel model.
        - No manual thread management.
        - Good when the workload is CPU-heavy and the key distribution is wide.

        Weaknesses:
        - Shared-state contention can become expensive when many threads hit the same key.
        - Locking a mutable bucket adds overhead.
        - Performance depends on how evenly the keys are spread.
    */
    public override Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        // Start timing before the parallel work begins.
        var sw = Stopwatch.StartNew();

        // Use a concurrent dictionary so many threads can access the shared state safely.
        var accumulator = new ConcurrentDictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Let Parallel.ForEach distribute the input across worker threads.
        Parallel.ForEach(lines, new ParallelOptions { CancellationToken = cancellationToken }, line =>
        {
            // Parse the current line before touching shared state.
            if (!Parser.TryParse(line, out var entry))
            {
                // Skip malformed input and keep the worker moving.
                return;
            }

            // Get or create the shared bucket for this error type.
            var bucket = accumulator.GetOrAdd(entry.ErrorType, _ => new GroupAccumulator { Severity = entry.Severity });

            // Lock the mutable bucket before changing its count.
            lock (bucket)
            {
                // Increase the count safely.
                bucket.Count++;
            }
        });

        // Stop timing after all workers finish.
        sw.Stop();

        // Normalize the concurrent dictionary into the report shape.
        var result = BuildResult(filePath, Name, sw.Elapsed, accumulator.ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase));

        // Return the final result wrapped in a completed task.
        return Task.FromResult(result);
    }
}
