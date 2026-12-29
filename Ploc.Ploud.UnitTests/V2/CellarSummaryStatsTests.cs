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
    public class CellarSummaryStatsTests
    {
        private const string Account = "account";

        private static readonly DateTimeOffset Now = new DateTimeOffset(2025, 12, 29, 10, 0, 0, TimeSpan.Zero);

        private static string template;
        private FakeTimeProvider timeProvider;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-summary-stats-", Guid.NewGuid(), ".co"));
            CellarFixture.Create(template);
            ICellar cellar = new Cellar(template);
            SaveWine(cellar, "young", 1, 2030, 2040, 10);
            SaveWine(cellar, "ready", 2, 2020, 2030, 20);
            SaveWine(cellar, "past", 4, 2010, 2020, 0);
            CellarFixture.Save<Wine>(cellar, "peak", "peak", wine =>
            {
                wine.Bottles = 8;
                wine.ApogeePeriodFrom = 2024;
                wine.ApogeePeriodTo = 2026;
            });
            SaveWine(cellar, "unknown", 16, 0, 0, 0);
            SaveWine(cellar, "empty", 0, 2010, 2020, 50);
            SaveOrder(cellar, "today", new DateTime(2025, 12, 29, 9, 0, 0, DateTimeKind.Utc), 6, 0, 10, "EUR");
            SaveOrder(cellar, "month", new DateTime(2025, 11, 30, 23, 30, 0, DateTimeKind.Utc), 1, 0, 0, null);
            SaveOrder(cellar, "year", new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc), 2, 0, 30, "CHF");
            SaveOrder(cellar, "rolling", new DateTime(2024, 12, 30, 12, 0, 0, DateTimeKind.Utc), 3, 1, 20, "EUR");
            SaveOrder(cellar, "old", new DateTime(2024, 12, 29, 12, 0, 0, DateTimeKind.Utc), 50, 0, 20, "EUR");
            SaveOrder(cellar, "future", new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc), 50, 0, 20, "EUR");
            SaveOrder(cellar, "out", new DateTime(2025, 12, 20, 12, 0, 0, DateTimeKind.Utc), 0, 5, 0, null);
            SaveOrder(cellar, "out-enjoy", new DateTime(2025, 11, 1, 0, 0, 0, DateTimeKind.Utc), 0, 2, 0, null, OccasionType.Enjoy);
            SaveOrder(cellar, "out-sale", new DateTime(2025, 11, 30, 22, 59, 0, DateTimeKind.Utc), 0, 3, 0, null, OccasionType.Sale);
            SaveOrder(cellar, "out-old", new DateTime(2024, 12, 29, 12, 0, 0, DateTimeKind.Utc), 0, 40, 0, null);
            SaveOrder(cellar, "out-future", new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc), 0, 40, 0, null);
            SaveNotes(cellar, "n1", new DateTime(2025, 12, 24, 20, 0, 0, DateTimeKind.Utc), 90);
            SaveNotes(cellar, "n2", new DateTime(2025, 12, 25, 20, 0, 0, DateTimeKind.Utc), 0);
            SaveNotes(cellar, "n3", new DateTime(2025, 6, 1, 20, 0, 0, DateTimeKind.Utc), 81);
            SaveNotes(cellar, "n4", new DateTime(2024, 12, 31, 20, 0, 0, DateTimeKind.Utc), 60);
        }

        [ClassCleanup(ClassCleanupBehavior.EndOfClass)]
        public static void ClassCleanup()
        {
            File.Delete(template);
        }

        [TestInitialize]
        public async Task TestInitialize()
        {
            this.timeProvider = new FakeTimeProvider();
            this.timeProvider.Advance(Now - this.timeProvider.GetUtcNow());
            this.server = new CellarTestServer();
            await this.server.StartAsync(timeProvider: this.timeProvider);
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
            this.Execute("delete from wine where id not in ('young', 'ready', 'past', 'peak', 'unknown', 'empty')");

            Assert.AreEqual(
                "{\"timeZone\":\"UTC\","
                    + "\"wines\":{\"count\":5,\"bottles\":31,\"unracked\":31,\"estimateValue\":50,\"estimatedBottles\":3,\"phases\":{\"tooYoung\":1,\"ready\":2,\"apogee\":8,\"past\":4,\"none\":16}},"
                    + "\"racks\":{\"occupied\":3,\"capacity\":24,\"free\":22},"
                    + "\"purchases\":{"
                    + "\"month\":{\"from\":\"2025-12-01\",\"to\":\"2025-12-29\",\"orders\":1,\"bottles\":6,\"spent\":[{\"currency\":\"EUR\",\"amount\":60,\"bottles\":6,\"averageUnitPrice\":10}]},"
                    + "\"lastMonth\":{\"from\":\"2025-11-01\",\"to\":\"2025-11-30\",\"orders\":1,\"bottles\":1,\"spent\":[]},"
                    + "\"year\":{\"from\":\"2025-01-01\",\"to\":\"2025-12-29\",\"orders\":3,\"bottles\":9,\"spent\":[{\"currency\":\"EUR\",\"amount\":60,\"bottles\":6,\"averageUnitPrice\":10},{\"currency\":\"CHF\",\"amount\":60,\"bottles\":2,\"averageUnitPrice\":30}]},"
                    + "\"last12Months\":{\"from\":\"2024-12-30\",\"to\":\"2025-12-29\",\"orders\":4,\"bottles\":12,\"spent\":[{\"currency\":\"EUR\",\"amount\":120,\"bottles\":9,\"averageUnitPrice\":13.33},{\"currency\":\"CHF\",\"amount\":60,\"bottles\":2,\"averageUnitPrice\":30}]}},"
                    + "\"consumptions\":{"
                    + "\"month\":{\"from\":\"2025-12-01\",\"to\":\"2025-12-29\",\"orders\":1,\"bottles\":5,\"occasions\":[{\"occasion\":null,\"bottles\":5}]},"
                    + "\"lastMonth\":{\"from\":\"2025-11-01\",\"to\":\"2025-11-30\",\"orders\":2,\"bottles\":5,\"occasions\":[{\"occasion\":\"sale\",\"bottles\":3},{\"occasion\":\"enjoy\",\"bottles\":2}]},"
                    + "\"year\":{\"from\":\"2025-01-01\",\"to\":\"2025-12-29\",\"orders\":3,\"bottles\":10,\"occasions\":[{\"occasion\":\"sale\",\"bottles\":3},{\"occasion\":\"enjoy\",\"bottles\":2},{\"occasion\":null,\"bottles\":5}]},"
                    + "\"last12Months\":{\"from\":\"2024-12-30\",\"to\":\"2025-12-29\",\"orders\":4,\"bottles\":11,\"occasions\":[{\"occasion\":\"sale\",\"bottles\":3},{\"occasion\":\"enjoy\",\"bottles\":2},{\"occasion\":null,\"bottles\":6}]}},"
                    + "\"tastingNotes\":{"
                    + "\"month\":{\"from\":\"2025-12-01\",\"to\":\"2025-12-29\",\"count\":2,\"rated\":1,\"averageNote\":90},"
                    + "\"lastMonth\":{\"from\":\"2025-11-01\",\"to\":\"2025-11-30\",\"count\":0,\"rated\":0,\"averageNote\":null},"
                    + "\"year\":{\"from\":\"2025-01-01\",\"to\":\"2025-12-29\",\"count\":3,\"rated\":2,\"averageNote\":85.5},"
                    + "\"last12Months\":{\"from\":\"2024-12-30\",\"to\":\"2025-12-29\",\"count\":4,\"rated\":3,\"averageNote\":77}}}",
                (await this.GetStatsAsync(string.Empty)).GetRawText());
        }

        [TestMethod]
        public async Task PeriodsFollowTheTimeZone()
        {
            JsonElement stats = await this.GetStatsAsync("?timeZone=Europe/Paris");

            Assert.AreEqual("Europe/Paris", stats.GetProperty("timeZone").GetString());
            Assert.AreEqual(7, stats.GetProperty("purchases").GetProperty("month").GetProperty("bottles").GetInt32());
        }

        [TestMethod]
        public async Task PeriodsStartAgainWithTheYear()
        {
            this.timeProvider.Advance(TimeSpan.FromDays(3));

            JsonElement purchases = (await this.GetStatsAsync(string.Empty)).GetProperty("purchases");

            foreach (string period in new[] { "month", "year" })
            {
                Assert.AreEqual("2026-01-01", purchases.GetProperty(period).GetProperty("from").GetString());
                Assert.AreEqual("2026-01-01", purchases.GetProperty(period).GetProperty("to").GetString());
                Assert.AreEqual("[]", purchases.GetProperty(period).GetProperty("spent").GetRawText());
            }

            Assert.AreEqual("2025-12-01", purchases.GetProperty("lastMonth").GetProperty("from").GetString());
            Assert.AreEqual("2025-12-31", purchases.GetProperty("lastMonth").GetProperty("to").GetString());
            Assert.AreEqual(6, purchases.GetProperty("lastMonth").GetProperty("bottles").GetInt32());
            Assert.AreEqual("2025-01-02", purchases.GetProperty("last12Months").GetProperty("from").GetString());
        }

        [TestMethod]
        public async Task ValuesMatchTheStatisticsRoutes()
        {
            JsonElement stats = await this.GetStatsAsync(string.Empty);
            JsonElement wines = await this.GetTotalAsync("wines?inStock=true");
            JsonElement racks = await this.GetTotalAsync("racks");

            Assert.AreEqual(wines.GetProperty("wines").GetRawText(), stats.GetProperty("wines").GetProperty("count").GetRawText());
            AssertSame(wines, stats.GetProperty("wines"), "bottles", "unracked", "estimateValue", "estimatedBottles");
            AssertSame(racks, stats.GetProperty("racks"), "occupied", "capacity", "free");
            Assert.AreEqual(wines.GetProperty("bottles").GetDouble(), stats.GetProperty("wines").GetProperty("phases").EnumerateObject().Sum(phase => phase.Value.GetDouble()));

            foreach (string period in new[] { "month", "lastMonth", "year", "last12Months" })
            {
                JsonElement purchases = stats.GetProperty("purchases").GetProperty(period);
                JsonElement consumptions = stats.GetProperty("consumptions").GetProperty(period);
                JsonElement notes = stats.GetProperty("tastingNotes").GetProperty(period);
                string dates = $"from={purchases.GetProperty("from").GetString()}&to={purchases.GetProperty("to").GetString()}";

                JsonElement incoming = await this.GetTotalAsync(string.Concat("orders?direction=in&", dates));
                JsonElement outgoing = await this.GetTotalAsync(string.Concat("orders?direction=out&", dates));

                AssertSame(incoming, purchases, "orders", "spent");
                AssertSame(outgoing, consumptions, "orders");
                Assert.AreEqual(incoming.GetProperty("purchases").GetRawText(), purchases.GetProperty("bottles").GetRawText());
                Assert.AreEqual(outgoing.GetProperty("consumptions").GetRawText(), consumptions.GetProperty("bottles").GetRawText());
                JsonElement occasions = (await this.GetAsync(string.Concat("/stats/orders?groupBy=occasion&direction=out&", dates))).GetProperty("groups");

                Assert.AreEqual(
                    string.Join("|", occasions.EnumerateArray().Select(group => $"{group.GetProperty("occasion")} {group.GetProperty("consumptions")}")),
                    string.Join("|", consumptions.GetProperty("occasions").EnumerateArray().Select(group => $"{group.GetProperty("occasion")} {group.GetProperty("bottles")}")));
                AssertSame(await this.GetTotalAsync(string.Concat("tasting-notes?", dates)), notes, "rated", "averageNote");
            }
        }

        [TestMethod]
        public async Task EmptyCellarHasEmptyStats()
        {
            this.Execute("delete from wine; delete from rack; delete from rackitem; delete from io; delete from tastingnotes");

            JsonElement stats = await this.GetStatsAsync(string.Empty);

            Assert.AreEqual("{\"count\":0,\"bottles\":0,\"unracked\":0,\"estimateValue\":null,\"estimatedBottles\":0,\"phases\":{\"tooYoung\":0,\"ready\":0,\"apogee\":0,\"past\":0,\"none\":0}}", stats.GetProperty("wines").GetRawText());
            Assert.AreEqual("{\"occupied\":0,\"capacity\":0,\"free\":0}", stats.GetProperty("racks").GetRawText());
            Assert.AreEqual("{\"from\":\"2025-01-01\",\"to\":\"2025-12-29\",\"orders\":0,\"bottles\":0,\"spent\":[]}", stats.GetProperty("purchases").GetProperty("year").GetRawText());
            Assert.AreEqual("{\"from\":\"2025-01-01\",\"to\":\"2025-12-29\",\"orders\":0,\"bottles\":0,\"occasions\":[]}", stats.GetProperty("consumptions").GetProperty("year").GetRawText());
            Assert.AreEqual("{\"from\":\"2025-01-01\",\"to\":\"2025-12-29\",\"count\":0,\"rated\":0,\"averageNote\":null}", stats.GetProperty("tastingNotes").GetProperty("year").GetRawText());
        }

        [TestMethod]
        [DataRow("timeZone=Paris", "invalid_parameter", "timeZone")]
        [DataRow("timeZone=", "invalid_parameter", "timeZone")]
        [DataRow("phaseYear=2030", "unknown_parameter", "phaseYear")]
        [DataRow("direction=in", "unknown_parameter", "direction")]
        [DataRow("color=8024", "unknown_parameter", "color")]
        public async Task InvalidParametersAreRefused(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        private static void SaveWine(ICellar cellar, string identifier, int bottles, int from, int to, float price)
        {
            CellarFixture.Save<Wine>(cellar, identifier, identifier, wine =>
            {
                wine.Bottles = bottles;
                wine.DrinkPeriodFrom = from;
                wine.DrinkPeriodTo = to;
                wine.EstimatePrice = price;
            });
        }

        private static void SaveOrder(ICellar cellar, string identifier, DateTime date, int purchases, int consumptions, float price, string currency, OccasionType occasion = OccasionType.None)
        {
            CellarFixture.Save<Order>(cellar, identifier, null, order =>
            {
                order.Wine = "young";
                order.When = date;
                order.Purchases = purchases;
                order.Consumptions = consumptions;
                order.UnitPrice = price;
                order.Currency = currency;
                order.Occasion = occasion;
            });
        }

        private static void SaveNotes(ICellar cellar, string identifier, DateTime date, int note)
        {
            CellarFixture.Save<TastingNotes>(cellar, identifier, null, notes =>
            {
                notes.Wine = "young";
                notes.When = date;
                notes.Note = note;
            });
        }

        private static void AssertSame(JsonElement expected, JsonElement actual, params string[] names)
        {
            foreach (string name in names)
            {
                Assert.AreEqual(expected.GetProperty(name).GetRawText(), actual.GetProperty(name).GetRawText(), name);
            }
        }

        private void Execute(string sql)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private async Task<JsonElement> GetStatsAsync(string query)
        {
            return (await this.GetAsync(query)).GetProperty("stats");
        }

        private async Task<JsonElement> GetTotalAsync(string query)
        {
            return (await this.GetAsync(string.Concat("/stats/", query))).GetProperty("total");
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar", query), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }
}
