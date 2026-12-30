using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarTranslationsTests
    {
        private const string Account = "account";

        private const string Identifier = "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11";

        private static readonly string[] Keys =
        {
            "tsdate", "tscolor", "tsintroduction", "tsplace", "tspeople", "tsmeals", "tscomments", "tsvisual", "tslimpidity", "tslimpidity1", "tslimpidity2", "occasion"
        };

        private CellarTestServer server;

        [TestCleanup]
        public async Task TestCleanup()
        {
            if (this.server != null)
            {
                await this.server.DisposeAsync();
            }
        }

        [TestMethod]
        [DataRow("tasting-notes/" + Identifier)]
        [DataRow("tasting-notes")]
        [DataRow("wines/w1")]
        [DataRow("wines?include=tastingNotes")]
        [DataRow("")]
        public async Task SheetsComeWithTheirTexts(string path)
        {
            await this.StartAsync();
            JsonElement translations = (await this.GetAsync(path, "fr")).GetProperty("translations");

            foreach (string key in new[] { "tsdate", "tscolor", "tsplace", "tsvisual", "tslimpidity", "tslimpidity1" })
            {
                Assert.AreEqual($"fr {key}", translations.GetProperty(key).GetString(), key);
            }

            Assert.AreEqual("fr tsintroduction", translations.GetProperty("introduction").GetString());
            Assert.IsFalse(translations.TryGetProperty("tslimpidity2", out _));
            Assert.IsFalse(translations.TryGetProperty("occasion", out _));
        }

        [TestMethod]
        [DataRow("tasting-note-templates")]
        [DataRow("tasting-note-templates/expert")]
        public async Task TemplatesComeWithEveryChoice(string path)
        {
            await this.StartAsync();
            JsonElement translations = (await this.GetAsync(path, "fr")).GetProperty("translations");

            foreach (string key in new[] { "tsdate", "tscolor", "tsvisual", "tslimpidity", "tslimpidity1", "tslimpidity2" })
            {
                Assert.AreEqual($"fr {key}", translations.GetProperty(key).GetString(), key);
            }

            Assert.AreEqual("fr tsintroduction", translations.GetProperty("introduction").GetString());
        }

        [TestMethod]
        public async Task EveryKeyOfTheTemplatesHasAText()
        {
            TranslationService service = new TranslationService();

            if (!service.IsAvailable)
            {
                Assert.Inconclusive("The translations are only embedded by the CI.");
            }

            await this.StartAsync(service);
            JsonElement template = await this.GetAsync("tasting-note-templates/expert", "fr");
            JsonElement translations = template.GetProperty("translations");

            foreach (JsonElement section in template.GetProperty("fields").EnumerateArray())
            {
                AssertTranslated(section);

                foreach (JsonElement field in section.GetProperty("f").EnumerateArray())
                {
                    AssertTranslated(field);

                    foreach (JsonElement option in field.TryGetProperty("o", out JsonElement options) ? options.EnumerateArray().ToArray() : [])
                    {
                        AssertTranslated(option);
                    }
                }
            }

            void AssertTranslated(JsonElement element)
            {
                string key = element.GetProperty("l").GetString();
                Assert.IsTrue(key.Length == 0 || translations.TryGetProperty(key, out _), key);
            }
        }

        [TestMethod]
        public async Task ParameterWinsOverHeader()
        {
            await this.StartAsync();

            Assert.AreEqual("en tsdate", (await this.GetAsync("tasting-notes?language=en&pageSize=1", "fr")).GetProperty("translations").GetProperty("tsdate").GetString());
            Assert.AreEqual("en tsdate", (await this.GetAsync("tasting-notes/t1", null)).GetProperty("translations").GetProperty("tsdate").GetString());
        }

        [TestMethod]
        [DataRow("tasting-notes?language=nl", "invalid_parameter")]
        [DataRow("tasting-notes/t1?language=", "invalid_parameter")]
        [DataRow("wines/w1?language=nl", "invalid_parameter")]
        [DataRow("tasting-note-templates/simple?language=nl", "invalid_parameter")]
        [DataRow("?language=nl", "invalid_parameter")]
        [DataRow("racks?language=fr", "unknown_parameter")]
        [DataRow("racks/rack-a?language=fr", "unknown_parameter")]
        public async Task InvalidLanguagesAreRejected(string path, string error)
        {
            await this.StartAsync();
            using HttpResponseMessage response = await this.SendAsync(path, null);
            JsonElement content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual(error, content.GetProperty("error").GetString());
            Assert.AreEqual("language", content.GetProperty("parameter").GetString());
        }

        [TestMethod]
        public async Task OtherResponsesHaveNoTexts()
        {
            await this.StartAsync();

            foreach (string path in new[] { "wines", "racks", "racks/rack-a", "issues" })
            {
                Assert.IsFalse((await this.GetAsync(path, "fr")).TryGetProperty("translations", out _), path);
            }

            Assert.IsFalse((await this.GetAsync("tasting-notes", "fr")).GetProperty("items")[0].TryGetProperty("translations", out _));
            Assert.IsFalse((await this.GetAsync("tasting-note-templates", "fr")).GetProperty("items")[0].TryGetProperty("translations", out _));
        }

        [TestMethod]
        public async Task MissingTextsDoNotHideTheSheets()
        {
            await this.StartAsync(new TranslationService(new Dictionary<string, Dictionary<string, string>>()));
            JsonElement note = await this.GetAsync($"tasting-notes/{Identifier}?language=fr", null);

            Assert.AreEqual("{}", note.GetProperty("translations").GetRawText());
            Assert.AreEqual("tslimpidity1", note.GetProperty("fields").GetProperty("tsvisual").GetProperty("tslimpidity").GetString());
        }

        private static Dictionary<string, string> CreateTexts(string language)
        {
            return Keys.ToDictionary(key => key, key => $"{language} {key}");
        }

        private async Task StartAsync(TranslationService translations = null)
        {
            this.server = new CellarTestServer();
            await this.server.StartAsync(translations: translations ?? new TranslationService(new Dictionary<string, Dictionary<string, string>> { ["fr"] = CreateTexts("fr"), ["en"] = CreateTexts("en") }));
            this.server.Ploc.Respond("/v1/notifications/ploud/cellarchanged", 200);
            CellarFixture.Create(this.server.GetCellarPath(Account));

            using StringContent content = new StringContent(
                $$"""{ "id": "{{Identifier}}", "wine": "w1", "template": "expert", "fields": { "introduction": { "tsplace": "Paris" }, "tsvisual": { "tslimpidity": "tslimpidity1" } } }""", Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/cellar/tasting-notes", Account, PloudAccess.Write, content: content);
            Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync());
            Assert.IsFalse((await response.Content.ReadAsStringAsync()).Contains("\"translations\""));
        }

        private Task<HttpResponseMessage> SendAsync(string path, string language)
        {
            string url = path.Length == 0 || path[0] == '?' ? $"v2/cellar{path}" : $"v2/cellar/{path}";

            return this.server.SendAsync(HttpMethod.Get, url, Account, headers: language == null ? null : new Dictionary<string, string> { ["x-ploc-language"] = language });
        }

        private async Task<JsonElement> GetAsync(string path, string language)
        {
            using HttpResponseMessage response = await this.SendAsync(path, language);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }
}
