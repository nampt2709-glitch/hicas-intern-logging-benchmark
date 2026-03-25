// File purpose: Export the grouped analysis and the benchmark ranking to CSV files inside the Results folder.
namespace LogAnalyzerTool.Services;

// CSV export is lightweight, portable, and easy to open in Excel or other spreadsheet tools.
public sealed class ResultExporterService : IResultExporter
{
    // Export the latest analysis run to a pair of CSV files and return the output folder path.
    public string ExportCsv(IReadOnlyList<StrategyRunResult> runs)
    {
        // Create the Results folder if it does not already exist.
        Directory.CreateDirectory(PathHelper.ResultsFolder);

        // Select the fastest run as the default grouped dataset to export.
        var bestRun = runs.OrderBy(x => x.Elapsed).FirstOrDefault();

        // Build the path for the grouped errors CSV.
        var groupedPath = Path.Combine(PathHelper.ResultsFolder, "grouped_errors.csv");

        // Build the path for the speed ranking CSV.
        var rankingPath = Path.Combine(PathHelper.ResultsFolder, "performance_ranking.csv");

        // Write the grouped result if at least one run exists.
        if (bestRun is not null)
        {
            // Open the grouped CSV for writing.
            using var groupedWriter = new StreamWriter(groupedPath, false, Encoding.UTF8);

            // Write the CSV header.
            groupedWriter.WriteLine("ErrorType,Count,Severity");

            // Write every grouped row.
            foreach (var item in bestRun.AnalysisResult.Groups)
            {
                // Escape any commas or quotes in the error type.
                var type = EscapeCsv(item.ErrorType);

                // Write one row containing the type, count, and severity.
                groupedWriter.WriteLine($"{type},{item.Count},{item.Severity}");
            }
        }

        // Write the ranking file for every strategy.
        using (var rankingWriter = new StreamWriter(rankingPath, false, Encoding.UTF8))
        {
            // Write the CSV header.
            rankingWriter.WriteLine("Rank,Strategy,ElapsedMilliseconds,TotalErrors,TotalTypes");

            // Sort by elapsed time so rank 1 is the fastest strategy.
            var ranked = runs.OrderBy(x => x.Elapsed).ToList();

            // Write every benchmark row.
            for (var i = 0; i < ranked.Count; i++)
            {
                // Pick the current strategy run.
                var item = ranked[i];

                // Escape the strategy name in case it ever contains commas.
                var strategy = EscapeCsv(item.StrategyName);

                // Write one row for the current ranking position.
                rankingWriter.WriteLine($"{i + 1},{strategy},{item.Elapsed.TotalMilliseconds:F2},{item.AnalysisResult.TotalErrors},{item.AnalysisResult.TotalTypes}");
            }
        }

        // Return the folder so the user knows where the files were saved.
        return PathHelper.ResultsFolder;
    }

    // Escape CSV text by doubling quotes and wrapping the value when needed.
    private static string EscapeCsv(string value)
    {
        // Return empty text as-is because it needs no escaping.
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        // Check whether the value contains characters that require quoting.
        var needsQuotes = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');

        // Double every quote to keep the CSV valid.
        var escaped = value.Replace("\"", "\"\"");

        // Wrap in quotes only when necessary.
        return needsQuotes ? $"\"{escaped}\"" : escaped;
    }
}
