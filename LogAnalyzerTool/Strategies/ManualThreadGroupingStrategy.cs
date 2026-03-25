// File purpose: Group log entries with manual threads so the low-level multithreading model stays visible.
namespace LogAnalyzerTool.Strategies;

// This strategy demonstrates explicit thread creation, partitioning, join, and merge behavior.
public sealed class ManualThreadGroupingStrategy : GroupingBase
{
    // Provide a readable benchmark label.
    public override string Name => "Manual Thread";

    // Reuse the common parser through the base class.
    public ManualThreadGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - The work is divided manually into partitions.
        - Each partition is processed by its own Thread.
        - Each thread uses local memory first, then the partial results are merged.

        How it works:
        - The input is cut into ranges.
        - Threads are started explicitly with Thread.Start.
        - After all threads join, the local dictionaries are merged.

        Benefits:
        - The threading model is fully visible and easy to study.
        - No dependence on higher-level parallel helpers.
        - Local accumulation avoids shared-state contention during the hot path.

        Weaknesses:
        - Thread creation and join add overhead.
        - Manual partitioning is more error-prone than higher-level APIs.
        - The merge step still costs time at the end.
    */
    public override Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        // Start timing before any thread is created.
        var sw = Stopwatch.StartNew();

        // Decide how many threads to create.
        var workerCount = Math.Max(1, Environment.ProcessorCount);

        // Split the input into slices that can be handled independently.
        var chunks = ChunkLines(lines, workerCount);

        // Store each thread's local dictionary in an array slot.
        var partialResults = new Dictionary<string, GroupAccumulator>[chunks.Count];

        // Create one thread per chunk.
        var threads = new Thread[chunks.Count];

        // Start each worker thread.
        for (var i = 0; i < chunks.Count; i++)
        {
            // Capture the loop index for the thread closure.
            var index = i;

            // Create the worker thread.
            threads[i] = new Thread(() =>
            {
                // Build one local accumulator for this thread.
                partialResults[index] = ProcessChunk(chunks[index], cancellationToken);
            });

            // Start the thread immediately.
            threads[i].Start();
        }

        // Wait for every thread to finish.
        foreach (var thread in threads)
        {
            // Join blocks the current thread until the worker exits.
            thread.Join();
        }

        // Collect the completed partial dictionaries and merge them into one final result.
        var completedPartials = partialResults.Where(result => result is not null).Select(result => result!).ToList();

        // Merge the local dictionaries into one final result.
        var merged = MergeAccumulators(completedPartials);

        // Stop timing after the merge is complete.
        sw.Stop();

        // Build the final analysis result.
        var result = BuildResult(filePath, Name, sw.Elapsed, merged);

        // Return the completed result.
        return Task.FromResult(result);
    }

    // Process one chunk on one thread and return its local grouped data.
    private Dictionary<string, GroupAccumulator> ProcessChunk(IReadOnlyList<string> chunk, CancellationToken cancellationToken)
    {
        // Keep the work local so the thread does not touch shared state while processing.
        var accumulator = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Walk through the current partition sequentially.
        foreach (var line in chunk)
        {
            // Respect cancellation while the thread is running.
            cancellationToken.ThrowIfCancellationRequested();

            // Parse one line.
            if (!Parser.TryParse(line, out var entry))
            {
                // Skip malformed data.
                continue;
            }

            // Update the local accumulator.
            AddToAccumulator(accumulator, entry);
        }

        // Return the local grouped result.
        return accumulator;
    }

    // Split the input into slices of roughly equal size.
    private static List<IReadOnlyList<string>> ChunkLines(IReadOnlyList<string> lines, int desiredChunkCount)
    {
        // Prepare the output list.
        var chunks = new List<IReadOnlyList<string>>();

        // Return early for empty input.
        if (lines.Count == 0)
        {
            return chunks;
        }

        // Calculate a chunk size that keeps the number of threads under control.
        var chunkSize = Math.Max(1, (int)Math.Ceiling(lines.Count / (double)desiredChunkCount));

        // Walk through the input by chunk.
        for (var start = 0; start < lines.Count; start += chunkSize)
        {
            // Determine the current slice length.
            var count = Math.Min(chunkSize, lines.Count - start);

            // Copy the slice into a compact array so the thread can read it safely.
            var slice = new string[count];
            for (var i = 0; i < count; i++)
            {
                // Copy the current line into the chunk array.
                slice[i] = lines[start + i];
            }

            // Store the chunk as a read-only list.
            chunks.Add(slice);
        }

        // Return the prepared chunks.
        return chunks;
    }
}
