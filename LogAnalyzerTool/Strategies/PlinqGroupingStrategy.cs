// File purpose: Group log entries with PLINQ so the query engine can split the work across multiple cores automatically.
namespace LogAnalyzerTool.Strategies;

// PLINQ is convenient when the source is already enumerable and the grouping is primarily CPU-bound.
public sealed class PlinqGroupingStrategy : GroupingBase
{
    // Provide a readable strategy label.
    public override string Name => "PLINQ";

    // Reuse the parser through the constructor.
    public PlinqGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - PLINQ parallelizes a LINQ query for CPU-heavy workloads.
        - The query engine decides how to partition the data.
        - The final grouped result is materialized at the end.

        How it works:
        - The preloaded lines are fed into AsParallel.
        - Each line is parsed inside the query pipeline.
        - GroupBy, Count, and ordering happen on the parallel query output.

        Benefits:
        - Very compact code.
        - Good for studying declarative parallelism.
        - The runtime handles partitioning and scheduling.

        Weaknesses:
        - The query engine can add overhead.
        - PLINQ is often less predictable than explicit loops for this kind of benchmark.
        - For some workloads the merge and ordering phase can dominate.
    */
    public override Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        // Start measuring the query execution.
        var sw = Stopwatch.StartNew();

        // Run the grouping through PLINQ and then materialize the final list.
        var groups = lines
            .AsParallel()
            .WithCancellation(cancellationToken)
            .Select(line =>
            {
                // Parse one line inside the query pipeline.
                if (!Parser.TryParse(line, out var entry))
                {
                    // Return a marker for bad rows so they can be filtered out.
                    return (Valid: false, Entry: (LogEntry?)null);
                }

                // Return the valid entry for later aggregation.
                return (Valid: true, Entry: (LogEntry?)entry);
            })
            .Where(x => x.Valid && x.Entry is not null)
            .GroupBy(x => x.Entry!.ErrorType, StringComparer.OrdinalIgnoreCase)
            .Select(g => new ErrorGroupItem
            {
                ErrorType = g.Key,
                Count = g.Count(),
                Severity = g.First().Entry!.Severity
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.ErrorType, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Stop timing after the query completes.
        sw.Stop();

        // Create the final result object from the grouped query output.
        var result = new LogAnalysisResult
        {
            StrategyName = Name,
            SourceFilePath = filePath,
            TotalErrors = groups.Sum(x => x.Count),
            TotalTypes = groups.Count,
            Elapsed = sw.Elapsed,
            Groups = groups
        };

        // Return the query result wrapped in a completed task.
        return Task.FromResult(result);
    }
}
