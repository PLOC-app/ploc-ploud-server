using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarApiTests
    {
        private const string Account = "account";

        private static readonly string[] InternalProperties =
        {
            "deviceIdentifier", "sid", "tp", "app", "appChoppe", "appsku", "sku", "apppid", "wineNumber", "notification", "remoteNotification",
            "presheet", "sheetState", "lid", "localTemplateIdentifier", "pid", "plocIdentifier", "wpid", "winePlocIdentifier", "spid",
            "sourcePlocIdentifier", "occolor", "ocColor", "originalPath", "sizeMode", "content", "data", "url", "cellar"
        };

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-template-", Guid.NewGuid(), ".co"));
            CellarFixture.Create(template);
        }

        [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
        public static void ClassCleanup()
        {
            File.Delete(template);
        }

        [TestInitialize]
        public async Task TestInitialize()
        {
            this.server = new CellarTestServer();
            await this.server.StartAsync();
            this.path = this.server.GetCellarPath(Account);
            File.Copy(template, this.path);
        }

        [TestCleanup]
        public async Task TestCleanup()
        {
            await this.server.DisposeAsync();
        }

        [TestMethod]
        [DataRow("wines", 3)]
        [DataRow("racks", 2)]
        [DataRow("rack-items", 4)]
        [DataRow("tasting-notes", 2)]
        [DataRow("orders", 3)]
        [DataRow("documents", 4)]
        [DataRow("countries", 50)]
        [DataRow("regions", 387)]
        [DataRow("appellations", 2605)]
        [DataRow("classifications", 24)]
        [DataRow("colors", 8)]
        [DataRow("grapes", 711)]
        [DataRow("bottle-formats", 17)]
        [DataRow("owners", 1)]
        [DataRow("vendors", 1)]
        public async Task EveryTypeHasListAndDetail(string type, int totalItems)
        {
            JsonElement page = await this.GetAsync(type);
            JsonElement item = page.GetProperty("items")[0];
            JsonElement detail = await this.GetAsync(string.Concat(type, "/", item.GetProperty("id").GetString()));

            Assert.AreEqual(totalItems, page.GetProperty("totalItems").GetInt32());
            Assert.AreEqual(Math.Min(totalItems, 50), page.GetProperty("items").GetArrayLength());

            foreach (JsonProperty property in item.EnumerateObject())
            {
                Assert.AreEqual(property.Value.GetRawText(), detail.GetProperty(property.Name).GetRawText(), property.Name);
            }

            string[] names = item.EnumerateObject().Concat(detail.EnumerateObject()).Select(property => property.Name).ToArray();
            CollectionAssert.IsSubsetOf(new[] { "id", "name", "timeCreated", "timeLastModified", "timestamp" }, names);
            Assert.IsFalse(names.Intersect(InternalProperties, StringComparer.OrdinalIgnoreCase).Any(), string.Join(", ", names));
        }

        [TestMethod]
        public async Task SummaryCountsObjects()
        {
            JsonElement summary = await this.GetAsync(string.Empty);

            CollectionAssert.AreEqual(new[] { "currency", "timeLastModified", "size", "counts", "stats", "latest", "translations" }, summary.EnumerateObject().Select(property => property.Name).ToArray());
            Assert.AreEqual(
                "{\"wines\":3,\"bottles\":7,\"tastingNotes\":2,\"racks\":2,\"rackItems\":4,\"orders\":3,\"documents\":4,\"vendors\":1,\"owners\":1,\"countries\":50,\"regions\":387,\"appellations\":2605,\"classifications\":24,\"colors\":8,\"grapes\":711,\"bottleFormats\":17}",
                summary.GetProperty("counts").GetRawText());
            Assert.AreEqual(new FileInfo(this.path).Length, summary.GetProperty("size").GetInt64());
        }

        [TestMethod]
        [DataRow("regions", 50, 8)]
        [DataRow("appellations", 200, 14)]
        [DataRow("rack-items", 3, 2)]
        [DataRow("orders", 1, 3)]
        public async Task PagesCoverEverythingOnce(string type, int pageSize, int totalPages)
        {
            List<string> identifiers = new List<string>();
            int totalItems = 0;

            for (int i = 1; i <= totalPages; i++)
            {
                JsonElement page = await this.GetAsync($"{type}?page={i}&pageSize={pageSize}");
                totalItems = page.GetProperty("totalItems").GetInt32();
                Assert.AreEqual(i, page.GetProperty("page").GetInt32());
                Assert.AreEqual(pageSize, page.GetProperty("pageSize").GetInt32());
                Assert.AreEqual(totalPages, page.GetProperty("totalPages").GetInt32());
                identifiers.AddRange(Identifiers(page));
            }

            Assert.AreEqual(totalItems, identifiers.Count);
            Assert.AreEqual(totalItems, identifiers.Distinct().Count());

            JsonElement next = await this.GetAsync($"{type}?page={int.MaxValue}&pageSize={pageSize}");
            Assert.AreEqual(0, next.GetProperty("items").GetArrayLength());
            Assert.AreEqual(totalItems, next.GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task EmptyListHasNoPage()
        {
            JsonElement page = await this.GetAsync("wines?vintage=1900");

            Assert.AreEqual(0, page.GetProperty("items").GetArrayLength());
            Assert.AreEqual(1, page.GetProperty("page").GetInt32());
            Assert.AreEqual(0, page.GetProperty("totalItems").GetInt32());
            Assert.AreEqual(0, page.GetProperty("totalPages").GetInt32());
        }

        [TestMethod]
        [DataRow("wines", "w'3,w1,w2")]
        [DataRow("racks", "rack-b,rack-a")]
        [DataRow("rack-items", "ri4,ri3,ri2,ri1")]
        [DataRow("orders", "o2,o1,o3")]
        [DataRow("tasting-notes", "t2,t1")]
        [DataRow("wines?country=2584", "w1,w2")]
        [DataRow("wines?region=2686", "w1")]
        [DataRow("wines?appellation=2719", "w1")]
        [DataRow("wines?color=8020", "w2")]
        [DataRow("wines?vintage=2018", "w1,w2")]
        [DataRow("wines?isFavorite=true", "w1")]
        [DataRow("wines?isFavorite=false", "w'3,w2")]
        [DataRow("wines?inStock=true", "w'3,w1")]
        [DataRow("wines?inStock=false", "w2")]
        [DataRow("wines?inStock=true&vintage=2018", "w1")]
        [DataRow("wines?country=o'country", "w'3")]
        [DataRow("wines?country=' or 1=1 --", "")]
        [DataRow("wines?country=2584&pageSize=1&page=2", "w2")]
        [DataRow("rack-items?rack=rack-a", "ri4,ri3,ri2")]
        [DataRow("rack-items?wine=w1", "ri2,ri1")]
        [DataRow("orders?wine=w1", "o2,o1")]
        [DataRow("tasting-notes?wine=w2", "t2")]
        [DataRow("documents?parent=t1", "svg")]
        [DataRow("wines?q=chateau", "w1")]
        [DataRow("wines?q=MARGAUX château", "w1")]
        [DataRow("wines?q=d'or margaux", "w1")]
        [DataRow("wines?q=etoile", "w2")]
        [DataRow("wines?q=margaux sud", "")]
        [DataRow("wines?q=et&vintage=2018&inStock=false", "w2")]
        [DataRow("tasting-notes?q=note", "t2,t1")]
        [DataRow("documents?q=etiquette", "png")]
        [DataRow("appellations?q=margaux&region=2686", "2719")]
        public async Task ListsAreFilteredAndOrdered(string query, string expected)
        {
            JsonElement page = await this.GetAsync(query);

            Assert.AreEqual(expected, string.Join(',', Identifiers(page)));
        }

        [TestMethod]
        public async Task PlacesAreFilteredByParent()
        {
            JsonElement regions = await this.GetAsync($"regions?country={CellarFixture.France}&pageSize=200");
            JsonElement appellations = await this.GetAsync($"appellations?region={CellarFixture.Bordeaux}&pageSize=200");
            JsonElement countryAppellations = await this.GetAsync($"appellations?country={CellarFixture.France}&pageSize=200");

            Assert.IsTrue(regions.GetProperty("totalItems").GetInt32() is > 1 and < 387);
            Assert.IsTrue(regions.GetProperty("items").EnumerateArray().All(region => region.GetProperty("country").GetProperty("id").GetString() == CellarFixture.France));
            Assert.IsTrue(appellations.GetProperty("items").EnumerateArray().All(appellation => appellation.GetProperty("region").GetProperty("id").GetString() == CellarFixture.Bordeaux));
            Assert.IsTrue(countryAppellations.GetProperty("items").EnumerateArray().All(appellation => appellation.GetProperty("country").GetProperty("id").GetString() == CellarFixture.France));
            Assert.IsTrue(countryAppellations.GetProperty("totalItems").GetInt32() > appellations.GetProperty("totalItems").GetInt32());

            JsonElement margaux = await this.GetAsync(string.Concat("appellations/", CellarFixture.Margaux));
            Assert.AreEqual("Margaux", margaux.GetProperty("name").GetString());
            Assert.AreEqual("Bordeaux", margaux.GetProperty("region").GetProperty("name").GetString());
            Assert.AreEqual("France", margaux.GetProperty("country").GetProperty("name").GetString());
        }

        [TestMethod]
        [DataRow("wines?page=0", "invalid_parameter", "page")]
        [DataRow("wines?page=-1", "invalid_parameter", "page")]
        [DataRow("wines?page=1.5", "invalid_parameter", "page")]
        [DataRow("wines?page=99999999999", "invalid_parameter", "page")]
        [DataRow("wines?page=1&page=2", "invalid_parameter", "page")]
        [DataRow("wines?pageSize=0", "invalid_parameter", "pageSize")]
        [DataRow("wines?pageSize=201", "invalid_parameter", "pageSize")]
        [DataRow("wines?pageSize=abc", "invalid_parameter", "pageSize")]
        [DataRow("wines?vintage=abc", "invalid_parameter", "vintage")]
        [DataRow("wines?vintage=0", "invalid_parameter", "vintage")]
        [DataRow("wines?isFavorite=1", "invalid_parameter", "isFavorite")]
        [DataRow("wines?inStock=yes", "invalid_parameter", "inStock")]
        [DataRow("wines?country=", "invalid_parameter", "country")]
        [DataRow("wines?q=a", "invalid_parameter", "q")]
        [DataRow("wines?q=", "invalid_parameter", "q")]
        [DataRow("wines?include=vendors", "invalid_parameter", "include")]
        [DataRow("wines?include=", "invalid_parameter", "include")]
        [DataRow("wines?include=orders&include=documents", "invalid_parameter", "include")]
        [DataRow("racks?include=rackItems", "unknown_parameter", "include")]
        [DataRow("orders?q=margaux", "unknown_parameter", "q")]
        [DataRow("rack-items?q=margaux", "unknown_parameter", "q")]
        [DataRow("wines?limit=10", "unknown_parameter", "limit")]
        [DataRow("wines?cursor=abc", "unknown_parameter", "cursor")]
        [DataRow("wines?Page=1", "unknown_parameter", "Page")]
        [DataRow("racks?wine=w1", "unknown_parameter", "wine")]
        [DataRow("wines?name=Margaux", "unknown_parameter", "name")]
        [DataRow("wines/w1?include=orders", "unknown_parameter", "include")]
        [DataRow("documents/png/content?download=1", "unknown_parameter", "download")]
        [DataRow("?page=1", "unknown_parameter", "page")]
        [DataRow("wines?vintage=10000", "invalid_parameter", "vintage")]
        [DataRow("wines?q=     a", "invalid_parameter", "q")]
        [DataRow("wines?include=orders,", "invalid_parameter", "include")]
        [DataRow("documents?parent= ", "invalid_parameter", "parent")]
        public async Task InvalidParametersAreRejected(string query, string error, string parameter)
        {
            await this.AssertErrorAsync(HttpStatusCode.BadRequest, query, error, parameter: parameter);
        }

        [TestMethod]
        [DataRow("wine", "unknown_type")]
        [DataRow("Wines", "unknown_type")]
        [DataRow("global-parameters", "unknown_type")]
        [DataRow("globalparameter", "unknown_type")]
        [DataRow("deleted-objects", "unknown_type")]
        [DataRow("ploud", "unknown_type")]
        [DataRow("secrets", "unknown_type")]
        [DataRow("mbw", "unknown_type")]
        [DataRow("mbw/__global__", "unknown_type")]
        [DataRow("wines/none", "object_not_found")]
        [DataRow("wines/w1' or '1'='1", "object_not_found")]
        [DataRow("documents/none/content", "object_not_found")]
        [DataRow("documents/empty/content", "content_not_found")]
        public async Task UnknownTypesAndObjectsAreNotFound(string query, string error)
        {
            await this.AssertErrorAsync(HttpStatusCode.NotFound, query, error);
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("wines")]
        [DataRow("wines/w1")]
        [DataRow("documents/png/content")]
        [DataRow("mbw")]
        public async Task TokenIsRequired(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(query), null);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        [DataRow(PloudAccess.Read)]
        [DataRow(PloudAccess.Write)]
        public async Task ReadAndWriteTokensCanRead(string access)
        {
            foreach (string query in new[] { string.Empty, "wines", "wines/w1", "documents/png/content" })
            {
                HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(query), Account, access);

                Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
                Assert.IsTrue(response.Headers.CacheControl.NoStore);
            }
        }

        [TestMethod]
        public async Task AccountsAreIsolated()
        {
            const string OtherAccount = "other";
            string otherPath = this.server.GetCellarPath(OtherAccount);
            Shared.CopyDatabase(otherPath);
            CellarFixture.Save<Wine>(new Cellar(otherPath), "secret", "Autre cave");

            CollectionAssert.AreEqual(new[] { "secret" }, Identifiers(await this.GetAsync("wines", OtherAccount)));
            CollectionAssert.DoesNotContain(Identifiers(await this.GetAsync("wines")), "secret");
            await this.AssertErrorAsync(HttpStatusCode.NotFound, "wines/secret", "object_not_found");
            await this.AssertErrorAsync(HttpStatusCode.NotFound, "wines/w1", "object_not_found", OtherAccount);
            await this.AssertErrorAsync(HttpStatusCode.NotFound, "documents/png/content", "object_not_found", OtherAccount);
            await this.AssertErrorAsync(HttpStatusCode.BadRequest, "wines?account=account", "unknown_parameter", OtherAccount, "account");
        }

        [TestMethod]
        public async Task WineDetailDescribesEverything()
        {
            JsonElement wine = await this.GetAsync("wines/w1");

            Assert.AreEqual("Château Margaux", wine.GetProperty("name").GetString());
            Assert.AreEqual(2018, wine.GetProperty("vintage").GetInt32());
            Assert.AreEqual("{\"id\":\"2584\",\"name\":\"France\"}", wine.GetProperty("country").GetRawText());
            Assert.AreEqual("{\"id\":\"owner\",\"name\":\"Domaine\"}", wine.GetProperty("owner").GetRawText());
            Assert.AreEqual(JsonValueKind.Null, wine.GetProperty("classification").ValueKind);
            Assert.AreEqual("87% Cabernet sauvignon, 12.5% Merlot, Petit verdot", wine.GetProperty("grapes").GetString());
            Assert.AreEqual("[\"redMeat\",\"cheese\"]", wine.GetProperty("meals").GetRawText());
            Assert.AreEqual("automatic", wine.GetProperty("inventoryMode").GetString());
            Assert.AreEqual("{\"from\":2025,\"to\":2040}", wine.GetProperty("drinkPeriod").GetRawText());
            Assert.AreEqual(JsonValueKind.Null, wine.GetProperty("apogee").ValueKind);
            Assert.AreEqual(13.5, wine.GetProperty("degree").GetDouble());
            Assert.AreEqual("png", wine.GetProperty("image").GetProperty("id").GetString());
            Assert.AreEqual("2024-05-01T12:30:00Z", wine.GetProperty("timeCreated").GetString());
            Assert.AreEqual(JsonValueKind.Null, wine.GetProperty("timeLastModified").ValueKind);

            Assert.AreEqual("{\"id\":\"ri2\",\"rack\":{\"id\":\"rack-a\",\"name\":\"Mur\"},\"row\":2,\"column\":5,\"caption\":{\"full\":\"3;H\",\"row\":\"3\",\"column\":\"H\"},\"tags\":null,\"qrCode\":null}", wine.GetProperty("rackItems")[0].GetRawText());
            CollectionAssert.AreEqual(new[] { "ri2", "ri1" }, Identifiers(wine, "rackItems"));
            CollectionAssert.AreEqual(new[] { "o2", "o1" }, Identifiers(wine, "orders"));
            Assert.AreEqual("ephemeralCovid", wine.GetProperty("orders")[0].GetProperty("occasion").GetString());
            Assert.AreEqual(14.5, wine.GetProperty("orders")[1].GetProperty("unitPrice").GetDouble());
            Assert.AreEqual(6, wine.GetProperty("orders")[1].GetProperty("purchases").GetInt32());
            Assert.AreEqual(1, wine.GetProperty("orders")[0].GetProperty("consumptions").GetInt32());
            Assert.AreEqual("Caviste", wine.GetProperty("orders")[1].GetProperty("vendor").GetProperty("name").GetString());
            Assert.AreEqual(92, wine.GetProperty("tastingNotes")[0].GetProperty("note").GetInt32());
        }

        [TestMethod]
        public async Task MissingValuesAreNull()
        {
            JsonElement wine = await this.GetAsync("wines/w2");

            Assert.AreEqual("{\"id\":\"gone\",\"name\":null}", wine.GetProperty("region").GetRawText());
            Assert.AreEqual("Syrah", wine.GetProperty("grapes").GetString());
            Assert.AreEqual("manual", wine.GetProperty("inventoryMode").GetString());
            Assert.AreEqual(0, wine.GetProperty("rackItems").GetArrayLength());
            Assert.AreEqual(0, wine.GetProperty("meals").GetArrayLength());

            foreach (string name in new[] { "note", "degree", "estimatePrice", "location", "image", "comments" })
            {
                Assert.AreEqual(JsonValueKind.Null, wine.GetProperty(name).ValueKind, name);
            }

            JsonElement order = await this.GetAsync("orders/o3");
            Assert.AreEqual(JsonValueKind.Null, order.GetProperty("date").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, order.GetProperty("occasion").ValueKind);

            JsonElement item = await this.GetAsync("rack-items/ri4");
            Assert.AreEqual(JsonValueKind.Null, item.GetProperty("wine").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, item.GetProperty("contentAlignment").ValueKind);
            Assert.AreEqual("hexagon", item.GetProperty("shape").GetString());
        }

        [TestMethod]
        public async Task IncludeAddsRequestedLists()
        {
            JsonElement wine = (await this.GetAsync("wines?vintage=2018")).GetProperty("items")[0];
            JsonElement wineWithOrders = (await this.GetAsync("wines?vintage=2018&include=orders,rackItems")).GetProperty("items")[0];

            Assert.IsFalse(wine.TryGetProperty("orders", out _));
            Assert.IsFalse(wine.TryGetProperty("rackItems", out _));
            Assert.IsFalse(wine.TryGetProperty("tastingNotes", out _));
            Assert.IsFalse(wine.TryGetProperty("documents", out _));
            CollectionAssert.AreEquivalent(new[] { "png", "html", "empty" }, Identifiers((await this.GetAsync("wines?vintage=2018&include=documents")).GetProperty("items")[0], "documents"));
            CollectionAssert.AreEqual(new[] { "o2", "o1" }, Identifiers(wineWithOrders, "orders"));
            CollectionAssert.AreEqual(new[] { "ri2", "ri1" }, Identifiers(wineWithOrders, "rackItems"));
            Assert.IsFalse(wineWithOrders.TryGetProperty("tastingNotes", out _));
        }

        [TestMethod]
        public async Task OtherModelsAreReadable()
        {
            JsonElement rack = await this.GetAsync("racks/rack-a");
            Assert.AreEqual("xLetterYNumber", rack.GetProperty("gridLabel").GetString());
            Assert.AreEqual("reverseY", rack.GetProperty("gridDirection").GetString());
            Assert.AreEqual("{\"x\":2,\"y\":1}", rack.GetProperty("gridCustomNaming").GetRawText());
            Assert.AreEqual("[{\"type\":\"row\",\"value\":2},{\"type\":\"column\",\"value\":3}]", rack.GetProperty("intervals").GetRawText());

            JsonElement notes = await this.GetAsync("tasting-notes/t1");
            Assert.AreEqual("professional", notes.GetProperty("source").GetString());
            Assert.AreEqual("love", notes.GetProperty("mood").GetString());
            Assert.AreEqual("Très « élégant »", notes.GetProperty("fields").GetProperty("introduction").GetProperty("tscomments").GetString());
            Assert.AreEqual("Chez Paul", notes.GetProperty("fields").GetProperty("introduction").GetProperty("tsplace").GetString());
            Assert.AreEqual("Anne, Marc", notes.GetProperty("fields").GetProperty("introduction").GetProperty("tspeople").GetString());
            Assert.AreEqual("Agneau, Gratin", notes.GetProperty("fields").GetProperty("introduction").GetProperty("tsmeals").GetString());
            Assert.AreEqual(1, notes.GetProperty("fields").EnumerateObject().Count());
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("tasting-notes/t2")).GetProperty("mood").ValueKind);
            Assert.AreEqual("{\"r\":128,\"g\":0,\"b\":0,\"hex\":\"#800000\",\"ocValue\":\"red\"}", notes.GetProperty("color").GetRawText());
            Assert.AreEqual("{\"r\":null,\"g\":null,\"b\":null,\"hex\":null,\"ocValue\":\"red\"}", (await this.GetAsync("tasting-notes/t2")).GetProperty("color").GetRawText());

            Assert.AreEqual("#997355", (await this.GetAsync("colors/8019")).GetProperty("hex").GetString());
            Assert.AreEqual(0.75, (await this.GetAsync("bottle-formats/7585")).GetProperty("volume").GetDouble());

            JsonElement document = await this.GetAsync("documents/svg");
            Assert.AreEqual("{\"type\":\"tastingNote\",\"id\":\"t1\",\"name\":\"Première note\"}", document.GetProperty("parent").GetRawText());
            Assert.AreEqual("image", document.GetProperty("type").GetString());
            Assert.AreEqual("{\"type\":null,\"id\":\"w1\",\"name\":null}", (await this.GetAsync("documents/empty")).GetProperty("parent").GetRawText());
        }

        [TestMethod]
        public async Task ContactDetailsAreOnlyInDetail()
        {
            JsonElement item = (await this.GetAsync("owners")).GetProperty("items")[0];
            JsonElement detail = await this.GetAsync("owners/owner");

            CollectionAssert.AreEquivalent(new[] { "id", "name", "country", "website", "timeCreated", "timeLastModified", "timestamp" }, item.EnumerateObject().Select(property => property.Name).ToArray());
            Assert.AreEqual("France", item.GetProperty("country").GetProperty("name").GetString());
            Assert.AreEqual("owner@example.com", detail.GetProperty("email").GetString());
            Assert.AreEqual("Margaux", detail.GetProperty("city").GetString());
            Assert.AreEqual("Jean Exemple", detail.GetProperty("contact").GetString());
            Assert.AreEqual("0607080910", detail.GetProperty("mobilePhone").GetString());
            Assert.AreEqual("0102030405", (await this.GetAsync("vendors/vendor")).GetProperty("phone").GetString());
        }

        [TestMethod]
        public async Task ImageIsInline()
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath("documents/png/content"), Account);

            Assert.AreEqual("image/png", response.Content.Headers.ContentType.ToString());
            Assert.IsNull(response.Content.Headers.ContentDisposition);
            Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            CollectionAssert.AreEqual(CellarFixture.Png, await response.Content.ReadAsByteArrayAsync());
        }

        [TestMethod]
        [DataRow("svg", "dessin.svg")]
        [DataRow("html", "page \"1\"\r\n.html")]
        public async Task OtherContentIsAnAttachment(string identifier, string fileName)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath($"documents/{identifier}/content"), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("application/octet-stream", response.Content.Headers.ContentType.ToString());
            Assert.AreEqual("attachment", response.Content.Headers.ContentDisposition.DispositionType);
            Assert.AreEqual(fileName, response.Content.Headers.ContentDisposition.FileNameStar);
            Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        }

        [TestMethod]
        public async Task MissingCellarIsNotFound()
        {
            await this.AssertErrorAsync(HttpStatusCode.NotFound, string.Empty, "cellar_not_found", "nobody");
            await this.AssertErrorAsync(HttpStatusCode.NotFound, "wines", "cellar_not_found", "nobody");
            Assert.IsFalse(Directory.Exists(this.server.GetCellarDirectory("nobody")));
        }

        [TestMethod]
        public async Task CorruptedCellarIsUnavailable()
        {
            File.WriteAllText(this.path, new string('x', 4096));

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines", "cellar_unavailable");
            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, string.Empty, "cellar_unavailable");
            CollectionAssert.AreEqual(new[] { "Cellar.Read(), Reason = NotADb" }, this.server.Messages.Where(message => message.Contains("Cellar.Read()")).Distinct().ToArray());
            Assert.IsFalse(this.server.Messages.Any(message => message.Contains(this.path) || message.Contains("select", StringComparison.OrdinalIgnoreCase)));
        }

        [TestMethod]
        public async Task MissingTableIsUnavailable()
        {
            Execute(this.path, "drop table wine");

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines", "cellar_unavailable");
            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, string.Empty, "cellar_unavailable");
        }

        [TestMethod]
        public async Task CellarWithoutKeyIsNeitherReadNorChanged()
        {
            File.Delete(this.path);
            Shared.CopyDatabase(this.path);
            byte[] content = File.ReadAllBytes(this.path);

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "countries", "cellar_unavailable");
            CollectionAssert.AreEqual(content, File.ReadAllBytes(this.path));
        }

        [TestMethod]
        public async Task EmptyKeyTableIsUnavailable()
        {
            Execute(this.path, "delete from mbw");

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines", "cellar_unavailable");
        }

        [TestMethod]
        public async Task UnreadableTextIsUnavailableAndNotLogged()
        {
            Execute(this.path, "update wine set name = 'unreadable!' where id = 'w1'");

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines", "cellar_unavailable");
            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines/w1", "cellar_unavailable");
            Assert.AreEqual("w2", (await this.GetAsync("wines/w2")).GetProperty("id").GetString());
            CollectionAssert.AreEqual(new[] { "Cellar.Read(), Reason = FormatException" }, this.server.Messages.Where(message => message.Contains("Cellar.Read()")).Distinct().ToArray());
            Assert.IsFalse(this.server.Messages.Any(message => message.Contains("unreadable!")));
        }

        [TestMethod]
        public async Task MissingParentsDoNotBreakTheRead()
        {
            this.Save<Appellation>("orphan-appellation", "Orpheline");
            this.Save<Appellation>("lost-appellation", "Perdue", appellation => appellation.Region = "gone");
            this.Save<RackItem>("orphan-item", null, item => item.Wine = "w1");
            this.Save<RackItem>("lost-item", null, item =>
            {
                item.Rack = "gone";
                item.Wine = "w1";
            });

            JsonElement orphan = await this.GetAsync("appellations/orphan-appellation");
            JsonElement lost = await this.GetAsync("appellations/lost-appellation");
            JsonElement[] items = (await this.GetAsync("wines/w1")).GetProperty("rackItems").EnumerateArray().Where(item => item.GetProperty("id").GetString().EndsWith("-item")).ToArray();

            Assert.AreEqual(JsonValueKind.Null, orphan.GetProperty("region").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, orphan.GetProperty("country").ValueKind);
            Assert.AreEqual("gone", lost.GetProperty("region").GetProperty("id").GetString());
            Assert.AreEqual(JsonValueKind.Null, lost.GetProperty("country").ValueKind);
            Assert.IsTrue(items.All(item => item.GetProperty("caption").ValueKind == JsonValueKind.Null));
            CollectionAssert.AreEquivalent(new[] { "orphan-item", "lost-item" }, items.Select(item => item.GetProperty("id").GetString()).ToArray());
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("rack-items/orphan-item")).GetProperty("rack").ValueKind);
            Assert.AreEqual("gone", (await this.GetAsync("rack-items/lost-item")).GetProperty("rack").GetProperty("id").GetString());
        }

        [TestMethod]
        public async Task ReadingNeverChangesTheCellar()
        {
            byte[] content = File.ReadAllBytes(this.path);

            await this.GetAsync(string.Empty);
            await this.GetAsync("wines?q=margaux&include=orders,rackItems,tastingNotes,documents");
            await this.GetAsync("wines/w1");

            CollectionAssert.AreEqual(content, File.ReadAllBytes(this.path));
            CollectionAssert.AreEqual(new[] { this.path }, Directory.GetFiles(Path.GetDirectoryName(this.path)));
        }

        [TestMethod]
        public async Task OldSchemaIsStillReadable()
        {
            Execute(this.path, "alter table wine drop column producturl");

            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("wines/w1")).GetProperty("productUrl").ValueKind);
        }

        [TestMethod]
        public async Task ShortLockOnlyDelaysTheRead()
        {
            using SQLiteConnection connection = OpenWriter(this.path);
            Execute(connection, "begin exclusive");
            Task<JsonElement> read = this.GetAsync("wines");
            await Task.Delay(1500);

            Assert.IsFalse(read.IsCompleted);
            Execute(connection, "rollback");
            Assert.AreEqual(3, (await read).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task LongLockIsUnavailable()
        {
            using SQLiteConnection connection = OpenWriter(this.path);
            Execute(connection, "begin exclusive");
            Stopwatch stopwatch = Stopwatch.StartNew();

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines", "cellar_unavailable");
            Assert.IsTrue(stopwatch.Elapsed > TimeSpan.FromSeconds(4) && stopwatch.Elapsed < TimeSpan.FromSeconds(15), stopwatch.Elapsed.ToString());
            Execute(connection, "rollback");
        }

        [TestMethod]
        public async Task SyncCanWriteWhileTheCellarIsRead()
        {
            ICellar cellar = new Cellar(this.path);
            ICellarReader reader = await SqliteCellarReader.OpenAsync(this.path);
            Assert.AreEqual(3, await reader.CountAsync<Wine>());

            Task save = Task.Run(() => CellarFixture.Save<Wine>(cellar, "w4", "Nouveau"));
            await Task.Delay(1000);
            Assert.AreEqual(3, await reader.CountAsync<Wine>());
            reader.Dispose();
            await save;

            Assert.AreEqual(4, (await this.GetAsync("wines")).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task SearchIsNotLogged()
        {
            await this.GetAsync("wines?q=margaux");
            await this.AssertErrorAsync(HttpStatusCode.BadRequest, "orders?q=margaux", "unknown_parameter", parameter: "q");

            Assert.IsFalse(this.server.Messages.Any(message => message.Contains("margaux", StringComparison.OrdinalIgnoreCase)));

            RequestTelemetry v2 = new RequestTelemetry { Url = new Uri("https://localhost/ploud/v2/cellar/wines?q=margaux") };
            RequestTelemetry v1 = new RequestTelemetry { Url = new Uri("https://localhost/v1/status?a=b") };

            foreach (ITelemetryInitializer initializer in this.server.Services.GetServices<ITelemetryInitializer>().OfType<PloudV2TelemetryInitializer>())
            {
                initializer.Initialize(v2);
                initializer.Initialize(v1);
            }

            Assert.AreEqual("https://localhost/ploud/v2/cellar/wines", v2.Url.ToString());
            Assert.AreEqual("https://localhost/v1/status?a=b", v1.Url.ToString());
        }

        [TestMethod]
        [DataRow("POST", "v2/cellar", HttpStatusCode.MethodNotAllowed)]
        [DataRow("PUT", "v2/cellar/wines/w1", HttpStatusCode.MethodNotAllowed)]
        [DataRow("GET", "v2/unknown", HttpStatusCode.NotFound)]
        [DataRow("GET", "v2/cellar/wines/w1/orders", HttpStatusCode.NotFound)]
        public async Task OtherRoutesUseTheSameErrorFormat(string method, string path, HttpStatusCode statusCode)
        {
            HttpResponseMessage response = await this.server.SendAsync(new HttpMethod(method), path, Account, PloudAccess.Write);

            Assert.AreEqual(statusCode, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\"}", await response.Content.ReadAsStringAsync());
            Assert.IsTrue(response.Headers.CacheControl.NoStore);
        }

        [TestMethod]
        public async Task V1ErrorsAreUnchanged()
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, "v1/unknown", null);

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual(string.Empty, await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task DataDirectoryIsTheSameAsInV1()
        {
            await using CellarTestServer configuredServer = new CellarTestServer();
            await configuredServer.StartAsync(Path.Combine(this.server.Directory, "configured"));
            File.Copy(template, configuredServer.GetCellarPath(Account));

            HttpResponseMessage response = await configuredServer.SendAsync(HttpMethod.Get, GetPath("wines"), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        }

        [TestMethod]
        [DataRow("EUR", "EUR")]
        [DataRow(" chf ", "CHF")]
        [DataRow("", "EUR")]
        [DataRow("euros", "EUR")]
        [DataRow("12€", "EUR")]
        public async Task SummaryOnlyExposesTheCurrencyParameter(string value, string expected)
        {
            this.Save<GlobalParameter>("other", "ploc.other", parameter =>
            {
                parameter.Value = "GBP";
                parameter.TimeLastModified = CellarFixture.Date.AddDays(2);
            });
            this.Save<GlobalParameter>("old", "ploc.currency", parameter =>
            {
                parameter.Value = "USD";
                parameter.TimeLastModified = CellarFixture.Date;
            });
            this.Save<GlobalParameter>("currency", "ploc.currency", parameter =>
            {
                parameter.Value = value;
                parameter.TimeLastModified = CellarFixture.Date.AddDays(1);
            });

            JsonElement summary = await this.GetAsync(string.Empty);

            Assert.AreEqual(expected, summary.GetProperty("currency").GetString());
            Assert.IsFalse(summary.GetRawText().Contains("GBP"));
            Assert.IsFalse(summary.GetRawText().Contains("ploc."));
        }

        [TestMethod]
        public async Task MissingCurrencyIsEuro()
        {
            this.Save<GlobalParameter>("other", "ploc.other", parameter => parameter.Value = "GBP");

            Assert.AreEqual("EUR", (await this.GetAsync(string.Empty)).GetProperty("currency").GetString());
        }

        [TestMethod]
        public async Task SummaryUpdateDateIsTheFileDate()
        {
            File.SetLastWriteTimeUtc(this.path, CellarFixture.Date.AddMilliseconds(750));

            Assert.AreEqual("2024-05-01T12:30:00Z", (await this.GetAsync(string.Empty)).GetProperty("timeLastModified").GetString());
        }

        [TestMethod]
        public async Task SummaryListsTheLatestObjects()
        {
            for (int i = 1; i <= 5; i++)
            {
                this.Save<Wine>($"new{i}", $"Nouveau {i}", wine =>
                {
                    wine.Vintage = i == 1 ? 0 : 2015 + i;
                    wine.TimeCreated = CellarFixture.Date.AddDays(i);

                    if (i == 5)
                    {
                        wine.Country = CellarFixture.France;
                        wine.Region = CellarFixture.Bordeaux;
                        wine.Appellation = CellarFixture.Margaux;
                        wine.Classification = "gone";
                        wine.BottleFormat = "7585";
                        wine.Color = "8019";
                        wine.Grapes = "Merlot";
                        wine.Bottles = 6;
                    }
                });
                this.Save<Order>($"order{i}", null, order =>
                {
                    order.Wine = i == 5 ? "w1" : "gone";
                    order.Purchases = i;
                    order.UnitPrice = 14.5f;
                    order.Currency = "EUR";
                    order.Occasion = OccasionType.EphemeralCovid;
                    order.Comments = "Cadeau";
                    order.When = CellarFixture.Date.AddDays(10 + i);
                });
                this.Save<TastingNotes>($"note{i}", $"Note {i}", notes =>
                {
                    notes.Wine = i == 5 ? "w1" : "gone";
                    notes.Vintage = 2010 + i;
                    notes.Note = 80 + i;
                    notes.When = CellarFixture.Date.AddDays(10 - i);
                    notes.Mood = MoodType.SuperStar;
                    notes.Red = 128;
                    notes.Fields = CellarFixture.Fields;
                });
            }

            this.Save<TastingNotes>("undated", "Sans date");
            JsonElement latest = (await this.GetAsync(string.Empty)).GetProperty("latest");

            CollectionAssert.AreEqual(new[] { "wines", "orders", "tastingNotes" }, latest.EnumerateObject().Select(property => property.Name).ToArray());
            CollectionAssert.AreEqual(new[] { "new5", "new4", "new3", "new2", "new1" }, Identifiers(latest, "wines"));
            CollectionAssert.AreEqual(new[] { "order5", "order4", "order3", "order2", "order1" }, Identifiers(latest, "orders"));
            CollectionAssert.AreEqual(new[] { "note1", "note2", "note3", "note4", "note5" }, Identifiers(latest, "tastingNotes"));
            Assert.AreEqual("{\"id\":\"new5\",\"name\":\"Nouveau 5\",\"vintage\":2020,\"color\":{\"id\":\"8019\",\"name\":\"Other\",\"hex\":\"#997355\",\"ocValue\":\"misc\"},\"country\":{\"id\":\"2584\",\"name\":\"France\"},\"region\":{\"id\":\"2686\",\"name\":\"Bordeaux\"},\"appellation\":{\"id\":\"2719\",\"name\":\"Margaux\"},\"classification\":{\"id\":\"gone\",\"name\":null},\"bottleFormat\":{\"id\":\"7585\",\"name\":\"Bottle\"},\"grapes\":\"Merlot\",\"bottles\":6,\"timeCreated\":\"2024-05-06T12:30:00Z\"}", latest.GetProperty("wines")[0].GetRawText());
            Assert.AreEqual(JsonValueKind.Null, latest.GetProperty("wines")[4].GetProperty("vintage").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, latest.GetProperty("wines")[4].GetProperty("color").ValueKind);
            Assert.AreEqual("{\"id\":\"order5\",\"date\":\"2024-05-16T12:30:00Z\",\"purchases\":5,\"consumptions\":0,\"unitPrice\":14.5,\"amount\":72.5,\"currency\":\"EUR\",\"occasion\":\"ephemeralCovid\",\"comments\":\"Cadeau\",\"wine\":{\"id\":\"w1\",\"name\":\"Château Margaux\",\"vintage\":2018,\"color\":{\"id\":\"8019\",\"name\":\"Other\",\"hex\":\"#997355\",\"ocValue\":\"misc\"}}}", latest.GetProperty("orders")[0].GetRawText());
            Assert.AreEqual("{\"id\":\"gone\",\"name\":null,\"vintage\":null,\"color\":null}", latest.GetProperty("orders")[1].GetProperty("wine").GetRawText());
            Assert.AreEqual("{\"id\":\"note5\",\"name\":\"Note 5\",\"vintage\":2015,\"date\":\"2024-05-06T12:30:00Z\",\"note\":85,\"mood\":\"love\",\"color\":{\"r\":128,\"g\":0,\"b\":0,\"hex\":\"#800000\",\"ocValue\":\"red\"},\"fields\":{\"introduction\":{\"tsplace\":\"Chez Paul\",\"tspeople\":\"Anne, Marc\",\"tsmeals\":\"Agneau, Gratin\",\"tscomments\":\"Très « élégant »\"}},\"wine\":{\"id\":\"w1\",\"name\":\"Château Margaux\",\"vintage\":2018,\"color\":{\"id\":\"8019\",\"name\":\"Other\",\"hex\":\"#997355\",\"ocValue\":\"misc\"}}}", latest.GetProperty("tastingNotes")[4].GetRawText());
        }

        [TestMethod]
        public async Task EmptyCellarHasNoBottle()
        {
            Execute(this.path, "delete from wine");
            Execute(this.path, "delete from tastingnotes");
            Execute(this.path, "delete from io");
            JsonElement summary = await this.GetAsync(string.Empty);
            JsonElement counts = summary.GetProperty("counts");

            Assert.AreEqual(0, counts.GetProperty("wines").GetInt32());
            Assert.AreEqual(0, counts.GetProperty("bottles").GetInt32());
            Assert.AreEqual(0, summary.GetProperty("latest").GetProperty("wines").GetArrayLength());
            Assert.AreEqual(0, summary.GetProperty("latest").GetProperty("orders").GetArrayLength());
            Assert.AreEqual(0, summary.GetProperty("latest").GetProperty("tastingNotes").GetArrayLength());
        }

        [TestMethod]
        public async Task NegativeStockIsNotInStock()
        {
            this.Save<Wine>("w4", "Vide", wine => wine.Bottles = -1);

            CollectionAssert.AreEqual(new[] { "w2", "w4" }, Identifiers(await this.GetAsync("wines?inStock=false")));
            CollectionAssert.AreEqual(new[] { "w'3", "w1" }, Identifiers(await this.GetAsync("wines?inStock=true")));
            Assert.AreEqual(7, (await this.GetAsync(string.Empty)).GetProperty("counts").GetProperty("bottles").GetInt32());
        }

        [TestMethod]
        public async Task OptionalWineValuesAreReadable()
        {
            this.Save<Wine>("w4", "Complet", wine =>
            {
                wine.Latitude = 45.04;
                wine.Longitude = -0.67;
                wine.Image = "png";
                wine.ImageWidth = 800;
                wine.ImageHeight = 600;
                wine.CoverImage = "svg";
                wine.CoverImageWidth = 1200;
                wine.ApogeePeriodFrom = 2030;
                wine.TemperatureFrom = 16;
                wine.TemperatureTo = 18.5f;
                wine.EstimatePrice = 45.5f;
            });
            this.Save<Wine>("w5", "Equateur", wine => wine.Longitude = 9.45);

            JsonElement wine = await this.GetAsync("wines/w4");

            Assert.AreEqual(45.04, wine.GetProperty("location").GetProperty("latitude").GetDouble(), 0.001);
            Assert.AreEqual(-0.67, wine.GetProperty("location").GetProperty("longitude").GetDouble(), 0.001);
            Assert.AreEqual("{\"id\":\"png\",\"width\":800,\"height\":600}", wine.GetProperty("image").GetRawText());
            Assert.AreEqual("{\"id\":\"svg\",\"width\":1200,\"height\":null}", wine.GetProperty("coverImage").GetRawText());
            Assert.AreEqual("{\"from\":2030,\"to\":null}", wine.GetProperty("apogee").GetRawText());
            Assert.AreEqual("{\"from\":16,\"to\":18.5}", wine.GetProperty("service").GetRawText());
            Assert.AreEqual(45.5, wine.GetProperty("estimatePrice").GetDouble());
            Assert.AreEqual(0, (await this.GetAsync("wines/w5")).GetProperty("location").GetProperty("latitude").GetDouble());
        }

        [TestMethod]
        [DataRow(WineSheetState.None, false)]
        [DataRow(WineSheetState.Pending, true)]
        [DataRow(WineSheetState.Cancelling, false)]
        [DataRow(WineSheetState.Canceled, false)]
        [DataRow(WineSheetState.Completed, false)]
        [DataRow(WineSheetState.Sending, true)]
        public async Task PreSheetIsAPendingOrSendingSheet(WineSheetState state, bool expected)
        {
            this.Save<Wine>("w4", "Pré-fiche", wine => wine.SheetState = state);

            Assert.AreEqual(expected, (await this.GetAsync("wines/w4")).GetProperty("isPreSheet").GetBoolean());
        }

        [TestMethod]
        public async Task WineTastingNotesAreMostRecentFirst()
        {
            this.Save<TastingNotes>("t3", "Relecture", notes =>
            {
                notes.Wine = "w1";
                notes.When = CellarFixture.Date.AddDays(10);
            });

            CollectionAssert.AreEqual(new[] { "t3", "t1" }, Identifiers(await this.GetAsync("wines/w1"), "tastingNotes"));
        }

        [TestMethod]
        public async Task EqualNamesAndDatesKeepAStableOrder()
        {
            foreach (string identifier in new[] { "z-unnamed", "b-same", "a-same" })
            {
                this.Save<Owner>(identifier, identifier == "z-unnamed" ? null : "Même nom");
                this.Save<Order>(identifier, null, order =>
                {
                    order.Wine = "w'3";
                    order.When = CellarFixture.Date;
                });
            }

            CollectionAssert.AreEqual(new[] { "owner", "a-same", "b-same", "z-unnamed" }, Identifiers(await this.GetAsync("owners")));
            CollectionAssert.AreEqual(new[] { "b-same" }, Identifiers(await this.GetAsync("owners?pageSize=1&page=3")));
            CollectionAssert.AreEqual(new[] { "a-same", "b-same", "z-unnamed" }, Identifiers(await this.GetAsync("orders?wine=w'3")));
            CollectionAssert.AreEqual(new[] { "a-same", "b-same", "z-unnamed" }, Identifiers(await this.GetAsync("wines/w'3"), "orders"));
        }

        [TestMethod]
        [DataRow(100, HttpStatusCode.OK)]
        [DataRow(101, HttpStatusCode.BadRequest)]
        public async Task SearchLengthIsLimited(int length, HttpStatusCode statusCode)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(string.Concat("wines?q=", new string('a', length))), Account);

            Assert.AreEqual(statusCode, response.StatusCode);
        }

        [TestMethod]
        [DataRow(PloudObjectType.Wine, "w1", "wine", "Château Margaux")]
        [DataRow(PloudObjectType.Country, "2584", "country", "France")]
        [DataRow(PloudObjectType.Region, "2686", "region", "Bordeaux")]
        [DataRow(PloudObjectType.Appellation, "2719", "appellation", "Margaux")]
        [DataRow(PloudObjectType.BottleFormat, "extra", "bottleFormat", "Extra")]
        [DataRow(PloudObjectType.Owner, "owner", "owner", "Domaine")]
        [DataRow(PloudObjectType.Vendor, "vendor", "vendor", "Caviste")]
        [DataRow(PloudObjectType.Classification, "extra", "classification", "Extra")]
        [DataRow(PloudObjectType.Color, "extra", "color", "Extra")]
        [DataRow(PloudObjectType.Grapes, "extra", "grape", "Extra")]
        [DataRow(PloudObjectType.Rack, "rack-a", "rack", "Mur")]
        [DataRow(PloudObjectType.RackItem, "ri1", "rackItem", null)]
        [DataRow(PloudObjectType.Order, "o1", "order", null)]
        [DataRow(PloudObjectType.TastingNotes, "t1", "tastingNote", "Première note")]
        [DataRow(PloudObjectType.Document, "png", "document", "Étiquette.png")]
        public async Task DocumentParentIsDescribed(PloudObjectType parentType, string parent, string type, string name)
        {
            this.Save<BottleFormat>("extra", "Extra");
            this.Save<Classification>("extra", "Extra");
            this.Save<Color>("extra", "Extra");
            this.Save<Grapes>("extra", "Extra");
            this.Save<Document>("child", null, document =>
            {
                document.Parent = parent;
                document.ParentType = (int)parentType;
            });

            JsonElement element = (await this.GetAsync("documents/child")).GetProperty("parent");

            Assert.AreEqual(type, element.GetProperty("type").GetString());
            Assert.AreEqual(parent, element.GetProperty("id").GetString());
            Assert.AreEqual(name, element.GetProperty("name").GetString());
        }

        [TestMethod]
        [DataRow(" IMAGE/PNG ", "image/png")]
        [DataRow("image/jpg", "image/jpeg")]
        [DataRow("image/jpeg", "image/jpeg")]
        [DataRow("image/webp", "image/webp")]
        [DataRow("image/gif", "image/gif")]
        [DataRow("image/heic", "image/heic")]
        [DataRow("application/pdf", "application/octet-stream")]
        [DataRow(null, "application/octet-stream")]
        public async Task ContentTypeIsNormalized(string stored, string expected)
        {
            this.Save<Document>("file", null, document =>
            {
                document.ContentType = stored;
                document.Data = CellarFixture.Png;
            });

            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath("documents/file/content"), Account);
            bool isInline = expected.StartsWith("image/", StringComparison.Ordinal);

            Assert.AreEqual(expected, response.Content.Headers.ContentType.ToString());
            Assert.AreEqual(isInline ? null : "file", response.Content.Headers.ContentDisposition?.FileNameStar);
        }

        [TestMethod]
        public async Task DocumentContentIsNeverLoadedWithTheObject()
        {
            using ICellarReader reader = await SqliteCellarReader.OpenAsync(this.path);

            Assert.IsNull((await reader.GetAsync<Document>("png")).Data);
            Assert.IsNull((await reader.GetAllAsync<Document>("parent", new[] { "w1" }, Array.Empty<CellarOrder>())).First(document => document.Identifier == "png").Data);
            CollectionAssert.AreEqual(CellarFixture.Png, await reader.GetDocumentContentAsync("png"));
        }

        [TestMethod]
        public async Task ReaderRefusesEncryptedAndUnknownColumns()
        {
            using ICellarReader reader = await SqliteCellarReader.OpenAsync(this.path);

            foreach (string column in new[] { "name", "unknown", "id] or 1=1 --" })
            {
                await Assert.ThrowsExceptionAsync<ArgumentException>(() => reader.SumPositiveAsync<Wine>(column));
                await Assert.ThrowsExceptionAsync<ArgumentException>(() => reader.GetAllAsync<Wine>(column, new[] { "w1" }, Array.Empty<CellarOrder>()));
                await Assert.ThrowsExceptionAsync<ArgumentException>(() => reader.GetEntriesAsync<Wine>(new[] { CellarCondition.Equal(column, "w1") }, Array.Empty<CellarOrder>(), Array.Empty<string>()));
                await Assert.ThrowsExceptionAsync<ArgumentException>(() => reader.GetEntriesAsync<Wine>(Array.Empty<CellarCondition>(), new[] { new CellarOrder(column) }, Array.Empty<string>()));
            }
        }

        [TestMethod]
        public async Task ReaderConnectionIsReadOnly()
        {
            using ICellarReader reader = await SqliteCellarReader.OpenAsync(this.path);
            FieldInfo field = typeof(SqliteCellarReader).GetField("connection", BindingFlags.Instance | BindingFlags.NonPublic);

            SQLiteException exception = Assert.ThrowsException<SQLiteException>(() => Execute((SQLiteConnection)field.GetValue(reader), "delete from wine"));

            Assert.AreEqual(SQLiteErrorCode.ReadOnly, exception.ResultCode);
        }

        [TestMethod]
        public async Task ReaderNeverCreatesTheFile()
        {
            string missing = Path.Combine(this.server.Directory, "missing.co");

            await Assert.ThrowsExceptionAsync<CellarUnavailableException>(() => SqliteCellarReader.OpenAsync(missing, TimeSpan.Zero));

            Assert.IsFalse(File.Exists(missing));
        }

        private static string GetPath(string query)
        {
            return query.Length == 0 || query[0] == '?' ? string.Concat("v2/cellar", query) : string.Concat("v2/cellar/", query);
        }

        private static string[] Identifiers(JsonElement element, string name = "items")
        {
            return element.GetProperty(name).EnumerateArray().Select(item => item.GetProperty("id").GetString()).ToArray();
        }

        private static SQLiteConnection OpenWriter(string path)
        {
            SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", path));
            connection.Open();

            return connection;
        }

        private static void Execute(string path, string sql)
        {
            using SQLiteConnection connection = OpenWriter(path);
            Execute(connection, sql);
        }

        private static void Execute(SQLiteConnection connection, string sql)
        {
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private void Save<T>(string identifier, string name, Action<T> initialize = null) where T : PloudObject
        {
            CellarFixture.Save(new Cellar(this.path), identifier, name, initialize);
        }

        private async Task<JsonElement> GetAsync(string query, string account = Account)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(query), account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
            Assert.IsTrue(response.Headers.CacheControl.NoStore);

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private async Task AssertErrorAsync(HttpStatusCode statusCode, string query, string error, string account = Account, string parameter = null)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(query), account);

            Assert.AreEqual(statusCode, response.StatusCode);
            string suffix = parameter == null ? string.Empty : $",\"parameter\":\"{parameter}\"";
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\"{suffix}}}", await response.Content.ReadAsStringAsync());
            Assert.IsTrue(response.Headers.CacheControl.NoStore);
        }
    }
}
