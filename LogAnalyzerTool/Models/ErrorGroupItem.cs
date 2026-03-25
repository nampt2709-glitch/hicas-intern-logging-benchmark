// File purpose: Hold one grouped error type together with its count and severity for reporting and export.
namespace LogAnalyzerTool.Models;

// A simple DTO is ideal here because the report is read-only after grouping finishes.
public sealed class ErrorGroupItem
{
    // The error type name used as the grouping key.
    public string ErrorType { get; init; } = string.Empty;

    // The number of times this error type appeared in the log.
    public int Count { get; init; }

    // The severity assigned to this error type.
    public SeverityLevel Severity { get; init; }
}
