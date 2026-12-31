using System.Text;
using YoutubeExplode;

namespace SimpVid.Core;

public sealed record TranscriptResult(string Title, string? Text, string[] AvailableLanguages);

public sealed class TranscriptService
{
    private readonly YoutubeClient client = new();

    // Not having a video title is now allowed.
    public Task<TranscriptResult> ExtractAsync(string videoInput, string language,
        IProgress<string>? progress = null) =>
        ExtractAsync(videoInput, language, progress, allowMissingTitle: false);

    public async Task<TranscriptResult> ExtractAsync(string videoInput, string language,
        IProgress<string>? progress, bool allowMissingTitle)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(videoInput);
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        var captions = client.Videos.ClosedCaptions;
        var manifest = await captions.GetManifestAsync(videoInput).ConfigureAwait(false);
        string title = string.Empty;
        try
        {
            title = (await client.Videos.GetAsync(videoInput).ConfigureAwait(false)).Title;
        }
        catch (Exception ex) when (allowMissingTitle && ex is not OperationCanceledException)
        {
            // Caption downloads can succeed independently of the metadata request.
            // There goes the logs of not successfully obtaining the title.
        }
        // ToArray() to go throungh the sequence.
        var languages = manifest.Tracks.Select(t => t.Language.Code)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        // Find the first track to equal to selected langauge
        var info = manifest.Tracks.FirstOrDefault(t =>
            string.Equals(t.Language.Code, language, StringComparison.OrdinalIgnoreCase));
        if (info is null)
            return new(title, null, languages);

        // If the pregress is not null, then report the progress.
        progress?.Report("Downloading transcript...");
        var track = await captions.GetAsync(info).ConfigureAwait(false);
        var text = new StringBuilder();
        foreach (var caption in track.Captions)
            if (!string.IsNullOrWhiteSpace(caption.Text))
                text.AppendLine(caption.Text);

        return new(title, text.ToString(), languages);
    }
}
