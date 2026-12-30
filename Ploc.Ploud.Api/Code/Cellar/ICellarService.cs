using Microsoft.AspNetCore.Http;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarService
    {
        Task<CellarSummaryModel> GetSummaryAsync(SyncSettings cellar, IQueryCollection query, IHeaderDictionary headers);

        Task<CellarPageModel> ListAsync(SyncSettings cellar, string type, IQueryCollection query, IHeaderDictionary headers);

        Task<object> GetAsync(SyncSettings cellar, string type, string identifier, IQueryCollection query, IHeaderDictionary headers);

        Task<object> GetStatsAsync(SyncSettings cellar, string type, IQueryCollection query);

        Task<TastingNotesTemplatesModel> GetTemplatesAsync(SyncSettings cellar, IQueryCollection query, IHeaderDictionary headers);

        Task<TastingNotesTemplateModel> GetTemplateAsync(SyncSettings cellar, string name, IQueryCollection query, IHeaderDictionary headers);

        Task<CellarPageModel> GetIssuesAsync(SyncSettings cellar, IQueryCollection query);

        Task<CellarDocumentContent> GetDocumentContentAsync(SyncSettings cellar, string identifier, IQueryCollection query);
    }
}
