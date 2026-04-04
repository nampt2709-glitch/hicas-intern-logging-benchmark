// File purpose: Group log entries with Parallel.For (index-based) — TPL parallelism without LINQ.
namespace LogAnalyzerTool.Strategies;

// Parallel.For partitions by index range, which is a different scheduling shape than Parallel.ForEach.
public sealed class ParallelForGroupingStrategy : GroupingBase
{
    public override string Name => "Parallel.For";

    public ParallelForGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - Same shared-memory model as Parallel.ForEach, but the body receives an index into the list.
        - Useful to show an alternative TPL entry point that does not rely on IEnumerable iteration.

        How it works:
        - Parallel.For runs from 0 to lines.Count.
        - Each iteration reads lines[i], parses, and updates a concurrent dictionary.

        Benefits:
        - No LINQ; plain loops and index access only inside the parallel body.
        - Direct comparison with Parallel.ForEach in benchmarks.

        Weaknesses:
        - Shared dictionary contention, same as Parallel.ForEach.
    */
    public override Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        var accumulator = new ConcurrentDictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);
        var options = new ParallelOptions { CancellationToken = cancellationToken };

        Parallel.For(0, lines.Count, options, i =>
        {
            var line = lines[i];

            if (!Parser.TryParse(line, out var entry))
            {
                return;
            }

            var bucket = accumulator.GetOrAdd(entry.ErrorType, _ => new GroupAccumulator { Severity = entry.Severity });

            lock (bucket)
            {
                bucket.Count++;
            }
        });

        sw.Stop();

        var result = BuildResult(filePath, Name, sw.Elapsed, accumulator.ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase));

        return Task.FromResult(result);
    }
}
