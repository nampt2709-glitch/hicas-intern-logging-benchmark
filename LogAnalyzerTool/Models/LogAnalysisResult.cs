// File purpose: Store the full output of one grouping run so the console and CSV exporters can reuse the same data.
namespace LogAnalyzerTool.Models;

// One analysis result contains both the grouped items and summary values so nothing needs to be recalculated later.
public sealed class LogAnalysisResult
{
    // The name of the strategy that produced this result.
    public string StrategyName { get; init; } = string.Empty;

    // The file that was analyzed.
    public string SourceFilePath { get; init; } = string.Empty;

    // The total number of parsed log entries.
    public int TotalErrors { get; init; }

    // The number of distinct error types.
    public int TotalTypes { get; init; }

    // The elapsed time spent inside the strategy.
    public TimeSpan Elapsed { get; init; }

    // The grouped error items ordered by descending frequency.
    public IReadOnlyList<ErrorGroupItem> Groups { get; init; } = Array.Empty<ErrorGroupItem>();
}
