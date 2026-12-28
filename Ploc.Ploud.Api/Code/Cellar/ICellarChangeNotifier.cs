namespace Ploc.Ploud.Api
{
    public interface ICellarChangeNotifier
    {
        void Notify(SyncSettings cellar, string token);
    }
}
