using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SimpVid.Core;

public sealed class AiService
{
    // Reuse HTTP client with SharedClient
    private static readonly HttpClient SharedClient = new();
    private readonly HttpClient httpClient;

    // If the client is null, use the SharedClient, otherwise use client itself
    public AiService(HttpClient? client = null) => httpClient = client ?? SharedClient;

    // Asynchornously obtain multiple string
    public async IAsyncEnumerable<string> SummarizeAsync(string apiKey, string transcriptContent,
        string apiUrl, string modelName, string? videoTitle, string systemPrompt)
    {
        var requestBody = new JsonObject
        {
            ["model"] = modelName,
            ["messages"] = new JsonArray
    {
        new JsonObject
        {
            ["role"] = "system",
            ["content"] = systemPrompt
        },
        new JsonObject
        {
            ["role"] = "user",
            ["content"] = "Video Title:" + videoTitle + '\n' + "Transcript content:" + transcriptContent
        }
    },
            ["temperature"] = 0.5,
            ["stream"] = true // 1. Tell the API we want a stream back
        };

        string jsonPayload = requestBody.ToJsonString();

        using (var request = new HttpRequestMessage(HttpMethod.Post, apiUrl))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            // 2. Use ResponseHeadersRead to start processing the moment the server connects, instead of waiting for the full download
            using (HttpResponseMessage response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead))
            {
                if (!response.IsSuccessStatusCode)
                {
                    string error = await response.Content.ReadAsStringAsync();
                    throw new Exception($"({response.StatusCode})\nDetails:\n{error}");
                }

                // 3. Read the stream line by line
                using (Stream stream = await response.Content.ReadAsStreamAsync())
                using (StreamReader reader = new StreamReader(stream))
                {
                    // Break if the line is null
                    while (await reader.ReadLineAsync() is string line)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;

                        // 4. Server-Sent Events (SSE) usually prefix data with "data:"
                        if (line.StartsWith("data:"))
                        {
                            string data = line.Substring(5).Trim();

                            // The stream tells us it's finished by sending [DONE]
                            if (data == "[DONE]") break;

                            JsonDocument doc;
                            try
                            {
                                doc = JsonDocument.Parse(data);
                            }
                            catch (JsonException ex)
                            {
                                Debug.WriteLine("Json exception:", ex.Message);
                                continue;
                            }

                            using (doc)
                            {
                                var choices = doc.RootElement.GetProperty("choices");
                                if (choices.GetArrayLength() > 0)
                                {
                                    var delta = choices[0].GetProperty("delta");

                                    // In streaming mode, the text is inside 'delta.content' instead of 'message.content'
                                    // Check whether JSON has content attribute, confirm it is a string, and it is not null.
                                    if (delta.TryGetProperty("content", out var contentElement)
                                        && contentElement.ValueKind == JsonValueKind.String
                                        && contentElement.GetString() is string text)
                                    {
                                        yield return text; // The method may be continue executing
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
 }
