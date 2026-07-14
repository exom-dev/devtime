using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace devtime
{
    public static class DB
    {
        private static SqliteConnection? _connection;
        private static readonly object _lock = new object();

        public static void Initialize()
        {
            lock (_lock)
            {
                if (_connection != null)
                {
                    try { _connection.Close(); } catch {}
                    _connection = null;
                }

                string dbPath = Config.GetDatabaseAbsolutePath();
                string? dir = System.IO.Path.GetDirectoryName(dbPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    System.IO.Directory.CreateDirectory(dir);
                }

                _connection = new SqliteConnection($"Data Source={dbPath}");
                _connection.Open();
            }
        }

        public static void Close()
        {
            lock (_lock)
            {
                if (_connection != null)
                {
                    _connection.Close();
                    _connection = null;
                }
            }
        }

        private static SqliteCommand CreateCommand(string sql, SqliteConnection conn)
        {
            var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            return cmd;
        }

        public static void CreateTable(string name)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"CREATE TABLE IF NOT EXISTS \"{name.Replace("\"", "\"\"")}\" (date TEXT PRIMARY KEY NOT NULL, logged_time INTEGER, log TEXT);", _connection!))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DropTable(string name)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"DROP TABLE IF EXISTS \"{name.Replace("\"", "\"\"")}\";", _connection!))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void RenameTable(string oldName, string newName)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"ALTER TABLE \"{oldName.Replace("\"", "\"\"")}\" RENAME TO \"{newName.Replace("\"", "\"\"")}\";", _connection!))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void InsertEntry(string table, string date, long time, string? log)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"INSERT INTO \"{table.Replace("\"", "\"\"")}\" (date, logged_time, log) VALUES ($date, $time, $log);", _connection!))
                {
                    cmd.Parameters.AddWithValue("$date", date);
                    cmd.Parameters.AddWithValue("$time", time);
                    cmd.Parameters.AddWithValue("$log", (object?)log ?? DBNull.Value);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void DeleteEntry(string table, string date)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"DELETE FROM \"{table.Replace("\"", "\"\"")}\" WHERE date = $date;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$date", date);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void UpdateLoggedTime(string table, long time, string date)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"UPDATE \"{table.Replace("\"", "\"\"")}\" SET logged_time = $time WHERE date = $date;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$time", time);
                    cmd.Parameters.AddWithValue("$date", date);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void UpdateLog(string table, string? log, string date)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"UPDATE \"{table.Replace("\"", "\"\"")}\" SET log = $log WHERE date = $date;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$log", (object?)log ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("$date", date);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static string? SelectNewestDate(string table)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT date FROM \"{table.Replace("\"", "\"\"")}\" ORDER BY date DESC LIMIT 1;", _connection!))
                {
                    return cmd.ExecuteScalar() as string;
                }
            }
        }

        public static string? SelectOldestDate(string table)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT date FROM \"{table.Replace("\"", "\"\"")}\" ORDER BY date ASC LIMIT 1;", _connection!))
                {
                    return cmd.ExecuteScalar() as string;
                }
            }
        }

        public static string? SelectNewestDateBeforeMonth(string table, string month)
        {
            if (month == null || month.Length != 7) throw new ArgumentException("Month must be in yyyy-MM format", nameof(month));
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT date FROM \"{table.Replace("\"", "\"\"")}\" WHERE substr(date,1,7) < $month ORDER BY date DESC LIMIT 1;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$month", month);
                    return cmd.ExecuteScalar() as string;
                }
            }
        }

        public static string? SelectOldestDateAfterMonth(string table, string month)
        {
            if (month == null || month.Length != 7) throw new ArgumentException("Month must be in yyyy-MM format", nameof(month));
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT date FROM \"{table.Replace("\"", "\"\"")}\" WHERE substr(date,1,7) > $month ORDER BY date ASC LIMIT 1;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$month", month);
                    return cmd.ExecuteScalar() as string;
                }
            }
        }

        public static List<string> SelectDatesInMonth(string table, string month)
        {
            if (month == null || month.Length != 7) throw new ArgumentException("Month must be in yyyy-MM format", nameof(month));
            lock (_lock)
            {
                if (_connection == null) Initialize();
                var list = new List<string>();
                using (var cmd = CreateCommand($"SELECT date FROM \"{table.Replace("\"", "\"\"")}\" WHERE substr(date,1,7) = $month ORDER BY date DESC;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$month", month);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(reader.GetString(0));
                        }
                    }
                }
                return list;
            }
        }

        public static long? SelectLoggedTime(string table, string date)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT logged_time FROM \"{table.Replace("\"", "\"\"")}\" WHERE date = $date;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$date", date);
                    var result = cmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value) return null;
                    return Convert.ToInt64(result);
                }
            }
        }

        public static string? SelectLog(string table, string date)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT log FROM \"{table.Replace("\"", "\"\"")}\" WHERE date = $date;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$date", date);
                    var result = cmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value) return null;
                    return result as string;
                }
            }
        }

        public static bool DateExists(string table, string date)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT COUNT(*) FROM \"{table.Replace("\"", "\"\"")}\" WHERE date = $date;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$date", date);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        public static long SelectTotalLoggedTime(string table, string from, string to)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT SUM(logged_time) FROM \"{table.Replace("\"", "\"\"")}\" WHERE date >= $from AND date <= $to;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$from", from);
                    cmd.Parameters.AddWithValue("$to", to);
                    var result = cmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value) return 0;
                    return Convert.ToInt64(result);
                }
            }
        }

        public static long SelectTotalEntryCount(string table, string from, string to)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                using (var cmd = CreateCommand($"SELECT COUNT(*) FROM \"{table.Replace("\"", "\"\"")}\" WHERE date >= $from AND date <= $to;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$from", from);
                    cmd.Parameters.AddWithValue("$to", to);
                    var result = cmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value) return 0;
                    return Convert.ToInt64(result);
                }
            }
        }

        public static List<(string Date, long LoggedTime, string? Log)> SelectEntries(string table, string from, string to, int limit, int offset)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                var list = new List<(string Date, long LoggedTime, string? Log)>();
                using (var cmd = CreateCommand($"SELECT date, logged_time, log FROM \"{table.Replace("\"", "\"\"")}\" WHERE date >= $from AND date <= $to ORDER BY date ASC LIMIT $limit OFFSET $offset;", _connection!))
                {
                    cmd.Parameters.AddWithValue("$from", from);
                    cmd.Parameters.AddWithValue("$to", to);
                    cmd.Parameters.AddWithValue("$limit", limit);
                    cmd.Parameters.AddWithValue("$offset", offset);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string date = reader.GetString(0);
                            long loggedTime = reader.GetInt64(1);
                            string? log = reader.IsDBNull(2) ? null : reader.GetString(2);
                            list.Add((date, loggedTime, log));
                        }
                    }
                }
                return list;
            }
        }

        public static List<string> ListTables()
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                var list = new List<string>();
                using (var cmd = CreateCommand("SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' ORDER BY name COLLATE NOCASE ASC;", _connection!))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(reader.GetString(0));
                        }
                    }
                }
                return list;
            }
        }

        public static string ExecuteRaw(string sql)
        {
            lock (_lock)
            {
                if (_connection == null) Initialize();
                try
                {
                    using (var cmd = CreateCommand(sql, _connection!))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (!reader.HasRows)
                            {
                                int rowsAffected = reader.RecordsAffected;
                                return $"Query executed successfully. Rows affected: {(rowsAffected >= 0 ? rowsAffected : 0)}";
                            }

                            var columns = new List<string>();
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                columns.Add(reader.GetName(i));
                            }

                            var sb = new System.Text.StringBuilder();
                            
                            foreach (var col in columns)
                            {
                                sb.Append(PadRightTruncate(col, 20) + " ");
                            }
                            sb.AppendLine();

                            foreach (var col in columns)
                            {
                                sb.Append(new string('-', 20) + " ");
                            }
                            sb.AppendLine();

                            int count = 0;
                            while (reader.Read())
                            {
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    string val = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i).ToString() ?? "";
                                    sb.Append(PadRightTruncate(val, 20) + " ");
                                }
                                sb.AppendLine();
                                count++;
                            }
                            sb.AppendLine($"Rows returned: {count}");
                            return sb.ToString();
                        }
                    }
                }
                catch (Exception ex)
                {
                    return $"Error: {ex.Message}";
                }
            }
        }

        private static string PadRightTruncate(string value, int width)
        {
            if (value.Length > width)
            {
                return value.Substring(0, width - 3) + "...";
            }
            return value.PadRight(width);
        }
    }
}
