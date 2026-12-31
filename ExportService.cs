using System.Text;
using System.Text.RegularExpressions;

namespace SimpVid.Core;

// videoTitle and timestamp are created as private variables.
public sealed class ExportService(string? videoTitle, DateTime timestamp)
{
    private readonly string exportTime = timestamp.ToString("yyyy-MM-dd, HH_mm_ss");

    public string SuggestedFileName =>
        Regex.Replace(
            $"{videoTitle} ({exportTime})",
            @"[\\/:*?""<>|]", // makes "\" treated as in a raw string.
            "_"
        );

    // WPF
    public void Write(string path, string transcript, string summary)
    {
        using var writer = new StreamWriter(path, false, Encoding.UTF8);
        WriteContent(writer, transcript, summary, checkPlaceholder: true);
    }

    // WinUI
    // StorageFile providers may not expose a writable local path.
    public string Format(string transcript, string summary)
    {
        using var writer = new StringWriter();
        WriteContent(writer, transcript, summary, checkPlaceholder: false);
        return writer.ToString();
    }

    private void WriteContent(TextWriter writer, string transcript, string summary, bool checkPlaceholder)
    {
        string timeAndDate = "SimpVid Gist Export at " + exportTime.Replace("_", ":");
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
            writer.WriteLine((string.IsNullOrWhiteSpace(summary) || (checkPlaceholder && summary.StartsWith("Sorry"))) ? "[No Summary Generated]" : summary);
        }

    }
}
