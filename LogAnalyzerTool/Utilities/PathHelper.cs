// File purpose: Build project-relative output folders so generated logs and CSV results stay organized.
namespace LogAnalyzerTool.Utilities;

// This helper keeps all filesystem paths in one predictable place.
public static class PathHelper
{
    // The root output folder for generated logs.
    public static string GeneratedLogsFolder => Path.Combine(AppContext.BaseDirectory, "GeneratedLogs");

    // The root output folder for exported CSV files.
    public static string ResultsFolder => Path.Combine(AppContext.BaseDirectory, "Results");

    // Create a timestamped file name to reduce accidental overwrite risk.
    public static string BuildTimestampFileName(string prefix, string extension)
    {
        // Use an invariant timestamp so the file name stays safe across cultures.
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);

        // Return a predictable name that is still unique enough for normal use.
        return $"{prefix}_{stamp}.{extension.TrimStart('.')}";
    }
}
