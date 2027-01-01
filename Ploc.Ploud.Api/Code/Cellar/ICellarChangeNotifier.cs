using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface ICellarChangeNotifier
    {
        void Notify(SyncSettings cellar, string token);

        Task FlushAsync(SyncSettings cellar);
    }
}
