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
            "deviceIdentifier", "sid", "timestamp", "tp", "app", "appChoppe", "appsku", "sku", "apppid", "wineNumber", "notification", "remoteNotification",
            "presheet", "sheetState", "lid", "localTemplateIdentifier", "pid", "plocIdentifier", "wpid", "winePlocIdentifier", "spid",
            "sourcePlocIdentifier", "occolor", "ocColor", "fields", "originalPath", "sizeMode", "content", "data", "url", "cellar"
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
            CollectionAssert.IsSubsetOf(new[] { "id", "name", "createdAt", "updatedAt" }, names);
            Assert.IsFalse(names.Intersect(InternalProperties, StringComparer.OrdinalIgnoreCase).Any(), string.Join(", ", names));
        }

        [TestMethod]
        public async Task SummaryCountsObjects()
        {
            JsonElement summary = await this.GetAsync(string.Empty);

            Assert.AreEqual(3, summary.GetProperty("wines").GetInt32());
            Assert.AreEqual(2, summary.GetProperty("racks").GetInt32());
            Assert.AreEqual(2, summary.GetProperty("tastingNotes").GetInt32());
            Assert.AreEqual(new FileInfo(this.path).Length, summary.GetProperty("fileSize").GetInt64());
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
        [DataRow("wines?favorite=true", "w1")]
        [DataRow("wines?favorite=false", "w'3,w2")]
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
        [DataRow("wines?page=0", "invalid_page")]
        [DataRow("wines?page=-1", "invalid_page")]
        [DataRow("wines?page=1.5", "invalid_page")]
        [DataRow("wines?page=99999999999", "invalid_page")]
        [DataRow("wines?page=1&page=2", "invalid_page")]
        [DataRow("wines?pageSize=0", "invalid_page_size")]
        [DataRow("wines?pageSize=201", "invalid_page_size")]
        [DataRow("wines?pageSize=abc", "invalid_page_size")]
        [DataRow("wines?vintage=abc", "invalid_vintage")]
        [DataRow("wines?vintage=0", "invalid_vintage")]
        [DataRow("wines?favorite=1", "invalid_favorite")]
        [DataRow("wines?inStock=yes", "invalid_in_stock")]
        [DataRow("wines?country=", "invalid_country")]
        [DataRow("wines?q=a", "invalid_q")]
        [DataRow("wines?q=", "invalid_q")]
        [DataRow("wines?include=vendors", "invalid_include")]
        [DataRow("wines?include=", "invalid_include")]
        [DataRow("racks?include=rackItems", "unknown_parameter")]
        [DataRow("orders?q=margaux", "unknown_parameter")]
        [DataRow("rack-items?q=margaux", "unknown_parameter")]
        [DataRow("wines?limit=10", "unknown_parameter")]
        [DataRow("wines?cursor=abc", "unknown_parameter")]
        [DataRow("wines?Page=1", "unknown_parameter")]
        [DataRow("racks?wine=w1", "unknown_parameter")]
        [DataRow("wines?name=Margaux", "unknown_parameter")]
        [DataRow("wines/w1?include=orders", "unknown_parameter")]
        [DataRow("documents/png/content?download=1", "unknown_parameter")]
        [DataRow("?page=1", "unknown_parameter")]
        public async Task InvalidParametersAreRejected(string query, string error)
        {
            await this.AssertErrorAsync(HttpStatusCode.BadRequest, query, error);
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
            await this.AssertErrorAsync(HttpStatusCode.BadRequest, "wines?account=account", "unknown_parameter", OtherAccount);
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
            Assert.AreEqual("[{\"name\":\"Cabernet sauvignon\",\"percentage\":87},{\"name\":\"Merlot\",\"percentage\":12.5},{\"name\":\"Petit verdot\",\"percentage\":null}]", wine.GetProperty("grapes").GetRawText());
            Assert.AreEqual("[\"redMeat\",\"cheese\"]", wine.GetProperty("meals").GetRawText());
            Assert.AreEqual("automatic", wine.GetProperty("inventoryMode").GetString());
            Assert.AreEqual("{\"from\":2025,\"to\":2040}", wine.GetProperty("drinkPeriod").GetRawText());
            Assert.AreEqual(JsonValueKind.Null, wine.GetProperty("apogeePeriod").ValueKind);
            Assert.AreEqual(13.5, wine.GetProperty("degree").GetDouble());
            Assert.AreEqual("png", wine.GetProperty("image").GetProperty("id").GetString());
            Assert.AreEqual("2024-05-01T12:30:00Z", wine.GetProperty("createdAt").GetString());
            Assert.AreEqual(JsonValueKind.Null, wine.GetProperty("updatedAt").ValueKind);

            Assert.AreEqual("{\"id\":\"ri2\",\"rack\":{\"id\":\"rack-a\",\"name\":\"Mur\"},\"row\":2,\"column\":5}", wine.GetProperty("rackItems")[0].GetRawText());
            CollectionAssert.AreEqual(new[] { "ri2", "ri1" }, Identifiers(wine, "rackItems"));
            CollectionAssert.AreEqual(new[] { "o2", "o1" }, Identifiers(wine, "orders"));
            Assert.AreEqual("lockdown", wine.GetProperty("orders")[0].GetProperty("occasion").GetString());
            Assert.AreEqual(14.5, wine.GetProperty("orders")[1].GetProperty("unitPrice").GetDouble());
            Assert.AreEqual("Caviste", wine.GetProperty("orders")[1].GetProperty("vendor").GetProperty("name").GetString());
            Assert.AreEqual(92, wine.GetProperty("tastingNotes")[0].GetProperty("note").GetInt32());
        }

        [TestMethod]
        public async Task MissingValuesAreNull()
        {
            JsonElement wine = await this.GetAsync("wines/w2");

            Assert.AreEqual("{\"id\":\"gone\",\"name\":null}", wine.GetProperty("region").GetRawText());
            Assert.AreEqual("[{\"name\":\"Syrah\",\"percentage\":100}]", wine.GetProperty("grapes").GetRawText());
            Assert.AreEqual("manual", wine.GetProperty("inventoryMode").GetString());
            Assert.AreEqual(0, wine.GetProperty("rackItems").GetArrayLength());

            foreach (string name in new[] { "note", "degree", "estimatedPrice", "location", "image", "comments" })
            {
                Assert.AreEqual(JsonValueKind.Null, wine.GetProperty(name).ValueKind, name);
            }

            JsonElement order = await this.GetAsync("orders/o3");
            Assert.AreEqual(JsonValueKind.Null, order.GetProperty("date").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, order.GetProperty("occasion").ValueKind);

            JsonElement item = await this.GetAsync("rack-items/ri4");
            Assert.AreEqual(JsonValueKind.Null, item.GetProperty("wine").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, item.GetProperty("alignment").ValueKind);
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
            CollectionAssert.AreEqual(new[] { "o2", "o1" }, Identifiers(wineWithOrders, "orders"));
            CollectionAssert.AreEqual(new[] { "ri2", "ri1" }, Identifiers(wineWithOrders, "rackItems"));
            Assert.IsFalse(wineWithOrders.TryGetProperty("tastingNotes", out _));
        }

        [TestMethod]
        public async Task OtherModelsAreReadable()
        {
            JsonElement rack = await this.GetAsync("racks/rack-a");
            Assert.AreEqual("columnLettersRowNumbers", rack.GetProperty("legend").GetString());
            Assert.AreEqual("reverseRows", rack.GetProperty("naming").GetString());
            Assert.AreEqual(2, rack.GetProperty("columnLabelOffset").GetInt32());
            Assert.AreEqual("[{\"type\":\"row\",\"value\":2},{\"type\":\"column\",\"value\":3}]", rack.GetProperty("intervals").GetRawText());

            JsonElement notes = await this.GetAsync("tasting-notes/t1");
            Assert.AreEqual("professional", notes.GetProperty("source").GetString());
            Assert.AreEqual("superStar", notes.GetProperty("mood").GetString());
            Assert.AreEqual("#800000", notes.GetProperty("color").GetString());
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("tasting-notes/t2")).GetProperty("color").ValueKind);

            Assert.AreEqual("#997355", (await this.GetAsync("colors/8019")).GetProperty("hex").GetString());
            Assert.AreEqual(0.75, (await this.GetAsync("bottle-formats/7585")).GetProperty("volume").GetDouble());

            JsonElement document = await this.GetAsync("documents/svg");
            Assert.AreEqual("{\"type\":\"tasting-note\",\"id\":\"t1\",\"name\":\"Première note\"}", document.GetProperty("parent").GetRawText());
            Assert.AreEqual("image", document.GetProperty("type").GetString());
            Assert.AreEqual("{\"type\":null,\"id\":\"w1\",\"name\":null}", (await this.GetAsync("documents/empty")).GetProperty("parent").GetRawText());
        }

        [TestMethod]
        public async Task ContactDetailsAreOnlyInDetail()
        {
            JsonElement item = (await this.GetAsync("owners")).GetProperty("items")[0];
            JsonElement detail = await this.GetAsync("owners/owner");

            CollectionAssert.AreEquivalent(new[] { "id", "name", "country", "website", "createdAt", "updatedAt" }, item.EnumerateObject().Select(property => property.Name).ToArray());
            Assert.AreEqual("France", item.GetProperty("country").GetProperty("name").GetString());
            Assert.AreEqual("owner@example.com", detail.GetProperty("email").GetString());
            Assert.AreEqual("Margaux", detail.GetProperty("city").GetString());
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
        [DataRow("svg")]
        [DataRow("html")]
        public async Task OtherContentIsAnAttachment(string identifier)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath($"documents/{identifier}/content"), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual("application/octet-stream", response.Content.Headers.ContentType.ToString());
            Assert.AreEqual("attachment", response.Content.Headers.ContentDisposition.DispositionType);
            Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        }

        [TestMethod]
        public async Task MissingCellarIsNotFound()
        {
            await this.AssertErrorAsync(HttpStatusCode.NotFound, string.Empty, "cellar_not_found", "nobody");
            await this.AssertErrorAsync(HttpStatusCode.NotFound, "wines", "cellar_not_found", "nobody");
            Assert.IsFalse(File.Exists(this.server.GetCellarPath("nobody")));
        }

        [TestMethod]
        public async Task CorruptedCellarIsUnavailable()
        {
            File.WriteAllText(this.path, new string('x', 4096));

            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, "wines", "cellar_unavailable");
            await this.AssertErrorAsync(HttpStatusCode.ServiceUnavailable, string.Empty, "cellar_unavailable");
            Assert.IsTrue(this.server.Messages.Any(message => message.Contains("Cellar.Read()")));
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
        public async Task ReadingNeverChangesTheCellar()
        {
            byte[] content = File.ReadAllBytes(this.path);

            await this.GetAsync(string.Empty);
            await this.GetAsync("wines?q=margaux&include=orders,rackItems,tastingNotes");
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
            await this.AssertErrorAsync(HttpStatusCode.BadRequest, "orders?q=margaux", "unknown_parameter");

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
        [DataRow("POST", "v2/cellar/wines", HttpStatusCode.MethodNotAllowed)]
        [DataRow("DELETE", "v2/cellar/wines/w1", HttpStatusCode.MethodNotAllowed)]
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
        public async Task DataDirectoryIsSetAtStartup()
        {
            await using CellarTestServer defaultServer = new CellarTestServer();
            await defaultServer.StartAsync(true);
            string path = defaultServer.GetCellarPath(Path.Combine("data", Account));
            File.Copy(template, path);

            HttpResponseMessage response = await defaultServer.SendAsync(HttpMethod.Get, GetPath("wines"), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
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

        private async Task<JsonElement> GetAsync(string query, string account = Account)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(query), account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
            Assert.IsTrue(response.Headers.CacheControl.NoStore);

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private async Task AssertErrorAsync(HttpStatusCode statusCode, string query, string error, string account = Account)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, GetPath(query), account);

            Assert.AreEqual(statusCode, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\"}}", await response.Content.ReadAsStringAsync());
            Assert.IsTrue(response.Headers.CacheControl.NoStore);
        }
    }
}
