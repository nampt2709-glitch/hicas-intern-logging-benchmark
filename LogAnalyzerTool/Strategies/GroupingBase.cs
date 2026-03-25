// File purpose: Share the common grouping and sorting logic so every strategy focuses only on execution style.
namespace LogAnalyzerTool.Strategies;

// A base class keeps the code DRY and helps every strategy produce identical output.
public abstract class GroupingBase : ILogGroupingStrategy
{
    // The parser is shared by all strategies to keep parsing rules identical.
    protected readonly ILogParserService Parser;

    // Store the strategy name for reporting.
    public abstract string Name { get; }

    // Inject the parser through the constructor to keep the dependency explicit.
    protected GroupingBase(ILogParserService parser)
    {
        // Save the parser reference for child classes.
        Parser = parser;
    }

    // Group a dictionary into a sorted analysis result.
    protected LogAnalysisResult BuildResult(
        string filePath,
        string strategyName,
        TimeSpan elapsed,
        Dictionary<string, GroupAccumulator> accumulator)
    {
        // Convert the dictionary into a stable sorted list so output order is easy to compare.
        var groups = accumulator
            .OrderByDescending(x => x.Value.Count)
            .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .Select(x => new ErrorGroupItem
            {
                ErrorType = x.Key,
                Count = x.Value.Count,
                Severity = x.Value.Severity
            })
            .ToList();

        // Construct the final analysis result from the grouped data.
        return new LogAnalysisResult
        {
            StrategyName = strategyName,
            SourceFilePath = filePath,
            TotalErrors = groups.Sum(x => x.Count),
            TotalTypes = groups.Count,
            Elapsed = elapsed,
            Groups = groups
        };
    }

    // Update one accumulator with one parsed log entry.
    protected static void AddToAccumulator(Dictionary<string, GroupAccumulator> accumulator, LogEntry entry)
    {
        // Look up the bucket for the current error type.
        if (!accumulator.TryGetValue(entry.ErrorType, out var bucket))
        {
            // Create a bucket the first time this error type appears.
            bucket = new GroupAccumulator { Severity = entry.Severity };

            // Store the bucket in the dictionary.
            accumulator[entry.ErrorType] = bucket;
        }

        // Increase the count for this error type.
        bucket.Count++;
    }

    // Merge a set of local dictionaries into one final dictionary.
    protected static Dictionary<string, GroupAccumulator> MergeAccumulators(IEnumerable<Dictionary<string, GroupAccumulator>> partials)
    {
        // Hold the merged result in a normal dictionary because the merge happens on one thread.
        var merged = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Walk through every partial dictionary.
        foreach (var partial in partials)
        {
            // Walk through every grouped entry inside the partial result.
            foreach (var pair in partial)
            {
                // Create the target bucket if it does not exist yet.
                if (!merged.TryGetValue(pair.Key, out var target))
                {
                    // Copy the local bucket values into the merged dictionary.
                    merged[pair.Key] = new GroupAccumulator
                    {
                        Count = pair.Value.Count,
                        Severity = pair.Value.Severity
                    };
                    continue;
                }

                // Add the local count into the merged bucket.
                target.Count += pair.Value.Count;

                // Keep the highest severity seen for that type.
                if (pair.Value.Severity > target.Severity)
                {
                    target.Severity = pair.Value.Severity;
                }
            }
        }

        // Return the merged result.
        return merged;
    }

    // Each strategy implements its own execution model but returns the same analysis shape.
    public abstract Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default);

    // Small mutable accumulator used only while grouping, not exposed outside the strategy.
    protected sealed class GroupAccumulator
    {
        // Count of how many times the error type appeared.
        public int Count { get; set; }

        // Severity for the error type.
        public SeverityLevel Severity { get; set; }
    }
}
