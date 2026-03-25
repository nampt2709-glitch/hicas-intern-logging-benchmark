// File purpose: Define a common contract for every grouping implementation so they can be benchmarked fairly.
namespace LogAnalyzerTool.Services.Interfaces;

// Each strategy does the same grouping work with a different execution model.
public interface ILogGroupingStrategy
{
    // Human readable strategy name for console output and CSV export.
    string Name { get; }

    // Execute the grouping algorithm over the same preloaded log lines and return a detailed result.
    Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default);
}
