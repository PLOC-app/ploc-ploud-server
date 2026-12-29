using Microsoft.AspNetCore.Http;
using System;

namespace Ploc.Ploud.Api
{
    public class CellarException : Exception
    {
        public CellarException(int statusCode, string error, string parameter = null)
            : base(error)
        {
            this.StatusCode = statusCode;
            this.Error = error;
            this.Parameter = parameter;
        }

        public static CellarException NotWritable()
        {
            return new CellarException(StatusCodes.Status405MethodNotAllowed, CellarErrors.TypeNotWritable);
        }

        public int StatusCode { get; }

        public string Error { get; }

        public string Parameter { get; }

        public int? Operation { get; set; }
    }
}
