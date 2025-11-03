# 日文翻譯繁體中文工具

使用 Ollama 將日文 JSON 資料翻譯成繁體中文的 C# Console 程式。

## 功能特色

- ✅ 使用 Ollama API 進行翻譯
- ✅ 支援 .NET Framework 4.8
- ✅ JSON 格式輸入/輸出
- ✅ 可自訂 Prompt（存放在文字檔）
- ✅ 可設定 Ollama 參數（存放在文字檔）
- ✅ 批次處理（可指定每次 API 呼叫處理的項目數）
- ✅ 同時間只允許一次 API 呼叫
- ✅ 使用 SQLite 記錄翻譯進度
- ✅ 支援中斷續傳（避免重複翻譯）

## 系統需求

- Windows 作業系統
- .NET Framework 4.8
- Ollama (需先安裝並啟動)

## 建置專案

### 使用 Visual Studio
1. 開啟 `JapaneseTranslator.sln`
2. 還原 NuGet 套件
3. 建置專案

### 使用 MSBuild (命令列)
```bash
# 還原 NuGet 套件
nuget restore JapaneseTranslator.sln

# 建置專案
msbuild JapaneseTranslator.sln /p:Configuration=Release
```

## 使用方式

### 1. 設定 Ollama
編輯 `ollama_config.txt` 設定檔：

```
ApiUrl=http://localhost:11434
ModelName=llama3.1
Temperature=0.7
TopP=0.9
TimeoutSeconds=300
BatchSize=10
```

### 2. 自訂翻譯 Prompt
編輯 `prompt.txt` 檔案，自訂翻譯指令。

### 3. 準備輸入 JSON
輸入檔案格式範例：
```json
{
  "原文1": "原文1",
  "原文2": "原文2",
  "原文3": "原文3"
}
```

### 4. 執行程式

#### 方法一：命令列參數
```bash
JapaneseTranslator.exe "C:\path\to\input.json"
```

#### 方法二：互動式輸入
直接執行程式，然後輸入檔案路徑：
```bash
JapaneseTranslator.exe
```

### 5. 查看結果
翻譯結果會儲存在 `output\translated.json`：
```json
{
  "原文1": "譯文1",
  "原文2": "譯文2",
  "原文3": "譯文3"
}
```

## 進度管理

程式會自動建立 `progress.db` SQLite 資料庫來記錄翻譯進度。

### 優點
- 中斷後重新執行會自動跳過已翻譯的項目
- 避免重複呼叫 API
- 節省時間和資源

### 清除進度
如需重新翻譯所有項目，請刪除 `progress.db` 檔案。

## 專案結構

```
JapaneseTranslator/
├── Program.cs              # 主程式進入點
├── ConfigManager.cs        # 設定檔管理
├── OllamaClient.cs        # Ollama API 客戶端
├── TranslationService.cs  # 翻譯服務邏輯
├── ProgressTracker.cs     # 進度追蹤（SQLite）
├── prompt.txt             # 翻譯 Prompt 模板
├── ollama_config.txt      # Ollama 設定檔
└── output/                # 輸出目錄
    └── translated.json    # 翻譯結果
```

## NuGet 套件

- Newtonsoft.Json 13.0.3
- System.Data.SQLite.Core 1.0.118.0

## 注意事項

1. 確保 Ollama 服務正在運行
2. 確認模型已下載（例如：`ollama pull llama3.1`）
3. 批次大小可根據模型性能調整
4. 翻譯大型檔案時請耐心等待
5. 建議定期備份 `progress.db` 檔案

## 疑難排解

### Ollama 連線失敗
- 檢查 Ollama 是否正在運行：`ollama list`
- 確認 API URL 設定正確
- 確認防火牆設定

### 翻譯結果格式錯誤
- 調整 Prompt，要求更明確的 JSON 輸出格式
- 降低 Temperature 參數（例如：0.3）
- 嘗試不同的模型

### 記憶體不足
- 減少 BatchSize 數值
- 分批處理大型 JSON 檔案

## 授權

此專案僅供學習和個人使用。

## 更新日誌

### v1.0.0 (2025-11-03)
- 初始版本發布
- 支援批次翻譯
- 實作進度追蹤功能
