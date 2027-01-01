using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public class PloudAccessService : IPloudAccessService
    {
        public const string HttpClientName = "PloudAccess";

        private const string AccessPath = "authorization/ploud/access";

        private const string RenewPath = "authorization/ploud/access/renew";

        private const string RevokePath = "authorization/ploud/access/revoke";

        private const string CellarChangedPath = "notifications/ploud/cellarchanged";

        private static readonly JsonSerializerOptions ResponseOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly IHttpClientFactory httpClientFactory;
        private readonly PloudAccessCache cache;
        private readonly PloudSettings ploudSettings;
        private readonly TimeProvider timeProvider;
        private readonly ILogger<PloudAccessService> logger;

        public PloudAccessService(
            IHttpClientFactory httpClientFactory,
            PloudAccessCache cache,
            PloudSettings ploudSettings,
            TimeProvider timeProvider,
            ILogger<PloudAccessService> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.cache = cache;
            this.ploudSettings = ploudSettings;
            this.timeProvider = timeProvider;
            this.logger = logger;
        }

        public async Task<PloudAccessResult> AuthenticateAsync(string token, CancellationToken cancellationToken)
        {
            PloudAccess cachedAccess = this.cache.Get(token);

            if (cachedAccess != null)
            {
                return PloudAccessResult.Ok(cachedAccess);
            }

            (PloudAccessStatus status, AccessBody body) = await this.PostAsync<AccessBody>(AccessPath, token, cancellationToken);

            if (status == PloudAccessStatus.Unavailable)
            {
                return PloudAccessResult.Unavailable;
            }

            if (status != PloudAccessStatus.Ok || !body.IsAuthenticated || !PloudAccess.IsKnown(body.Access))
            {
                return PloudAccessResult.Denied;
            }

            if (body.Expires == null || string.IsNullOrEmpty(body.FolderName) || string.IsNullOrEmpty(body.FileName))
            {
                this.logger.LogError("PloudAccess.Authenticate(), Incomplete response");

                return PloudAccessResult.Unavailable;
            }

            if (body.Expires.Value <= this.timeProvider.GetUtcNow())
            {
                return PloudAccessResult.Denied;
            }

            PloudAccess access = new PloudAccess(body.Access, body.Expires.Value, body.FolderName, body.FileName);
            this.cache.Set(token, access);

            return PloudAccessResult.Ok(access);
        }

        public async Task<PloudAccessRenewal> RenewAsync(string token)
        {
            (PloudAccessStatus status, RenewBody body) = await this.PostAsync<RenewBody>(RenewPath, token, CancellationToken.None);
            this.cache.Remove(token);

            if (status != PloudAccessStatus.Ok)
            {
                return new PloudAccessRenewal(status);
            }

            if (body.Expires == null)
            {
                this.logger.LogError("PloudAccess.Renew(), Incomplete response");

                return new PloudAccessRenewal(PloudAccessStatus.Unavailable);
            }

            return new PloudAccessRenewal(PloudAccessStatus.Ok, body.Expires.Value);
        }

        public async Task<PloudAccessStatus> RevokeAsync(string token)
        {
            (PloudAccessStatus status, _) = await this.PostAsync<object>(RevokePath, token, CancellationToken.None);

            if (status == PloudAccessStatus.Ok)
            {
                this.cache.Revoke(token);
            }
            else
            {
                this.cache.Remove(token);
            }

            return status;
        }

        public async Task<PloudAccessStatus> NotifyCellarChangedAsync(string token)
        {
            (PloudAccessStatus status, _) = await this.PostAsync<object>(CellarChangedPath, token, CancellationToken.None);

            return status;
        }

        private async Task<(PloudAccessStatus Status, T Body)> PostAsync<T>(string path, string token, CancellationToken cancellationToken)
            where T : class
        {
            string json = JsonSerializer.Serialize(new { Token = token, PublicKey = this.ploudSettings.PublicKey });

            try
            {
                using (HttpClient client = this.httpClientFactory.CreateClient(HttpClientName))
                using (StringContent content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage response = await client.PostAsync(path, content, cancellationToken))
                {
                    if (response.StatusCode == HttpStatusCode.BadRequest || response.StatusCode == HttpStatusCode.Forbidden)
                    {
                        return (PloudAccessStatus.Denied, null);
                    }

                    if (response.StatusCode != HttpStatusCode.OK)
                    {
                        this.logger.LogError("PloudAccess.Post(), Path = {Path}, StatusCode = {StatusCode}", path, (int)response.StatusCode);

                        return (PloudAccessStatus.Unavailable, null);
                    }

                    if (typeof(T) == typeof(object))
                    {
                        return (PloudAccessStatus.Ok, null);
                    }

                    string responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
                    T body = JsonSerializer.Deserialize<T>(responseJson, ResponseOptions);

                    return body == null ? (PloudAccessStatus.Unavailable, null) : (PloudAccessStatus.Ok, body);
                }
            }
            catch (Exception exception) when (IsUpstreamFailure(exception) && !cancellationToken.IsCancellationRequested)
            {
                this.logger.LogError("PloudAccess.Post(), Path = {Path}, Error = {Error}", path, exception.GetType().Name);

                return (PloudAccessStatus.Unavailable, null);
            }
        }

        private static bool IsUpstreamFailure(Exception exception)
        {
            return exception is HttpRequestException
                || exception is OperationCanceledException
                || exception is IOException
                || exception is JsonException;
        }

        private sealed class AccessBody
        {
            public bool IsAuthenticated { get; set; }

            public string FolderName { get; set; }

            public string FileName { get; set; }

            public string Access { get; set; }

            public DateTimeOffset? Expires { get; set; }
        }

        private sealed class RenewBody
        {
            public DateTimeOffset? Expires { get; set; }
        }
    }
}
