using System;

namespace Ploc.Ploud.Api
{
    public sealed class CellarRequestException : Exception
    {
        public CellarRequestException(string error)
            : base(error)
        {
            this.Error = error;
        }

        public string Error { get; }
    }
}
