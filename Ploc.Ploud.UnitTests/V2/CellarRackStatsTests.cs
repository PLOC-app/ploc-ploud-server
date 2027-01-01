using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Library;
using System;
using System.Data.SQLite;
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
    public class CellarRackStatsTests
    {
        private const string Account = "account";

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-rack-stats-", Guid.NewGuid(), ".co"));
            CellarFixture.Create(template);
            ICellar cellar = new Cellar(template);
            CellarFixture.Save<Wine>(cellar, "tagged", "Tagged", wine =>
            {
                wine.Tags = "Offrir, noël";
                wine.Meals = Meals.Game;
                wine.DrinkPeriodFrom = 2026;
                wine.DrinkPeriodTo = 2030;
            });
            SaveRack(cellar, "rack-c", "Cave", 2, 3);
            SaveRack(cellar, "rack-d", "Vide", 2, 2);
            SaveItem(cellar, "c1", "rack-c", "w1", 0, 0, "Garde, haut");
            SaveItem(cellar, "c2", "rack-c", "w1", 0, 1, "garde");
            SaveItem(cellar, "c3", "rack-c", null, 0, 2, "garde");
            SaveItem(cellar, "c4", "rack-c", "w2", 1, 0, null);
            SaveItem(cellar, "c5", "rack-c", "w2", 1, 0, null);
            SaveItem(cellar, "c6", "rack-c", "w1", 5, 5, null);
            SaveItem(cellar, "orphan", "gone", "w1", 0, 0, null);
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
                "{\"groupBy\":[\"rack\"],\"overlapping\":false,\"timeZone\":\"UTC\",\"phaseYear\":2030,"
                    + "\"total\":{\"wines\":3,\"occupied\":9,\"capacity\":34,\"free\":29},\"groupCount\":5,\"groups\":["
                    + "{\"rack\":{\"id\":\"rack-c\",\"name\":\"Cave\"},\"wines\":2,\"occupied\":5,\"capacity\":6,\"free\":3},"
                    + "{\"rack\":{\"id\":\"rack-a\",\"name\":\"Mur\"},\"wines\":2,\"occupied\":2,\"capacity\":24,\"free\":22},"
                    + "{\"rack\":{\"id\":\"rack-b\",\"name\":\"Armoire\"},\"wines\":1,\"occupied\":1,\"capacity\":0,\"free\":0},"
                    + "{\"rack\":{\"id\":\"gone\",\"name\":null},\"wines\":1,\"occupied\":1,\"capacity\":0,\"free\":0},"
                    + "{\"rack\":{\"id\":\"rack-d\",\"name\":\"Vide\"},\"wines\":0,\"occupied\":0,\"capacity\":4,\"free\":4}]}",
                (await this.GetAsync("?groupBy=rack&phaseYear=2030")).GetRawText());
        }

        [TestMethod]
        [DataRow("?rack=rack-c", 2, 5, 6, 3)]
        [DataRow("?rack=rack-a,rack-d", 2, 2, 28, 26)]
        [DataRow("?rack=gone", 1, 1, 0, 0)]
        [DataRow("?rack=unknown", 0, 0, 0, 0)]
        [DataRow("?rackItemTag=GARDE", 1, 2, 3, 1)]
        [DataRow("?rackItemTag=garde,haut", 1, 2, 3, 1)]
        [DataRow("?rackItemTag=none", 3, 7, 31, 28)]
        [DataRow("?rackItemTag=none&rack=rack-c", 2, 3, 3, 2)]
        [DataRow("?wine=w1", 1, 6, null, null)]
        [DataRow("?grape=syrah", 1, 2, null, null)]
        [DataRow("?grape=merlot&rack=rack-c", 1, 3, null, null)]
        [DataRow("?isFavorite=true&rackItemTag=garde", 1, 2, null, null)]
        public async Task FiltersAreApplied(string query, int wines, int occupied, int? capacity, int? free)
        {
            AssertMeasures((await this.GetAsync(query)).GetProperty("total"), wines, occupied, capacity, free);
        }

        [TestMethod]
        [DataRow("?groupBy=rack&sort=free", "rack", "rack-a|rack-d|rack-c|rack-b|gone")]
        [DataRow("?groupBy=rack&sort=capacity&limit=1", "rack", "rack-a")]
        [DataRow("?groupBy=rack,rackItemTag&rack=rack-c", "rackItemTag", "garde|haut|")]
        [DataRow("?groupBy=rack&wine=w2", "rack", "rack-c")]
        [DataRow("?groupBy=rackItemTag&rackItemTag=garde", "rackItemTag", "garde")]
        [DataRow("?groupBy=wine", "wine", "w1|w2|w'3")]
        [DataRow("?groupBy=wine&rack=rack-d", "wine", "")]
        public async Task GroupsAreOrdered(string query, string axis, string expected)
        {
            string[] keys = (await this.GetAsync(query)).GetProperty("groups").EnumerateArray()
                .Select(group => group.GetProperty(axis))
                .Select(key => key.ValueKind == JsonValueKind.Object ? key.GetProperty("id").GetString() : key.ToString())
                .ToArray();

            Assert.AreEqual(expected, string.Join("|", keys));
        }

        [TestMethod]
        public async Task RackItemTagsAreCountedInEachGroup()
        {
            JsonElement stats = await this.GetAsync("?groupBy=rackItemTag");
            JsonElement[] groups = stats.GetProperty("groups").EnumerateArray().ToArray();

            Assert.IsTrue(stats.GetProperty("overlapping").GetBoolean());
            Assert.AreEqual(3, groups.Length);
            AssertMeasures(groups[0], 1, 2, 3, 1);
            AssertMeasures(groups[1], 1, 1, 1, 0);
            AssertMeasures(groups[2], 3, 7, 31, 28);
        }

        [TestMethod]
        [DataRow("rack")]
        [DataRow("rack,color")]
        [DataRow("phase")]
        [DataRow("region")]
        public async Task GroupsAddUpToTheTotal(string groupBy)
        {
            JsonElement stats = await this.GetAsync(string.Concat("?groupBy=", groupBy));

            foreach (string measure in new[] { "occupied", "capacity", "free" })
            {
                Assert.AreEqual(GetNumber(stats.GetProperty("total"), measure) ?? 0, stats.GetProperty("groups").EnumerateArray().Sum(group => GetNumber(group, measure) ?? 0), measure);
            }

            Assert.AreEqual(9, GetNumber(stats.GetProperty("total"), "occupied"));
        }

        [TestMethod]
        [DataRow("rackItemTag")]
        [DataRow("wine")]
        public async Task EveryGroupCanBeListed(string axis)
        {
            foreach (JsonElement group in (await this.GetAsync(string.Concat("?isFavorite=true,false&groupBy=", axis))).GetProperty("groups").EnumerateArray())
            {
                JsonElement key = group.GetProperty(axis);
                string value = key.ValueKind switch
                {
                    JsonValueKind.Null => "none",
                    JsonValueKind.Object => key.GetProperty("id").GetString(),
                    _ => key.ToString()
                };
                string filter = string.Concat(axis, "=", Uri.EscapeDataString(value));

                Assert.AreEqual(group.GetProperty("occupied").GetInt32(), (await this.GetItemsAsync(string.Concat(filter, "&isFavorite=true,false"))).Length, filter);
            }
        }

        [TestMethod]
        [DataRow("rack=rack-c&rackItemTag=garde", "c1|c2|c3")]
        [DataRow("rack=rack-c&rackItemTag=garde&wine=w1", "c1|c2")]
        [DataRow("rack=rack-d", "")]
        [DataRow("rack=gone,rack-b", "orphan|ri1")]
        [DataRow("grape=syrah", "c4|c5")]
        public async Task ListAcceptsTheSameFilters(string query, string expected)
        {
            Assert.AreEqual(expected, string.Join("|", await this.GetItemsAsync(query)));
        }

        [TestMethod]
        [DataRow("limit=1", "unknown_parameter", "limit")]
        [DataRow("sort=x", "unknown_parameter", "sort")]
        [DataRow("groupBy=wine", "unknown_parameter", "groupBy")]
        [DataRow("rackItemTag=", "invalid_parameter", "rackItemTag")]
        [DataRow("from=2025-01-01", "unknown_parameter", "from")]
        public async Task ListRefusesInvalidParameters(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/rack-items?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        [DataRow("?groupBy=tag&rack=rack-c", "tag", "noël|Offrir|")]
        [DataRow("?groupBy=rack,tag&tag=offrir", "rack", "rack-c")]
        [DataRow("?groupBy=rack&meal=game", "rack", "rack-c")]
        [DataRow("?groupBy=meal&rack=rack-c&tag=noel", "meal", "game")]
        [DataRow("?groupBy=phase&wine=tagged&phaseYear=2025", "phase", "tooYoung")]
        [DataRow("?groupBy=phase&wine=tagged&phaseYear=2031", "phase", "past")]
        public async Task WineAxesFollowTheRack(string query, string axis, string expected)
        {
            SaveItem(new Cellar(this.path), "tagged", "rack-c", "tagged", 1, 1, null);

            await this.GroupsAreOrdered(query, axis, expected);
        }

        [TestMethod]
        public async Task OccupiedItemHidesTheEmptyItemOfTheSameSlot()
        {
            ICellar cellar = new Cellar(this.path);
            SaveItem(cellar, "a-empty", "rack-d", null, 0, 0, null);
            SaveItem(cellar, "b-full", "rack-d", "w1", 0, 0, null);

            AssertMeasures((await this.GetAsync("?rack=rack-d")).GetProperty("total"), 1, 1, 4, 3);
        }

        [TestMethod]
        public async Task FullRackHasNoUntaggedSlots()
        {
            ICellar cellar = new Cellar(this.path);
            SaveRack(cellar, "full", "Plein", 1, 1);
            SaveItem(cellar, "full", "full", "w1", 0, 0, "seul");

            await this.GroupsAreOrdered("?groupBy=rackItemTag&rack=full", "rackItemTag", "seul");
        }

        [TestMethod]
        public async Task RackWithoutSizeIsStillListed()
        {
            SaveRack(new Cellar(this.path), "flat", "Plat", 0, 0);

            await this.GroupsAreOrdered("?groupBy=rack&rack=flat", "rack", "flat");
        }

        [TestMethod]
        [DataRow(-1, 0)]
        [DataRow(0, -1)]
        [DataRow(2, 0)]
        [DataRow(0, 2)]
        public async Task ItemsOutsideTheRackDoNotFillIt(int row, int column)
        {
            SaveItem(new Cellar(this.path), "outside", "rack-d", "w1", row, column, null);

            AssertMeasures((await this.GetAsync("?rack=rack-d")).GetProperty("total"), 1, 1, 4, 4);
        }

        [TestMethod]
        [DataRow("groupBy=color&sort=free", "invalid_parameter", "sort")]
        [DataRow("sort=capacity&groupBy=rack&wine=w1", "invalid_parameter", "sort")]
        [DataRow("groupBy=rackItemTag,tag", "invalid_parameter", "groupBy")]
        [DataRow("rackItemTag=", "invalid_parameter", "rackItemTag")]
        [DataRow("inStock=true", "unknown_parameter", "inStock")]
        [DataRow("from=2025-01-01", "unknown_parameter", "from")]
        [DataRow("shape=round", "unknown_parameter", "shape")]
        public async Task InvalidParametersAreRefused(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/stats/racks?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task CellarWithoutRacksHasEmptyStats()
        {
            this.Execute("delete from rack; delete from rackitem");

            JsonElement stats = await this.GetAsync("?groupBy=rack");

            AssertMeasures(stats.GetProperty("total"), 0, 0, 0, 0);
            Assert.AreEqual(0, stats.GetProperty("groups").GetArrayLength());
        }

        [TestMethod]
        public async Task InvalidSizesNeverGiveNegativeNumbers()
        {
            this.Execute("update rack set rows = -2, columns = 3 where id = 'rack-a'; update rack set rows = 2000000000, columns = 2 where id = 'rack-d'");

            AssertMeasures((await this.GetAsync("?rack=rack-a")).GetProperty("total"), 2, 2, 0, 0);
            Assert.AreEqual(4000000000d, GetNumber((await this.GetAsync("?rack=rack-d")).GetProperty("total"), "free"));
        }

        [TestMethod]
        public async Task OldSchemaIsStillReadable()
        {
            this.Execute("alter table rackitem drop column tags");

            Assert.AreEqual(1, (await this.GetAsync("?groupBy=rackItemTag")).GetProperty("groupCount").GetInt32());
        }

        private static void SaveRack(ICellar cellar, string identifier, string name, int rows, int columns)
        {
            CellarFixture.Save<Rack>(cellar, identifier, name, rack =>
            {
                rack.Rows = rows;
                rack.Columns = columns;
            });
        }

        private static void SaveItem(ICellar cellar, string identifier, string rack, string wine, int row, int column, string tags)
        {
            CellarFixture.Save<RackItem>(cellar, identifier, null, rackItem =>
            {
                rackItem.Rack = rack;
                rackItem.Wine = wine;
                rackItem.Row = row;
                rackItem.Column = column;
                rackItem.Tags = tags;
            });
        }

        private static void AssertMeasures(JsonElement measures, int wines, int occupied, int? capacity, int? free)
        {
            Assert.AreEqual(
                (wines, occupied, capacity, free),
                ((double)GetNumber(measures, "wines"), (double)GetNumber(measures, "occupied"), GetNumber(measures, "capacity"), GetNumber(measures, "free")));
        }

        private static double? GetNumber(JsonElement measures, string name)
        {
            JsonElement value = measures.GetProperty(name);

            return value.ValueKind == JsonValueKind.Null ? null : value.GetDouble();
        }

        private async Task<string[]> GetItemsAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/rack-items?", query), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetString()).ToArray();
        }

        private void Execute(string sql)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/stats/racks", query), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }
}
