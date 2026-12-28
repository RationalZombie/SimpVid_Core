# SimpVid Core

SimpVid Core is the .NET 10 library behind [SimpVid Gist WPF](https://github.com/RationalZombie/SimpVid_Gist_WPF) and [SimpVid Gist WinUI](https://github.com/RationalZombie/SimpVid_Gist_WinUI3). It retrieves YouTube captions, streams AI summaries, saves user preferences, and exports transcripts to text files.

The library has no WPF or WinUI dependencies. The host application handles controls, dialogs, and error messages. You can extract and export captions without an AI API key.

## Build from source

With the .NET 10 SDK installed, run these commands from the directory where you keep your repositories.

```sh
git clone https://github.com/RationalZombie/SimpVid_Core.git
dotnet build SimpVid_Core/SimpVid_Core.csproj -c Release
```

The build restores [YoutubeExplode 6.6.4](https://www.nuget.org/packages/YoutubeExplode/6.6.4). Core builds as a class library. To launch the desktop app, follow the WPF setup below.

### Develop with WPF

Clone [SimpVid_Gist_WPF](https://github.com/RationalZombie/SimpVid_Gist_WPF) alongside this repository. The WPF project uses a relative project reference, so keep the two repository folders under the same parent.

```sh
git clone https://github.com/RationalZombie/SimpVid_Gist_WPF.git
dotnet build SimpVid_Gist_WPF/SimpVid_Gist_WPF.slnx
```

On Windows, open `SimpVid_Gist_WPF.slnx` in Visual Studio with the .NET desktop development workload installed. Select `SimpVid_Gist_WPF` as the startup project and press **F5**. Rebuilding the app picks up local changes to Core.

## Extract and export a transcript

This example runs in a .NET 10 console app that references `SimpVid_Core.csproj`. Pass a YouTube URL or video ID as the first argument and an optional caption language code as the second.

```csharp
using SimpVid.Core;

if (args.Length == 0)
{
    Console.WriteLine("Usage: dotnet run -- <video-url-or-id> [language-code]");
    return;
}

var transcripts = new TranscriptService();
var language = args.Length > 1 ? args[1] : "en";
var result = await transcripts.ExtractAsync(args[0], language);

if (result.Text is null)
{
    Console.WriteLine($"No captions found for '{language}'.");
    Console.WriteLine("Available codes: " + string.Join(", ", result.AvailableLanguages));
    return;
}

var export = new ExportService(result.Title, DateTime.Now);
var path = export.SuggestedFileName + ".txt";
export.Write(path, result.Text, string.Empty);
Console.WriteLine($"Saved {path}");
```

[TranscriptService](TranscriptService.cs) selects the first track whose language code matches exactly, ignoring case. For example, `en` and `en-US` are distinct. A missing track returns a null `Text` value. A matching track with no usable caption lines returns an empty string. Network and parsing errors can throw exceptions.

[ExportService](ExportService.cs) writes UTF-8 text with the video title, export time, transcript, and optional summary. An empty summary omits the summary section. Writing to an existing path replaces its contents.

## Stream a summary

Run this snippet after the transcript example. Set the three environment variables in your host process. The endpoint must be a complete OpenAI-compatible Chat Completions URL, including the path such as `/v1/chat/completions`.

```csharp
static string Required(string name) =>
    Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException($"Missing {name}");

var ai = new AiService();
await foreach (var chunk in ai.SummarizeAsync(
    apiKey: Required("SIMPVID_API_KEY"),
    transcriptContent: result.Text,
    apiUrl: Required("SIMPVID_API_URL"),
    modelName: Required("SIMPVID_MODEL"),
    videoTitle: result.Title,
    systemPrompt: SettingsService.DefaultPrompt))
{
    Console.Write(chunk);
}
```

[AiService](AiService.cs) sends the video title, full transcript, and system prompt to the configured endpoint using bearer authentication. Use an endpoint you trust. The service reads server-sent events from `data:` lines, yields text from `choices[0].delta.content`, and stops at `[DONE]` or the end of the stream.

## Settings

[SettingsService](SettingsService.cs) reads and writes `UserSettings(BaseUrl, Model, SystemPrompt)`. On Windows, the default file is `%APPDATA%\SimpVid Gist\userdata.txt`. The first two lines store the endpoint and model name. The remaining lines hold the system prompt.

If the file is missing, `Load()` returns an empty endpoint and model name with the default prompt. `Save()` creates the directory if needed. The settings file is plain text and has no API key field. Keep credentials out of the URL and prompt.
