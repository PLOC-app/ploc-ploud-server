using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Data.SQLite;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public static class DbDataReaderExtensions
    {
        public static void MapDataToObject(this DbDataReader dataReader, IPloudObject obj, ICryptoProvider cryptoProvider)
        {
            MapDataToObject(dataReader, obj, cryptoProvider, false);
        }

        public static void MapDataToObject(this DbDataReader dataReader, IPloudObject obj, ICryptoProvider cryptoProvider, bool loadBinaryData)
        {
            Type typeOfT = obj.GetType();
            PropertyInfo[] properties = typeOfT.GetProperties();
            
            foreach (PropertyInfo propertyInfo in properties)
            {
                DataStoreAttribute dataStoreAttribute = propertyInfo.GetAttribute<DataStoreAttribute>();
            
                if (dataStoreAttribute == null)
                {
                    continue;
                }
                
                int ordinal = dataReader.GetOrdinal(dataStoreAttribute.Name);
                
                if (ordinal == -1)
                {
                    continue;
                }
                
                object rawValue = dataReader[ordinal];
                
                if (rawValue == null | rawValue == DBNull.Value)
                {
                    continue;
                }
                
                SetValue(obj, propertyInfo, dataStoreAttribute, rawValue, cryptoProvider);
            }
        }

        public static void MapDataToObject(this DbDataReader dataReader, IPloudObject obj, ICryptoProvider cryptoProvider, IReadOnlyList<(PropertyInfo Property, DataStoreAttribute Attribute)> columns)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                if (!dataReader.IsDBNull(i))
                {
                    SetValue(obj, columns[i].Property, columns[i].Attribute, dataReader.GetValue(i), cryptoProvider);
                }
            }
        }

        public static IReadOnlyList<string> MapReadableDataToObject(this DbDataReader dataReader, IPloudObject obj, ICryptoProvider cryptoProvider, IReadOnlyList<(PropertyInfo Property, DataStoreAttribute Attribute)> columns)
        {
            List<string> unreadableProperties = new List<string>();

            for (int i = 0; i < columns.Count; i++)
            {
                try
                {
                    if (dataReader.IsDBNull(i))
                    {
                        continue;
                    }

                    SetValue(obj, columns[i].Property, columns[i].Attribute, dataReader.GetValue(i), cryptoProvider);

                    if (IsReplacedByDefault(dataReader, i, columns[i].Property.PropertyType))
                    {
                        unreadableProperties.Add(columns[i].Property.Name);
                    }
                }
                catch (Exception exception) when (exception is not SQLiteException)
                {
                    unreadableProperties.Add(columns[i].Property.Name);
                }
            }

            return unreadableProperties;
        }

        private static bool IsReplacedByDefault(DbDataReader dataReader, int ordinal, Type propertyType)
        {
            if (propertyType == typeof(string))
            {
                return false;
            }

            object rawValue = dataReader.GetValue(ordinal);

            if (rawValue is not string && dataReader is SQLiteDataReader sqliteDataReader)
            {
                switch (sqliteDataReader.GetFieldAffinity(ordinal))
                {
                    case TypeAffinity.Blob:
                        return true;
                    case TypeAffinity.Text:
                        return !string.IsNullOrWhiteSpace(sqliteDataReader.GetString(ordinal));
                }
            }

            return propertyType == typeof(int) && Convert.ToInt64(rawValue) is < int.MinValue or > int.MaxValue;
        }

        private static void SetValue(IPloudObject obj, PropertyInfo propertyInfo, DataStoreAttribute dataStoreAttribute, object rawValue, ICryptoProvider cryptoProvider)
        {
            if (propertyInfo.PropertyType.IsEnum)
            {
                propertyInfo.SetValue(obj, Convert.ToInt32(rawValue));
            }
            else if (propertyInfo.PropertyType == typeof(DateTime))
            {
                long longValue = Convert.ToInt64(rawValue);
                propertyInfo.SetValue(obj, longValue.DateTimeValue());
            }
            else if (propertyInfo.PropertyType == typeof(Boolean))
            {
                int intValue = Convert.ToInt32(rawValue);
                propertyInfo.SetValue(obj, intValue == 0 ? false : true);
            }
            else if (propertyInfo.PropertyType == typeof(Int16))
            {
                TryConvert(() =>
                {
                    Int16 shortValue = Convert.ToInt16(rawValue);
                    propertyInfo.SetValue(obj, shortValue);

                }, obj.GetType(), propertyInfo.Name, rawValue);
            }
            else if (propertyInfo.PropertyType == typeof(Int32))
            {
                TryConvert(() =>
                {
                    long longValue = Convert.ToInt64(rawValue);
                    if (longValue >= Int32.MinValue && longValue <= Int32.MaxValue)
                    {
                        Int32 intValue = (Int32)(longValue);
                        propertyInfo.SetValue(obj, intValue);
                    }
                }, obj.GetType(), propertyInfo.Name, rawValue);
            }
            else if (propertyInfo.PropertyType == typeof(Int64))
            {
                TryConvert(() =>
                {
                    Int64 longValue = Convert.ToInt64(rawValue);
                    propertyInfo.SetValue(obj, longValue);

                }, obj.GetType(), propertyInfo.Name, rawValue);
            }
            else if (propertyInfo.PropertyType == typeof(Single))
            {
                TryConvert(() =>
                {
                    Single singleValue = Convert.ToSingle(rawValue);
                    propertyInfo.SetValue(obj, singleValue);

                }, obj.GetType(), propertyInfo.Name, rawValue);
            }
            else if (propertyInfo.PropertyType == typeof(Double))
            {
                TryConvert(() =>
                {
                    double doubleValue = Convert.ToDouble(rawValue);
                    propertyInfo.SetValue(obj, doubleValue);

                }, obj.GetType(), propertyInfo.Name, rawValue);
            }
            else if (propertyInfo.PropertyType == typeof(String))
            {
                if (dataStoreAttribute.IsEncrypted)
                {
                    propertyInfo.SetValue(obj, cryptoProvider.Decrypt(rawValue.ToString()));
                }
                else
                {
                    propertyInfo.SetValue(obj, rawValue.ToString());
                }
            }
            else if (propertyInfo.PropertyType == typeof(byte[]))
            {
                propertyInfo.SetValue(obj, rawValue);
            }
            else
            {
                Console.WriteLine("Not Implemented {0}", propertyInfo.PropertyType);
                throw new NotImplementedException();
            }
        }

        public static DbDataReader ExecuteReaderWithRetry(this SQLiteCommand command)
        {
            DbDataReader dbDataReader = null;
            int retryCount = 0;

            while (true)
            {
                try
                {
                    dbDataReader = command.ExecuteReader();
                    break;
                }
                catch (Exception ex)
                {
                    Logger.Error(new Exception(command.CommandText, ex));
                    Thread.Sleep(Config.Data.RetryDelay);

                    if (++retryCount > Config.Data.MaxRetries)
                    {
                        break;
                    }
                }
            }

            return dbDataReader;
        }

        public static async Task<DbDataReader> ExecuteReaderWithRetryAsync(this SQLiteCommand command)
        {
            DbDataReader dbDataReader = null;
            int retryCount = 0;

            while (true)
            {
                try
                {
                    dbDataReader = await command.ExecuteReaderAsync();
                    break;
                }
                catch (Exception ex)
                {
                    Logger.Error(new Exception(command.CommandText, ex));
                    await Task.Delay(Config.Data.RetryDelay);

                    if (++retryCount > Config.Data.MaxRetries)
                    {
                        break;
                    }
                }
            }

            return dbDataReader;
        }

        private static void TryConvert(Action action, Type ploudObjectType, string propertyName, object rawValue)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                throw new Exception($"{ex.Message}\n{ploudObjectType.Name}.{propertyName} = {rawValue}", ex);
            }
        }
    }
}
