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

            return ReadAsync(cellar, async reader => new CellarSummaryModel(
                await reader.CountAsync<Wine>(),
                await reader.CountAsync<Rack>(),
                await reader.CountAsync<TastingNotes>(),
                new FileInfo(cellar.PloudFilePath).Length));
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
