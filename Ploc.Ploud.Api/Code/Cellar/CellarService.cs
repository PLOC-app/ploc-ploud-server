using Microsoft.AspNetCore.Http;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CellarService : ICellarService
    {
        private const int LatestCount = 5;

        private const string CurrencyParameter = "ploc.currency";

        private static readonly IReadOnlyDictionary<string, ICellarResource> Resources = new ICellarResource[]
        {
            new WineResource(),
            new RackResource(),
            new RackItemResource(),
            new TastingNotesResource(),
            new OrderResource(),
            new DocumentResource(),
            new CountryResource(),
            new RegionResource(),
            new AppellationResource(),
            new ClassificationResource(),
            new ColorResource(),
            new GrapesResource(),
            new BottleFormatResource(),
            new OwnerResource(),
            new VendorResource()
        }.ToDictionary(resource => resource.Name, StringComparer.Ordinal);

        public Task<CellarSummaryModel> GetSummaryAsync(SyncSettings cellar, IQueryCollection query)
        {
            CellarRequest.RejectParameters(query);

            return ReadAsync(cellar, async reader =>
            {
                FileInfo file = new FileInfo(cellar.PloudFilePath);

                return new CellarSummaryModel(
                    await GetCurrencyAsync(reader),
                    CellarValues.Seconds(file.LastWriteTimeUtc),
                    file.Length,
                    await GetCountsAsync(reader),
                    await GetLatestWinesAsync(reader),
                    await GetLatestTastingNotesAsync(reader));
            });
        }

        public Task<CellarPageModel> ListAsync(SyncSettings cellar, string type, IQueryCollection query)
        {
            ICellarResource resource = GetResource(type);
            CellarRequest request = CellarRequest.Parse(resource, query);

            return ReadAsync(cellar, reader => resource.ListAsync(reader, request));
        }

        public Task<object> GetAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query)
        {
            ICellarResource resource = GetResource(type);
            CellarRequest.RejectParameters(query);

            return ReadAsync(cellar, async reader => await resource.GetAsync(reader, identifier) ?? throw new CellarNotFoundException(CellarErrors.ObjectNotFound));
        }

        public Task<CellarDocumentContent> GetDocumentContentAsync(SyncSettings cellar, string identifier, IQueryCollection query)
        {
            CellarRequest.RejectParameters(query);

            return ReadAsync(cellar, async reader =>
            {
                Document document = await reader.GetAsync<Document>(identifier) ?? throw new CellarNotFoundException(CellarErrors.ObjectNotFound);
                byte[] data = await reader.GetDocumentContentAsync(identifier) ?? throw new CellarNotFoundException(CellarErrors.ContentNotFound);

                return new CellarDocumentContent(document, data);
            });
        }

        private static async Task<string> GetCurrencyAsync(ICellarReader reader)
        {
            IReadOnlyList<CellarEntry> entries = await reader.GetEntriesAsync<GlobalParameter>(Array.Empty<CellarCondition>(), new[] { new CellarOrder("tm", true) }, new[] { "name" });
            CellarEntry entry = entries.FirstOrDefault(parameter => parameter.Values[0] == CurrencyParameter);

            return CellarValues.Currency(entry == null ? null : (await reader.GetAsync<GlobalParameter>(entry.Identifier)).Value);
        }

        private static async Task<CellarCountsModel> GetCountsAsync(ICellarReader reader)
        {
            return new CellarCountsModel
            {
                Wines = await reader.CountAsync<Wine>(),
                Bottles = await reader.SumPositiveAsync<Wine>("bottles"),
                TastingNotes = await reader.CountAsync<TastingNotes>(),
                Racks = await reader.CountAsync<Rack>(),
                RackItems = await reader.CountAsync<RackItem>(),
                Orders = await reader.CountAsync<Order>(),
                Documents = await reader.CountAsync<Document>(),
                Vendors = await reader.CountAsync<Vendor>(),
                Owners = await reader.CountAsync<Owner>(),
                Countries = await reader.CountAsync<Country>(),
                Regions = await reader.CountAsync<Region>(),
                Appellations = await reader.CountAsync<Appellation>(),
                Classifications = await reader.CountAsync<Classification>(),
                Colors = await reader.CountAsync<Color>(),
                Grapes = await reader.CountAsync<Grapes>(),
                BottleFormats = await reader.CountAsync<BottleFormat>()
            };
        }

        private static async Task<IReadOnlyList<LatestWineModel>> GetLatestWinesAsync(ICellarReader reader)
        {
            IReadOnlyList<Wine> wines = await GetLatestAsync<Wine>(reader, "tc");

            return wines
                .Select(wine => new LatestWineModel(wine.Identifier, CellarValues.Text(wine.Name), CellarValues.Number(wine.Vintage), CellarValues.Date(wine.TimeCreated)))
                .ToList();
        }

        private static async Task<IReadOnlyList<LatestTastingNotesModel>> GetLatestTastingNotesAsync(ICellarReader reader)
        {
            IReadOnlyList<TastingNotes> tastingNotes = await GetLatestAsync<TastingNotes>(reader, "date");
            IReadOnlyDictionary<string, string> wineNames = await reader.GetNamesAsync<Wine>(tastingNotes.Select(notes => notes.Wine));

            return tastingNotes
                .Select(notes => new LatestTastingNotesModel(
                    notes.Identifier,
                    CellarValues.Text(notes.Name),
                    CellarValues.Number(notes.Vintage),
                    CellarValues.Date(notes.When),
                    CellarValues.Number(notes.Note),
                    ReferenceModel.From(notes.Wine, wineNames)))
                .ToList();
        }

        private static async Task<IReadOnlyList<T>> GetLatestAsync<T>(ICellarReader reader, string dateColumn) where T : IPloudObject, new()
        {
            IReadOnlyList<CellarEntry> entries = await reader.GetEntriesAsync<T>(Array.Empty<CellarCondition>(), new[] { new CellarOrder(dateColumn, true) }, Array.Empty<string>());

            return await reader.GetAllAsync<T>(entries.Take(LatestCount).Select(entry => entry.Identifier));
        }

        private static ICellarResource GetResource(string type)
        {
            return Resources.TryGetValue(type, out ICellarResource resource) ? resource : throw new CellarNotFoundException(CellarErrors.UnknownType);
        }

        private static async Task<T> ReadAsync<T>(SyncSettings cellar, Func<ICellarReader, Task<T>> read)
        {
            if (!cellar.IsPloudEnabled)
            {
                throw new CellarNotFoundException(CellarErrors.CellarNotFound);
            }

            using (ICellarReader reader = await SqliteCellarReader.OpenAsync(cellar.PloudFilePath))
            {
                return await read(reader);
            }
        }
    }
}
