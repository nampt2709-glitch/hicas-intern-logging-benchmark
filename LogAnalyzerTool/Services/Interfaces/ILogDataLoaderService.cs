// File purpose: Define the shared file-loading contract so every strategy receives the same preloaded input data.
namespace LogAnalyzerTool.Services.Interfaces;

// The loader abstraction keeps file reading outside the benchmark strategies so only the processing model changes.
public interface ILogDataLoaderService
{
    // Load every line from the selected log file using one consistent implementation.
    Task<IReadOnlyList<string>> LoadLinesAsync(string filePath, CancellationToken cancellationToken = default);
}
