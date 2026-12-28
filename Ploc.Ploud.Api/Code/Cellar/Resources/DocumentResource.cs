using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class DocumentResource : CellarResource<Document>
    {
        private static readonly IReadOnlyDictionary<int, (string Name, Func<ICellarReader, IEnumerable<string>, Task<IReadOnlyDictionary<string, string>>> GetNamesAsync)> ParentTypes = new Dictionary<int, (string, Func<ICellarReader, IEnumerable<string>, Task<IReadOnlyDictionary<string, string>>>)>
        {
            [(int)PloudObjectType.Wine] = ("wine", (reader, identifiers) => reader.GetNamesAsync<Wine>(identifiers)),
            [(int)PloudObjectType.Country] = ("country", (reader, identifiers) => reader.GetNamesAsync<Country>(identifiers)),
            [(int)PloudObjectType.Region] = ("region", (reader, identifiers) => reader.GetNamesAsync<Region>(identifiers)),
            [(int)PloudObjectType.Appellation] = ("appellation", (reader, identifiers) => reader.GetNamesAsync<Appellation>(identifiers)),
            [(int)PloudObjectType.BottleFormat] = ("bottle-format", (reader, identifiers) => reader.GetNamesAsync<BottleFormat>(identifiers)),
            [(int)PloudObjectType.Owner] = ("owner", (reader, identifiers) => reader.GetNamesAsync<Owner>(identifiers)),
            [(int)PloudObjectType.Vendor] = ("vendor", (reader, identifiers) => reader.GetNamesAsync<Vendor>(identifiers)),
            [(int)PloudObjectType.Classification] = ("classification", (reader, identifiers) => reader.GetNamesAsync<Classification>(identifiers)),
            [(int)PloudObjectType.Color] = ("color", (reader, identifiers) => reader.GetNamesAsync<Color>(identifiers)),
            [(int)PloudObjectType.Grapes] = ("grape", (reader, identifiers) => reader.GetNamesAsync<Grapes>(identifiers)),
            [(int)PloudObjectType.Rack] = ("rack", (reader, identifiers) => reader.GetNamesAsync<Rack>(identifiers)),
            [(int)PloudObjectType.RackItem] = ("rack-item", (reader, identifiers) => reader.GetNamesAsync<RackItem>(identifiers)),
            [(int)PloudObjectType.Order] = ("order", (reader, identifiers) => reader.GetNamesAsync<Order>(identifiers)),
            [(int)PloudObjectType.TastingNotes] = ("tasting-note", (reader, identifiers) => reader.GetNamesAsync<TastingNotes>(identifiers)),
            [(int)PloudObjectType.Document] = ("document", (reader, identifiers) => reader.GetNamesAsync<Document>(identifiers))
        };

        public override string Name => "documents";

        public override string SingularName => "document";

        public override IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; } = new Dictionary<string, Func<string, CellarCondition>>
        {
            ["parent"] = CellarFilters.Identifier("parent")
        };

        protected override async Task<IReadOnlyList<object>> MapAsync(ICellarReader reader, IReadOnlyList<Document> documents, IReadOnlySet<string> includes)
        {
            Dictionary<string, DocumentParentModel> parents = new Dictionary<string, DocumentParentModel>(StringComparer.Ordinal);

            foreach (IGrouping<int, Document> group in documents.Where(document => !string.IsNullOrEmpty(document.Parent)).GroupBy(document => document.ParentType))
            {
                bool isKnown = ParentTypes.TryGetValue(group.Key, out var parentType);
                IReadOnlyDictionary<string, string> names = isKnown
                    ? await parentType.GetNamesAsync(reader, group.Select(document => document.Parent))
                    : new Dictionary<string, string>();

                foreach (Document document in group)
                {
                    parents[document.Identifier] = new DocumentParentModel(parentType.Name, document.Parent, CellarValues.Text(names.GetValueOrDefault(document.Parent)));
                }
            }

            return documents.Select(document => new DocumentModel(document)
            {
                Parent = parents.GetValueOrDefault(document.Identifier)
            }).ToList();
        }
    }
}
