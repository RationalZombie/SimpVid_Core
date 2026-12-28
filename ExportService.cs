using System.Text;
using System.Text.RegularExpressions;

namespace SimpVid.Core;

public sealed class ExportService(string? videoTitle, DateTime timestamp)
{
    private readonly string exportTime = timestamp.ToString("yyyy-MM-dd, HH_mm_ss");

    public string SuggestedFileName =>
        Regex.Replace(
            $"{videoTitle} ({exportTime})",
            @"[\\/:*?""<>|]",
            "_"
        );

    public void Write(string path, string transcript, string summary)
    {
        string timeAndDate = "SimpVid Gist Export at " + exportTime.Replace("_", ":");
        using var writer = new StreamWriter(path, false, Encoding.UTF8);
        // First line of the file: overall video info (same text as the file name).
        writer.WriteLine(string.IsNullOrWhiteSpace(videoTitle) ? $"{timeAndDate}" : videoTitle + "\n" + timeAndDate);
        writer.WriteLine();

        writer.WriteLine("========================================");
        writer.WriteLine("           YOUTUBE TRANSCRIPT           ");
        writer.WriteLine("========================================");
        writer.WriteLine(transcript);

        if (!string.IsNullOrEmpty(summary))
        {
            writer.WriteLine();
            writer.WriteLine("========================================");
            writer.WriteLine("               AI SUMMARY               ");
            writer.WriteLine("========================================");
            writer.WriteLine((string.IsNullOrWhiteSpace(summary) || summary.StartsWith("Sorry")) ? "[No Summary Generated]" : summary);
        }

    }
}
