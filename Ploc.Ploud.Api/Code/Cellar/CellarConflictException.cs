using Microsoft.AspNetCore.Http;

namespace Ploc.Ploud.Api
{
    public sealed class CellarConflictException : CellarException
    {
        public CellarConflictException(string error)
            : base(StatusCodes.Status409Conflict, error)
        {
        }
    }
}
