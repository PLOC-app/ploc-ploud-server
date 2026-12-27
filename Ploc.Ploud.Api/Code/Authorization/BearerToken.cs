using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using System;
using System.Net.Http.Headers;

namespace Ploc.Ploud.Api
{
    public static class BearerToken
    {
        public const string Scheme = "Bearer";

        public static string Read(HttpRequest request)
        {
            StringValues values = request.Headers.Authorization;

            if (values.Count != 1
                || !AuthenticationHeaderValue.TryParse(values[0], out AuthenticationHeaderValue header)
                || !string.Equals(header.Scheme, Scheme, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(header.Parameter))
            {
                return null;
            }

            return header.Parameter;
        }
    }
}
