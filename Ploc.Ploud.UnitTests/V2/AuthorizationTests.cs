using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class AuthorizationTests
    {
        private const string Token = "fake+token/for-tests==";

        private const string Origin = "https://client.example";

        private static readonly TimeSpan UpstreamTimeout = TimeSpan.FromSeconds(3);

        private static readonly Guid PublicKey = Guid.Parse("11111111-2222-3333-4444-555555555555");

        private readonly TestTimeProvider time = new TestTimeProvider();
        private readonly TestLoggerProvider logs = new TestLoggerProvider();
        private readonly FakeV1AuthenticationService v1Authentication = new FakeV1AuthenticationService();
        private FakePlocServer ploc;
        private IHost host;
        private HttpClient client;
        private string directory;

        [TestInitialize]
        public async Task TestInitialize()
        {
            this.directory = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-", Guid.NewGuid()));
            this.ploc = new FakePlocServer();
            await this.ploc.StartAsync();

            Directory.CreateDirectory(this.directory);
            this.host = Program.CreateHostBuilder(Array.Empty<string>())
                .UseContentRoot(this.directory)
                .ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["Ploud:PublicKey"] = PublicKey.ToString(),
                    ["Ploud:VerifySignature"] = "false"
                }))
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddProvider(this.logs);
                    logging.AddFilter<TestLoggerProvider>(null, LogLevel.Trace);
                })
                .ConfigureWebHost(web => web.UseTestServer().ConfigureServices(services =>
                {
                    services.AddSingleton<TimeProvider>(this.time);
                    services.AddSingleton<IAuthenticationService>(this.v1Authentication);
                    services.AddHttpClient(PloudAccessService.HttpClientName, http =>
                    {
                        http.BaseAddress = this.ploc.BaseAddress;
                        http.Timeout = UpstreamTimeout;
                    });
                    services.AddControllers().AddApplicationPart(typeof(AuthorizationProbeController).Assembly);
                }))
                .Build();

            await this.host.StartAsync();
            this.client = this.host.GetTestClient();
            this.client.BaseAddress = new Uri("https://localhost/");
        }

        [TestCleanup]
        public async Task TestCleanup()
        {
            this.client.Dispose();
            await this.host.StopAsync();
            this.host.Dispose();
            await this.ploc.DisposeAsync();

            if (Directory.Exists(this.directory))
            {
                Directory.Delete(this.directory, true);
            }
        }

        [TestMethod]
        public async Task MissingTokenIsUnauthorized()
        {
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, "v2/token", null);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.AreEqual("Bearer", response.Headers.WwwAuthenticate.Single().Scheme);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());
            Assert.AreEqual(0, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        public async Task TokenIsOnlyReadFromBearerHeader()
        {
            this.AcceptFor(PloudAccess.Write, TimeSpan.FromHours(1));

            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, string.Concat("v2/token?access_token=", Uri.EscapeDataString(Token)));
            request.Headers.TryAddWithoutValidation("Cookie", string.Concat("Authorization=", Token));
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.client.SendAsync(request)).StatusCode);

            using HttpRequestMessage basic = new HttpRequestMessage(HttpMethod.Get, "v2/token");
            basic.Headers.TryAddWithoutValidation("Authorization", string.Concat("Basic ", Token));
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.client.SendAsync(basic)).StatusCode);

            Assert.AreEqual(0, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        [DataRow(400)]
        [DataRow(403)]
        public async Task RefusedTokenIsUnauthorizedAndNotCached(int statusCode)
        {
            this.ploc.Respond(FakePlocServer.AccessPath, statusCode, "{\"IsAuthenticated\":false,\"ErrorMessage\":\"InvalidToken\"}");

            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, "v2/token");
            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());

            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
            Assert.AreEqual(2, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        public async Task NotAuthenticatedBodyIsUnauthorized()
        {
            this.ploc.Respond(FakePlocServer.AccessPath, 200, "{\"IsAuthenticated\":false}");

            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        [DataRow("admin")]
        [DataRow("Write")]
        [DataRow("")]
        public async Task UnknownAccessIsUnauthorized(string access)
        {
            this.AcceptFor(access, TimeSpan.FromHours(1));

            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        public async Task ExpiredTokenIsUnauthorized()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromSeconds(-1));

            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        public async Task ReadTokenCanReadButNotWrite()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/probe/read");

            HttpResponseMessage response = await this.SendAsync(HttpMethod.Put, "v2/probe/write");
            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task WriteTokenCanReadAndWrite()
        {
            this.AcceptFor(PloudAccess.Write, TimeSpan.FromHours(1));

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/probe/read");
            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Put, "v2/probe/write");
        }

        [TestMethod]
        public async Task UndeclaredActionIsRefused()
        {
            this.AcceptFor(PloudAccess.Write, TimeSpan.FromHours(1));

            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.SendAsync(HttpMethod.Get, "v2/probe/undeclared", null)).StatusCode);
            await this.AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Get, "v2/probe/undeclared");
        }

        [TestMethod]
        public async Task TranslationsNeverCheckTheToken()
        {
            this.ploc.Respond(FakePlocServer.AccessPath, 401);

            HttpResponseMessage expected = await this.SendAsync(HttpMethod.Get, "v2/translations", null);
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, "v2/translations");

            Assert.AreNotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.AreEqual(expected.StatusCode, response.StatusCode);
            Assert.AreEqual(0, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        public async Task ControllerReceivesAuthorizedCellar()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));

            JsonElement body = await this.ReadJsonAsync(await this.SendAsync(HttpMethod.Get, "v2/probe/read"));

            Assert.AreEqual(Path.Combine(this.directory, "data", "folder"), body.GetProperty("directory").GetString());
            Assert.AreEqual(Path.Combine(this.directory, "data", "folder", "cellar.co"), body.GetProperty("file").GetString());
        }

        [TestMethod]
        public async Task UpstreamReceivesTokenAndPublicKey()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");

            JsonElement body = JsonDocument.Parse(this.ploc.LastBody(FakePlocServer.AccessPath)).RootElement;
            Assert.AreEqual(2, body.EnumerateObject().Count());
            Assert.AreEqual(Token, body.GetProperty("Token").GetString());
            Assert.AreEqual(PublicKey, body.GetProperty("PublicKey").GetGuid());
        }

        [TestMethod]
        public async Task TokenDescribesAccessOnly()
        {
            DateTimeOffset expires = this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));

            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, "v2/token");
            JsonElement body = await this.ReadJsonAsync(response);

            Assert.AreEqual(2, body.EnumerateObject().Count());
            Assert.AreEqual("read", body.GetProperty("access").GetString());
            Assert.AreEqual(expires, body.GetProperty("expires").GetDateTimeOffset());
            StringAssert.EndsWith(body.GetProperty("expires").GetString(), "Z");
            Assert.IsTrue(response.Headers.CacheControl.NoStore);
        }

        [TestMethod]
        public async Task SuccessIsCachedTwoMinutes()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");
            this.time.Advance(TimeSpan.FromSeconds(119));
            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");
            Assert.AreEqual(1, this.ploc.Count(FakePlocServer.AccessPath));

            this.time.Advance(TimeSpan.FromSeconds(1));
            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");
            Assert.AreEqual(2, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        public async Task CacheNeverOutlivesExpiration()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromSeconds(30));

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");
            this.time.Advance(TimeSpan.FromSeconds(30));
            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
            Assert.AreEqual(2, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        [DataRow(500, "{}")]
        [DataRow(404, "{}")]
        [DataRow(200, "<html>")]
        [DataRow(200, "{\"IsAuthenticated\":true,\"Access\":\"read\"}")]
        public async Task UnexpectedUpstreamResponseIsUnavailable(int statusCode, string body)
        {
            this.ploc.Respond(FakePlocServer.AccessPath, statusCode, body);
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, "v2/token");
            Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());

            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));
            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        public async Task UnreachableUpstreamIsUnavailable()
        {
            await this.ploc.StopAsync();

            await this.AssertStatusAsync(HttpStatusCode.ServiceUnavailable, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        public async Task SlowUpstreamIsUnavailable()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));
            this.ploc.Delay = UpstreamTimeout * 3;

            await this.AssertStatusAsync(HttpStatusCode.ServiceUnavailable, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        public async Task RenewReturnsExpirationAndPurgesCache()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));
            DateTimeOffset expires = this.time.GetUtcNow().AddDays(90);
            this.ploc.Respond(FakePlocServer.RenewPath, 200, string.Concat("{\"Expires\":\"", expires.UtcDateTime.ToString("o"), "\"}"));

            JsonElement body = await this.ReadJsonAsync(await this.SendAsync(HttpMethod.Post, "v2/token/renew"));
            Assert.AreEqual(1, body.EnumerateObject().Count());
            Assert.AreEqual(expires, body.GetProperty("expires").GetDateTimeOffset());

            JsonElement sent = JsonDocument.Parse(this.ploc.LastBody(FakePlocServer.RenewPath)).RootElement;
            Assert.AreEqual(Token, sent.GetProperty("Token").GetString());
            Assert.AreEqual(PublicKey, sent.GetProperty("PublicKey").GetGuid());

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");
            Assert.AreEqual(2, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        [DataRow("renew")]
        [DataRow("revoke")]
        public async Task RelayedRefusalAndFailureKeepTheirStatus(string action)
        {
            string path = string.Concat(FakePlocServer.AccessPath, "/", action);
            this.AcceptFor(PloudAccess.Write, TimeSpan.FromHours(1));

            this.ploc.Respond(path, 403);
            await this.AssertStatusAsync(HttpStatusCode.Forbidden, HttpMethod.Post, string.Concat("v2/token/", action));

            this.ploc.Respond(path, 500);
            await this.AssertStatusAsync(HttpStatusCode.ServiceUnavailable, HttpMethod.Post, string.Concat("v2/token/", action));

            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.SendAsync(HttpMethod.Post, string.Concat("v2/token/", action), null)).StatusCode);
        }

        [TestMethod]
        public async Task RevokedTokenIsRefusedImmediately()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));
            this.ploc.Respond(FakePlocServer.RevokePath, 200);
            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");

            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Post, "v2/token/revoke");

            JsonElement sent = JsonDocument.Parse(this.ploc.LastBody(FakePlocServer.RevokePath)).RootElement;
            Assert.AreEqual(2, sent.EnumerateObject().Count());
            Assert.AreEqual(Token, sent.GetProperty("Token").GetString());
            Assert.AreEqual(PublicKey, sent.GetProperty("PublicKey").GetGuid());

            this.ploc.Respond(FakePlocServer.AccessPath, 403);
            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
        }

        [TestMethod]
        public void LateValidationCannotRestoreRevokedToken()
        {
            using PloudAccessCache cache = new PloudAccessCache(this.time);
            PloudAccess access = new PloudAccess(PloudAccess.Write, this.time.GetUtcNow().AddHours(1), "folder", "cellar.co");

            cache.Revoke(Token);
            this.time.Advance(TimeSpan.FromSeconds(4));
            cache.Set(Token, access);
            Assert.IsNull(cache.Get(Token));

            this.time.Advance(TimeSpan.FromSeconds(117));
            Assert.IsNull(cache.Get(Token));
        }

        [TestMethod]
        public async Task LimitedTokenCachedByV2IsNotAcceptedByV1()
        {
            this.AcceptFor(PloudAccess.Write, TimeSpan.FromHours(1));
            await this.AssertStatusAsync(HttpStatusCode.OK, HttpMethod.Get, "v2/token");

            HttpResponseMessage response = await this.SendV1Async();

            Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.AreEqual(1, this.v1Authentication.Calls);
        }

        [TestMethod]
        public async Task TokenCachedByV1IsNotAcceptedByV2()
        {
            this.v1Authentication.IsAuthenticated = true;
            this.ploc.Respond(FakePlocServer.AccessPath, 403);

            await this.SendV1Async();
            await this.SendV1Async();
            Assert.AreEqual(1, this.v1Authentication.Calls);

            await this.AssertStatusAsync(HttpStatusCode.Unauthorized, HttpMethod.Get, "v2/token");
            Assert.AreEqual(1, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        public async Task V1IgnoresBearerToken()
        {
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, "v1/status");

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual(0, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        [DataRow("v2/token", "GET")]
        [DataRow("v2/token/renew", "POST")]
        [DataRow("v2/probe/write", "PUT")]
        public async Task V2PreflightWorksWithoutToken(string path, string method)
        {
            HttpResponseMessage response = await this.PreflightAsync(path, method);

            Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
            Assert.AreEqual("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
            string headers = response.Headers.GetValues("Access-Control-Allow-Headers").Single().ToLowerInvariant();
            StringAssert.Contains(headers, "authorization");
            StringAssert.Contains(headers, "content-type");
            StringAssert.Contains(headers, "x-ploc-language");
            Assert.IsFalse(response.Headers.Contains("Access-Control-Allow-Credentials"));
            Assert.AreEqual(0, this.ploc.Count(FakePlocServer.AccessPath));
        }

        [TestMethod]
        public async Task V2ErrorsAreReadableByBrowsers()
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "v2/token");
            request.Headers.Add("Origin", Origin);

            HttpResponseMessage response = await this.client.SendAsync(request);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.AreEqual("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        }

        [TestMethod]
        public async Task V1HasNoCors()
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "v1/status");
            request.Headers.Add("Origin", Origin);
            HttpResponseMessage response = await this.client.SendAsync(request);
            HttpResponseMessage preflight = await this.PreflightAsync("v1/sync/exec", "POST");

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.IsFalse(response.Headers.Any(header => header.Key.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase)));
            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, preflight.StatusCode);
            Assert.IsFalse(preflight.Headers.Any(header => header.Key.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public async Task TokenIsNeverLogged()
        {
            this.AcceptFor(PloudAccess.Read, TimeSpan.FromHours(1));
            await this.SendAsync(HttpMethod.Get, "v2/token");
            await this.SendAsync(HttpMethod.Put, "v2/probe/write");
            await this.SendAsync(HttpMethod.Post, "v2/token/renew");
            await this.SendAsync(HttpMethod.Post, "v2/token/revoke");
            this.ploc.Respond(FakePlocServer.AccessPath, 403);
            await this.SendAsync(HttpMethod.Get, "v2/token");
            await this.ploc.StopAsync();
            await this.SendAsync(HttpMethod.Get, "v2/token");

            Assert.IsTrue(this.logs.Messages.Any(message => message.Contains("PloudAccess.Post()")));
            Assert.IsFalse(this.logs.Messages.Any(message => message.Contains(Token)));
        }

        private DateTimeOffset AcceptFor(string access, TimeSpan lifetime)
        {
            DateTimeOffset expires = this.time.GetUtcNow() + lifetime;
            this.ploc.Accept(access, expires);

            return expires;
        }

        private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string token = Token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, path);

            if (token != null)
            {
                request.Headers.TryAddWithoutValidation("Authorization", string.Concat("Bearer ", token));
            }

            return await this.client.SendAsync(request);
        }

        private async Task AssertStatusAsync(HttpStatusCode expected, HttpMethod method, string path)
        {
            Assert.AreEqual(expected, (await this.SendAsync(method, path)).StatusCode);
        }

        private async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
        {
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private Task<HttpResponseMessage> SendV1Async()
        {
            return this.client.PostAsJsonAsync("v1/dashboard", new
            {
                Token,
                Signature = "unused",
                Device = "device",
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });
        }

        private async Task<HttpResponseMessage> PreflightAsync(string path, string method)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Options, path);
            request.Headers.Add("Origin", Origin);
            request.Headers.Add("Access-Control-Request-Method", method);
            request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,x-ploc-language");

            return await this.client.SendAsync(request);
        }

        private sealed class TestTimeProvider : TimeProvider
        {
            private DateTimeOffset now = DateTimeOffset.UtcNow;

            public override DateTimeOffset GetUtcNow()
            {
                return this.now;
            }

            public void Advance(TimeSpan duration)
            {
                this.now += duration;
            }
        }

        private sealed class FakeV1AuthenticationService : IAuthenticationService
        {
            public bool IsAuthenticated { get; set; }

            public int Calls { get; private set; }

            public Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest authenticationRequest)
            {
                this.Calls++;

                return Task.FromResult(new AuthenticationResponse
                {
                    IsAuthenticated = this.IsAuthenticated,
                    FolderName = "folder",
                    FileName = "missing.co"
                });
            }
        }

        private sealed class TestLoggerProvider : ILoggerProvider, ILogger
        {
            public ConcurrentQueue<string> Messages { get; } = new ConcurrentQueue<string>();

            public ILogger CreateLogger(string categoryName)
            {
                return this;
            }

            public IDisposable BeginScope<TState>(TState state)
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
                this.Messages.Enqueue(string.Concat(formatter(state, exception), exception));
            }

            public void Dispose()
            {
            }
        }
    }
}
