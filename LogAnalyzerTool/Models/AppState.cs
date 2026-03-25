// File purpose: Keep the current UI state, selected file, and latest analysis so the nested menus can move cleanly.
namespace LogAnalyzerTool.Models;

// A small state holder avoids passing many parameters through every menu method.
public sealed class AppState
{
    // The currently selected log file, if one has been chosen.
    public string? CurrentLogFilePath { get; set; }

    // The latest analysis run produced by the selected strategies.
    public IReadOnlyList<StrategyRunResult> LatestRuns { get; set; } = Array.Empty<StrategyRunResult>();

    // The best ranked run from the last analysis session.
    public StrategyRunResult? BestRun { get; set; }
}
