using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.SQLite;
using System.IO;
using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public static class SqliteCellarOptimizer
    {
        private const int CommandTimeoutInSeconds = 10;

        public static async Task<bool> OptimizeAsync(string sqlitePath, double minFreeRatio)
        {
            DateTime? lastWriteTime = null;

            try
            {
                using (SQLiteConnection connection = new SQLiteConnection(GetConnectionString(sqlitePath)))
                {
                    await connection.OpenAsync();

                    long pages = await GetCountAsync(connection, "pragma page_count");
                    long freePages = await GetCountAsync(connection, "pragma freelist_count");

                    if (pages == 0)
                    {
                        throw new InvalidDataException();
                    }

                    await CheckAsync(connection);

                    if (freePages == 0 || freePages < pages * minFreeRatio)
                    {
                        return false;
                    }

                    lastWriteTime = File.GetLastWriteTimeUtc(sqlitePath);

                    using (SQLiteCommand command = connection.CreateCommand())
                    {
                        command.CommandText = "vacuum";
                        await command.ExecuteNonQueryAsync();
                    }
                }

                return true;
            }
            catch (CellarCorruptedException)
            {
                throw;
            }
            catch (SQLiteException exception) when ((exception.ResultCode & SQLiteErrorCode.NonExtendedMask) is SQLiteErrorCode.Corrupt or SQLiteErrorCode.NotADb)
            {
                throw new CellarCorruptedException(new[] { exception.Message });
            }
            catch (Exception exception)
            {
                throw new CellarUnavailableException(exception);
            }
            finally
            {
                RestoreLastWriteTime(sqlitePath, lastWriteTime);
            }
        }

        private static void RestoreLastWriteTime(string sqlitePath, DateTime? lastWriteTime)
        {
            if (lastWriteTime == null)
            {
                return;
            }

            try
            {
                File.SetLastWriteTimeUtc(sqlitePath, lastWriteTime.Value);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Logger.Error(exception);
            }
        }

        private static async Task CheckAsync(SQLiteConnection connection)
        {
            List<string> errors = new List<string>();

            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "pragma quick_check";

                using (DbDataReader reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        errors.Add(reader.GetString(0));
                    }
                }
            }

            if (errors.Count != 1 || errors[0] != "ok")
            {
                throw new CellarCorruptedException(errors);
            }
        }

        private static async Task<long> GetCountAsync(SQLiteConnection connection, string sql)
        {
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = sql;

                return Convert.ToInt64(await command.ExecuteScalarAsync());
            }
        }

        private static string GetConnectionString(string sqlitePath)
        {
            return new SQLiteConnectionStringBuilder
            {
                DataSource = sqlitePath,
                FailIfMissing = true,
                DefaultTimeout = CommandTimeoutInSeconds
            }.ConnectionString;
        }
    }
}
