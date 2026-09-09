using Project_Manager.Desktop.Models;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Project_Manager.Desktop.Services
{
    public sealed class WebSearchService
    {
        private const string SearchEndpoint =
            "https://api.tavily.com/search";

        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        public WebSearchService(
            string? apiKey = null)
        {
            _apiKey =
                string.IsNullOrWhiteSpace(apiKey)
                    ? Environment.GetEnvironmentVariable(
                        "TAVILY_API_KEY") ?? string.Empty
                    : apiKey;

            _httpClient =
                new HttpClient
                {
                    Timeout =
                        TimeSpan.FromSeconds(30)
                };
        }

        public async Task<WebSearchResult> SearchAsync(
            string query,
            string topic = "general",
            int maxResults = 5,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new WebSearchResult
                {
                    Query = query,
                    Success = false,
                    ErrorMessage =
                        "The search query cannot be empty."
                };
            }

            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                return new WebSearchResult
                {
                    Query = query,
                    Success = false,
                    ErrorMessage =
                        "Tavily API key is not configured."
                };
            }

            string normalizedTopic =
                string.Equals(
                    topic,
                    "news",
                    StringComparison.OrdinalIgnoreCase)
                    ? "news"
                    : "general";

            int normalizedMaxResults =
                Math.Clamp(
                    maxResults,
                    1,
                    8);

            var requestBody =
                new
                {
                    query =
                        query.Trim(),

                    search_depth =
                        "basic",

                    topic =
                        normalizedTopic,

                    max_results =
                        normalizedMaxResults,

                    include_answer =
                        false,

                    include_raw_content =
                        false,

                    include_images =
                        false,

                    safe_search =
                        true
                };

            string json =
                JsonSerializer.Serialize(
                    requestBody);

            using var request =
                new HttpRequestMessage(
                    HttpMethod.Post,
                    SearchEndpoint);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    _apiKey);

            request.Content =
                new StringContent(
                    json,
                    Encoding.UTF8,
                    "application/json");

            try
            {
                using HttpResponseMessage response =
                    await _httpClient.SendAsync(
                        request,
                        cancellationToken);

                string responseText =
                    await response.Content
                        .ReadAsStringAsync(
                            cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    return new WebSearchResult
                    {
                        Query =
                            query,

                        Success =
                            false,

                        ErrorMessage =
                            $"Web search failed: " +
                            $"{(int)response.StatusCode} " +
                            $"{response.ReasonPhrase}"
                    };
                }

                using JsonDocument document =
                    JsonDocument.Parse(
                        responseText);

                var result =
                    new WebSearchResult
                    {
                        Query =
                            query,

                        Success =
                            true,

                        SearchedAt =
                            DateTime.Now
                    };

                if (!document.RootElement
                        .TryGetProperty(
                            "results",
                            out JsonElement resultsElement) ||
                    resultsElement.ValueKind !=
                        JsonValueKind.Array)
                {
                    return result;
                }

                foreach (JsonElement item
                         in resultsElement.EnumerateArray())
                {
                    string title =
                        GetString(
                            item,
                            "title");

                    string url =
                        GetString(
                            item,
                            "url");

                    string content =
                        GetString(
                            item,
                            "content");

                    double score =
                        GetDouble(
                            item,
                            "score");

                    result.Results.Add(
                        new WebSearchItem
                        {
                            Title =
                                title,

                            Url =
                                url,

                            // Avoid sending extremely large
                            // search snippets into the LLM.
                            Content =
                                LimitLength(
                                    content,
                                    2500),

                            Score =
                                score
                        });
                }

                return result;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return new WebSearchResult
                {
                    Query =
                        query,

                    Success =
                        false,

                    ErrorMessage =
                        ex.Message
                };
            }
        }

        private static string GetString(
            JsonElement element,
            string propertyName)
        {
            if (!element.TryGetProperty(
                    propertyName,
                    out JsonElement property))
            {
                return string.Empty;
            }

            return property.ValueKind ==
                   JsonValueKind.String
                ? property.GetString()
                    ?? string.Empty
                : string.Empty;
        }

        private static double GetDouble(
            JsonElement element,
            string propertyName)
        {
            if (!element.TryGetProperty(
                    propertyName,
                    out JsonElement property))
            {
                return 0;
            }

            return property.TryGetDouble(
                out double value)
                ? value
                : 0;
        }

        private static string LimitLength(
            string text,
            int maximumLength)
        {
            if (string.IsNullOrEmpty(text) ||
                text.Length <= maximumLength)
            {
                return text;
            }

            return text.Substring(
                       0,
                       maximumLength) +
                   "...";
        }
    }
}