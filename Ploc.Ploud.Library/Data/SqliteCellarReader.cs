using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.SQLite;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public class SqliteCellarReader : ICellarReader
    {
        public static readonly TimeSpan DefaultOpenTimeout = TimeSpan.FromSeconds(5);

        private const int CommandTimeoutInSeconds = 1;

        private const string IdentifierColumn = "id";

        private const string NameColumn = "name";

        private const string ContentColumn = "content";

        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);

        private readonly SQLiteConnection connection;
        private readonly IsolationLevel isolationLevel;
        private readonly Dictionary<Type, IReadOnlySet<string>> storedColumns = new Dictionary<Type, IReadOnlySet<string>>();
        private SQLiteTransaction transaction;
        private AesCryptoProvider cryptoProvider;

        private SqliteCellarReader(string sqlitePath)
            : this(sqlitePath, true, CommandTimeoutInSeconds, IsolationLevel.ReadCommitted)
        {
        }

        protected SqliteCellarReader(string sqlitePath, bool isReadOnly, int commandTimeoutInSeconds, IsolationLevel isolationLevel)
        {
            this.connection = new SQLiteConnection(GetConnectionString(sqlitePath, isReadOnly, commandTimeoutInSeconds));
            this.isolationLevel = isolationLevel;
        }

        protected SQLiteConnection Connection
        {
            get
            {
                return this.connection;
            }
        }

        protected SQLiteTransaction Transaction
        {
            get
            {
                return this.transaction;
            }
        }

        protected ICryptoProvider CryptoProvider
        {
            get
            {
                return this.cryptoProvider;
            }
        }

        public static Task<ICellarReader> OpenAsync(string sqlitePath)
        {
            return OpenAsync(sqlitePath, DefaultOpenTimeout);
        }

        public static async Task<ICellarReader> OpenAsync(string sqlitePath, TimeSpan timeout)
        {
            return await OpenAsync(() => new SqliteCellarReader(sqlitePath), timeout);
        }

        protected static async Task<T> OpenAsync<T>(Func<T> create, TimeSpan timeout) where T : SqliteCellarReader
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            while (true)
            {
                T reader = create();

                try
                {
                    await reader.InitializeAsync();

                    return reader;
                }
                catch (Exception exception)
                {
                    reader.Dispose();

                    if (!IsBusy(exception) || stopwatch.Elapsed >= timeout)
                    {
                        throw ToUnavailable(exception);
                    }
                }

                await Task.Delay(RetryDelay);
            }
        }

        public async Task<long> CountAsync<T>() where T : IPloudObject
        {
            IReadOnlyList<long> rows = await this.ReadAsync($"select count(*) from {GetTable(typeof(T))}", row => row.GetInt64(0));

            return rows[0];
        }

        public async Task<long> SumPositiveAsync<T>(string column) where T : IPloudObject
        {
            IReadOnlyList<long> rows = await this.ReadAsync($"select coalesce(sum(max({GetSearchableColumn(typeof(T), column)}, 0)), 0) from {GetTable(typeof(T))}", row => row.GetInt64(0));

            return rows[0];
        }

        public async Task<IReadOnlyList<CellarEntry>> GetEntriesAsync<T>(IReadOnlyList<CellarCondition> conditions, IReadOnlyList<CellarOrder> orders, IReadOnlyList<string> columns) where T : IPloudObject
        {
            DataStoreAttribute[] attributes = columns.Select(column => GetAttribute(typeof(T), column)).ToArray();
            List<object> values = new List<object>();
            string where = string.Join(" and ", conditions.Select(condition => GetWhere(typeof(T), condition, values)));
            string select = string.Join(", ", attributes.Select(attribute => attribute.Name).Prepend(IdentifierColumn).Select(Quote));
            string sql = $"select {select} from {GetTable(typeof(T))}{(where.Length == 0 ? string.Empty : " where ")}{where}{GetOrderBy(typeof(T), orders)}";

            return await this.ReadAsync(sql, row => this.MapEntry(row, attributes), values);
        }

        public async Task<T> GetAsync<T>(string identifier) where T : IPloudObject, new()
        {
            return (await this.GetAllAsync<T>(new[] { identifier })).FirstOrDefault();
        }

        public async Task<IReadOnlyList<T>> GetAllAsync<T>(IEnumerable<string> identifiers) where T : IPloudObject, new()
        {
            string[] orderedIdentifiers = GetDistinct(identifiers);
            IReadOnlyList<T> ploudObjects = await this.GetAllAsync<T>(IdentifierColumn, orderedIdentifiers, Array.Empty<CellarOrder>());
            Dictionary<string, T> ploudObjectsByIdentifier = ploudObjects.ToDictionary(ploudObject => ploudObject.Identifier, StringComparer.Ordinal);

            return orderedIdentifiers.Where(ploudObjectsByIdentifier.ContainsKey).Select(identifier => ploudObjectsByIdentifier[identifier]).ToList();
        }

        public async Task<IReadOnlyList<T>> GetAllAsync<T>(string column, IEnumerable<string> values, IReadOnlyList<CellarOrder> orders) where T : IPloudObject, new()
        {
            string[] parameters = GetDistinct(values);
            string filteredColumn = GetSearchableColumn(typeof(T), column);

            if (parameters.Length == 0)
            {
                return Array.Empty<T>();
            }

            IReadOnlySet<string> existingColumns = await this.GetStoredColumnsAsync<T>();

            if (!existingColumns.Contains(column))
            {
                return Array.Empty<T>();
            }

            string select = string.Join(", ", GetAttributes(typeof(T)).Select(attribute => attribute.Name).Where(existingColumns.Contains).Select(Quote));
            string sql = $"select {select} from {GetTable(typeof(T))} where {filteredColumn} in ({GetPlaceholders(parameters.Length)}){GetOrderBy(typeof(T), orders)}";

            return await this.ReadAsync(sql, this.MapObject<T>, parameters);
        }

        public async Task<IReadOnlyList<T>> GetPartialAsync<T>(IReadOnlyList<string> columns) where T : IPloudObject, new()
        {
            IReadOnlySet<string> existingColumns = await this.GetStoredColumnsAsync<T>();
            string[] names = columns.Select(column => GetAttribute(typeof(T), column).Name).Prepend(IdentifierColumn).Distinct().Where(existingColumns.Contains).ToArray();
            (PropertyInfo Property, DataStoreAttribute Attribute)[] properties = GetProperties(typeof(T), names);
            string sql = $"select {string.Join(", ", names.Select(Quote))} from {GetTable(typeof(T))} order by {Quote(IdentifierColumn)}";

            return await this.ReadAsync(sql, row =>
            {
                T ploudObject = new T();
                row.MapDataToObject(ploudObject, this.cryptoProvider, properties);

                return ploudObject;
            });
        }

        public async Task<IReadOnlyList<CellarRow<T>>> ScanAsync<T>() where T : IPloudObject, new()
        {
            IReadOnlySet<string> existingColumns = await this.GetStoredColumnsAsync<T>();
            string[] names = GetAttributes(typeof(T)).Select(attribute => attribute.Name).Where(existingColumns.Contains).ToArray();
            (PropertyInfo Property, DataStoreAttribute Attribute)[] properties = GetProperties(typeof(T), names);
            string sql = $"select {string.Join(", ", names.Select(Quote))} from {GetTable(typeof(T))} order by {Quote(IdentifierColumn)}";

            return await this.ReadAsync(sql, row =>
            {
                T ploudObject = new T();
                IReadOnlyList<string> unreadableProperties = row.MapReadableDataToObject(ploudObject, this.cryptoProvider, properties);

                return new CellarRow<T>(ploudObject, unreadableProperties);
            });
        }

        public async Task<IReadOnlyDictionary<string, string>> GetNamesAsync<T>(IEnumerable<string> identifiers) where T : IPloudObject
        {
            string[] parameters = GetDistinct(identifiers);

            if (parameters.Length == 0)
            {
                return new Dictionary<string, string>();
            }

            DataStoreAttribute[] attributes = { GetAttribute(typeof(T), NameColumn) };
            string sql = $"select {Quote(IdentifierColumn)}, {Quote(NameColumn)} from {GetTable(typeof(T))} where {Quote(IdentifierColumn)} in ({GetPlaceholders(parameters.Length)})";
            IReadOnlyList<CellarEntry> entries = await this.ReadAsync(sql, row => this.MapEntry(row, attributes), parameters);

            return entries.ToDictionary(entry => entry.Identifier, entry => entry.Values[0], StringComparer.Ordinal);
        }

        public async Task<byte[]> GetDocumentContentAsync(string identifier)
        {
            string sql = $"select {Quote(ContentColumn)} from {GetTable(typeof(Document))} where {Quote(IdentifierColumn)} = @p0";
            IReadOnlyList<byte[]> rows = await this.ReadAsync(sql, row => row.IsDBNull(0) ? null : (byte[])row.GetValue(0), identifier);

            return rows.FirstOrDefault();
        }

        public Task<IReadOnlyList<string>> GetDocumentsWithContentAsync()
        {
            string sql = $"select {Quote(IdentifierColumn)} from {GetTable(typeof(Document))} where length({Quote(ContentColumn)}) > 0";

            return this.ReadAsync(sql, row => row.GetString(0));
        }

        public void Dispose()
        {
            this.transaction?.Dispose();
            this.connection.Dispose();
            this.cryptoProvider?.Dispose();
        }

        private async Task InitializeAsync()
        {
            await this.connection.OpenAsync();
            this.transaction = this.connection.BeginTransaction(this.isolationLevel);
            PloudSecret secret = await this.GetAsync<PloudSecret>(PloudSecret.GlobalIdentifier);

            if (secret == null)
            {
                throw new CellarUnavailableException(null);
            }

            this.cryptoProvider = new AesCryptoProvider(secret.Key, secret.Iv);
        }

        protected async Task<IReadOnlySet<string>> GetStoredColumnsAsync<T>()
        {
            if (!this.storedColumns.TryGetValue(typeof(T), out IReadOnlySet<string> columns))
            {
                IReadOnlyList<string> names = await this.ReadAsync("select name from pragma_table_info(@p0)", row => row.GetString(0), typeof(T).GetTableName());
                columns = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
                this.storedColumns[typeof(T)] = columns;
            }

            return columns;
        }

        private async Task<IReadOnlyList<TRow>> ReadAsync<TRow>(string sql, Func<DbDataReader, TRow> map, params IReadOnlyList<object> parameters)
        {
            try
            {
                using (SQLiteCommand command = this.connection.CreateCommand())
                {
                    command.CommandText = sql;

                    for (int i = 0; i < parameters.Count; i++)
                    {
                        command.Parameters.AddWithValue(GetPlaceholder(i), parameters[i]);
                    }

                    List<TRow> rows = new List<TRow>();

                    using (DbDataReader reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            rows.Add(map(reader));
                        }
                    }

                    return rows;
                }
            }
            catch (Exception exception)
            {
                throw ToUnavailable(exception);
            }
        }

        private CellarEntry MapEntry(DbDataReader row, DataStoreAttribute[] attributes)
        {
            string[] values = new string[attributes.Length];

            for (int i = 0; i < attributes.Length; i++)
            {
                if (row.IsDBNull(i + 1))
                {
                    continue;
                }

                string value = Convert.ToString(row.GetValue(i + 1));
                values[i] = attributes[i].IsEncrypted ? this.cryptoProvider.Decrypt(value) : value;
            }

            return new CellarEntry(row.GetString(0), values);
        }

        private T MapObject<T>(DbDataReader row) where T : IPloudObject, new()
        {
            T ploudObject = new T();
            row.MapDataToObject(ploudObject, this.cryptoProvider);

            return ploudObject;
        }

        private static string GetConnectionString(string sqlitePath, bool isReadOnly, int commandTimeoutInSeconds)
        {
            return new SQLiteConnectionStringBuilder
            {
                DataSource = sqlitePath,
                ReadOnly = isReadOnly,
                FailIfMissing = true,
                DefaultTimeout = commandTimeoutInSeconds
            }.ConnectionString;
        }

        private static string GetWhere(Type type, CellarCondition condition, List<object> values)
        {
            string column = GetSearchableColumn(type, condition.Column);

            switch (condition.Type)
            {
                case CellarConditionType.Equal:
                    values.Add(condition.Value);

                    return $"{column} = {GetPlaceholder(values.Count - 1)}";
                case CellarConditionType.Positive:
                    return $"coalesce({column}, 0) > 0";
                case CellarConditionType.NotPositive:
                    return $"coalesce({column}, 0) <= 0";
                case CellarConditionType.Related:
                    return $"{column} in (select {Quote(IdentifierColumn)} from {GetTable(condition.RelatedType)} where {GetWhere(condition.RelatedType, condition.RelatedCondition, values)})";
                default:
                    throw new ArgumentOutOfRangeException(nameof(condition));
            }
        }

        private static string GetOrderBy(Type type, IReadOnlyList<CellarOrder> orders)
        {
            IEnumerable<string> columns = orders
                .Select(order => string.Concat(GetSearchableColumn(type, order.Column), order.IsDescending ? " desc" : string.Empty))
                .Append(Quote(IdentifierColumn));

            return string.Concat(" order by ", string.Join(", ", columns));
        }

        private static string GetSearchableColumn(Type type, string column)
        {
            DataStoreAttribute attribute = GetAttribute(type, column);

            if (attribute.IsEncrypted)
            {
                throw new ArgumentException("Encrypted columns can't be searched.", nameof(column));
            }

            return Quote(attribute.Name);
        }

        private static DataStoreAttribute GetAttribute(Type type, string column)
        {
            return GetAttributes(type).FirstOrDefault(attribute => attribute.Name == column)
                ?? throw new ArgumentException("Unknown column.", nameof(column));
        }

        private static IEnumerable<DataStoreAttribute> GetAttributes(Type type)
        {
            return type.GetProperties()
                .Where(property => property.PropertyType != typeof(byte[]))
                .Select(property => property.GetAttribute<DataStoreAttribute>())
                .Where(attribute => attribute != null);
        }

        private static (PropertyInfo Property, DataStoreAttribute Attribute)[] GetProperties(Type type, IEnumerable<string> names)
        {
            return names
                .Select(name => type.GetProperties().Select(property => (Property: property, Attribute: property.GetAttribute<DataStoreAttribute>())).First(property => property.Attribute?.Name == name))
                .ToArray();
        }

        private static string[] GetDistinct(IEnumerable<string> values)
        {
            return values.Where(value => !string.IsNullOrEmpty(value)).Distinct(StringComparer.Ordinal).ToArray();
        }

        protected static string GetTable(Type type)
        {
            return Quote(type.GetTableName());
        }

        protected static string Quote(string name)
        {
            return string.Concat("[", name, "]");
        }

        private static string GetPlaceholders(int count)
        {
            return string.Join(", ", Enumerable.Range(0, count).Select(GetPlaceholder));
        }

        protected static string GetPlaceholder(int index)
        {
            return string.Concat("@p", index);
        }

        private static bool IsBusy(Exception exception)
        {
            SQLiteException sqliteException = exception as SQLiteException ?? exception.InnerException as SQLiteException;

            return sqliteException != null && (sqliteException.ResultCode & SQLiteErrorCode.NonExtendedMask) is SQLiteErrorCode.Busy or SQLiteErrorCode.Locked;
        }

        protected static CellarUnavailableException ToUnavailable(Exception exception)
        {
            return exception as CellarUnavailableException ?? new CellarUnavailableException(exception);
        }
    }
}
