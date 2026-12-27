using System;

namespace Ploc.Ploud.Api
{
    public sealed class CellarRequestException : Exception
    {
        public CellarRequestException(string error, string parameter)
            : base(error)
        {
            this.Error = error;
            this.Parameter = parameter;
        }

        public string Error { get; }

        public string Parameter { get; }
    }
}
