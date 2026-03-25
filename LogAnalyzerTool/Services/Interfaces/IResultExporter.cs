// File purpose: Define the contract for exporting grouped results and benchmark rankings to CSV files.
namespace LogAnalyzerTool.Services.Interfaces;

// Keeping export behind an interface makes it easy to replace CSV with Excel, JSON, or database output later.
public interface IResultExporter
{
    // Export the grouped error list and the benchmark ranking into the Results folder.
    string ExportCsv(IReadOnlyList<StrategyRunResult> runs);
}
