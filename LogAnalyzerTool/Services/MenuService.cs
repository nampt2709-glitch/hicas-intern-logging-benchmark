// File purpose: Drive the nested console menus, keep the application state, and connect generation, loading, benchmarking, and export together.
namespace LogAnalyzerTool.Services;

// The menu service is the high-level UI coordinator for the console application.
public sealed class MenuService
{
    // The generator creates large synthetic log files.
    private readonly ILogGeneratorService _generator;

    // The loader reads the selected file once so every strategy gets the same data.
    private readonly ILogDataLoaderService _loader;

    // The runner executes all grouping strategies and ranks them.
    private readonly BenchmarkRunnerService _benchmarkRunner;

    // The exporter saves CSV files.
    private readonly IResultExporter _exporter;

    // The app state stores the current file and last analysis.
    private readonly AppState _state = new();

    // Create the menu service from the needed dependencies.
    public MenuService(ILogGeneratorService generator, ILogDataLoaderService loader, BenchmarkRunnerService benchmarkRunner, IResultExporter exporter)
    {
        // Save the generator dependency.
        _generator = generator;

        // Save the loader dependency.
        _loader = loader;

        // Save the benchmark runner dependency.
        _benchmarkRunner = benchmarkRunner;

        // Save the exporter dependency.
        _exporter = exporter;
    }

    // Run the complete application menu loop until the user exits.
    public async Task RunAsync()
    {
        // Keep the outer menu alive until the user chooses to exit.
        while (true)
        {
            // Show the main menu and capture the choice.
            var choice = ReadChoice("===== LOG ANALYZER TOOL =====", new[]
            {
                "1. Bắt đầu",
                "0. Thoát"
            });

            // Handle the selected main menu item.
            switch (choice)
            {
                // Start the second-level menu.
                case 1:
                    await RunStartMenuAsync();
                    break;

                // Exit the entire application.
                case 0:
                    return;
            }
        }
    }

    // Show the second-level menu after the user starts the tool.
    private async Task RunStartMenuAsync()
    {
        // Keep the inner menu alive until the user goes back or exits.
        while (true)
        {
            // Show the start submenu.
            var choice = ReadChoice("===== BẮT ĐẦU =====", new[]
            {
                "1. Tạo file log lỗi",
                "2. Làm nhiệm vụ",
                "3. Quay về",
                "0. Thoát"
            });

            // React to the user's choice.
            switch (choice)
            {
                // Generate a large synthetic log file.
                case 1:
                    CreateLogFile();
                    break;

                // Move to the analysis menu.
                case 2:
                    await RunTaskMenuAsync();
                    break;

                // Go back to the main menu.
                case 3:
                    return;

                // Exit the application.
                case 0:
                    Environment.Exit(0);
                    return;
            }
        }
    }

    // Generate a large error log file for testing.
    private void CreateLogFile()
    {
        // Ask for the number of lines using a default value if the user presses Enter.
        var lineCount = ReadIntWithDefault("Nhập số dòng log cần tạo", 10_000_000);

        // Ask for the number of distinct error types to create.
        var distinctTypes = ReadIntWithDefault("Nhập số loại lỗi khác nhau", 1000);

        // Show a message before generation starts.
        Console.WriteLine("Đang tạo file log lỗi lớn...");

        // Generate the file using the dedicated service.
        var path = _generator.GenerateLargeLogFile(lineCount, distinctTypes);

        // Tell the user where the file was saved.
        Console.WriteLine($"Đã tạo xong file log: {path}");
    }

    // Show the task menu where the user can select a file and run all grouping strategies.
    private async Task RunTaskMenuAsync()
    {
        // Keep looping until the user backs out or exits.
        while (true)
        {
            // Show the task submenu.
            var choice = ReadChoice("===== LÀM NHIỆM VỤ =====", new[]
            {
                "1. Chọn log lỗi từ máy",
                "2. Quay lại",
                "0. Thoát chương trình"
            });

            // Handle the task submenu choice.
            switch (choice)
            {
                // Ask the user for a log file and analyze it.
                case 1:
                    await SelectFileAndAnalyzeAsync();
                    break;

                // Return to the previous menu.
                case 2:
                    return;

                // Exit the application immediately.
                case 0:
                    Environment.Exit(0);
                    return;
            }
        }
    }

    // Let the user enter a file path and then run every grouping strategy.
    private async Task SelectFileAndAnalyzeAsync()
    {
        // Ask the user for the file path.
        var filePath = ReadExistingFilePath("Nhập đường dẫn file log lỗi");

        // Store the path in the application state.
        _state.CurrentLogFilePath = filePath;

        // Load the file once so every benchmark strategy receives the exact same input data.
        Console.WriteLine("Đang nạp dữ liệu log vào bộ nhớ...");
        var lines = await _loader.LoadLinesAsync(filePath);

        // Show a simple progress message.
        Console.WriteLine("Đang phân tích file log...");

        // Run all available strategies and rank them.
        var runs = await _benchmarkRunner.RunAllAsync(filePath, lines);

        // Store the latest benchmark output in memory.
        _state.LatestRuns = runs;

        // Store the best result for quick export use.
        _state.BestRun = runs.OrderBy(x => x.Elapsed).FirstOrDefault();

        // Show the follow-up menu.
        await RunPostAnalysisMenuAsync();
    }

    // Show the menu that appears after the grouping task has completed.
    private async Task RunPostAnalysisMenuAsync()
    {
        // Keep the menu alive until the user chooses to leave it.
        while (true)
        {
            // Print the message requested in the prompt.
            Console.WriteLine("Nhiệm vụ hoàn tất! Giờ bạn muốn tôi làm gì tiếp?");

            // Show the next-step options.
            var choice = ReadChoice("===== SAU KHI HOÀN TẤT =====", new[]
            {
                "1. Xuất ra file CSV",
                "2. Chọn file log khác",
                "3. Quay về",
                "0. Thoát"
            });

            // Handle the selected action.
            switch (choice)
            {
                // Export the latest benchmark data to CSV.
                case 1:
                    await RunExportMenuAsync();
                    break;

                // Go back and choose another file immediately.
                case 2:
                    await SelectFileAndAnalyzeAsync();
                    return;

                // Return to the task menu.
                case 3:
                    return;

                // Exit the application.
                case 0:
                    Environment.Exit(0);
                    return;
            }
        }
    }

    // Export the latest data and then show the final navigation menu.
    private async Task RunExportMenuAsync()
    {
        // Export the CSV files using the stored results.
        var folder = _exporter.ExportCsv(_state.LatestRuns);

        // Show the location of the exported files.
        Console.WriteLine($"Đã xuất CSV vào thư mục: {folder}");

        // Keep the export follow-up menu alive.
        while (true)
        {
            // Ask what the user wants next.
            var choice = ReadChoice("===== XUẤT CSV HOÀN TẤT =====", new[]
            {
                "1. Xuất lại CSV",
                "2. Chọn lại file log lỗi",
                "3. Quay về menu chính",
                "0. Thoát chương trình"
            });

            // Handle the follow-up selection.
            switch (choice)
            {
                // Export the same latest result again.
                case 1:
                    folder = _exporter.ExportCsv(_state.LatestRuns);
                    Console.WriteLine($"Đã xuất lại CSV vào thư mục: {folder}");
                    break;

                // Ask for another file and run the benchmark again.
                case 2:
                    await SelectFileAndAnalyzeAsync();
                    return;

                // Return all the way to the first menu.
                case 3:
                    return;

                // Exit immediately.
                case 0:
                    Environment.Exit(0);
                    return;
            }
        }
    }

    // Read a menu choice and validate that it is one of the allowed numbers.
    private static int ReadChoice(string title, IReadOnlyList<string> options)
    {
        // Print the menu title.
        Console.WriteLine();
        Console.WriteLine(title);

        // Print each option line.
        foreach (var option in options)
        {
            // Write one visible option for the user.
            Console.WriteLine(option);
        }

        // Build the allowed choice set from the option prefixes.
        var allowedChoices = options
            .Select(option => option.Split('.', 2)[0])
            .Select(prefix => int.TryParse(prefix, out var value) ? value : (int?)null)
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .ToHashSet();

        // Loop until a valid choice is entered.
        while (true)
        {
            // Ask the user for the choice number.
            Console.Write("Chọn: ");

            // Read the next input line from the console.
            var input = Console.ReadLine();

            // Try to parse the number.
            if (int.TryParse(input, out var choice) && allowedChoices.Contains(choice))
            {
                // Return the valid choice.
                return choice;
            }

            // Tell the user the input was invalid.
            Console.WriteLine("Lựa chọn không hợp lệ, vui lòng thử lại.");
        }
    }

    // Read an existing file path from the console and keep prompting until the path exists.
    private static string ReadExistingFilePath(string prompt)
    {
        // Keep asking until a valid file path is entered.
        while (true)
        {
            // Prompt the user.
            Console.Write($"{prompt}: ");

            // Read the raw path text.
            var path = Console.ReadLine()?.Trim().Trim('"');

            // Reject blank values early.
            if (string.IsNullOrWhiteSpace(path))
            {
                // Tell the user the input was empty.
                Console.WriteLine("Đường dẫn không được để trống.");
                continue;
            }

            // Check whether the file exists.
            if (File.Exists(path))
            {
                // Return the valid path.
                return path;
            }

            // Inform the user that the file was not found.
            Console.WriteLine("Không tìm thấy file. Hãy nhập lại đường dẫn hợp lệ.");
        }
    }

    // Read an integer value and use a default when the user presses Enter.
    private static int ReadIntWithDefault(string prompt, int defaultValue)
    {
        // Keep asking until a valid integer is entered.
        while (true)
        {
            // Print the prompt with the default value.
            Console.Write($"{prompt} [mặc định {defaultValue}]: ");

            // Read the raw input text.
            var input = Console.ReadLine();

            // Use the default when the user does not type anything.
            if (string.IsNullOrWhiteSpace(input))
            {
                // Return the default value immediately.
                return defaultValue;
            }

            // Parse the text into an integer.
            if (int.TryParse(input, out var value) && value > 0)
            {
                // Return the valid positive value.
                return value;
            }

            // Tell the user the value must be a positive integer.
            Console.WriteLine("Giá trị không hợp lệ, vui lòng nhập số nguyên dương.");
        }
    }
}
