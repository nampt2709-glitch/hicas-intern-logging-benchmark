// File purpose: Assemble all dependencies and start the console application.
namespace LogAnalyzerTool;

// The program entry point keeps composition at the top so the rest of the app stays focused on behavior.
internal static class Program
{
    // Main starts the menu loop and wires the concrete services together.
    private static async Task Main()
    {
        // Build the parser service once because every strategy will reuse it.
        ILogParserService parser = new LogParserService();

        // Build the generator service for synthetic log file creation.
        ILogGeneratorService generator = new LogGeneratorService();

        // Build the shared loader so every strategy receives the exact same preloaded lines.
        ILogDataLoaderService loader = new LogDataLoaderService();

        // Build every grouping strategy that will be benchmarked.
        IReadOnlyList<ILogGroupingStrategy> strategies = new ILogGroupingStrategy[]
        {
            new SequentialGroupingStrategy(parser),
            new AsyncSequentialGroupingStrategy(parser),
            new TaskWhenAllGroupingStrategy(parser),
            new ParallelForEachGroupingStrategy(parser),
            new ManualThreadGroupingStrategy(parser),
            new PlinqGroupingStrategy(parser)
        };

        // Create the runner that coordinates all strategies.
        var benchmarkRunner = new BenchmarkRunnerService(strategies);

        // Create the CSV exporter.
        IResultExporter exporter = new ResultExporterService();

        // Create the menu controller that owns the user experience.
        var menu = new MenuService(generator, loader, benchmarkRunner, exporter);

        // Start the application.
        await menu.RunAsync();
    }
}
