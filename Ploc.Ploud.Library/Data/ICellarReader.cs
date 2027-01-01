using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public interface ICellarReader : IDisposable
    {
        Task<long> CountAsync<T>() where T : IPloudObject;

        Task<long> SumPositiveAsync<T>(string column) where T : IPloudObject;

        Task<IReadOnlyList<CellarEntry>> GetEntriesAsync<T>(IReadOnlyList<CellarCondition> conditions, IReadOnlyList<CellarOrder> orders, IReadOnlyList<string> columns) where T : IPloudObject;

        Task<T> GetAsync<T>(string identifier) where T : IPloudObject, new();

        Task<IReadOnlyList<T>> GetAllAsync<T>(IEnumerable<string> identifiers) where T : IPloudObject, new();

        Task<IReadOnlyList<T>> GetAllAsync<T>(string column, IEnumerable<string> values, IReadOnlyList<CellarOrder> orders) where T : IPloudObject, new();

        Task<IReadOnlyList<T>> GetPartialAsync<T>(IReadOnlyList<string> columns) where T : IPloudObject, new();

        Task<IReadOnlyDictionary<string, string>> GetNamesAsync<T>(IEnumerable<string> identifiers) where T : IPloudObject;

        Task<IReadOnlyList<CellarRow<T>>> ScanAsync<T>() where T : IPloudObject, new();

        Task<byte[]> GetDocumentContentAsync(string identifier);

        Task<IReadOnlyList<string>> GetDocumentsWithContentAsync();
    }
}
