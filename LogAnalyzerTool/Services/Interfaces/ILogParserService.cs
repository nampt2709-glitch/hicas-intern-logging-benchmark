// File purpose: Define how a raw log line is converted into a structured log entry.
namespace LogAnalyzerTool.Services.Interfaces;

// Parsing is isolated so all strategies share the same parsing rules.
public interface ILogParserService
{
    // Try to parse one raw line and return a structured entry when successful.
    bool TryParse(string line, out LogEntry entry);
}
