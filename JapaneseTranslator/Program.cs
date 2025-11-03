using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace JapaneseTranslator
{
    internal class Program
    {
        static void Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.WriteLine("=== 日文翻譯繁體中文工具 ===");
                Console.WriteLine();

                // 取得輸入檔案路徑
                string inputPath = GetInputPath(args);
                if (!File.Exists(inputPath))
                {
                    Console.WriteLine($"錯誤：找不到輸入檔案 {inputPath}");
                    return;
                }

                // 設定輸出路徑
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string outputDir = Path.Combine(exeDir, "output");
                Directory.CreateDirectory(outputDir);
                string outputPath = Path.Combine(outputDir, "translated.json");

                // 載入設定
                var configManager = new ConfigManager(exeDir);
                var config = configManager.LoadConfig();

                Console.WriteLine($"輸入檔案: {inputPath}");
                Console.WriteLine($"輸出檔案: {outputPath}");
                Console.WriteLine($"Ollama URL: {config.ApiUrl}");
                Console.WriteLine($"模型: {config.ModelName}");
                Console.WriteLine($"批次處理數量: {config.BatchSize}");
                Console.WriteLine();

                // 讀取 JSON 資料
                string jsonContent = File.ReadAllText(inputPath);
                var sourceData = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonContent);

                if (sourceData == null || sourceData.Count == 0)
                {
                    Console.WriteLine("錯誤：JSON 檔案為空或格式不正確");
                    return;
                }

                Console.WriteLine($"載入 {sourceData.Count} 個項目");
                Console.WriteLine();

                // 初始化服務
                var progressTracker = new ProgressTracker(Path.Combine(exeDir, "progress.db"));
                var ollamaClient = new OllamaClient(config);
                var translationService = new TranslationService(
                    ollamaClient,
                    progressTracker,
                    config.Prompt,
                    config.BatchSize
                );

                // 執行翻譯
                var translatedData = translationService.TranslateJson(sourceData);

                // 儲存結果
                string outputJson = JsonConvert.SerializeObject(translatedData, Formatting.Indented);
                File.WriteAllText(outputPath, outputJson, System.Text.Encoding.UTF8);

                Console.WriteLine();
                Console.WriteLine($"翻譯完成！結果已儲存至: {outputPath}");
                Console.WriteLine("按任意鍵結束...");
                Console.ReadKey();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"發生錯誤: {ex.Message}");
                Console.WriteLine($"詳細資訊: {ex.StackTrace}");
                Console.WriteLine("按任意鍵結束...");
                Console.ReadKey();
            }
        }

        static string GetInputPath(string[] args)
        {
            if (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
            {
                return args[0];
            }

            Console.Write("請輸入 JSON 檔案路徑: ");
            string path = Console.ReadLine();
            return path?.Trim('"') ?? string.Empty;
        }
    }
}
