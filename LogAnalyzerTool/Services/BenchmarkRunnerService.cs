// File purpose: Run every available grouping strategy one by one, measure them, rank them, and print the analysis to the console.
namespace LogAnalyzerTool.Services;

// This service keeps the benchmark orchestration separate from the UI menus so the code stays easier to maintain.
public sealed class BenchmarkRunnerService
{
    // Hold the strategies that will be compared.
    private readonly IReadOnlyList<ILogGroupingStrategy> _strategies;

    // Hold the parser only so the runner can pass it into strategies at construction time.
    public BenchmarkRunnerService(IReadOnlyList<ILogGroupingStrategy> strategies)
    {
        // Store the available strategies for later execution.
        _strategies = strategies;
    }

    // Run every strategy sequentially so each method gets a fair and isolated timing window.
    public async Task<IReadOnlyList<StrategyRunResult>> RunAllAsync(string filePath, IReadOnlyList<string> lines, CancellationToken cancellationToken = default)
    {
        // Create a list to store the measured results.
        var results = new List<StrategyRunResult>(_strategies.Count);

        // Go through the strategies one by one.
        foreach (var strategy in _strategies)
        {
            // Respect cancellation between strategy runs.
            cancellationToken.ThrowIfCancellationRequested();

            // Perform a quick garbage collection to reduce interference from previous runs.
            GC.Collect();

            // Wait for pending finalizers so timing noise is a bit lower.
            GC.WaitForPendingFinalizers();

            // Collect once more so each benchmark starts from a cleaner baseline.
            GC.Collect();

            // Ask the strategy to group the file.
            var analysis = await strategy.GroupAsync(filePath, lines, cancellationToken);

            // Wrap the result together with the time for ranking and export.
            results.Add(new StrategyRunResult
            {
                StrategyName = strategy.Name,
                Elapsed = analysis.Elapsed,
                AnalysisResult = analysis
            });

            // Print one compact summary to the console right away.
            PrintCompactSummary(analysis);
        }

        // Rank the strategies from fastest to slowest.
        var ranked = results
            .OrderBy(x => x.Elapsed)
            .ToList();

        // Print the final ranking table.
        PrintRanking(ranked);

        // Return the ranked results to the caller.
        return ranked;
    }

    // Print a compact summary for one strategy so the user can see progress without flooding the console.
    private static void PrintCompactSummary(LogAnalysisResult result)
    {
        // Add a blank line so each strategy block is visually separated.
        Console.WriteLine();

        // Show the strategy name.
        Console.WriteLine($"Strategy: {result.StrategyName}");

        // Show the elapsed time.
        Console.WriteLine($"Elapsed: {result.Elapsed.TotalMilliseconds:N2} ms");

        // Show the total number of log rows analyzed.
        Console.WriteLine($"Total errors: {result.TotalErrors}");

        // Show the number of unique error types.
        Console.WriteLine($"Total types: {result.TotalTypes}");

        // Tell the user how many items will be shown on screen.
        var maxToShow = Math.Min(20, result.Groups.Count);

        // Show the top groups so the console stays readable.
        Console.WriteLine($"Top {maxToShow} grouped error types:");

        // Print the first few grouped rows.
        foreach (var item in result.Groups.Take(maxToShow))
        {
            // Show the type, count, and severity in one line.
            Console.WriteLine($"  - {item.ErrorType} | Count: {item.Count} | Severity: {item.Severity}");
        }

        // Warn the user when the data set contains more groups than the console preview shows.
        if (result.Groups.Count > maxToShow)
        {
            // Explain that the CSV export contains the full list.
            Console.WriteLine($"  ... {result.Groups.Count - maxToShow} more types omitted here. Full details will be exported to CSV.");
        }
    }

    // Print the speed ranking after every strategy has completed.
    private static void PrintRanking(IReadOnlyList<StrategyRunResult> ranked)
    {
        // Add a blank line before the ranking table.
        Console.WriteLine();

        // Show a simple heading for the ranking section.
        Console.WriteLine("Speed ranking from fastest to slowest:");

        // Print each strategy in order.
        for (var i = 0; i < ranked.Count; i++)
        {
            // Capture the current item.
            var item = ranked[i];

            // Display the rank together with the timing result.
            Console.WriteLine($"{i + 1}. {item.StrategyName} - {item.Elapsed.TotalMilliseconds:N2} ms");
        }

        // Add a closing blank line for readability.
        Console.WriteLine();
    }
}
