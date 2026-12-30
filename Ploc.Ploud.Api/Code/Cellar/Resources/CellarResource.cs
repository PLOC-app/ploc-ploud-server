using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public abstract class CellarResource<T> : ICellarResource where T : IPloudObject, new()
    {
        protected const string NameColumn = "name";

        public abstract string Name { get; }

        public abstract string SingularName { get; }

        public Type ObjectType => typeof(T);

        public virtual IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>();

        public virtual StatsSource Stats => null;

        public virtual IReadOnlyList<string> SearchColumns { get; } = new[] { NameColumn };

        public virtual IReadOnlySet<string> Includes { get; } = new HashSet<string>();

        protected virtual IReadOnlyList<CellarOrder> Orders { get; } = Array.Empty<CellarOrder>();

        public virtual bool HasTastingNotes(IReadOnlySet<string> includes)
        {
            return false;
        }

        public async Task<CellarPageModel> ListAsync(ICellarReader reader, CellarRequest request)
        {
            IReadOnlyList<CellarEntry> entries = await reader.GetEntriesAsync<T>(request.Conditions, this.Orders, this.SearchColumns);

            if (request.Stats?.HasFilters == true)
            {
                IReadOnlySet<string> matches = await this.GetMatchesAsync(reader, request.Stats);
                entries = entries.Where(entry => matches.Contains(entry.Identifier)).ToList();
            }

            if (request.Search != null)
            {
                entries = entries.Where(entry => request.Search.IsMatch(entry.Values)).ToList();
            }

            if (this.Orders.Count == 0)
            {
                entries = entries
                    .OrderBy(entry => string.IsNullOrWhiteSpace(entry.Values[0]))
                    .ThenBy(entry => entry.Values[0], CellarSearch.Comparer)
                    .ThenBy(entry => entry.Identifier, StringComparer.Ordinal)
                    .ToList();
            }

            long offset = (request.Page - 1L) * request.PageSize;
            IEnumerable<string> identifiers = offset >= entries.Count
                ? Enumerable.Empty<string>()
                : entries.Skip((int)offset).Take(request.PageSize).Select(entry => entry.Identifier);
            IReadOnlyList<T> ploudObjects = await reader.GetAllAsync<T>(identifiers);
            int totalPages = (entries.Count + request.PageSize - 1) / request.PageSize;

            return new CellarPageModel(await this.MapAsync(reader, ploudObjects, request.Includes), request.Page, request.PageSize, entries.Count, totalPages);
        }

        public async Task<object> GetAsync(ICellarReader reader, string identifier)
        {
            T ploudObject = await reader.GetAsync<T>(identifier);

            return ploudObject == null ? null : await this.MapDetailAsync(reader, ploudObject);
        }

        public async Task<IReadOnlyList<object>> GetAllAsync(ICellarReader reader, IEnumerable<string> identifiers)
        {
            return await this.MapAsync(reader, await reader.GetAllAsync<T>(identifiers), this.Includes);
        }

        protected abstract Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<T> ploudObjects, IReadOnlySet<string> includes);

        protected virtual Task<IReadOnlySet<string>> GetMatchesAsync(ICellarReader reader, StatsRequest request)
        {
            throw new NotSupportedException();
        }

        protected virtual async Task<object> MapDetailAsync(ICellarReader reader, T ploudObject)
        {
            return (await this.MapAsync(reader, new[] { ploudObject }, this.Includes))[0];
        }
    }
}
