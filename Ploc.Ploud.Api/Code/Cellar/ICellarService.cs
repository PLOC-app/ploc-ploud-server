using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarService
    {
        Task<CellarSummaryModel> GetSummaryAsync(SyncSettings cellar, IQueryCollection query);

        Task<CellarPageModel> ListAsync(SyncSettings cellar, string type, IQueryCollection query);

        Task<object> GetAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query);

        Task<WineStatsModel> GetStatsAsync(SyncSettings cellar, string type, IQueryCollection query);

        Task<CellarDocumentContent> GetDocumentContentAsync(SyncSettings cellar, string identifier, IQueryCollection query);
    }
}
