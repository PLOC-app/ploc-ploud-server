using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarService
    {
        Task<CellarSummaryModel> GetSummaryAsync(SyncSettings cellar, IQueryCollection query);

        Task<CellarPageModel> ListAsync(SyncSettings cellar, string type, IQueryCollection query);

        Task<object> GetAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query);

        Task<object> GetStatsAsync(SyncSettings cellar, string type, IQueryCollection query);

        Task<TastingNotesTemplatesModel> GetTemplatesAsync(SyncSettings cellar, IQueryCollection query);

        Task<TastingNotesTemplateModel> GetTemplateAsync(SyncSettings cellar, string name, IQueryCollection query);

        Task<CellarPageModel> GetIssuesAsync(SyncSettings cellar, IQueryCollection query);

        Task<CellarDocumentContent> GetDocumentContentAsync(SyncSettings cellar, string identifier, IQueryCollection query);
    }
}
