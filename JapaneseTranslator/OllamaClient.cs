using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JapaneseTranslator
{
    public class OllamaClient
    {
        private readonly string _apiUrl;
        private readonly string _modelName;
        private readonly double _temperature;
        private readonly double _topP;
        private readonly int _timeoutSeconds;
        private readonly HttpClient _httpClient;
        private static readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);

        public OllamaClient(OllamaConfig config)
        {
            _apiUrl = config.ApiUrl.TrimEnd('/');
            _modelName = config.ModelName;
            _temperature = config.Temperature;
            _topP = config.TopP;
            _timeoutSeconds = config.TimeoutSeconds;

            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(_timeoutSeconds)
            };
        }

        public string Generate(string prompt)
        {
            _semaphore.Wait(); // 確保同時只有一個 API 呼叫
            try
            {
                var requestData = new
                {
                    model = _modelName,
                    prompt = prompt,
                    stream = false,
                    options = new
                    {
                        temperature = _temperature,
                        top_p = _topP
                    }
                };

                string jsonRequest = JsonConvert.SerializeObject(requestData);
                var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

                var response = _httpClient.PostAsync($"{_apiUrl}/api/generate", content).Result;
                response.EnsureSuccessStatusCode();

                string responseBody = response.Content.ReadAsStringAsync().Result;
                var jsonResponse = JObject.Parse(responseBody);
                
                return jsonResponse["response"]?.ToString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                throw new Exception($"Ollama API 呼叫失敗: {ex.Message}", ex);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        public bool TestConnection()
        {
            try
            {
                var response = _httpClient.GetAsync($"{_apiUrl}/api/tags").Result;
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}
