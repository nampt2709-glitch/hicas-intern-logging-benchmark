// File purpose: Parse one text line into a structured log entry using the file format used by the generator.
namespace LogAnalyzerTool.Services;

// Parsing is intentionally small and deterministic so all grouping strategies see identical data.
public sealed class LogParserService : ILogParserService
{
    // The delimiter is fixed so line parsing remains fast and easy to reason about.
    private const char Delimiter = '|';

    // TryParse converts one raw line into a LogEntry if the expected format is present.
    public bool TryParse(string line, out LogEntry entry)
    {
        // Start with a safe default so the out parameter is always initialized.
        entry = new LogEntry();

        // Ignore empty lines early to avoid unnecessary work.
        if (string.IsNullOrWhiteSpace(line))
        {
            // Return false because no useful data exists here.
            return false;
        }

        // Split the line into its fixed fields.
        var parts = line.Split(Delimiter, StringSplitOptions.TrimEntries);

        // Reject malformed lines that do not have the expected five columns.
        if (parts.Length != 5)
        {
            // Return false because the parser cannot trust the input shape.
            return false;
        }

        // Parse the timestamp using the round-trip format produced by the generator.
        if (!DateTimeOffset.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var timestamp))
        {
            // Return false because a bad time stamp means the line is not valid enough for analysis.
            return false;
        }

        // Parse the severity text into the enum.
        if (!Enum.TryParse<SeverityLevel>(parts[2], ignoreCase: true, out var severity))
        {
            // Return false because the severity is part of the analysis summary.
            return false;
        }

        // Build the final structured entry after all validations pass.
        entry = new LogEntry
        {
            // Keep the original time stamp.
            Timestamp = timestamp,

            // Store the error type for grouping.
            ErrorType = parts[1],

            // Store the severity for reporting.
            Severity = severity,

            // Store the location for context.
            Location = parts[3],

            // Store the original message for tracing.
            Message = parts[4],

            // Keep the raw text for debugging and auditing.
            RawLine = line
        };

        // Signal success because the line was fully parsed.
        return true;
    }
}
