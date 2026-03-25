// File purpose: Define the contract for creating a large synthetic error log file.
namespace LogAnalyzerTool.Services.Interfaces;

// The interface follows dependency inversion so the menu only depends on an abstraction.
public interface ILogGeneratorService
{
    // Generate a large log file with the requested number of lines and distinct error types.
    string GenerateLargeLogFile(int lineCount, int distinctTypeCount);
}
