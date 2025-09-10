using Microsoft.Data.Sqlite;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace GovernmentServices
{
    internal class DBHandler : SqliteConnection
    {
        private static readonly Regex TableName = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

        public DBHandler(string dbPath)
            : base(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString())
        {
            Open();

            Console.WriteLine($"Are we even her {dbPath}");
            // Optional but recommended for robustness
            using var pragma = CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL;";
            pragma.ExecuteNonQuery();
        }

        // INSERT/UPDATE (UPSERT) a key/value
        public void add_item(string table, string key, object value)
        {
            if (string.IsNullOrWhiteSpace(key))
                throw new ArgumentException("Key must not be empty.", nameof(key));

            var qTable = QuoteAndValidate(table);
            EnsureTableExists(qTable);

            using var cmd = CreateCommand();
            cmd.CommandText = $@"
                INSERT INTO {qTable} (key, value) VALUES ($key, $value)
                ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
            cmd.Parameters.AddWithValue("$key", key);
            cmd.Parameters.AddWithValue("$value", Serialize(value));
            cmd.ExecuteNonQuery();
        }

        // Get value for key; if missing, return the provided default (value?.ToString() ?? "")
        public string return_item(string table, string key, object value)
        {
            var qTable = QuoteAndValidate(table);
            EnsureTableExists(qTable);

            using var cmd = CreateCommand();
            cmd.CommandText = $"SELECT value FROM {qTable} WHERE key = $key LIMIT 1;";
            cmd.Parameters.AddWithValue("$key", key);

            var result = cmd.ExecuteScalar() as string;
            return result ?? (value?.ToString() ?? string.Empty);
        }

        // Reverse lookup: find a key by an exact value match (JSON-equality)
        public string search_item(string table, string key, object value)
        {
            _ = key; // kept for signature compatibility

            var qTable = QuoteAndValidate(table);
            EnsureTableExists(qTable);

            using var cmd = CreateCommand();
            cmd.CommandText = $"SELECT key FROM {qTable} WHERE value = $value LIMIT 1;";
            cmd.Parameters.AddWithValue("$value", Serialize(value));

            var result = cmd.ExecuteScalar() as string;
            return result ?? string.Empty;
        }

        // --- helpers ---
        private static string Serialize(object value) =>
            value is null ? "null" : JsonSerializer.Serialize(value);

        private static string QuoteAndValidate(string table)
        {
            if (!TableName.IsMatch(table))
                throw new ArgumentException("Invalid table name. Use letters, digits, underscore; start with letter/_", nameof(table));
            return $"\"{table}\""; // quote identifier
        }

        private void EnsureTableExists(string qTable)
        {
            using var cmd = CreateCommand();
            cmd.CommandText = $@"
                CREATE TABLE IF NOT EXISTS {qTable} (
                    key   TEXT PRIMARY KEY,
                    value TEXT NOT NULL
                );";
            cmd.ExecuteNonQuery();
        }

        // Create the 'issues' table if it doesn't exist (idempotent)
        public void EnsureIssuesTable()
        {
            using var cmd = CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS issues (
                  id INTEGER PRIMARY KEY AUTOINCREMENT,
                  location    TEXT NOT NULL,
                  category    TEXT NOT NULL,
                  description TEXT NOT NULL,
                  media       TEXT,  -- JSON array of file paths
                  created_at  TEXT NOT NULL DEFAULT (strftime('%Y-%m-%dT%H:%M:%fZ','now'))
                );";
            cmd.ExecuteNonQuery();
        }

        // Insert a new issue row
        public void InsertIssue(string location, string category, string description, IEnumerable<string>? mediaPaths)
        {
            using var cmd = CreateCommand();
            cmd.CommandText = @"
                INSERT INTO issues (location, category, description, media)
                VALUES ($loc, $cat, $desc, $media);";
            cmd.Parameters.AddWithValue("$loc", location);
            cmd.Parameters.AddWithValue("$cat", category);
            cmd.Parameters.AddWithValue("$desc", description);

            string? mediaJson = (mediaPaths != null && mediaPaths.Any())
                ? JsonSerializer.Serialize(mediaPaths)
                : null;

            if (mediaJson is null)
                cmd.Parameters.AddWithValue("$media", DBNull.Value);
            else
                cmd.Parameters.AddWithValue("$media", mediaJson);

            cmd.ExecuteNonQuery();
        }
    }
}
