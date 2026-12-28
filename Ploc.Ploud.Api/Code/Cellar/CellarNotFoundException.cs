using System;

namespace Ploc.Ploud.Api
{
    public sealed class CellarNotFoundException : Exception
    {
        public CellarNotFoundException(string error)
            : base(error)
        {
            this.Error = error;
        }

        public string Error { get; }
    }
}
