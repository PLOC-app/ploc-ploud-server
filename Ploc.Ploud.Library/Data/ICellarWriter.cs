using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public interface ICellarWriter : ICellarReader
    {
        Task<bool> HasChangesAsync<T>(T ploudObject) where T : IPloudObject, new();

        Task InsertAsync<T>(T ploudObject) where T : IPloudObject, new();

        Task UpdateAsync<T>(T ploudObject) where T : IPloudObject, new();

        Task DeleteAsync<T>(string identifier) where T : IPloudObject;

        Task CommitAsync();
    }
}
