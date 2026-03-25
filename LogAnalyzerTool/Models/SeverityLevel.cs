// File purpose: Define the severity levels that a generated or parsed log entry can carry.
namespace LogAnalyzerTool.Models;

// Severity is kept as an enum because it is compact, fast to compare, and easy to export to CSV.
public enum SeverityLevel
{
    // Lowest severity used for warnings and low-risk issues.
    Low = 0,

    // Medium severity used for issues that deserve attention but are not critical.
    Medium = 1,

    // High severity used for serious failures that likely need immediate attention.
    High = 2,

    // Critical severity used for events that may represent system-wide outages or data loss risk.
    Critical = 3
}
