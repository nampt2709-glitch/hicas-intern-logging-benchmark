// File purpose: Wrap a strategy result with its measured time so ranking and export remain straightforward.
namespace LogAnalyzerTool.Models;

// This object is separate from LogAnalysisResult because the runner needs a lightweight ranking view.
public sealed class StrategyRunResult
{
    // The grouping strategy name.
    public string StrategyName { get; init; } = string.Empty;

    // The measured elapsed time for this strategy.
    public TimeSpan Elapsed { get; init; }

    // The detailed grouping result.
    public LogAnalysisResult AnalysisResult { get; init; } = new LogAnalysisResult();
}
