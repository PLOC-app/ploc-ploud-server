using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class StatsAxis
    {
        public string Name { get; init; }

        public IReadOnlyList<string> Columns { get; init; } = Array.Empty<string>();

        public Func<StatsRow, object> GetKey { get; init; }

        public Func<StatsRow, IReadOnlyCollection<object>> GetKeys { get; init; }

        public Func<string, object> ParseKey { get; init; }

        public Func<ICellarReader, Task<Func<object, StatsLabel>>> GetLabelsAsync { get; init; }

        public bool IsOrdered { get; init; }

        public bool HasNone { get; init; } = true;

        public bool HasCommas { get; init; }

        public bool IsMultiple
        {
            get
            {
                return this.GetKeys != null;
            }
        }

        public static StatsAxis CreateReference<T>(string name, Func<StatsRow, string> getIdentifier, params string[] columns) where T : PloudObject, new()
        {
            return new StatsAxis
            {
                Name = name,
                Columns = columns,
                GetKey = row => GetReference(getIdentifier(row)),
                ParseKey = value => value,
                GetLabelsAsync = StatsLabels.GetReferencesAsync<T>
            };
        }

        public static string GetReference(string identifier)
        {
            return string.IsNullOrEmpty(identifier) ? null : identifier;
        }

        public IReadOnlyCollection<object> Read(StatsRow row)
        {
            IReadOnlyCollection<object> keys = this.IsMultiple ? this.GetKeys(row) : new[] { this.GetKey(row) };

            return keys.Count == 0 ? new object[] { null } : keys;
        }
    }
}
