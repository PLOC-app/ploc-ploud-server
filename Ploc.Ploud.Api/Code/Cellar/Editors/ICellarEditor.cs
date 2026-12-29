using System;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarEditor
    {
        Type ObjectType { get; }

        bool IsUpdateOnly { get; }

        Task ApplyAsync(CellarChanges changes, CellarWriteOperation operation);
    }
}
