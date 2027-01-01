using Microsoft.AspNetCore.Http;

namespace Ploc.Ploud.Api
{
    public sealed class CellarNotFoundException : CellarException
    {
        public CellarNotFoundException(string error)
            : base(StatusCodes.Status404NotFound, error)
        {
        }
    }
}
