using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public sealed class SqliteCellarWriter : SqliteCellarReader, ICellarWriter
    {
        private const int CommandTimeoutInSeconds = 10;

        private SqliteCellarWriter(string sqlitePath)
            : base(sqlitePath, false, CommandTimeoutInSeconds, IsolationLevel.Serializable)
        {
        }

        public static async Task<ICellarWriter> BeginAsync(string sqlitePath)
        {
            return await OpenAsync(() => new SqliteCellarWriter(sqlitePath), DefaultOpenTimeout);
        }

        public async Task<bool> HasChangesAsync<T>(T ploudObject) where T : IPloudObject, new()
        {
            return (await this.GetChangedColumnsAsync(ploudObject)).Count > 0;
        }

        public async Task InsertAsync<T>(T ploudObject) where T : IPloudObject, new()
        {
            T defaultObject = new T();
            IReadOnlySet<string> storedColumns = await this.GetStoredColumnsAsync<T>();
            Column[] columns = GetColumns(typeof(T))
                .Where(column => storedColumns.Contains(column.Attribute.Name) || !Equals(column.Property.GetValue(defaultObject), column.Property.GetValue(ploudObject)))
                .ToArray();
            string names = string.Join(", ", columns.Select(column => Quote(column.Attribute.Name)));
            string values = string.Join(", ", columns.Select((column, index) => GetPlaceholder(index)));

            await this.ExecuteAsync($"insert into {GetTable(typeof(T))} ({names}) values ({values})", ploudObject, columns);
        }

        public async Task UpdateAsync<T>(T ploudObject) where T : IPloudObject, new()
        {
            Column key = GetColumns(typeof(T)).First(column => column.Attribute.IsPrimaryKey);
            IReadOnlyList<Column> changedColumns = await this.GetChangedColumnsAsync(ploudObject);

            if (changedColumns.Count == 0)
            {
                return;
            }

            string assignments = string.Join(", ", changedColumns.Select((column, index) => $"{Quote(column.Attribute.Name)} = {GetPlaceholder(index)}"));
            string sql = $"update {GetTable(typeof(T))} set {assignments} where {Quote(key.Attribute.Name)} = {GetPlaceholder(changedColumns.Count)}";

            await this.ExecuteAsync(sql, ploudObject, changedColumns.Append(key).ToArray());
        }

        public Task DeleteAsync<T>(string identifier) where T : IPloudObject
        {
            Column key = GetColumns(typeof(T)).First(column => column.Attribute.IsPrimaryKey);
            string sql = $"delete from {GetTable(typeof(T))} where {Quote(key.Attribute.Name)} = {GetPlaceholder(0)}";

            return this.ExecuteAsync(sql, command => command.Parameters.AddWithValue(GetPlaceholder(0), identifier));
        }

        public async Task CommitAsync()
        {
            try
            {
                await this.Transaction.CommitAsync();
            }
            catch (Exception exception)
            {
                throw ToUnavailable(exception);
            }
        }

        private async Task<IReadOnlyList<Column>> GetChangedColumnsAsync<T>(T ploudObject) where T : IPloudObject, new()
        {
            T storedObject = await this.GetAsync<T>(ploudObject.Identifier) ?? throw new ArgumentException("Unknown object.", nameof(ploudObject));

            return GetColumns(typeof(T))
                .Where(column => !Equals(column.Property.GetValue(storedObject), column.Property.GetValue(ploudObject)))
                .ToArray();
        }

        private Task ExecuteAsync(string sql, IPloudObject ploudObject, IReadOnlyList<Column> columns)
        {
            return this.ExecuteAsync(sql, command =>
            {
                for (int i = 0; i < columns.Count; i++)
                {
                    PropertyInfo property = columns[i].Property;
                    command.Bind(property.PropertyType, GetPlaceholder(i), property.GetValue(ploudObject), columns[i].Attribute.IsEncrypted, this.CryptoProvider);
                }
            });
        }

        private async Task ExecuteAsync(string sql, Action<SQLiteCommand> bind)
        {
            try
            {
                using (SQLiteCommand command = this.Connection.CreateCommand())
                {
                    command.CommandText = sql;
                    bind(command);
                    await command.ExecuteNonQueryAsync();
                }
            }
            catch (Exception exception)
            {
                throw ToUnavailable(exception);
            }
        }

        private static IEnumerable<Column> GetColumns(Type type)
        {
            return type.GetProperties()
                .Select(property => new Column(property, property.GetAttribute<DataStoreAttribute>()))
                .Where(column => column.Attribute != null);
        }

        private sealed record Column(PropertyInfo Property, DataStoreAttribute Attribute);
    }
}
