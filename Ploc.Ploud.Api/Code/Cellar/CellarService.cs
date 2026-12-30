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
        private const string CurrencyParameter = "ploc.currency";

        private readonly TimeProvider timeProvider;

        public CellarService(TimeProvider timeProvider)
        {
            this.timeProvider = timeProvider;
        }

        public Task<CellarSummaryModel> GetSummaryAsync(SyncSettings cellar, IQueryCollection query)
        {
            CellarStats stats = CellarStats.Parse(query, this.timeProvider);

            return ReadAsync(cellar, async reader =>
            {
                FileInfo file = new FileInfo(cellar.PloudFilePath);

                return new CellarSummaryModel(
                    await GetCurrencyAsync(reader),
                    CellarValues.Seconds(file.LastWriteTimeUtc),
                    file.Length,
                    await GetCountsAsync(reader),
                    await stats.GetAsync(reader),
                    await CellarLatest.GetAsync(reader));
            });
        }

        public Task<CellarPageModel> ListAsync(SyncSettings cellar, string type, IQueryCollection query)
        {
            ICellarResource resource = CellarResources.Get(type);
            CellarRequest request = CellarRequest.Parse(resource, query, this.timeProvider);

            return ReadAsync(cellar, reader => resource.ListAsync(reader, request));
        }

        public Task<object> GetAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query)
        {
            ICellarResource resource = CellarResources.Get(type);
            CellarRequest.RejectParameters(query);

            return ReadAsync(cellar, async reader => await resource.GetAsync(reader, identifier) ?? throw new CellarNotFoundException(CellarErrors.ObjectNotFound));
        }

        public Task<object> GetStatsAsync(SyncSettings cellar, string type, IQueryCollection query)
        {
            StatsRequest request;

            switch (type)
            {
                case "wines":
                    request = StatsRequest.Parse(WineStats.Source, query, this.timeProvider);

                    return ReadAsync<object>(cellar, async reader => await WineStats.GetAsync(reader, request, await GetCurrencyAsync(reader)));
                case "orders":
                    request = StatsRequest.Parse(OrderStats.Source, query, this.timeProvider);

                    return ReadAsync<object>(cellar, async reader => await OrderStats.GetAsync(reader, request));
                case "racks":
                    request = StatsRequest.Parse(RackStats.Source, query, this.timeProvider);

                    return ReadAsync<object>(cellar, async reader => await RackStats.GetAsync(reader, request));
                case "tasting-notes":
                    request = StatsRequest.Parse(TastingNotesStats.Source, query, this.timeProvider);

                    return ReadAsync<object>(cellar, async reader => await TastingNotesStats.GetAsync(reader, request));
                default:
                    throw new CellarNotFoundException(CellarErrors.UnknownType);
            }
        }

        public Task<TastingNotesTemplatesModel> GetTemplatesAsync(SyncSettings cellar, IQueryCollection query)
        {
            CellarRequest.RejectParameters(query);

            return ReadAsync(cellar, reader => Task.FromResult(new TastingNotesTemplatesModel(
                new TastingNotesTemplates(cellar.PloudFilePath).GetAll().Select(template => new TastingNotesTemplateModel(template)).ToList())));
        }

        public Task<TastingNotesTemplateModel> GetTemplateAsync(SyncSettings cellar, string name, IQueryCollection query)
        {
            CellarRequest.RejectParameters(query);

            return ReadAsync(cellar, reader => Task.FromResult(new TastingNotesTemplateModel(
                new TastingNotesTemplates(cellar.PloudFilePath).Get(name) ?? throw new CellarNotFoundException(CellarErrors.TemplateNotFound))));
        }

        public Task<CellarPageModel> GetIssuesAsync(SyncSettings cellar, IQueryCollection query)
        {
            CellarIssueRequest request = CellarIssueRequest.Parse(query);

            return ReadAsync(cellar, async reader =>
            {
                CellarSnapshot snapshot = await CellarSnapshot.LoadAsync(reader);

                return request.GetPage(new CellarIssueFinder(snapshot, this.timeProvider.GetUtcNow()).Find());
            });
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
