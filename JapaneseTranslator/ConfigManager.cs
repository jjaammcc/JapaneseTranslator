using System;
using System.IO;

namespace JapaneseTranslator
{
    public class OllamaConfig
    {
        public string ApiUrl { get; set; }
        public string ModelName { get; set; }
        public double Temperature { get; set; }
        public double TopP { get; set; }
        public int TimeoutSeconds { get; set; }
        public int BatchSize { get; set; }
        public string Prompt { get; set; }
    }

    public class ConfigManager
    {
        private readonly string _baseDir;
        private readonly string _ollamaConfigPath;
        private readonly string _promptPath;

        public ConfigManager(string baseDir)
        {
            _baseDir = baseDir;
            _ollamaConfigPath = Path.Combine(_baseDir, "ollama_config.txt");
            _promptPath = Path.Combine(_baseDir, "prompt.txt");
        }

        public OllamaConfig LoadConfig()
        {
            var config = new OllamaConfig
            {
                ApiUrl = "http://localhost:11434",
                ModelName = "llama3.1",
                Temperature = 0.7,
                TopP = 0.9,
                TimeoutSeconds = 300,
                BatchSize = 10
            };

            // 載入 Ollama 設定
            if (File.Exists(_ollamaConfigPath))
            {
                var lines = File.ReadAllLines(_ollamaConfigPath);
                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                        continue;

                    var parts = line.Split(new[] { '=' }, 2);
                    if (parts.Length != 2)
                        continue;

                    string key = parts[0].Trim();
                    string value = parts[1].Trim();

                    switch (key.ToLower())
                    {
                        case "apiurl":
                        case "api_url":
                            config.ApiUrl = value;
                            break;
                        case "modelname":
                        case "model_name":
                        case "model":
                            config.ModelName = value;
                            break;
                        case "temperature":
                            if (double.TryParse(value, out double temp))
                                config.Temperature = temp;
                            break;
                        case "topp":
                        case "top_p":
                            if (double.TryParse(value, out double topP))
                                config.TopP = topP;
                            break;
                        case "timeout":
                        case "timeoutseconds":
                        case "timeout_seconds":
                            if (int.TryParse(value, out int timeout))
                                config.TimeoutSeconds = timeout;
                            break;
                        case "batchsize":
                        case "batch_size":
                            if (int.TryParse(value, out int batchSize))
                                config.BatchSize = batchSize;
                            break;
                    }
                }
            }
            else
            {
                // 建立預設設定檔
                CreateDefaultOllamaConfig();
            }

            // 載入 Prompt
            if (File.Exists(_promptPath))
            {
                config.Prompt = File.ReadAllText(_promptPath, System.Text.Encoding.UTF8);
            }
            else
            {
                // 建立預設 Prompt
                CreateDefaultPrompt();
                config.Prompt = File.ReadAllText(_promptPath, System.Text.Encoding.UTF8);
            }

            return config;
        }

        private void CreateDefaultOllamaConfig()
        {
            string defaultConfig = @"# Ollama API 設定檔
# 每行格式: 參數名稱=參數值

# API 網址
ApiUrl=http://localhost:11434

# 模型名稱
ModelName=llama3.1

# Temperature (0.0-1.0，數值越高越有創意)
Temperature=0.7

# Top P (0.0-1.0)
TopP=0.9

# 逾時時間（秒）
TimeoutSeconds=300

# 批次處理數量（一次翻譯幾個項目）
BatchSize=10
";
            File.WriteAllText(_ollamaConfigPath, defaultConfig, System.Text.Encoding.UTF8);
            Console.WriteLine($"已建立預設 Ollama 設定檔: {_ollamaConfigPath}");
        }

        private void CreateDefaultPrompt()
        {
            string defaultPrompt = @"你是一個專業的日文翻譯專家，請將以下日文文本翻譯成繁體中文。

翻譯要求：
1. 保持原文的語氣和風格
2. 使用自然流暢的繁體中文
3. 保留專有名詞和人名
4. 不要添加任何解釋或註解
5. 只輸出翻譯結果，格式為 JSON，key 保持不變，value 為翻譯後的繁體中文

請翻譯以下內容：";

            File.WriteAllText(_promptPath, defaultPrompt, System.Text.Encoding.UTF8);
            Console.WriteLine($"已建立預設 Prompt 檔案: {_promptPath}");
        }
    }
}
