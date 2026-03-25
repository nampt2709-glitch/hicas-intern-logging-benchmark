// File purpose: Create a huge synthetic log file so the analyzer can test performance on realistic-sized data.
namespace LogAnalyzerTool.Services;

// This service uses synchronous streaming writes because one sequential file is faster and simpler than adding unnecessary thread overhead.
public sealed class LogGeneratorService : ILogGeneratorService
{
    // The parser and analyzer expect this exact separator in every generated line.
    private const string Separator = " | ";

    // Generate a large log file with the requested line count and type count.
    public string GenerateLargeLogFile(int lineCount, int distinctTypeCount)
    {
        // Make sure the output folder exists before writing anything.
        Directory.CreateDirectory(PathHelper.GeneratedLogsFolder);

        // Build a stable file name so the user can find the generated test log easily.
        var filePath = Path.Combine(PathHelper.GeneratedLogsFolder, PathHelper.BuildTimestampFileName("error_log", "log"));

        // Prepare a type catalog once so the loop can reuse cached values instead of rebuilding them on every line.
        var catalog = BuildCatalog(distinctTypeCount);

        // Use a buffered stream to reduce disk overhead during the huge write operation.
        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read, bufferSize: 1 << 20);

        // Wrap the stream in a writer so text output stays simple.
        using var writer = new StreamWriter(stream, Encoding.UTF8, bufferSize: 1 << 20);

        // Create one random generator for the entire file build.
        var random = Random.Shared;

        // Capture a reference time so the log looks realistic.
        var now = DateTimeOffset.Now;

        // Write each line one by one to avoid holding millions of lines in memory.
        for (var i = 0; i < lineCount; i++)
        {
            // Pick a random entry from the catalog to create variety.
            var sample = catalog[random.Next(catalog.Count)];

            // Create a timestamp that appears naturally spread over time.
            var timestamp = now.AddSeconds(-random.Next(0, 60 * 60 * 24 * 30)).AddMilliseconds(random.Next(0, 1000));

            // Build one log line in the expected pipe-separated format.
            var line = string.Concat(
                timestamp.ToString("O", CultureInfo.InvariantCulture),
                Separator,
                sample.ErrorType,
                Separator,
                sample.Severity,
                Separator,
                sample.Location,
                Separator,
                sample.Message
            );

            // Write the line directly to the file stream.
            writer.WriteLine(line);

            // Flush occasionally so the OS buffer does not hold too much data for too long.
            if (i > 0 && i % 250_000 == 0)
            {
                // Force the current buffer to disk so very large files feel more stable during generation.
                writer.Flush();
            }
        }

        // Flush everything at the end so the file is complete.
        writer.Flush();

        // Return the final path so the menu can show the user where the file is.
        return filePath;
    }

    // Build a synthetic catalog of unique error types with varied severities and locations.
    private static List<GeneratedErrorType> BuildCatalog(int distinctTypeCount)
    {
        // Normalize the requested count so the generator always has a valid positive size.
        var count = Math.Max(100, distinctTypeCount);

        // Create the target list with enough capacity to reduce reallocations.
        var catalog = new List<GeneratedErrorType>(count);

        // Use a few text pools so the final names look more like real issues.
        var domains = new[] { "Auth", "Payment", "Database", "Cache", "Api", "Queue", "File", "Network", "Report", "Sync" };
        var actions = new[] { "Timeout", "Failure", "Rejected", "Corrupted", "Missing", "Conflict", "Overflow", "Unavailable", "Decode", "Invalid" };
        var targets = new[] { "Service", "Worker", "Controller", "Repository", "Gateway", "Adapter", "Processor", "Handler", "Pipeline", "Agent" };
        var locations = new[] { "AuthService", "BillingWorker", "OrderController", "InventoryRepository", "GatewayNode", "ReportEngine", "SyncAgent", "ApiRouter", "QueueConsumer", "FileWatcher" };
        var messages = new[] { "Operation failed during processing.", "The subsystem returned an unexpected result.", "Retry limit reached while handling the request.", "Data shape did not match the expected schema.", "An external dependency became unavailable.", "The request was rejected because validation failed.", "A cached value could not be refreshed.", "The stream closed before completion.", "The transaction could not be finalized.", "A timeout was detected in the workflow." };

        // Generate unique names by combining different word pools with the index.
        for (var i = 1; i <= count; i++)
        {
            // Build a readable type identifier that still scales to many thousands of unique values.
            var errorType = $"ERR_{i:D5}_{domains[i % domains.Length]}_{actions[i % actions.Length]}_{targets[i % targets.Length]}";

            // Assign a severity in a repeating but non-trivial pattern.
            var severity = i % 17 == 0 ? SeverityLevel.Critical : i % 7 == 0 ? SeverityLevel.High : i % 3 == 0 ? SeverityLevel.Medium : SeverityLevel.Low;

            // Give each type a primary location for context.
            var location = locations[i % locations.Length];

            // Attach a message that looks like a realistic production failure.
            var message = messages[i % messages.Length];

            // Add the generated entry to the catalog.
            catalog.Add(new GeneratedErrorType(errorType, severity, location, message));
        }

        // Return the full catalog to the caller.
        return catalog;
    }

    // This private record stores the generated metadata for one unique error type.
    private sealed record GeneratedErrorType(string ErrorType, SeverityLevel Severity, string Location, string Message);
}
