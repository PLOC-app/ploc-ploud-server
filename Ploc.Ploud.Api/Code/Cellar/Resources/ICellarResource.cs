using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarResource
    {
        string Name { get; }

        string SingularName { get; }

        Type ObjectType { get; }

        IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; }

        StatsSource Stats { get; }

        IReadOnlyList<string> SearchColumns { get; }

        IReadOnlySet<string> Includes { get; }

        bool HasTastingNotes(IReadOnlySet<string> includes);

        Task<CellarPageModel> ListAsync(ICellarReader reader, CellarRequest request);

        Task<object> GetAsync(ICellarReader reader, string identifier);

        Task<IReadOnlyList<object>> GetAllAsync(ICellarReader reader, IEnumerable<string> identifiers);
    }
}
