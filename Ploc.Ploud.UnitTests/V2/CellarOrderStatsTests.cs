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
    public class CellarOrderStatsTests
    {
        private const string Account = "account";

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-order-stats-", Guid.NewGuid(), ".co"));
            CellarFixture.Create(template);
            ICellar cellar = new Cellar(template);
            CellarFixture.Save<Vendor>(cellar, "domain", "Domaine");
            CellarFixture.Save<Wine>(cellar, "aged", "Garde", wine =>
            {
                wine.Color = "8024";
                wine.Grapes = "Merlot, Syrah";
                wine.DrinkPeriodFrom = 2024;
                wine.DrinkPeriodTo = 2025;
            });
            Save(cellar, "in-eur", "aged", new DateTime(2025, 1, 10, 12, 0, 0, DateTimeKind.Utc), 12, 0, 10.125f, " eur ", "vendor");
            Save(cellar, "in-chf", "aged", new DateTime(2025, 2, 10, 12, 0, 0, DateTimeKind.Utc), 6, 0, 40, "CHF", "domain");
            Save(cellar, "in-none", "w1", new DateTime(2025, 2, 11, 12, 0, 0, DateTimeKind.Utc), 3, 0, 5, null, "domain");
            Save(cellar, "in-unpriced", "w1", new DateTime(2025, 2, 12, 12, 0, 0, DateTimeKind.Utc), 2, 0, 0, "EUR", "domain");
            Save(cellar, "mixed", "aged", new DateTime(2025, 3, 1, 12, 0, 0, DateTimeKind.Utc), 1, 4, 20, "EUR", "vendor", OccasionType.Gift);
            Save(cellar, "new-year", "aged", new DateTime(2023, 12, 31, 23, 30, 0, DateTimeKind.Utc), 0, 1, 0, null, null, OccasionType.Party);
            Save(cellar, "undated", "aged", DateTime.UnixEpoch, 0, 2, 0, null, null, OccasionType.Party);
            Save(cellar, "orphan", "deleted", new DateTime(2025, 4, 1, 12, 0, 0, DateTimeKind.Utc), 0, 1, 0, null, null, OccasionType.Enjoy);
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
                "{\"groupBy\":[\"vendor\"],\"overlapping\":false,\"timeZone\":\"UTC\","
                    + "\"total\":{\"orders\":5,\"purchases\":24,\"consumptions\":0,\"spent\":["
                    + "{\"currency\":\"EUR\",\"amount\":141.5,\"bottles\":13,\"averageUnitPrice\":10.88},{\"currency\":\"CHF\",\"amount\":240,\"bottles\":6,\"averageUnitPrice\":40},{\"currency\":null,\"amount\":15,\"bottles\":3,\"averageUnitPrice\":5}],"
                    + "\"lastDate\":\"2025-03-01T12:00:00Z\"},\"groupCount\":2,\"groups\":["
                    + "{\"vendor\":{\"id\":\"vendor\",\"name\":\"Caviste\"},\"orders\":2,\"purchases\":13,\"consumptions\":0,\"spent\":[{\"currency\":\"EUR\",\"amount\":141.5,\"bottles\":13,\"averageUnitPrice\":10.88}],\"lastDate\":\"2025-03-01T12:00:00Z\"},"
                    + "{\"vendor\":{\"id\":\"domain\",\"name\":\"Domaine\"},\"orders\":3,\"purchases\":11,\"consumptions\":0,\"spent\":[{\"currency\":\"CHF\",\"amount\":240,\"bottles\":6,\"averageUnitPrice\":40},{\"currency\":null,\"amount\":15,\"bottles\":3,\"averageUnitPrice\":5}],\"lastDate\":\"2025-02-12T12:00:00Z\"}]}",
                (await this.GetAsync("?groupBy=vendor&direction=in&from=2025-01-01&to=2025-12-31")).GetRawText());
        }

        [TestMethod]
        [DataRow("", 11, 30, 9)]
        [DataRow("?direction=in", 6, 30, 0)]
        [DataRow("?direction=out", 5, 0, 9)]
        [DataRow("?direction=out&occasion=gift", 1, 0, 4)]
        [DataRow("?direction=in&occasion=gift", 1, 1, 0)]
        [DataRow("?occasion=party,enjoy", 3, 0, 4)]
        [DataRow("?vendor=domain", 3, 11, 0)]
        [DataRow("?vendor=none", 5, 0, 5)]
        [DataRow("?year=none", 2, 0, 2)]
        [DataRow("?year=2024,2025", 8, 30, 6)]
        [DataRow("?occasion=none&direction=out", 0, 0, 0)]
        [DataRow("?occasion=none&direction=in", 5, 29, 0)]
        [DataRow("?month=2025-02", 3, 11, 0)]
        [DataRow("?month=2025-01,2025-03", 2, 13, 4)]
        [DataRow("?wine=deleted", 1, 0, 1)]
        [DataRow("?color=8024", 5, 19, 7)]
        [DataRow("?grape=merlot&direction=out", 4, 0, 8)]
        [DataRow("?isFavorite=true", 4, 11, 1)]
        [DataRow("?isFavorite=false", 6, 19, 7)]
        [DataRow("?from=2025-02-10&to=2025-02-11", 2, 9, 0)]
        [DataRow("?to=2023-12-31", 1, 0, 1)]
        [DataRow("?to=2023-12-31&timeZone=Europe/Paris", 0, 0, 0)]
        [DataRow("?from=2024-01-01&to=2024-01-01&timeZone=Europe/Paris", 1, 0, 1)]
        public async Task FiltersAreApplied(string query, int orders, int purchases, int consumptions)
        {
            JsonElement total = (await this.GetAsync(query)).GetProperty("total");

            Assert.AreEqual((orders, purchases, consumptions), (total.GetProperty("orders").GetInt32(), total.GetProperty("purchases").GetInt32(), total.GetProperty("consumptions").GetInt32()));
        }

        [TestMethod]
        [DataRow("?groupBy=year", "year", "2023|2024|2025|")]
        [DataRow("?groupBy=year&timeZone=Europe/Paris", "year", "2024|2025|")]
        [DataRow("?groupBy=month", "month", "2023-12|2024-05|2025-01|2025-02|2025-03|2025-04|")]
        [DataRow("?groupBy=month&timeZone=Europe/Paris", "month", "2024-01|2024-05|2025-01|2025-02|2025-03|2025-04|")]
        [DataRow("?groupBy=vendor,occasion&direction=in&sort=orders&limit=2", "vendor", "vendor|domain")]
        [DataRow("?groupBy=occasion&direction=out", "occasion", "gift|party|enjoy|ephemeralCovid")]
        [DataRow("?groupBy=vendor&sort=lastDate", "vendor", "vendor|domain|")]
        [DataRow("?groupBy=vendor&sort=purchases&limit=1", "vendor", "vendor")]
        [DataRow("?groupBy=phase&direction=out&wine=aged", "phase", "tooYoung|ready|")]
        [DataRow("?groupBy=phase&direction=out&wine=aged&timeZone=Europe/Paris", "phase", "ready|")]
        [DataRow("?groupBy=isFavorite&wine=deleted", "isFavorite", "")]
        [DataRow("?groupBy=wine&direction=out", "wine", "aged|w1|deleted")]
        public async Task GroupsAreOrdered(string query, string axis, string expected)
        {
            string[] keys = (await this.GetAsync(query)).GetProperty("groups").EnumerateArray()
                .Select(group => group.GetProperty(axis))
                .Select(key => key.ValueKind == JsonValueKind.Object ? key.GetProperty("id").GetString() : key.ToString())
                .ToArray();

            Assert.AreEqual(expected, string.Join("|", keys));
        }

        [TestMethod]
        [DataRow("year")]
        [DataRow("month,vendor")]
        [DataRow("occasion,color")]
        [DataRow("wine")]
        [DataRow("phase")]
        public async Task GroupsAddUpToTheTotal(string groupBy)
        {
            JsonElement stats = await this.GetAsync(string.Concat("?groupBy=", groupBy));

            foreach (string measure in new[] { "orders", "purchases", "consumptions" })
            {
                Assert.AreEqual(stats.GetProperty("total").GetProperty(measure).GetInt32(), stats.GetProperty("groups").EnumerateArray().Sum(group => group.GetProperty(measure).GetInt32()), measure);
            }

            Assert.AreEqual(GetAmount(stats.GetProperty("total")), Math.Round(stats.GetProperty("groups").EnumerateArray().Sum(GetAmount), 2));
        }

        [TestMethod]
        public async Task SpentMatchesTheOrders()
        {
            double amount = (await this.GetAsync("v2/cellar/orders", true)).GetProperty("items").EnumerateArray()
                .Select(order => order.GetProperty("amount"))
                .Where(value => value.ValueKind != JsonValueKind.Null)
                .Sum(value => value.GetDouble());

            Assert.AreEqual(Math.Round(amount, 2), GetAmount((await this.GetAsync(string.Empty)).GetProperty("total")));
        }

        [TestMethod]
        [DataRow("year")]
        [DataRow("month")]
        [DataRow("occasion")]
        [DataRow("vendor")]
        [DataRow("wine")]
        [DataRow("color")]
        public async Task EveryGroupCanBeListed(string axis)
        {
            foreach (JsonElement group in (await this.GetAsync(string.Concat("?groupBy=", axis))).GetProperty("groups").EnumerateArray())
            {
                JsonElement key = group.GetProperty(axis);
                string value = key.ValueKind switch
                {
                    JsonValueKind.Null => "none",
                    JsonValueKind.Object => key.GetProperty("id").GetString(),
                    _ => key.ToString()
                };
                string filter = string.Concat(axis, "=", Uri.EscapeDataString(value));

                Assert.AreEqual(group.GetProperty("orders").GetInt32(), (await this.GetItemsAsync(filter)).Length, filter);
            }
        }

        [TestMethod]
        [DataRow("direction=out&from=2025-01-01", "orphan|mixed")]
        [DataRow("direction=in&month=2025-02", "in-unpriced|in-none|in-chf")]
        [DataRow("occasion=gift,enjoy&timeZone=Europe/Paris", "orphan|mixed")]
        [DataRow("from=2024-01-01&to=2024-01-01&timeZone=Europe/Paris", "new-year")]
        [DataRow("to=2023-12-31&timeZone=Europe/Paris", "")]
        [DataRow("wine=aged,deleted&direction=out&year=2025", "orphan|mixed")]
        [DataRow("direction=out&pageSize=1&page=2", "mixed")]
        public async Task ListAcceptsTheSameFilters(string query, string expected)
        {
            Assert.AreEqual(expected, string.Join("|", await this.GetItemsAsync(query)));
        }

        [TestMethod]
        [DataRow("limit=1", "unknown_parameter", "limit")]
        [DataRow("sort=x", "unknown_parameter", "sort")]
        [DataRow("groupBy=wine", "unknown_parameter", "groupBy")]
        [DataRow("from=2025-02-01&to=2025-01-01", "invalid_parameter", "to")]
        [DataRow("direction=both", "invalid_parameter", "direction")]
        [DataRow("phaseYear=2025", "unknown_parameter", "phaseYear")]
        public async Task ListRefusesInvalidParameters(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/orders?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task LastDateStaysInUtc()
        {
            Assert.AreEqual("2025-04-01T12:00:00Z", (await this.GetAsync("?timeZone=Europe/Paris")).GetProperty("total").GetProperty("lastDate").GetString());
        }

        [TestMethod]
        public async Task NegativeQuantitiesAreIgnored()
        {
            this.Execute("update io set \"in\" = -5 where id = 'mixed'; update io set \"out\" = -5 where id = 'in-chf'");

            JsonElement total = (await this.GetAsync("?wine=aged")).GetProperty("total");

            Assert.AreEqual((18, 7), (total.GetProperty("purchases").GetInt32(), total.GetProperty("consumptions").GetInt32()));
        }

        [TestMethod]
        public async Task SpentIsRoundedAndMissingCurrencyIsLast()
        {
            ICellar cellar = new Cellar(this.path);
            Save(cellar, "a", "spent", CellarFixture.Date, 1, 0, 0.1f, "EUR", null);
            Save(cellar, "b", "spent", CellarFixture.Date, 1, 0, 0.2f, "EUR", null);
            Save(cellar, "c", "spent", CellarFixture.Date, 9, 0, 1, null, null);

            Assert.AreEqual(
                "[{\"currency\":\"EUR\",\"amount\":0.3,\"bottles\":2,\"averageUnitPrice\":0.15},{\"currency\":null,\"amount\":9,\"bottles\":9,\"averageUnitPrice\":1}]",
                (await this.GetAsync("?wine=spent")).GetProperty("total").GetProperty("spent").GetRawText());
        }

        [TestMethod]
        [DataRow("from=2025", "invalid_parameter", "from")]
        [DataRow("from=2025-02-30", "invalid_parameter", "from")]
        [DataRow("to=", "invalid_parameter", "to")]
        [DataRow("to=2025-01-01T00:00:00Z", "invalid_parameter", "to")]
        [DataRow("from=2025-02-01&to=2025-01-01", "invalid_parameter", "to")]
        [DataRow("direction=both", "invalid_parameter", "direction")]
        [DataRow("month=2025", "invalid_parameter", "month")]
        [DataRow("month=2025-13", "invalid_parameter", "month")]
        [DataRow("year=abc", "invalid_parameter", "year")]
        [DataRow("occasion=birthday", "invalid_parameter", "occasion")]
        [DataRow("sort=spent", "invalid_parameter", "sort")]
        [DataRow("sort=bottles", "invalid_parameter", "sort")]
        [DataRow("inStock=true", "unknown_parameter", "inStock")]
        [DataRow("phaseYear=2025", "unknown_parameter", "phaseYear")]
        [DataRow("page=1", "unknown_parameter", "page")]
        public async Task InvalidParametersAreRefused(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/stats/orders?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        [DataRow("from=2025-01-01")]
        [DataRow("vendor=vendor")]
        [DataRow("direction=in")]
        public async Task WinesRefuseOrderParameters(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/stats/wines?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public async Task EmptyCellarHasEmptyStats()
        {
            this.Execute("delete from io");

            JsonElement stats = await this.GetAsync("?groupBy=month,vendor");

            Assert.AreEqual("{\"orders\":0,\"purchases\":0,\"consumptions\":0,\"spent\":[],\"lastDate\":null}", stats.GetProperty("total").GetRawText());
            Assert.AreEqual(0, stats.GetProperty("groups").GetArrayLength());
        }

        [TestMethod]
        public async Task OldSchemaIsStillReadable()
        {
            this.Execute("alter table io drop column occasion");

            Assert.AreEqual(1, (await this.GetAsync("?groupBy=occasion")).GetProperty("groupCount").GetInt32());
        }

        private static void Save(ICellar cellar, string identifier, string wine, DateTime date, int purchases, int consumptions, float unitPrice, string currency, string vendor, OccasionType occasion = OccasionType.None)
        {
            CellarFixture.Save<Order>(cellar, identifier, null, order =>
            {
                order.Wine = wine;
                order.When = date;
                order.Purchases = purchases;
                order.Consumptions = consumptions;
                order.UnitPrice = unitPrice;
                order.Currency = currency;
                order.Vendor = vendor;
                order.Occasion = occasion;
            });
        }

        private static double GetAmount(JsonElement measures)
        {
            return measures.GetProperty("spent").EnumerateArray().Sum(spent => spent.GetProperty("amount").GetDouble());
        }

        private async Task<string[]> GetItemsAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/orders?", query), Account);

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

        private async Task<JsonElement> GetAsync(string query, bool isFullPath = false)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, isFullPath ? query : string.Concat("v2/cellar/stats/orders", query), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }
}
