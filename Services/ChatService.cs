using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using TruYum.Models;

namespace TruYum.Services
{
    public class ChatService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<ChatService> _logger;
        private readonly string _deploymentName;
        private readonly string _endpoint;
        private readonly string _apiKey;

        // Azure OpenAI API version
        private const string ApiVersion = "2023-05-15";

        public ChatService(IHttpClientFactory httpFactory, IConfiguration config, ILogger<ChatService> logger)
        {
            _httpFactory = httpFactory;
            _config = config;
            _logger = logger;

            // Load config values safely
            _deploymentName = _config["AzureOpenAI:DeploymentName"]
                              ?? throw new InvalidOperationException("AzureOpenAI:DeploymentName missing in config");
            _endpoint = _config["AzureOpenAI:Endpoint"]
                        ?? throw new InvalidOperationException("AzureOpenAI:Endpoint missing in config");
            _apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY")
              ?? throw new InvalidOperationException("AZURE_OPENAI_KEY missing in environment variables");
        }

        public async Task<ChatResponse> GetResponseAsync(ChatRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
                return new ChatResponse { Reply = "Please provide a message." };

            try
            {
                var client = _httpFactory.CreateClient();

                // Add required headers
                client.DefaultRequestHeaders.Clear();
                client.DefaultRequestHeaders.Add("api-key", _apiKey);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                // 🔹 TruYum-aware system prompt
                var payload = new
                {
                    messages = new object[]
                    {
                        new { role = "system", content =
                            "You are TruYum’s AI assistant. " +
                            "TruYum is a food ordering application where users can register, login, browse menu items (veg / non-veg, active / inactive, categories), " +
                            "add items to their cart, and place orders. " +
                            "Admins can login to manage menu items and categories. " +
                            "When answering, act as if you are helping a TruYum customer or admin. " +
                            "Keep answers concise, polite, and helpful." },
                        new { role = "user", content = request.Message }
                    },
                    temperature = 0.7,
                    max_tokens = 600
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                // Build full request URL
                var requestUri = $"{_endpoint.TrimEnd('/')}/openai/deployments/{_deploymentName}/chat/completions?api-version={ApiVersion}";

                var resp = await client.PostAsync(requestUri, content);
                var respText = await resp.Content.ReadAsStringAsync();

                if (!resp.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Azure OpenAI returned {Status}. Body: {Body}", resp.StatusCode, respText);
                    return new ChatResponse { Reply = "⚠️ AI service returned an error. Try again later." };
                }

                // Parse the response
                using var doc = JsonDocument.Parse(respText);
                if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
                {
                    var first = choices[0];
                    if (first.TryGetProperty("message", out var messageObj) &&
                        messageObj.TryGetProperty("content", out var contentEl))
                    {
                        return new ChatResponse
                        {
                            Reply = contentEl.GetString() ?? string.Empty,
                            ConversationId = request.ConversationId ?? Guid.NewGuid().ToString()
                        };
                    }

                    if (first.TryGetProperty("text", out var textEl))
                    {
                        return new ChatResponse
                        {
                            Reply = textEl.GetString() ?? string.Empty,
                            ConversationId = request.ConversationId ?? Guid.NewGuid().ToString()
                        };
                    }
                }

                // Fallback if parsing fails
                var truncated = respText.Length > 1000 ? respText.Substring(0, 1000) + "..." : respText;
                return new ChatResponse { Reply = "⚠️ Could not parse AI response: " + truncated };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ChatService.GetResponseAsync failed");
                return new ChatResponse { Reply = "⚠️ Error contacting AI service — try again later." };
            }
        }
    }
}

