using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Data.SQLite;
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
    public class CellarIssuesTests
    {
        private const string Account = "account";

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-issues-", Guid.NewGuid(), ".co"));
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
        public async Task ResponseFormatIsStable()
        {
            Assert.AreEqual(
                "{\"items\":["
                    + "{\"code\":\"broken-reference\",\"severity\":\"error\",\"object\":{\"type\":\"wine\",\"id\":\"w\\u00273\",\"name\":\"bandol\"},\"details\":{\"field\":\"country\",\"id\":\"o\\u0027country\"}},"
                    + "{\"code\":\"broken-reference\",\"severity\":\"error\",\"object\":{\"type\":\"wine\",\"id\":\"w2\",\"name\":\"Étoile du Sud\",\"vintage\":2018,\"color\":{\"id\":\"8020\",\"name\":\"White\"}},\"details\":{\"field\":\"region\",\"id\":\"gone\"}},"
                    + "{\"code\":\"empty-document\",\"severity\":\"warning\",\"object\":{\"type\":\"document\",\"id\":\"empty\",\"name\":\"vide\"},\"details\":null},"
                    + "{\"code\":\"invalid-value\",\"severity\":\"warning\",\"object\":{\"type\":\"document\",\"id\":\"empty\",\"name\":\"vide\"},\"details\":{\"field\":\"parent.type\",\"value\":999}},"
                    + "{\"code\":\"outside-rack\",\"severity\":\"warning\",\"object\":{\"type\":\"rackItem\",\"id\":\"ri1\",\"name\":null},\"details\":{\"row\":0,\"column\":0,\"rows\":1,\"columns\":0}},"
                    + "{\"code\":\"stock-mismatch\",\"severity\":\"warning\",\"object\":{\"type\":\"wine\",\"id\":\"w1\",\"name\":\"Château Margaux\",\"vintage\":2018,\"color\":{\"id\":\"8019\",\"name\":\"Other\"}},\"details\":{\"actual\":6,\"expected\":5,\"purchases\":6,\"consumptions\":1,\"racked\":2}},"
                    + "{\"code\":\"empty-order\",\"severity\":\"info\",\"object\":{\"type\":\"order\",\"id\":\"o3\",\"name\":null},\"details\":null},"
                    + "{\"code\":\"unsupported-inventory-mode\",\"severity\":\"info\",\"object\":{\"type\":\"wine\",\"id\":\"w2\",\"name\":\"Étoile du Sud\",\"vintage\":2018,\"color\":{\"id\":\"8020\",\"name\":\"White\"}},\"details\":{\"inventoryMode\":\"manual\"}}"
                    + "],\"page\":1,\"pageSize\":50,\"totalItems\":8,\"totalPages\":1}",
                (await this.GetAsync(string.Empty)).GetRawText());
        }

        [TestMethod]
        [DataRow("bottles = 1", "invalid-stock", "{\"bottles\":1,\"racked\":2}")]
        [DataRow("bottles = -1", "invalid-stock", "{\"bottles\":-1,\"racked\":2}")]
        [DataRow("bottles = 9, inventorytype = 1", "stock-mismatch", "{\"actual\":9,\"expected\":5,\"purchases\":6,\"consumptions\":1,\"racked\":2}")]
        [DataRow("inventorytype = 7", "unsupported-inventory-mode", "{\"inventoryMode\":null}")]
        [DataRow("image = 'gone'", "missing-image", "{\"field\":\"image\",\"document\":\"gone\"}")]
        [DataRow("coverimage = 'gone'", "missing-image", "{\"field\":\"coverImage\",\"document\":\"gone\"}")]
        [DataRow("coverimage = 'empty'", "empty-image", "{\"field\":\"coverImage\",\"document\":\"empty\"}")]
        [DataRow("color = 'gone'", "broken-reference", "{\"field\":\"color\",\"id\":\"gone\"}")]
        [DataRow("classification = 'gone'", "broken-reference", "{\"field\":\"classification\",\"id\":\"gone\"}")]
        [DataRow("bottleformat = 'gone'", "broken-reference", "{\"field\":\"bottleFormat\",\"id\":\"gone\"}")]
        [DataRow("owner = 'gone'", "broken-reference", "{\"field\":\"owner\",\"id\":\"gone\"}")]
        [DataRow("appellation = 'gone'", "broken-reference", "{\"field\":\"appellation\",\"id\":\"gone\"}")]
        [DataRow("country = '2585'", "place-mismatch", "{\"field\":\"country\",\"actual\":\"2585\",\"expected\":\"2584\"}")]
        [DataRow("note = 101", "invalid-value", "{\"field\":\"note\",\"value\":101}")]
        [DataRow("vintage = -5", "invalid-value", "{\"field\":\"vintage\",\"value\":-5}")]
        [DataRow("estimateprice = -2.5", "invalid-value", "{\"field\":\"estimatePrice\",\"value\":-2.5}")]
        [DataRow("degree = 9e999", "unreadable-object", "{\"fields\":[\"degree\"]}")]
        [DataRow("latitude = 91", "invalid-value", "{\"field\":\"location.latitude\",\"value\":91}")]
        [DataRow("consumefrom = 2040, consumeto = 2025", "reversed-period", "{\"field\":\"drinkPeriod\",\"from\":2040,\"to\":2025}")]
        [DataRow("apogeefrom = 2040, apogeeto = 2025", "reversed-period", "{\"field\":\"apogee\",\"from\":2040,\"to\":2025}")]
        [DataRow("tempmin = 18.5, tempmax = 16", "reversed-period", "{\"field\":\"service\",\"from\":18.5,\"to\":16}")]
        [DataRow("bottles = 'abc'", "unreadable-object", "{\"fields\":[\"bottles\"]}")]
        [DataRow("bottles = x'00'", "unreadable-object", "{\"fields\":[\"bottles\"]}")]
        [DataRow("favorite = 'true'", "unreadable-object", "{\"fields\":[\"favorite\"]}")]
        [DataRow("food = 'abc'", "unreadable-object", "{\"fields\":[\"meals\"]}")]
        [DataRow("bottles = 3000000000", "unreadable-object", "{\"fields\":[\"bottles\"]}")]
        [DataRow("region = '2687', appellation = '2719'", "place-mismatch", "{\"field\":\"region\",\"actual\":\"2687\",\"expected\":\"2686\"}")]
        [DataRow("region = null", "missing-region", "{\"field\":\"region\",\"expected\":\"2686\"}")]
        [DataRow("region = '', appellation = 'gone'", "missing-region", "{\"field\":\"region\",\"expected\":null}")]
        [DataRow("country = null", "missing-country", "{\"field\":\"country\",\"expected\":\"2584\"}")]
        [DataRow("name = ''", "missing-name", "null")]
        [DataRow("comments = 'unreadable!'", "unreadable-object", "{\"fields\":[\"comments\"]}")]
        [DataRow("name = 'unreadable!', tags = 'unreadable!'", "unreadable-object", "{\"fields\":[\"tags\",\"name\"]}")]
        public async Task WineIssuesAreFound(string update, string code, string details)
        {
            this.Execute($"update wine set {update} where id = 'w1'");

            CollectionAssert.AreEqual(new[] { string.Concat("w1 ", details) }, await this.FindAsync($"code={code}&type=wine", "w1"));
        }

        [TestMethod]
        [DataRow("bottles = 5", "stock-mismatch,invalid-stock")]
        [DataRow("bottles = 'abc'", "stock-mismatch,invalid-stock")]
        [DataRow("bottles = 3000000000", "stock-mismatch,invalid-stock")]
        [DataRow("note = '', degree = ' '", "unreadable-object,invalid-value")]
        [DataRow("name = 'unreadable!'", "missing-name")]
        [DataRow("bottles = 9e999", "stock-mismatch,invalid-stock")]
        [DataRow("coverimage = 'svg'", "missing-image,empty-image,invalid-image")]
        [DataRow("coverimage = ''", "missing-image,empty-image,invalid-image")]
        [DataRow("region = null, country = null", "place-mismatch,broken-reference")]
        [DataRow("appellation = null", "missing-region,missing-country,place-mismatch")]
        [DataRow("appellation = null, region = null", "missing-region,missing-country,place-mismatch")]
        [DataRow("appellation = null, region = null, country = null", "missing-region,missing-country,place-mismatch")]
        [DataRow("consumefrom = 2040, consumeto = 0", "reversed-period")]
        [DataRow("note = 0, vintage = 0, degree = 0, estimateprice = 0", "invalid-value")]
        public async Task ValidWinesAreNotReported(string update, string codes)
        {
            this.Execute($"update wine set {update} where id = 'w1'");

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync($"code={codes}", "w1"));
        }

        [TestMethod]
        [DataRow("update document set type = 3, contenttype = 'application/pdf' where id = 'png'", "invalid-image", "w1", "{\"field\":\"image\",\"document\":\"png\"}")]
        [DataRow("update document set content = x'' where id = 'png'", "empty-image", "w1", "{\"field\":\"image\",\"document\":\"png\"}")]
        [DataRow("update document set parent = 'gone' where id = 'png'", "broken-reference", "png", "{\"field\":\"parent\",\"id\":\"gone\"}")]
        [DataRow("update document set parent = null where id = 'html'", "missing-parent", "html", "{\"field\":\"parent\"}")]
        [DataRow("update document set parent = '' where id = 'html'", "missing-parent", "html", "{\"field\":\"parent\"}")]
        [DataRow("update document set parent = 'gone', parenttype = 113 where id = 'html'", "broken-reference", "html", "{\"field\":\"parent\",\"id\":\"gone\"}")]
        [DataRow("update document set parent = null, parenttype = 113 where id = 'html'", "missing-parent", "html", "{\"field\":\"parent\"}")]
        [DataRow("update document set parent = 'o1', parenttype = 113 where id = 'html'; delete from io where id = 'o1'", "broken-reference", "html", "{\"field\":\"parent\",\"id\":\"o1\"}")]
        [DataRow("update document set parent = 'gone', parenttype = 0 where id = 'html'", "broken-reference", "html", "{\"field\":\"parent\",\"id\":\"gone\"}")]
        [DataRow("update document set parent = 'gone', parenttype = 999 where id = 'html'", "broken-reference", "html", "{\"field\":\"parent\",\"id\":\"gone\"}")]
        [DataRow("update tastingnotes set image = 'gone' where id = 't1'", "missing-image", "t1", "{\"field\":\"image\",\"document\":\"gone\"}")]
        [DataRow("update tastingnotes set wine = 'gone' where id = 't1'", "broken-reference", "t1", "{\"field\":\"wine\",\"id\":\"gone\"}")]
        [DataRow("update tastingnotes set note = 200 where id = 't1'", "invalid-value", "t1", "{\"field\":\"note\",\"value\":200}")]
        [DataRow("update io set wine = 'gone' where id = 'o1'", "broken-reference", "o1", "{\"field\":\"wine\",\"id\":\"gone\"}")]
        [DataRow("update io set wine = null where id = 'o1'", "missing-parent", "o1", "{\"field\":\"wine\"}")]
        [DataRow("update io set vendor = 'gone' where id = 'o1'", "broken-reference", "o1", "{\"field\":\"vendor\",\"id\":\"gone\"}")]
        [DataRow("update io set unitprice = -1 where id = 'o1'", "invalid-value", "o1", "{\"field\":\"unitPrice\",\"value\":-1}")]
        [DataRow("update io set currency = 'euro' where id = 'o1'", "invalid-value", "o1", "{\"field\":\"currency\",\"value\":\"euro\"}")]
        [DataRow("update rackitem set rack = 'gone' where id = 'ri2'", "broken-reference", "ri2", "{\"field\":\"rack\",\"id\":\"gone\"}")]
        [DataRow("update rackitem set rack = null where id = 'ri2'", "missing-parent", "ri2", "{\"field\":\"rack\"}")]
        [DataRow("update rackitem set wine = 'gone' where id = 'ri2'", "broken-reference", "ri2", "{\"field\":\"wine\",\"id\":\"gone\"}")]
        [DataRow("update rackitem set [column] = 6 where id = 'ri2'", "outside-rack", "ri2", "{\"row\":2,\"column\":6,\"rows\":4,\"columns\":6}")]
        [DataRow("update rack set columns = -2 where id = 'rack-a'", "invalid-value", "rack-a", "{\"field\":\"columns\",\"value\":-2}")]
        [DataRow("update io set [in] = 100001 where id = 'o1'", "invalid-value", "o1", "{\"field\":\"purchases\",\"value\":100001}")]
        [DataRow("update io set out = -1 where id = 'o1'", "invalid-value", "o1", "{\"field\":\"consumptions\",\"value\":-1}")]
        [DataRow("update io set [in] = 0 where id = 'o1'", "empty-order", "o1", "null")]
        [DataRow("update tastingnotes set vintage = 10000 where id = 't1'", "invalid-value", "t1", "{\"field\":\"vintage\",\"value\":10000}")]
        [DataRow("update tastingnotes set longitude = -181 where id = 't1'", "invalid-value", "t1", "{\"field\":\"location.longitude\",\"value\":-181}")]
        [DataRow("update rack set rows = -2 where id = 'rack-a'", "invalid-value", "rack-a", "{\"field\":\"rows\",\"value\":-2}")]
        [DataRow("update region set parent = null where id = '2686'", "missing-country", "2686", "{\"field\":\"country\"}")]
        [DataRow("update region set parent = 'gone' where id = '2686'", "broken-reference", "2686", "{\"field\":\"country\",\"id\":\"gone\"}")]
        [DataRow("update appellation set parent = '' where id = '2719'", "missing-region", "2719", "{\"field\":\"region\"}")]
        [DataRow("update appellation set parent = 'gone' where id = '2719'", "broken-reference", "2719", "{\"field\":\"region\",\"id\":\"gone\"}")]
        [DataRow("update rack set comments = 'unreadable!' where id = 'rack-a'", "unreadable-object", "rack-a", "{\"fields\":[\"comments\"]}")]
        public async Task OtherIssuesAreFound(string sql, string code, string identifier, string details)
        {
            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync($"code={code}", identifier));

            this.Execute(sql);

            CollectionAssert.AreEqual(new[] { string.Concat(identifier, " ", details) }, await this.FindAsync($"code={code}", identifier));
        }

        [TestMethod]
        [DataRow("vintage = 0", "{\"type\":\"wine\",\"id\":\"w1\",\"name\":\"Château Margaux\",\"color\":{\"id\":\"8019\",\"name\":\"Other\"}}")]
        [DataRow("color = ''", "{\"type\":\"wine\",\"id\":\"w1\",\"name\":\"Château Margaux\",\"vintage\":2018}")]
        [DataRow("color = ' '", "{\"type\":\"wine\",\"id\":\"w1\",\"name\":\"Château Margaux\",\"vintage\":2018}")]
        [DataRow("color = 'gone'", "{\"type\":\"wine\",\"id\":\"w1\",\"name\":\"Château Margaux\",\"vintage\":2018,\"color\":{\"id\":\"gone\",\"name\":null}}")]
        public async Task WineIsDescribed(string update, string expected)
        {
            this.Execute($"update wine set {update} where id = 'w1'");

            Assert.AreEqual(expected, (await this.GetAsync("code=stock-mismatch")).GetProperty("items")[0].GetProperty("object").GetRawText());
        }

        [TestMethod]
        public async Task StockWithoutMovementIsKept()
        {
            this.Save<Wine>("legacy", "Ancien", wine => wine.Bottles = 9);

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync(string.Empty, "legacy"));

            this.Execute("update wine set bottles = -1 where id = 'legacy'");

            CollectionAssert.AreEqual(new[] { "legacy {\"bottles\":-1,\"racked\":0}" }, await this.FindAsync(string.Empty, "legacy"));
        }

        [TestMethod]
        public async Task RackedBottlesExplainTheStock()
        {
            this.Execute("update io set out = 5 where id = 'o2'; update wine set bottles = 2 where id = 'w1'");

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=stock-mismatch,invalid-stock", "w1"));
        }

        [TestMethod]
        public async Task RackWritesAreConsistentWithTheChecks()
        {
            this.Execute("update io set [in] = 3 where id = 'o1'; update wine set bottles = 2 where id = 'w1'");
            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=stock-mismatch,invalid-stock", "w1"));

            await this.PatchRackItemAsync("ri4", "\"wine\": \"w1\"");
            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=stock-mismatch,invalid-stock", "w1"));

            await this.PatchRackItemAsync("ri4", "\"wine\": null");
            CollectionAssert.AreEqual(new[] { "w1 {\"actual\":3,\"expected\":2,\"purchases\":3,\"consumptions\":1,\"racked\":2}" }, await this.FindAsync("code=stock-mismatch,invalid-stock", "w1"));

            await this.PatchRackItemAsync("ri2", "\"wine\": null, \"order\": {}");
            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=stock-mismatch,invalid-stock", "w1"));
        }

        [TestMethod]
        public async Task UnreadableQuantityHidesTheMismatch()
        {
            this.Execute("update io set [in] = 9e999 where id = 'o1'");

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=stock-mismatch", "w1"));
            CollectionAssert.AreEqual(new[] { "o1 {\"fields\":[\"purchases\"]}" }, await this.FindAsync("code=unreadable-object", "o1"));
        }

        [TestMethod]
        public async Task MovementsWithoutInitialPurchaseAreExplained()
        {
            this.Save<Wine>("legacy", "Ancien", wine => wine.Bottles = 8);
            this.Save<Order>("out", null, order =>
            {
                order.Wine = "legacy";
                order.Consumptions = 1;
            });

            CollectionAssert.AreEqual(new[] { "legacy {\"actual\":8,\"expected\":0,\"purchases\":0,\"consumptions\":1,\"racked\":0}" }, await this.FindAsync(string.Empty, "legacy"));
        }

        [TestMethod]
        public async Task UnreadableParameterIsFound()
        {
            this.Save<GlobalParameter>("currency", "ploc.currency", parameter => parameter.Value = "EUR");
            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("type=globalParameter"));

            this.Execute("update globalparameter set name = 'unreadable!' where id = 'currency'");
            HttpResponseMessage summary = await this.server.SendAsync(HttpMethod.Get, "v2/cellar", Account);

            Assert.AreEqual(HttpStatusCode.ServiceUnavailable, summary.StatusCode);
            CollectionAssert.AreEqual(new[] { "currency {\"fields\":[\"name\"]}" }, await this.FindAsync("code=unreadable-object&type=globalParameter"));
        }

        [TestMethod]
        public async Task ContactCountriesAreChecked()
        {
            this.Save<Owner>("lost-owner", "Domaine", owner => owner.Country = "gone");
            this.Save<Vendor>("lost-vendor", "Caviste", vendor => vendor.Country = "gone");

            CollectionAssert.AreEqual(new[] { "lost-owner {\"field\":\"country\",\"id\":\"gone\"}", "lost-vendor {\"field\":\"country\",\"id\":\"gone\"}" }, await this.FindAsync("type=owner,vendor&code=broken-reference"));
        }

        [TestMethod]
        [DataRow("", "ri2,ri5")]
        [DataRow("update rackitem set wine = null where id = 'ri5'", "")]
        [DataRow("update rackitem set [column] = 4 where id = 'ri5'", "")]
        [DataRow("update rackitem set type = (select type from rackitem where id = 'box') where id in ('ri2', 'ri5')", "")]
        [DataRow("update rackitem set type = (select type from rackitem where id = 'box') where id = 'ri5'", "")]
        public async Task DuplicatePositionsAreFound(string sql, string expected)
        {
            this.Save<RackItem>("box", null, item => item.Type = RackItemType.Box);
            this.Save<RackItem>("ri5", null, item =>
            {
                item.Rack = "rack-a";
                item.Wine = "w2";
                item.Row = 2;
                item.Column = 5;
            });

            if (sql.Length > 0)
            {
                this.Execute(sql);
            }

            string[] issues = await this.FindAsync("code=duplicate-position");

            Assert.AreEqual(expected, string.Join(",", issues.Select(issue => issue.Split(' ')[0])));
            Assert.IsTrue(expected.Length == 0 || issues[0] == "ri2 {\"row\":2,\"column\":5,\"ids\":[\"ri5\"]}");
        }

        [TestMethod]
        public async Task MissingCellarIsNotFound()
        {
            File.Delete(this.path);

            Assert.AreEqual(HttpStatusCode.NotFound, (await this.server.SendAsync(HttpMethod.Get, "v2/cellar/issues", Account)).StatusCode);
        }

        [TestMethod]
        public async Task TokenIsRequired()
        {
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.server.SendAsync(HttpMethod.Get, "v2/cellar/issues", null)).StatusCode);
        }

        [TestMethod]
        public async Task UnreadableTextIsNotLogged()
        {
            this.Execute("update wine set name = 'unreadable!' where id = 'w1'");

            JsonElement issue = (await this.GetAsync("code=unreadable-object")).GetProperty("items")[0];

            Assert.AreEqual(JsonValueKind.Null, issue.GetProperty("object").GetProperty("name").ValueKind);
            Assert.IsFalse(issue.GetRawText().Contains("unreadable!"));
            Assert.IsFalse(this.server.Messages.Any(message => message.Contains("unreadable!") || message.Contains("bandol")));
        }

        [TestMethod]
        public async Task DeletedObjectsAreFound()
        {
            this.Execute("insert into ploud (id, sid, type, tp) values ('w1', 'device', 100, 1), ('t1', 'device', 100, 1), ('w2', 'device', 9999, 1), (null, 'device', 100, 1), ('gone', 'device', 100, 1)");

            CollectionAssert.AreEqual(new[] { "w1 null" }, await this.FindAsync("code=deleted-object"));
        }

        [TestMethod]
        public async Task IdentifiersDifferingByCaseAreFound()
        {
            this.Save<Wine>("W1", "Double");
            this.Save<Vendor>("W2", "Autre type");

            CollectionAssert.AreEquivalent(new[] { "w1 {\"ids\":[\"W1\"]}", "W1 {\"ids\":[\"w1\"]}" }, await this.FindAsync("code=ambiguous-identifier"));
        }

        [TestMethod]
        public async Task TimestampToleratesOneDay()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            long hour = (long)TimeSpan.FromHours(1).TotalMilliseconds;
            this.Execute($"update wine set tp = {now + 23 * hour} where id = 'w1'; update wine set tp = {now + 25 * hour} where id = 'w2'");

            CollectionAssert.AreEqual(new[] { $"w2 {{\"timestamp\":{now + 25 * hour}}}" }, await this.FindAsync("code=future-timestamp"));
        }

        [TestMethod]
        public async Task OnlyPersonalObjectsAreUnused()
        {
            this.Save<Region>("used-region", "Utilisée", region => region.Country = CellarFixture.France);
            this.Save<Appellation>("used-appellation", "Utilisée", appellation => appellation.Region = "used-region");
            this.Save<Wine>("w4", "Vin", wine => wine.Appellation = "used-appellation");
            this.Save<Region>("free-region", "Libre", region => region.Country = CellarFixture.France);
            this.Save<Appellation>("free-appellation", "Libre", appellation => appellation.Region = "free-region");
            this.Save<Vendor>("free-vendor", "Libre");

            CollectionAssert.AreEqual(new[] { "free-appellation null", "free-region null", "free-vendor null" }, await this.FindAsync("code=unused"));
        }

        [TestMethod]
        public async Task DocumentsOfOrdersAreNotReported()
        {
            this.Execute("update document set parent = 'o1', parenttype = 113 where id = 'html'");

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync(string.Empty, "html"));
        }

        [TestMethod]
        [DataRow("update document set type = 12, parent = null where id = 'html'")]
        [DataRow("update document set parenttype = 0 where id = 'html'")]
        [DataRow("update document set parenttype = 'abc' where id = 'html'")]
        [DataRow("update document set parent = null where id = 'html'; update wine set image = 'html' where id = 'w1'")]
        [DataRow("update document set parent = null where id = 'html'; update wine set coverimage = 'html' where id = 'w1'")]
        [DataRow("update document set parent = null where id = 'html'; update tastingnotes set image = 'html' where id = 't1'")]
        public async Task DocumentsMayHaveNoParent(string sql)
        {
            this.Execute(sql);

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=missing-parent,broken-reference", "html"));
        }

        [TestMethod]
        public async Task FoldersMayBeEmpty()
        {
            this.Execute("update document set type = 12 where id = 'empty'");

            CollectionAssert.AreEqual(Array.Empty<string>(), await this.FindAsync("code=empty-document"));
        }

        [TestMethod]
        [DataRow("severity=error", 2)]
        [DataRow("severity=error,info", 4)]
        [DataRow("type=wine", 4)]
        [DataRow("type=wine,document", 6)]
        [DataRow("type=vendor", 0)]
        [DataRow("code=stock-mismatch,outside-rack", 2)]
        [DataRow("code=stock-mismatch&type=rackItem", 0)]
        public async Task FiltersAreApplied(string query, int count)
        {
            Assert.AreEqual(count, (await this.GetAsync(query)).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        [DataRow("page=1&pageSize=5", 5)]
        [DataRow("page=2&pageSize=5", 3)]
        [DataRow("page=3&pageSize=5", 0)]
        [DataRow("page=2147483647&pageSize=5", 0)]
        public async Task PagesAreComplete(string query, int count)
        {
            JsonElement page = await this.GetAsync(query);

            Assert.AreEqual(count, page.GetProperty("items").GetArrayLength());
            Assert.AreEqual(8, page.GetProperty("totalItems").GetInt32());
            Assert.AreEqual(2, page.GetProperty("totalPages").GetInt32());
        }

        [TestMethod]
        [DataRow("code=unknown", "invalid_parameter", "code")]
        [DataRow("code=", "invalid_parameter", "code")]
        [DataRow("code=unused&code=unused", "invalid_parameter", "code")]
        [DataRow("type=wines", "invalid_parameter", "type")]
        [DataRow("severity=fatal", "invalid_parameter", "severity")]
        [DataRow("page=0", "invalid_parameter", "page")]
        [DataRow("pageSize=201", "invalid_parameter", "pageSize")]
        [DataRow("q=margaux", "unknown_parameter", "q")]
        public async Task InvalidParametersAreRefused(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/issues?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task OldSchemaIsStillReadable()
        {
            this.Execute("alter table wine drop column coverimage; alter table rackitem drop column tags");

            Assert.AreEqual(8, (await this.GetAsync(string.Empty)).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task CellarIsNotModified()
        {
            byte[] before = File.ReadAllBytes(this.path);
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, "v2/cellar/issues", Account);

            Assert.IsTrue(response.Headers.CacheControl.NoStore);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(this.path));
        }

        private async Task PatchRackItemAsync(string identifier, string fields)
        {
            HttpResponseMessage item = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/rack-items/", identifier), Account);
            long timestamp = (await item.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("timestamp").GetInt64();
            using StringContent content = new StringContent($"{{ \"timestamp\": {timestamp}, {fields} }}", Encoding.UTF8, "application/json");
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Patch, string.Concat("v2/cellar/rack-items/", identifier), Account, PloudAccess.Write, content: content);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        }

        private async Task<string[]> FindAsync(string query, string identifier = null)
        {
            return (await this.GetAsync(string.Concat("pageSize=200&", query))).GetProperty("items").EnumerateArray()
                .Where(item => identifier == null || item.GetProperty("object").GetProperty("id").GetString() == identifier)
                .Select(item => string.Concat(item.GetProperty("object").GetProperty("id").GetString(), " ", item.GetProperty("details").GetRawText()))
                .ToArray();
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/issues?", query), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private void Save<T>(string identifier, string name, Action<T> initialize = null) where T : PloudObject
        {
            CellarFixture.Save(new Cellar(this.path), identifier, name, initialize);
        }

        private void Execute(string sql)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
    }
}
