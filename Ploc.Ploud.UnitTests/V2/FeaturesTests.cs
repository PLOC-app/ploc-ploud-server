using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class FeaturesTests
    {
        private const string Account = "folder";

        [TestMethod]
        public void FeaturesAreEnabledByDefault()
        {
            PloudSettings ploudSettings = new PloudSettings();

            Assert.IsTrue(ploudSettings.Features.IsApiEnabled);
            Assert.IsTrue(ploudSettings.Features.IsWebEnabled);
            Assert.IsTrue(ploudSettings.Features.IsWebAvailable);
        }

        [TestMethod]
        [DataRow(null, null, true, true)]
        [DataRow("true", "false", true, false)]
        [DataRow("FALSE", "True", false, false)]
        [DataRow("false", "true", false, false)]
        [DataRow("false", "false", false, false)]
        public async Task VersionReturnsActiveFeatures(string api, string web, bool expectedApi, bool expectedWeb)
        {
            await using CellarTestServer server = await StartAsync(api, web);

            using HttpResponseMessage response = await server.SendAsync(HttpMethod.Get, "version", null);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            JsonElement features = json.RootElement.GetProperty("features");
            Assert.AreEqual(expectedApi, features.GetProperty("api").GetBoolean());
            Assert.AreEqual(expectedWeb, features.GetProperty("web").GetBoolean());
        }

        [TestMethod]
        [DataRow("")]
        [DataRow(null)]
        public async Task EmptySettingsKeepFeaturesEnabled(string value)
        {
            await using CellarTestServer server = new CellarTestServer();
            await server.StartAsync(settings: new Dictionary<string, string>
            {
                ["Ploud:Features:Api"] = value,
                ["Ploud:Features:Web"] = value
            });

            using HttpResponseMessage version = await server.SendAsync(HttpMethod.Get, "version", null);
            using JsonDocument json = JsonDocument.Parse(await version.Content.ReadAsStringAsync());
            JsonElement features = json.RootElement.GetProperty("features");
            Assert.IsTrue(features.GetProperty("api").GetBoolean());
            Assert.IsTrue(features.GetProperty("web").GetBoolean());

            using HttpResponseMessage token = await server.SendAsync(HttpMethod.Get, "v2/token", Account);
            Assert.AreEqual(HttpStatusCode.OK, token.StatusCode);
        }

        [TestMethod]
        [DataRow("false", HttpStatusCode.NotFound, false)]
        [DataRow("true", HttpStatusCode.NoContent, true)]
        public async Task PreflightFollowsApiSetting(string api, HttpStatusCode expectedStatus, bool expectedCors)
        {
            await using CellarTestServer server = await StartAsync(api, null);

            using HttpResponseMessage response = await server.SendAsync(HttpMethod.Options, "v2/token", null, headers: new Dictionary<string, string>
            {
                ["Origin"] = "https://client.example",
                ["Access-Control-Request-Method"] = "GET"
            });

            Assert.AreEqual(expectedStatus, response.StatusCode);
            Assert.AreEqual(expectedCors, response.Headers.Contains("Access-Control-Allow-Origin"));
        }

        [TestMethod]
        public async Task DisabledApiIsNotFoundForHead()
        {
            await using CellarTestServer server = await StartAsync("false", null);

            using HttpResponseMessage response = await server.SendAsync(HttpMethod.Head, "v2/token", Account);

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual(0, server.CountAccessCalls());
        }

        [TestMethod]
        [DataRow("GET", "v2")]
        [DataRow("GET", "v2/token")]
        [DataRow("GET", "V2/cellar")]
        [DataRow("GET", "v2/translations")]
        [DataRow("POST", "v2/token/revoke")]
        [DataRow("PUT", "v2/token")]
        public async Task DisabledApiIsNotFound(string method, string path)
        {
            await using CellarTestServer server = await StartAsync("false", null);

            using HttpResponseMessage response = await server.SendAsync(new HttpMethod(method), path, Account);

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());
            Assert.AreEqual(0, server.CountAccessCalls());
        }

        [TestMethod]
        public async Task DisabledApiClosesEveryV2Route()
        {
            await using CellarTestServer server = await StartAsync("false", null);
            List<(string Method, string Path)> routes = GetV2Routes(server);

            Assert.IsTrue(routes.Count >= 8);

            foreach ((string method, string path) in routes)
            {
                using HttpResponseMessage response = await server.SendAsync(new HttpMethod(method), path, Account, PloudAccess.Write);

                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode, path);
                Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync(), path);
            }

            Assert.AreEqual(0, server.CountAccessCalls());
        }

        [TestMethod]
        public async Task EnabledApiKeepsEveryProtectedV2RouteReachable()
        {
            await using CellarTestServer server = await StartAsync("true", null);

            foreach ((string method, string path) in GetV2Routes(server).Where(route => !route.Path.StartsWith("v2/translations", StringComparison.Ordinal)))
            {
                using HttpResponseMessage response = await server.SendAsync(new HttpMethod(method), path, null);

                Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode, path);
            }
        }

        [TestMethod]
        [DataRow("https://localhost/v2/token/")]
        [DataRow("https://localhost/%762/token")]
        [DataRow("https://localhost/v2/token?api=true")]
        [DataRow("http://localhost/v2/token")]
        public async Task DisabledApiCannotBeReachedWithAnotherAddress(string address)
        {
            await using CellarTestServer server = await StartAsync("false", null);

            using HttpResponseMessage response = await server.SendAsync(HttpMethod.Get, address, Account);

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual(0, server.CountAccessCalls());
        }

        [TestMethod]
        public async Task DisabledApiKeepsV1Available()
        {
            await using CellarTestServer server = await StartAsync("false", null);

            foreach (string path in new[] { "", "v1", "v1/status" })
            {
                using HttpResponseMessage response = await server.SendAsync(HttpMethod.Get, path, null);
                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, path);
            }

            using HttpResponseMessage sync = await server.SendAsync(HttpMethod.Get, "v1/sync/exec", null);
            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, sync.StatusCode);
        }

        [TestMethod]
        public async Task DisabledWebKeepsApiAvailable()
        {
            await using CellarTestServer server = await StartAsync(null, "false");

            using HttpResponseMessage response = await server.SendAsync(HttpMethod.Get, "v2/token", Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        [TestMethod]
        [DataRow("false", "true", true)]
        [DataRow("false", "false", false)]
        [DataRow("true", "true", false)]
        public async Task WebWithoutApiIsLogged(string api, string web, bool expected)
        {
            await using CellarTestServer server = await StartAsync(api, web);

            Assert.AreEqual(expected, server.Messages.Any(message => message.Contains("Ploud:Features:Api")));
        }

        private static List<(string Method, string Path)> GetV2Routes(CellarTestServer server)
        {
            return server.Services.GetRequiredService<EndpointDataSource>().Endpoints
                .OfType<RouteEndpoint>()
                .Where(endpoint => endpoint.RoutePattern.RawText.StartsWith("v2", StringComparison.OrdinalIgnoreCase))
                .SelectMany(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>().HttpMethods
                    .Select(method => (method, endpoint.RoutePattern.RawText.Replace("{type}", "wines").Replace("{id}", "1"))))
                .ToList();
        }

        private static async Task<CellarTestServer> StartAsync(string api, string web)
        {
            Dictionary<string, string> settings = new Dictionary<string, string>();

            if (api != null)
            {
                settings["Ploud:Features:Api"] = api;
            }

            if (web != null)
            {
                settings["Ploud:Features:Web"] = web;
            }

            CellarTestServer server = new CellarTestServer();
            await server.StartAsync(settings: settings);

            return server;
        }
    }
}
