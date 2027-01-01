using Microsoft.AspNetCore.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarWriteService
    {
        Task<CellarChangesModel> CreateAsync(SyncSettings cellar, string type, JsonElement body, CancellationToken cancellationToken);

        Task<CellarChangesModel> CreateDocumentAsync(SyncSettings cellar, DocumentForm form, CancellationToken cancellationToken);

        Task<CellarChangesModel> DuplicateRackAsync(SyncSettings cellar, string identifier);

        Task<CellarChangesModel> UpdateAsync(SyncSettings cellar, string type, string identifier, JsonElement body);

        Task<CellarChangesModel> DeleteAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query);

        Task<CellarChangesModel> ApplyBatchAsync(SyncSettings cellar, JsonElement body, CancellationToken cancellationToken);

        Task<CellarChangesModel> CreateTemplateAsync(SyncSettings cellar, JsonElement body);

        Task<CellarChangesModel> DeleteTemplateAsync(SyncSettings cellar, string name, IQueryCollection query);

        Task<CellarOptimizationModel> OptimizeAsync(SyncSettings cellar, IQueryCollection query);
    }
}
