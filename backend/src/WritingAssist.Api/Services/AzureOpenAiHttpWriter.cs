using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WritingAssist.Core.Contracts;

namespace WritingAssist.Api.Services
{
    public class AzureOpenAiHttpWriter : IAiWriter
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AzureOpenAiHttpWriter> _logger;

        public AzureOpenAiHttpWriter(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<AzureOpenAiHttpWriter> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public async IAsyncEnumerable<string> StreamAsync(AssistRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var endpoint = _configuration["AzureOpenAI:Endpoint"];
            var apiKey = _configuration["AzureOpenAI:ApiKey"];
            var deployment = _configuration["AzureOpenAI:Deployment"];
            var apiVersion = _configuration["AzureOpenAI:ApiVersion"] ?? "2024-02-15-preview";

            if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(deployment))
            {
                await foreach (var chunk in StubStreamAsync(request, cancellationToken))
                {
                    yield return chunk;
                }

                yield break;
            }

            var systemPrompt = "You are an AI writing assistant embedded in an editor. Return only the rewritten text, with no preamble.";
            var userPrompt = BuildPrompt(request);

            var url = $"{endpoint.TrimEnd('/')}/openai/deployments/{Uri.EscapeDataString(deployment)}/chat/completions?api-version={Uri.EscapeDataString(apiVersion)}";

            var payload = new
            {
                stream = true,
                temperature = 0.3,
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt },
                }
            };

            var client = _httpClientFactory.CreateClient();
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Headers.Add("api-key", apiKey);
            httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync();
                if (line == null)
                {
                    break;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (!line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var data = line.Substring("data:".Length).Trim();
                if (data == "[DONE]")
                {
                    break;
                }

                var content = TryExtractDeltaContent(data);
                if (!string.IsNullOrEmpty(content))
                {
                    yield return content;
                }
            }
        }

        private static string BuildPrompt(AssistRequest request)
        {
            var action = request.Action.ToString();
            var input = request.Text ?? string.Empty;

            return $"Action: {action}\n\nText:\n{input}";
        }

        private string TryExtractDeltaContent(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);

                // Expected shape: { choices: [ { delta: { content: "..." } } ] }
                if (!doc.RootElement.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
                {
                    return string.Empty;
                }

                var choice0 = choices[0];
                if (!choice0.TryGetProperty("delta", out var delta))
                {
                    return string.Empty;
                }

                if (delta.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                {
                    return content.GetString() ?? string.Empty;
                }

                return string.Empty;
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Failed to parse SSE JSON chunk");
                return string.Empty;
            }
        }

        private static async IAsyncEnumerable<string> StubStreamAsync(AssistRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var input = request.Text ?? string.Empty;

            var simulated = $"{input.Trim()}\n\n[Stubbed suggestion] Consider shortening sentences and using active voice.";

            foreach (var piece in Chunk(simulated, 24))
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Delay(35, cancellationToken);
                yield return piece;
            }
        }

        private static IEnumerable<string> Chunk(string text, int size)
        {
            if (string.IsNullOrEmpty(text))
            {
                yield break;
            }

            for (var i = 0; i < text.Length; i += size)
            {
                yield return text.Substring(i, Math.Min(size, text.Length - i));
            }
        }
    }
}
