using Microsoft.AspNetCore.Http;

namespace Ploc.Ploud.Api
{
    public sealed class CellarRequestException : CellarException
    {
        public CellarRequestException(string error, string parameter)
            : base(StatusCodes.Status400BadRequest, error, parameter)
        {
        }
    }
}
