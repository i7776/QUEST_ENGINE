using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace QuestEngine.Services
{
    public class OllamaService : IAiServices
    {
        private static readonly HttpClient _client = new HttpClient();

        public async Task<string> GetResponseAsync(string userPrompt, string systemInstructions)
        {
            string fullPrompt = $"IMPORTANT SYSTEM RULE: {systemInstructions}\n\nUser: {userPrompt}\nAssistant:";
            var requestData = new
            {
                model = "llama3",
                prompt = fullPrompt,
                stream = false,
                options = new
                {
                    stop = new string[] { "User:", "User", "Вы:", "<|end|>", "<|user|>" },
                    temperature = 0.7
                }
            };

            try
            {
                var response = await _client.PostAsJsonAsync("http://localhost:11434/api/generate", requestData);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<OllamaResponse>();
                    var text = result?.ResponseText ?? "Ошибка: пустой ответ";
                    int userIndex = text.IndexOf("User:");
                    if (userIndex != -1)
                    {
                        text = text.Substring(0, userIndex).Trim();
                    }
                    return text;
                }
                
                return $"Ошибка сервера: {response.StatusCode}";
            }

            catch (Exception ex)
            {
                return $"Ошибка связи: {ex.Message}";
            }

        }

        public class OllamaResponse
        {
            [JsonPropertyName("response")]
            public string ResponseText { get; set; } = string.Empty;
        }

    }
}
