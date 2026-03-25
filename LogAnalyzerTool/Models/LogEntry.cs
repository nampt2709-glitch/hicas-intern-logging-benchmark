// File purpose: Represent a single parsed log line in a structured and strongly typed way.
namespace LogAnalyzerTool.Models;

// This class carries the parsed shape of one log record so grouping strategies can work with structured data instead of raw strings.
public sealed class LogEntry
{
    // The time when the error was logged.
    public DateTimeOffset Timestamp { get; init; }

    // The logical error type used for grouping.
    public string ErrorType { get; init; } = string.Empty;

    // The severity assigned to the error type.
    public SeverityLevel Severity { get; init; }

    // The component or location where the error occurred.
    public string Location { get; init; } = string.Empty;

    // The human-readable message for the error.
    public string Message { get; init; } = string.Empty;

    // The original raw line is kept for debugging and traceability.
    public string RawLine { get; init; } = string.Empty;
}
