using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CellarChanges
    {
        public const string DeviceIdentifier = "ploud-v2";

        private const int MaxCreatedRackItems = 10000;

        private static readonly IReadOnlyDictionary<Type, PloudObjectType> ObjectTypes = Enum.GetValues<PloudObjectType>()
            .Where(type => type != PloudObjectType.Unknown)
            .ToDictionary(type => type.GetAttribute<MappingToAttribute>().Type);

        private readonly ICellarWriter writer;
        private readonly Dictionary<(Type Type, string Identifier), long> timestamps = new Dictionary<(Type, string), long>();
        private readonly List<(Type Type, string Identifier)> saved = new List<(Type, string)>();
        private readonly List<(Type Type, string Identifier)> deleted = new List<(Type, string)>();
        private readonly HashSet<string> winesToCount = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> placedWines = new HashSet<string>(StringComparer.Ordinal);
        private int createdRackItems;

        public CellarChanges(ICellarWriter writer, DateTimeOffset now, TastingNotesTemplates templates)
        {
            this.writer = writer;
            this.Now = now.UtcDateTime;
            this.Templates = templates;
        }

        public TastingNotesTemplates Templates { get; }

        public DateTime Now { get; }

        public ICellarReader Reader
        {
            get
            {
                return this.writer;
            }
        }

        public static PloudObjectType GetObjectType<T>() where T : IPloudObject
        {
            return ObjectTypes[typeof(T)];
        }

        public async Task<bool> IsIdentifierUsedAsync<T>(string identifier) where T : IPloudObject, new()
        {
            string[] identifiers = { identifier, identifier.ToLowerInvariant(), identifier.ToUpperInvariant() };
            IReadOnlyList<DeletedObject> deletedObjects = await this.writer.GetAllAsync<DeletedObject>(CellarWriteOperation.IdentifierField, identifiers, Array.Empty<CellarOrder>());

            return deletedObjects.Any(deletedObject => deletedObject.Type == GetObjectType<T>())
                || (await this.writer.GetAllAsync<T>(identifiers)).Count > 0;
        }

        public long GetTimestamp<T>(T ploudObject) where T : IPloudObject
        {
            return this.timestamps.GetValueOrDefault((typeof(T), ploudObject.Identifier), ploudObject.Timestamp);
        }

        public Task CreateAsync<T>(T ploudObject) where T : IPloudObject, new()
        {
            ploudObject.TimeCreated = this.Now;
            this.Sign(ploudObject);

            return this.writer.InsertAsync(ploudObject);
        }

        public async Task<bool> UpdateAsync<T>(T ploudObject) where T : IPloudObject, new()
        {
            if (!await this.writer.HasChangesAsync(ploudObject))
            {
                return false;
            }

            this.Sign(ploudObject);
            await this.writer.UpdateAsync(ploudObject);

            return true;
        }

        public async Task DeleteAsync<T>(T ploudObject) where T : IPloudObject
        {
            (Type, string) key = (typeof(T), ploudObject.Identifier);
            this.saved.Remove(key);
            this.deleted.Add(key);

            await this.writer.DeleteAsync<T>(ploudObject.Identifier);
            await this.writer.InsertAsync(new DeletedObject
            {
                Identifier = ploudObject.Identifier,
                Type = GetObjectType<T>(),
                DeviceIdentifier = DeviceIdentifier,
                Timestamp = this.GetNextTimestamp(ploudObject)
            });
        }

        public bool TryReserveRackItems(int count)
        {
            this.createdRackItems += count;

            return this.createdRackItems <= MaxCreatedRackItems;
        }

        public void CountBottles(string wine)
        {
            this.winesToCount.Add(wine);
        }

        public void IncludePlacedBottles(string wine)
        {
            this.placedWines.Add(wine);
        }

        public async Task<CellarChangesModel> CompleteAsync()
        {
            await this.CountBottlesAsync();

            Dictionary<(Type, string), object> models = new Dictionary<(Type, string), object>();

            foreach (IGrouping<Type, string> group in this.saved.GroupBy(key => key.Type, key => key.Identifier))
            {
                IReadOnlyList<object> groupModels = await CellarResources.Get(group.Key).GetAllAsync(this.writer, group);

                foreach ((string identifier, object model) in group.Zip(groupModels))
                {
                    models[(group.Key, identifier)] = model;
                }
            }

            return new CellarChangesModel(
                this.saved.Select(key => new SavedObjectModel(CellarResources.Get(key.Type).SingularName, models[key])).ToList(),
                this.deleted.Select(key => new DeletedObjectModel(CellarResources.Get(key.Type).SingularName, key.Identifier)).ToList());
        }

        private async Task CountBottlesAsync()
        {
            HashSet<string> changedWines = this.winesToCount.Union(this.placedWines).ToHashSet(StringComparer.Ordinal);
            IReadOnlyList<Wine> wines = await this.writer.GetAllAsync<Wine>(changedWines);
            ILookup<string, Order> orders = (await this.writer.GetAllAsync<Order>("wine", this.winesToCount, Array.Empty<CellarOrder>())).ToLookup(order => order.Wine);
            ILookup<string, RackItem> rackItems = (await this.writer.GetAllAsync<RackItem>("wine", changedWines, Array.Empty<CellarOrder>())).ToLookup(rackItem => rackItem.Wine);

            foreach (Wine wine in wines)
            {
                int stock = this.winesToCount.Contains(wine.Identifier) ? orders[wine.Identifier].Sum(order => order.Purchases - order.Consumptions) : wine.Bottles;
                int bottles = Math.Max(rackItems[wine.Identifier].Count(), stock);

                if (bottles != wine.Bottles)
                {
                    wine.Bottles = bottles;
                    await this.UpdateAsync(wine);
                }
            }
        }

        private void Sign<T>(T ploudObject) where T : IPloudObject
        {
            (Type, string) key = (typeof(T), ploudObject.Identifier);
            this.timestamps.TryAdd(key, ploudObject.Timestamp);

            if (!this.saved.Contains(key))
            {
                this.saved.Add(key);
            }

            ploudObject.Timestamp = this.GetNextTimestamp(ploudObject);
            ploudObject.TimeLastModified = this.Now;
            ploudObject.DeviceIdentifier = DeviceIdentifier;
        }

        private long GetNextTimestamp<T>(T ploudObject) where T : IPloudObject
        {
            return Math.Max(this.Now.GetMillisecondsSince1970(), this.GetTimestamp(ploudObject) + 1);
        }
    }
}
