// File purpose: Load the selected log file into memory once so every strategy benchmarks the same input data.
namespace LogAnalyzerTool.Services;

// This service isolates file I/O from the benchmark strategies so the comparison focuses on processing style.
public sealed class LogDataLoaderService : ILogDataLoaderService
{
    // Use a large buffer so large files are read efficiently and consistently.
    private const int BufferSize = 1 << 20;

    /*
        Concept:
        - This method performs asynchronous file loading once before benchmarking starts.
        - The file is read line by line and stored in memory so each strategy can process the exact same input.

        How it works:
        - FileStream is opened with asynchronous I/O enabled.
        - StreamReader.ReadLineAsync is awaited until the end of the file.
        - Every line is added to a List<string> and returned as a read-only snapshot.

        Benefits:
        - All strategies share the same input data, which makes the benchmark fair.
        - File reading is removed from the strategy timing window, so only processing style differs.
        - The app can reuse the same preloaded lines for multiple strategies without rereading the file.

        Weaknesses:
        - Memory usage can become large for very big logs because all lines are loaded at once.
        - The loading phase itself is not part of the strategy benchmark.
        - For extremely large logs, streaming would be more memory efficient, but less fair for this comparison.
    */
    public async Task<IReadOnlyList<string>> LoadLinesAsync(string filePath, CancellationToken cancellationToken = default)
    {
        // Pre-allocate a list with a moderate default capacity so it can grow efficiently.
        var lines = new List<string>(capacity: 1 << 20);

        // Open the file stream with async I/O so the load phase does not block while waiting for disk data.
        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: BufferSize,
            options: FileOptions.Asynchronous | FileOptions.SequentialScan);

        // Wrap the stream in a reader so line parsing stays simple.
        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: BufferSize);

        // Keep reading until the end of the file.
        while (true)
        {
            // Respect cancellation before the next awaited read.
            cancellationToken.ThrowIfCancellationRequested();

            // Await the next line from the file.
            var line = await reader.ReadLineAsync();

            // Stop when the file ends.
            if (line is null)
            {
                break;
            }

            // Store the line so every strategy can process the exact same content.
            lines.Add(line);
        }

        // Return a read-only view over the loaded lines.
        return lines;
    }
}
