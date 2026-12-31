using System.Text;

namespace SimpVid.Core;

public sealed record UserSettings(string BaseUrl, string Model, string SystemPrompt);

public sealed class SettingsService
{
    public const string DefaultPrompt = "You are an expert AI summarizer. Summarize the following YouTube transcript into clear, structured paragraphs. You may use bullet points.\r\n\r\nNOTICE: Avoid using Markdown. Respond with Plain Text.";
    public string FilePath { get; }

    public SettingsService(string? directory = null)
    {
        // If the directory is null, then create a directory
        directory ??= Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData), "SimpVid Gist");
        FilePath = Path.Combine(directory, "userdata.txt");
    }

    public UserSettings Load()
    {
        if (!File.Exists(FilePath)) return new("", "", DefaultPrompt);
        using var reader = new StreamReader(FilePath, Encoding.UTF8);
        // If the read line is null, then let the line be an empty string / default system prompt
        return new(reader.ReadLine() ?? "", reader.ReadLine() ?? "",
            reader.EndOfStream ? DefaultPrompt : reader.ReadToEnd());
    }

    public void Save(UserSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(FilePath))!);
        File.WriteAllText(FilePath, $"{settings.BaseUrl}\n{settings.Model}\n{settings.SystemPrompt}", Encoding.UTF8);
    }
}
