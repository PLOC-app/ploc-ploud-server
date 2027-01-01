using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class SdkTests
    {
        private const string Account = "account";

        private const string ScriptPath = "v2/sdk/ploud.js";

        private const string NotificationPath = "/v1/notifications/ploud/cellarchanged";

        private static readonly TimeSpan NodeTimeout = TimeSpan.FromMinutes(2);

        private CellarTestServer server;

        [TestInitialize]
        public void TestInitialize()
        {
            this.server = new CellarTestServer();
        }

        [TestCleanup]
        public async Task TestCleanup()
        {
            await this.server.DisposeAsync();
        }

        [TestMethod]
        public async Task ScriptIsServedWithoutToken()
        {
            await this.server.StartAsync();
            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, ScriptPath, null, headers: new Dictionary<string, string> { ["Origin"] = "https://client.example" });

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("text/javascript; charset=utf-8", response.Content.Headers.ContentType.ToString());
            Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            Assert.AreEqual("*", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
            Assert.IsTrue(response.Headers.CacheControl.NoCache);
            Assert.IsFalse(response.Headers.CacheControl.NoStore);
            CollectionAssert.AreEqual(await File.ReadAllBytesAsync(GetSdkPath("src", "ploud.js")), await response.Content.ReadAsByteArrayAsync());
            Assert.AreEqual(0, this.server.CountAccessCalls());
        }

        [TestMethod]
        public async Task UnchangedScriptIsNotSentAgain()
        {
            await this.server.StartAsync();
            using HttpResponseMessage first = await this.server.SendAsync(HttpMethod.Get, ScriptPath, null);
            Assert.IsFalse(first.Headers.ETag.IsWeak);

            using HttpResponseMessage second = await this.server.SendAsync(HttpMethod.Get, ScriptPath, null, headers: new Dictionary<string, string> { ["If-None-Match"] = first.Headers.ETag.ToString() });

            Assert.AreEqual(HttpStatusCode.NotModified, second.StatusCode);
            Assert.AreEqual(0, (await second.Content.ReadAsByteArrayAsync()).Length);
        }

        [TestMethod]
        public async Task EveryVersionIsTheSame()
        {
            await this.server.StartAsync();
            string version = await this.GetVersionAsync("v2/sdk/version");
            string script = await File.ReadAllTextAsync(GetSdkPath("src", "ploud.js"));

            Assert.AreEqual(string.Concat(version, ".0"), await this.GetVersionAsync("version"));
            StringAssert.Contains(script, $"export const version = \"{version}\";");
        }

        [TestMethod]
        [DataRow("false", "true", HttpStatusCode.NotFound)]
        [DataRow("true", "false", HttpStatusCode.OK)]
        public async Task ScriptFollowsTheApiSetting(string api, string web, HttpStatusCode expected)
        {
            await this.server.StartAsync(settings: new Dictionary<string, string> { ["Ploud:Features:Api"] = api, ["Ploud:Features:Web"] = web });

            foreach (string path in new[] { ScriptPath, "v2/sdk/version" })
            {
                using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, path, null);
                Assert.AreEqual(expected, response.StatusCode, path);
            }
        }

        [TestMethod]
        public async Task SdkWorksWithTheServer()
        {
            if (!Directory.Exists(GetSdkPath("node_modules")))
            {
                Skip("Run npm ci in sdk/js to test the SDK with the server.");
            }

            Dictionary<string, Dictionary<string, string>> texts = new[] { "fr", "en" }.ToDictionary(language => language, language => new Dictionary<string, string> { ["tslimpidity"] = language });
            await this.server.StartAsync(translations: new TranslationService(texts), isListening: true);
            this.server.Ploc.Accept(PloudAccess.Write, DateTimeOffset.UtcNow.AddHours(1), Account);
            this.server.Ploc.Respond(FakePlocServer.RenewPath, 200, "{\"Expires\":\"2030-01-01T00:00:00Z\"}");
            this.server.Ploc.Respond(FakePlocServer.RevokePath, 200);
            this.server.Ploc.Respond(NotificationPath, 200);
            this.server.Ploc.Received += path =>
            {
                if (path == FakePlocServer.RevokePath)
                {
                    this.server.Ploc.Respond(FakePlocServer.AccessPath, 403);
                }
            };
            CellarFixture.Create(this.server.GetCellarPath(Account));

            ProcessStartInfo startInfo = new ProcessStartInfo("node", new[] { "--test", "--test-reporter=spec", "test/server.e2e.mjs" })
            {
                WorkingDirectory = GetSdkPath(),
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.Environment["PLOUD_URL"] = this.server.BaseAddress.ToString();

            using Process process = Start(startInfo);
            using CancellationTokenSource timeout = new CancellationTokenSource(NodeTimeout);
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                }
            }

            Assert.AreEqual(0, process.ExitCode, string.Concat(await output, await error));
            Assert.AreEqual(1, this.server.Ploc.Count(FakePlocServer.RevokePath));
        }

        private static Process Start(ProcessStartInfo startInfo)
        {
            try
            {
                return Process.Start(startInfo);
            }
            catch (Win32Exception)
            {
                Skip("Install Node to test the SDK with the server.");

                throw;
            }
        }

        private static void Skip(string message)
        {
            if (Environment.GetEnvironmentVariable("CI") == "true")
            {
                Assert.Fail(message);
            }

            Assert.Inconclusive(message);
        }

        private static string GetSdkPath(params string[] names)
        {
            return Path.Combine(names.Prepend(Path.Combine(GetDirectory(), "..", "..", "sdk", "js")).ToArray());
        }

        private static string GetDirectory([CallerFilePath] string path = null)
        {
            return Path.GetDirectoryName(path);
        }

        private async Task<string> GetVersionAsync(string path)
        {
            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, path, null);
            using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            return json.RootElement.GetProperty("version").GetString();
        }
    }
}
