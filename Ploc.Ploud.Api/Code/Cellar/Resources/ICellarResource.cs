using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarResource
    {
        string Name { get; }

        IReadOnlyDictionary<string, Func<string, CellarCondition>> Filters { get; }

        IReadOnlyList<string> SearchColumns { get; }

        IReadOnlySet<string> Includes { get; }

        Task<CellarPageModel> ListAsync(ICellarReader reader, CellarRequest request);

        Task<object> GetAsync(ICellarReader reader, string identifier);
    }
}
