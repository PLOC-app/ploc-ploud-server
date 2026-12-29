using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CellarSnapshot
    {
        private readonly Dictionary<Type, IReadOnlyList<PloudObject>> objects = new Dictionary<Type, IReadOnlyList<PloudObject>>();
        private readonly Dictionary<Type, IReadOnlySet<string>> identifiers = new Dictionary<Type, IReadOnlySet<string>>();
        private readonly Dictionary<PloudObject, IReadOnlyList<string>> unreadableProperties = new Dictionary<PloudObject, IReadOnlyList<string>>();

        private CellarSnapshot()
        {
        }

        public IEnumerable<PloudObject> All => this.objects.Values.SelectMany(ploudObjects => ploudObjects);

        public IReadOnlyDictionary<PloudObject, IReadOnlyList<string>> UnreadableProperties => this.unreadableProperties;

        public IReadOnlySet<string> DocumentsWithContent { get; private set; }

        public IReadOnlySet<(Type Type, string Identifier)> DeletedKeys { get; private set; }

        public static async Task<CellarSnapshot> LoadAsync(ICellarReader reader)
        {
            CellarSnapshot snapshot = new CellarSnapshot();
            await snapshot.AddAsync<Wine>(reader);
            await snapshot.AddAsync<Rack>(reader);
            await snapshot.AddAsync<RackItem>(reader);
            await snapshot.AddAsync<TastingNotes>(reader);
            await snapshot.AddAsync<Order>(reader);
            await snapshot.AddAsync<Document>(reader);
            await snapshot.AddAsync<Country>(reader);
            await snapshot.AddAsync<Region>(reader);
            await snapshot.AddAsync<Appellation>(reader);
            await snapshot.AddAsync<Classification>(reader);
            await snapshot.AddAsync<Color>(reader);
            await snapshot.AddAsync<Grapes>(reader);
            await snapshot.AddAsync<BottleFormat>(reader);
            await snapshot.AddAsync<Owner>(reader);
            await snapshot.AddAsync<Vendor>(reader);
            await snapshot.AddAsync<GlobalParameter>(reader);
            snapshot.DocumentsWithContent = (await reader.GetDocumentsWithContentAsync()).ToHashSet(StringComparer.Ordinal);
            snapshot.DeletedKeys = (await reader.ScanAsync<DeletedObject>())
                .Select(row => row.Value)
                .Where(deletedObject => Enum.IsDefined(deletedObject.Type))
                .Select(deletedObject => (deletedObject.Type.GetAttribute<MappingToAttribute>()?.Type, deletedObject.Identifier))
                .ToHashSet();

            return snapshot;
        }

        public IEnumerable<T> Get<T>() where T : PloudObject
        {
            return this.objects[typeof(T)].Cast<T>();
        }

        public bool IsKnown(Type type)
        {
            return type != null && this.objects.ContainsKey(type);
        }

        public bool Contains(Type type, string identifier)
        {
            return this.identifiers[type].Contains(identifier);
        }

        public bool CanRead(PloudObject ploudObject, params string[] properties)
        {
            return !this.unreadableProperties.TryGetValue(ploudObject, out IReadOnlyList<string> unreadable) || !properties.Any(unreadable.Contains);
        }

        private async Task AddAsync<T>(ICellarReader reader) where T : PloudObject, new()
        {
            IReadOnlyList<CellarRow<T>> rows = await reader.ScanAsync<T>();
            this.objects[typeof(T)] = rows.Select(row => row.Value).ToList();
            this.identifiers[typeof(T)] = rows.Select(row => row.Value.Identifier).ToHashSet(StringComparer.Ordinal);

            foreach (CellarRow<T> row in rows.Where(row => row.UnreadableProperties.Count > 0))
            {
                this.unreadableProperties[row.Value] = row.UnreadableProperties;
            }
        }
    }
}
