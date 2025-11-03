using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JapaneseTranslator
{
    public class TranslationService
    {
        private readonly OllamaClient _ollamaClient;
        private readonly ProgressTracker _progressTracker;
        private readonly string _promptTemplate;
        private readonly int _batchSize;

        public TranslationService(
            OllamaClient ollamaClient, 
            ProgressTracker progressTracker, 
            string promptTemplate, 
            int batchSize)
        {
            _ollamaClient = ollamaClient;
            _progressTracker = progressTracker;
            _promptTemplate = promptTemplate;
            _batchSize = batchSize;
        }

        public Dictionary<string, string> TranslateJson(Dictionary<string, string> sourceData)
        {
            var result = new Dictionary<string, string>();
            var toTranslate = new Dictionary<string, string>();

            int totalItems = sourceData.Count;
            int processedItems = 0;
            int skippedItems = 0;

            Console.WriteLine("檢查已翻譯項目與非日文項目...");

            // 先檢查哪些項目已經翻譯過，以及哪些項目不是日文
            foreach (var kvp in sourceData)
            {
                if (_progressTracker.IsTranslated(kvp.Key))
                {
                    string cached = _progressTracker.GetTranslation(kvp.Key);
                    result[kvp.Key] = cached;
                    skippedItems++;
                }
                else if (!ContainsJapanese(kvp.Value))
                {
                    // 非日文項目，直接複製原文並標記為已翻譯
                    result[kvp.Key] = kvp.Value;
                    _progressTracker.SaveTranslation(kvp.Key, kvp.Value, kvp.Value);
                    skippedItems++;
                    Console.WriteLine($"  跳過非日文項目: {kvp.Key}");
                }
                else
                {
                    toTranslate[kvp.Key] = kvp.Value;
                }
            }

            Console.WriteLine($"已翻譯/非日文: {skippedItems} 項");
            Console.WriteLine($"待翻譯: {toTranslate.Count} 項");
            Console.WriteLine();

            if (toTranslate.Count == 0)
            {
                Console.WriteLine("所有項目都已翻譯完成！");
                return result;
            }

            // 批次翻譯
            var batches = CreateBatches(toTranslate, _batchSize);
            int batchNumber = 1;

            foreach (var batch in batches)
            {
                int retryCount = 0;
                const int maxRetries = 3;
                bool batchSuccess = false;

                while (!batchSuccess && retryCount < maxRetries)
                {
                    try
                    {
                        if (retryCount > 0)
                        {
                            Console.WriteLine($"重試批次 {batchNumber} (第 {retryCount} 次)...");
                        }
                        else
                        {
                            Console.WriteLine($"處理批次 {batchNumber}/{batches.Count} ({batch.Count} 項)...");
                        }

                        var batchJson = JsonConvert.SerializeObject(batch, Formatting.Indented);
                        string prompt = $"{_promptTemplate}\n\n{batchJson}";

                        Console.WriteLine($"  呼叫 Ollama API...");
                        string response = _ollamaClient.Generate(prompt);

                        // 解析翻譯結果
                        var translatedBatch = ParseTranslationResponse(response, batch);

                        // 驗證回應項目數量
                        if (translatedBatch.Count != batch.Count)
                        {
                            Console.WriteLine($"  警告: 回應項目數量不符 (預期: {batch.Count}, 實際: {translatedBatch.Count})");
                            
                            // 檢查缺少哪些項目
                            var missingKeys = batch.Keys.Except(translatedBatch.Keys).ToList();
                            if (missingKeys.Count > 0)
                            {
                                Console.WriteLine($"  缺少的項目: {string.Join(", ", missingKeys)}");
                                throw new Exception($"回應缺少 {missingKeys.Count} 個項目");
                            }
                        }

                        // 檢查翻譯結果是否與原文相同
                        var unchangedItems = new List<string>();
                        foreach (var kvp in translatedBatch)
                        {
                            if (batch.ContainsKey(kvp.Key) && kvp.Value == batch[kvp.Key])
                            {
                                unchangedItems.Add(kvp.Key);
                            }
                        }

                        if (unchangedItems.Count > 0)
                        {
                            Console.WriteLine($"  警告: 發現 {unchangedItems.Count} 個項目翻譯結果與原文相同");
                            foreach (var key in unchangedItems)
                            {
                                Console.WriteLine($"    - {key}: {batch[key]}");
                            }
                            
                            // 如果超過一半的項目沒有翻譯，視為翻譯失敗
                            if (unchangedItems.Count > batch.Count / 2)
                            {
                                throw new Exception($"超過一半的項目({unchangedItems.Count}/{batch.Count})未被翻譯");
                            }
                            else
                            {
                                Console.WriteLine($"  繼續處理 (未翻譯項目數量在可接受範圍內)");
                            }
                        }

                        // 儲存結果
                        foreach (var kvp in translatedBatch)
                        {
                            result[kvp.Key] = kvp.Value;
                            _progressTracker.SaveTranslation(kvp.Key, batch[kvp.Key], kvp.Value);
                            processedItems++;
                        }

                        Console.WriteLine($"  完成 ({processedItems}/{toTranslate.Count})");
                        Console.WriteLine();

                        batchSuccess = true;
                        batchNumber++;
                    }
                    catch (Exception ex)
                    {
                        retryCount++;
                        Console.WriteLine($"  批次處理失敗: {ex.Message}");
                        
                        if (retryCount >= maxRetries)
                        {
                            Console.WriteLine($"  已達最大重試次數 ({maxRetries})，跳過此批次");
                            Console.WriteLine();
                            batchNumber++;
                        }
                        else
                        {
                            Console.WriteLine($"  準備重試...");
                            System.Threading.Thread.Sleep(2000); // 等待 2 秒後重試
                        }
                    }
                }
            }

            Console.WriteLine($"翻譯完成統計:");
            Console.WriteLine($"  總項目: {totalItems}");
            Console.WriteLine($"  使用快取: {skippedItems}");
            Console.WriteLine($"  新翻譯: {processedItems}");

            return result;
        }

        private List<Dictionary<string, string>> CreateBatches(Dictionary<string, string> data, int batchSize)
        {
            var batches = new List<Dictionary<string, string>>();
            var currentBatch = new Dictionary<string, string>();

            foreach (var kvp in data)
            {
                currentBatch[kvp.Key] = kvp.Value;

                if (currentBatch.Count >= batchSize)
                {
                    batches.Add(currentBatch);
                    currentBatch = new Dictionary<string, string>();
                }
            }

            if (currentBatch.Count > 0)
            {
                batches.Add(currentBatch);
            }

            return batches;
        }

        private Dictionary<string, string> ParseTranslationResponse(string response, Dictionary<string, string> originalBatch)
        {
            try
            {
                // 嘗試直接解析 JSON
                var translated = JsonConvert.DeserializeObject<Dictionary<string, string>>(response);
                if (translated != null && translated.Count > 0)
                {
                    return translated;
                }
            }
            catch
            {
                // 如果直接解析失敗，嘗試從回應中提取 JSON
            }

            try
            {
                // 嘗試找出 JSON 區塊
                int jsonStart = response.IndexOf('{');
                int jsonEnd = response.LastIndexOf('}');

                if (jsonStart >= 0 && jsonEnd > jsonStart)
                {
                    string jsonPart = response.Substring(jsonStart, jsonEnd - jsonStart + 1);
                    var translated = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonPart);
                    if (translated != null && translated.Count > 0)
                    {
                        return translated;
                    }
                }
            }
            catch
            {
                // 繼續嘗試其他方法
            }

            // 如果都失敗，拋出例外讓上層重試
            throw new Exception("無法從回應中解析出有效的 JSON 格式");
        }

        /// <summary>
        /// 檢查文字是否包含日文字符
        /// </summary>
        private bool ContainsJapanese(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // 日文字符範圍：
            // 平假名: \u3040-\u309F
            // 片假名: \u30A0-\u30FF
            // 漢字（CJK統一表意文字）: \u4E00-\u9FFF
            // 片假名音標擴展: \u31F0-\u31FF
            // 日文符號: \u3000-\u303F
            
            // 注意：漢字範圍會同時匹配中文，所以我們需要更精確的判斷
            // 如果包含平假名或片假名，肯定是日文
            Regex japaneseRegex = new Regex(@"[\u3040-\u309F\u30A0-\u30FF\u31F0-\u31FF]");
            
            return japaneseRegex.IsMatch(text);
        }
    }
}
