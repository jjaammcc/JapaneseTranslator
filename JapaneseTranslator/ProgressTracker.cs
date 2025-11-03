using System;
using System.Data.SQLite;
using System.IO;

namespace JapaneseTranslator
{
    public class ProgressTracker : IDisposable
    {
        private readonly string _dbPath;
        private SQLiteConnection _connection;

        public ProgressTracker(string dbPath)
        {
            _dbPath = dbPath;
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            bool dbExists = File.Exists(_dbPath);
            SQLiteConnectionStringBuilder builder = new SQLiteConnectionStringBuilder();
            builder.DataSource = _dbPath;
            _connection = new SQLiteConnection(builder.ToString());
            _connection.Open();

            if (!dbExists)
            {
                string createTableSql = @"
                    CREATE TABLE IF NOT EXISTS TranslationProgress (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        OriginalKey TEXT NOT NULL UNIQUE,
                        OriginalText TEXT NOT NULL,
                        TranslatedText TEXT NOT NULL,
                        TranslatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS idx_original_key ON TranslationProgress(OriginalKey);
                ";

                using (var command = new SQLiteCommand(createTableSql, _connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public bool IsTranslated(string key)
        {
            string sql = "SELECT COUNT(*) FROM TranslationProgress WHERE OriginalKey = @key";
            using (var command = new SQLiteCommand(sql, _connection))
            {
                command.Parameters.AddWithValue("@key", key);
                long count = (long)command.ExecuteScalar();
                return count > 0;
            }
        }

        public string GetTranslation(string key)
        {
            string sql = "SELECT TranslatedText FROM TranslationProgress WHERE OriginalKey = @key";
            using (var command = new SQLiteCommand(sql, _connection))
            {
                command.Parameters.AddWithValue("@key", key);
                var result = command.ExecuteScalar();
                return result?.ToString() ?? string.Empty;
            }
        }

        public void SaveTranslation(string key, string originalText, string translatedText)
        {
            string sql = @"
                INSERT OR REPLACE INTO TranslationProgress (OriginalKey, OriginalText, TranslatedText, TranslatedAt)
                VALUES (@key, @original, @translated, @timestamp)
            ";

            using (var command = new SQLiteCommand(sql, _connection))
            {
                command.Parameters.AddWithValue("@key", key);
                command.Parameters.AddWithValue("@original", originalText);
                command.Parameters.AddWithValue("@translated", translatedText);
                command.Parameters.AddWithValue("@timestamp", DateTime.Now);
                command.ExecuteNonQuery();
            }
        }

        public int GetTotalTranslated()
        {
            string sql = "SELECT COUNT(*) FROM TranslationProgress";
            using (var command = new SQLiteCommand(sql, _connection))
            {
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        public void ClearProgress()
        {
            string sql = "DELETE FROM TranslationProgress";
            using (var command = new SQLiteCommand(sql, _connection))
            {
                command.ExecuteNonQuery();
            }
        }

        public void Dispose()
        {
            _connection?.Close();
            _connection?.Dispose();
        }
    }
}
