using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class TranslationsTests
    {
        private static readonly string[] Languages = { "de", "en", "es", "fr", "it", "pt" };

        private static readonly IReadOnlyDictionary<string, Dictionary<string, string>> Resources = new Dictionary<string, Dictionary<string, string>>
        {
            ["fr"] = new Dictionary<string, string>
            {
                ["occasion16"] = "Beurk",
                ["foodtype2048"] = "fromages",
                ["tslimpidity1"] = "Limpide",
                ["tslimpidity"] = "Limpidité",
                ["ploud.mood.happy"] = "Content"
            },
            ["en"] = new Dictionary<string, string> { ["occasion16"] = "Yuck" },
            ["pt"] = new Dictionary<string, string> { ["occasion16"] = "Blergh" }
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
        [DataRow("occasion1", "order.occasion.enjoy")]
        [DataRow("occasion16", "order.occasion.beurk")]
        [DataRow("occasion200", "order.occasion.ephemeralCovid")]
        [DataRow("foodtype1", "wine.meals.aperitif")]
        [DataRow("foodtype512", "wine.meals.redMeat")]
        [DataRow("foodtype8192", "wine.meals.spicy")]
        [DataRow("tslimpidity1", "tslimpidity1")]
        [DataRow("occasion", "occasion")]
        [DataRow("occasion0", "occasion0")]
        [DataRow("foodtype3", "foodtype3")]
        [DataRow("tslimpidity", "tslimpidity")]
        [DataRow("tsintensityvt1", "tsintensityvt1")]
        [DataRow("ploud.mood.happy", "ploud.mood.happy")]
        public void KeysUseTheNamesOfTheApi(string key, string expected)
        {
            Assert.AreEqual(expected, TranslationKeys.GetName(key));
        }

        [TestMethod]
        public void EmbeddedTranslationsAreComplete()
        {
            TranslationService service = new TranslationService();

            if (!service.IsAvailable)
            {
                Assert.Inconclusive("The translations are only embedded by the CI.");
            }

            foreach (string language in Languages)
            {
                IReadOnlyDictionary<string, string> translations = service.Find(language).Translations;

                Assert.AreEqual(9, translations.Keys.Count(key => key.StartsWith("order.occasion.", StringComparison.Ordinal)), language);
                Assert.AreEqual(14, translations.Keys.Count(key => key.StartsWith("wine.meals.", StringComparison.Ordinal)), language);
                Assert.AreEqual(55, translations.Keys.Count(TastingNotesOptions.IsKey), language);
                Assert.IsFalse(translations.Values.Any(string.IsNullOrWhiteSpace), language);
            }
        }

        [TestMethod]
        public async Task TranslationsArePublic()
        {
            await this.StartAsync();

            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, "v2/translations?language=fr", null);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual(
                "{\"language\":\"fr\",\"translations\":{\"order.occasion.beurk\":\"Beurk\",\"wine.meals.cheese\":\"fromages\",\"tslimpidity1\":\"Limpide\",\"tslimpidity\":\"Limpidité\",\"ploud.mood.happy\":\"Content\"}}",
                await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        [DataRow(null, "en")]
        [DataRow("fr", "fr")]
        [DataRow("fr-CA", "fr")]
        [DataRow("PT-br,fr;q=0.8", "pt")]
        [DataRow("en;q=0.5,fr;q=0.9", "fr")]
        [DataRow("nl,fr;q=0.8", "fr")]
        [DataRow("fr;q=0,pt;q=0.1", "pt")]
        [DataRow("nl", "en")]
        [DataRow("*", "en")]
        [DataRow("???", "en")]
        public async Task BrowserLanguageIsTheDefault(string acceptLanguage, string expected)
        {
            await this.StartAsync();

            Assert.AreEqual(expected, await this.GetLanguageAsync("v2/translations", acceptLanguage));
        }

        [TestMethod]
        [DataRow("fr", "fr")]
        [DataRow("fr-CA", "fr")]
        [DataRow("pt_BR", "pt")]
        [DataRow("FR", "fr")]
        [DataRow("nl", "pt")]
        [DataRow("", "pt")]
        public async Task PlocHeaderWinsOverBrowserLanguage(string header, string expected)
        {
            await this.StartAsync();

            Assert.AreEqual(expected, await this.GetLanguageAsync("v2/translations", "pt", header));
            Assert.AreEqual("en", await this.GetLanguageAsync("v2/translations?language=en", "pt", header));
        }

        [TestMethod]
        public async Task LanguagesArePublic()
        {
            await this.StartAsync();

            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, "v2/translations/languages", null);
            JsonElement items = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items");

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            CollectionAssert.AreEqual(
                new[] { "fr Français 🇫🇷", "en English 🇬🇧", "pt Português 🇵🇹" },
                items.EnumerateArray().Select(item => $"{item.GetProperty("code").GetString()} {item.GetProperty("name").GetString()} {item.GetProperty("emoji").GetString()}").ToArray());

            using HttpResponseMessage invalid = await this.server.SendAsync(HttpMethod.Get, "v2/translations/languages?language=fr", null);
            Assert.AreEqual(HttpStatusCode.BadRequest, invalid.StatusCode);
        }

        [TestMethod]
        public void EveryEmbeddedLanguageIsListed()
        {
            TranslationService service = new TranslationService(Languages.ToDictionary(language => language, language => new Dictionary<string, string>()));

            CollectionAssert.AreEquivalent(Languages, service.Languages.Select(language => language.Code).ToArray());
        }

        [TestMethod]
        public async Task ParameterWinsOverBrowserLanguage()
        {
            await this.StartAsync();

            Assert.AreEqual("pt", await this.GetLanguageAsync("v2/translations?language=PT", "fr"));
        }

        [TestMethod]
        [DataRow("?language=nl", "invalid_parameter", "language")]
        [DataRow("?language=", "invalid_parameter", "language")]
        [DataRow("?language=fr-FR", "invalid_parameter", "language")]
        [DataRow("?language=fr&language=en", "invalid_parameter", "language")]
        [DataRow("?ln=fr", "unknown_parameter", "ln")]
        public async Task InvalidParametersAreRejected(string query, string error, string parameter)
        {
            await this.StartAsync();

            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/translations", query), null);
            JsonElement content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual(error, content.GetProperty("error").GetString());
            Assert.AreEqual(parameter, content.GetProperty("parameter").GetString());
        }

        [TestMethod]
        [DataRow("v2/translations")]
        [DataRow("v2/translations/languages")]
        public async Task MissingTranslationsAreReported(string path)
        {
            this.server = new CellarTestServer();
            await this.server.StartAsync(translations: new TranslationService(new Dictionary<string, Dictionary<string, string>>()));

            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, path, null);
            JsonElement content = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual("translations_not_found", content.GetProperty("error").GetString());
        }

        [TestMethod]
        public async Task TranslationsAreReadOnly()
        {
            await this.StartAsync();

            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/translations", null);

            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        }

        private async Task StartAsync()
        {
            this.server = new CellarTestServer();
            await this.server.StartAsync(translations: new TranslationService(Resources));
        }

        private async Task<string> GetLanguageAsync(string path, string acceptLanguage, string plocLanguage = null)
        {
            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, path, null, acceptLanguage: acceptLanguage, headers: plocLanguage == null ? null : new Dictionary<string, string> { ["x-ploc-language"] = plocLanguage });
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);

            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("language").GetString();
        }
    }
}
