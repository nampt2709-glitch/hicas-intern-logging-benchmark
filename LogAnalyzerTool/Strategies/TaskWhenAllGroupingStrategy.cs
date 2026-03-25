// File purpose: Group log entries with task-based concurrency so chunks can be processed independently and merged later.
namespace LogAnalyzerTool.Strategies;

// This strategy shows task concurrency without using Parallel.ForEach, so the task model stays easy to see.
public sealed class TaskWhenAllGroupingStrategy : GroupingBase
{
    // Provide a readable benchmark label.
    public override string Name => "Task.WhenAll";

    // Reuse the common parser through the base class.
    public TaskWhenAllGroupingStrategy(ILogParserService parser) : base(parser)
    {
    }

    /*
        Concept:
        - The workload is split into independent chunks.
        - Each chunk is processed by a separate task.
        - The tasks run concurrently on the thread pool.

        How it works:
        - The input is divided into ranges.
        - Each task builds a local dictionary for its own range.
        - When all tasks complete, the local results are merged into one final result.

        Benefits:
        - Demonstrates task concurrency clearly.
        - Avoids shared-state contention during the hot path.
        - The task API makes the orchestration easy to read.

        Weaknesses:
        - Chunking and merge steps add overhead.
        - If the chunks are too small, task scheduling cost grows.
        - If the chunks are too large, load balancing becomes worse.
    */
    public override async Task<LogAnalysisResult> GroupAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        // Start timing before any task is created.
        var sw = Stopwatch.StartNew();

        // Split the input into a limited number of chunks so task overhead stays controlled.
        var chunks = ChunkLines(lines, Math.Max(1, Environment.ProcessorCount * 4));

        // Start one task per chunk.
        var tasks = chunks.Select(chunk => Task.Run(() => ProcessChunk(chunk, cancellationToken), cancellationToken)).ToArray();

        // Wait for all chunks to complete.
        var partials = await Task.WhenAll(tasks);

        // Merge every local result into one final dictionary.
        var merged = MergeAccumulators(partials);

        // Stop the timer after the merge is complete.
        sw.Stop();

        // Build the final analysis result.
        var result = BuildResult(filePath, Name, sw.Elapsed, merged);

        // Return the completed result.
        return result;
    }

    // Process one chunk on one task and return its local grouped data.
    private Dictionary<string, GroupAccumulator> ProcessChunk(IReadOnlyList<string> chunk, CancellationToken cancellationToken)
    {
        // Keep the work local so this task does not touch shared state in the hot path.
        var accumulator = new Dictionary<string, GroupAccumulator>(StringComparer.OrdinalIgnoreCase);

        // Walk through the chunk sequentially inside this task.
        for (var i = 0; i < chunk.Count; i++)
        {
            // Respect cancellation in long-running chunks.
            cancellationToken.ThrowIfCancellationRequested();

            // Parse the current line.
            if (!Parser.TryParse(chunk[i], out var entry))
            {
                // Ignore malformed input.
                continue;
            }

            // Update the local accumulator.
            AddToAccumulator(accumulator, entry);
        }

        // Return the chunk result to the caller.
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

        // Calculate a chunk size that keeps the number of tasks under control.
        var chunkSize = Math.Max(1, (int)Math.Ceiling(lines.Count / (double)desiredChunkCount));

        // Walk through the input by chunk.
        for (var start = 0; start < lines.Count; start += chunkSize)
        {
            // Determine the current slice length.
            var count = Math.Min(chunkSize, lines.Count - start);

            // Copy the slice into a compact array so the task can read it safely.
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
