using System.Text.Json;
using MediaExtractor.Infrastructure;

namespace MediaExtractor.Reporting;

/// <summary>Writes report_&lt;timestamp&gt;.json and report_&lt;timestamp&gt;.txt as new files (never overwrites).</summary>
public sealed class ReportWriter(IFileSystem fileSystem)
{
    /// <returns>The paths of the JSON and text report.</returns>
    public (string JsonPath, string TextPath) Write(string reportDirectory, string timestamp, RunReport report, string summaryText)
    {
        fileSystem.CreateDirectory(reportDirectory);
        string baseName = UniqueFileName.FindFreeBaseName(fileSystem, reportDirectory, $"report_{timestamp}", [".json", ".txt"]);
        string jsonPath = Path.Combine(reportDirectory, baseName + ".json");
        string textPath = Path.Combine(reportDirectory, baseName + ".txt");
        fileSystem.WriteNewTextFile(jsonPath, JsonSerializer.Serialize(report, JsonDefaults.Options) + Environment.NewLine);
        fileSystem.WriteNewTextFile(textPath, summaryText);
        return (jsonPath, textPath);
    }
}
