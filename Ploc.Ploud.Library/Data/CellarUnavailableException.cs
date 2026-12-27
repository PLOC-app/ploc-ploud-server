using System;
using System.Data.SQLite;

namespace Ploc.Ploud.Library
{
    public sealed class CellarUnavailableException : Exception
    {
        public CellarUnavailableException(Exception innerException)
            : base("Cellar unavailable", innerException)
        {
        }

        public string Reason
        {
            get
            {
                return this.InnerException is SQLiteException exception
                    ? exception.ResultCode.ToString()
                    : this.InnerException?.GetType().Name;
            }
        }
    }
}
