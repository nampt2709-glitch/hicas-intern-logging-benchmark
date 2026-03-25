using System.Globalization;
using LogAnalyzerTool.Models;
using LogAnalyzerTool.Services;
using LogAnalyzerTool.Services.Interfaces;
using LogAnalyzerTool.Strategies;

namespace LogAnalyzerTool.Tests;

[TestFixture]
public class GroupingStrategyTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 3, 25, 12, 0, 0, TimeSpan.Zero);

    public static IEnumerable<TestCaseData> StrategyCases
    {
        get
        {
            yield return new TestCaseData(new SequentialGroupingStrategy(new LogParserService()))
                .SetName("SyncSequentialStrategy_GroupsCorrectly");

            yield return new TestCaseData(new AsyncSequentialGroupingStrategy(new LogParserService()))
                .SetName("AsyncSequentialStrategy_GroupsCorrectly");

            yield return new TestCaseData(new TaskWhenAllGroupingStrategy(new LogParserService()))
                .SetName("TaskWhenAllStrategy_GroupsCorrectly");

            yield return new TestCaseData(new ParallelForEachGroupingStrategy(new LogParserService()))
                .SetName("ParallelForEachStrategy_GroupsCorrectly");

            yield return new TestCaseData(new ManualThreadGroupingStrategy(new LogParserService()))
                .SetName("ManualThreadStrategy_GroupsCorrectly");

            yield return new TestCaseData(new PlinqGroupingStrategy(new LogParserService()))
                .SetName("PlinqStrategy_GroupsCorrectly");
        }
    }

    [Test]
    public void LogParserService_ParsesValidLine()
    {
        var parser = new LogParserService();
        var line = BuildLine("ERR_AUTH_TIMEOUT", SeverityLevel.High, "AuthService", "Timeout during authentication.", BaseTime);

        var parsed = parser.TryParse(line, out var entry);

        Assert.That(parsed, Is.True);
        Assert.That(entry.Timestamp, Is.EqualTo(BaseTime));
        Assert.That(entry.ErrorType, Is.EqualTo("ERR_AUTH_TIMEOUT"));
        Assert.That(entry.Severity, Is.EqualTo(SeverityLevel.High));
        Assert.That(entry.Location, Is.EqualTo("AuthService"));
        Assert.That(entry.Message, Is.EqualTo("Timeout during authentication."));
        Assert.That(entry.RawLine, Is.EqualTo(line));
    }

    [Test]
    public void LogParserService_RejectsMalformedLine()
    {
        var parser = new LogParserService();

        var parsed = parser.TryParse("not a valid log row", out var entry);

        Assert.That(parsed, Is.False);
        Assert.That(entry.ErrorType, Is.EqualTo(string.Empty));
    }

    [Test]
    public async Task LogDataLoaderService_LoadsLinesAsync_ReturnsExactContent()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"logtool-tests-{Guid.NewGuid():N}.log");
        var expected = new[]
        {
            "line-1",
            "line-2",
            "line-3"
        };

        try
        {
            await File.WriteAllLinesAsync(tempFile, expected);

            var loader = new LogDataLoaderService();

            var loaded = await loader.LoadLinesAsync(tempFile);

            Assert.That(loaded, Is.EqualTo(expected));
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    [TestCaseSource(nameof(StrategyCases))]
    public async Task GroupingStrategies_GroupTheSameValidDataAndIgnoreInvalidLines(ILogGroupingStrategy strategy)
    {
        var filePath = @"C:\logs\sample.log";
        var lines = CreateSampleLines();

        var result = await strategy.GroupAsync(filePath, lines);

        Assert.That(result.StrategyName, Is.EqualTo(strategy.Name));
        Assert.That(result.SourceFilePath, Is.EqualTo(filePath));
        Assert.That(result.TotalErrors, Is.EqualTo(6));
        Assert.That(result.TotalTypes, Is.EqualTo(3));
        Assert.That(result.Groups, Has.Count.EqualTo(3));

        AssertGroup(result.Groups[0], "ERR_B", 3, SeverityLevel.High);
        AssertGroup(result.Groups[1], "ERR_A", 2, SeverityLevel.Low);
        AssertGroup(result.Groups[2], "ERR_C", 1, SeverityLevel.Critical);
    }

    [TestCaseSource(nameof(StrategyCases))]
    public async Task GroupingStrategies_OrderGroupsByCountThenName(ILogGroupingStrategy strategy)
    {
        var filePath = @"C:\logs\ordering.log";
        var lines = new[]
        {
            BuildLine("ZETA", SeverityLevel.Low, "L1", "m1", BaseTime),
            BuildLine("alpha", SeverityLevel.Medium, "L2", "m2", BaseTime.AddMinutes(1)),
            BuildLine("ZETA", SeverityLevel.Low, "L1", "m3", BaseTime.AddMinutes(2)),
            BuildLine("ALPHA", SeverityLevel.Medium, "L2", "m4", BaseTime.AddMinutes(3)),
            BuildLine("BETA", SeverityLevel.High, "L3", "m5", BaseTime.AddMinutes(4))
        };

        var result = await strategy.GroupAsync(filePath, lines);

        Assert.That(result.Groups, Has.Count.EqualTo(3));
        AssertGroup(result.Groups[0], "alpha", 2, SeverityLevel.Medium);
        AssertGroup(result.Groups[1], "ZETA", 2, SeverityLevel.Low);
        AssertGroup(result.Groups[2], "BETA", 1, SeverityLevel.High);
    }

    private static string[] CreateSampleLines()
    {
        return new[]
        {
            BuildLine("ERR_A", SeverityLevel.Low, "AuthService", "A-1", BaseTime),
            BuildLine("ERR_B", SeverityLevel.High, "PaymentWorker", "B-1", BaseTime.AddMinutes(1)),
            BuildLine("ERR_A", SeverityLevel.Low, "AuthService", "A-2", BaseTime.AddMinutes(2)),
            BuildLine("ERR_B", SeverityLevel.High, "PaymentWorker", "B-2", BaseTime.AddMinutes(3)),
            "",
            BuildLine("ERR_C", SeverityLevel.Critical, "CacheNode", "C-1", BaseTime.AddMinutes(4)),
            "this line is malformed",
            BuildLine("ERR_B", SeverityLevel.High, "PaymentWorker", "B-3", BaseTime.AddMinutes(5))
        };
    }

    private static string BuildLine(string errorType, SeverityLevel severity, string location, string message, DateTimeOffset timestamp)
    {
        return string.Join(" | ", new[]
        {
            timestamp.ToString("O", CultureInfo.InvariantCulture),
            errorType,
            severity.ToString(),
            location,
            message
        });
    }

    private static void AssertGroup(ErrorGroupItem actual, string expectedErrorType, int expectedCount, SeverityLevel expectedSeverity)
    {
        Assert.That(actual.ErrorType, Is.EqualTo(expectedErrorType));
        Assert.That(actual.Count, Is.EqualTo(expectedCount));
        Assert.That(actual.Severity, Is.EqualTo(expectedSeverity));
    }
}