using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public interface IPloudAccessService
    {
        Task<PloudAccessResult> AuthenticateAsync(string token, CancellationToken cancellationToken);

        Task<PloudAccessRenewal> RenewAsync(string token);

        Task<PloudAccessStatus> RevokeAsync(string token);

        Task<PloudAccessStatus> NotifyCellarChangedAsync(string token);
    }
}
