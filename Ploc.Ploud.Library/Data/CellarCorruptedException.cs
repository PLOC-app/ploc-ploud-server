using System;
using System.Collections.Generic;

namespace Ploc.Ploud.Library
{
    public sealed class CellarCorruptedException : Exception
    {
        public CellarCorruptedException(IReadOnlyList<string> errors)
            : base("Cellar corrupted")
        {
            this.Errors = errors;
        }

        public IReadOnlyList<string> Errors { get; }
    }
}
