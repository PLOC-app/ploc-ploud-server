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
using System.Text.Json;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarWineStatsTests
    {
        private const string Account = "account";

        private const string Red = "8024";

        private const string White = "8020";

        private static readonly DateTimeOffset Now = new DateTimeOffset(2025, 12, 31, 23, 30, 0, TimeSpan.Zero);

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-stats-", Guid.NewGuid(), ".co"));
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
            FakeTimeProvider timeProvider = new FakeTimeProvider();
            timeProvider.Advance(Now - timeProvider.GetUtcNow());
            this.server = new CellarTestServer();
            await this.server.StartAsync(timeProvider: timeProvider);
            this.path = this.server.GetCellarPath(Account);
            File.Copy(template, this.path);
        }

        [TestCleanup]
        public async Task TestCleanup()
        {
            await this.server.DisposeAsync();
        }

        [TestMethod]
        public async Task TotalMatchesTheSummary()
        {
            this.Save("negative", wine => wine.Bottles = -3);

            JsonElement counts = (await this.GetAsync(string.Empty)).GetProperty("counts");
            JsonElement stats = await this.GetAsync("stats/wines");
            JsonElement total = stats.GetProperty("total");

            Assert.AreEqual(counts.GetProperty("wines").GetInt32(), total.GetProperty("wines").GetInt32());
            Assert.AreEqual(counts.GetProperty("bottles").GetInt32(), total.GetProperty("bottles").GetInt32());
            Assert.AreEqual(0, stats.GetProperty("groups").GetArrayLength());
            Assert.AreEqual(0, stats.GetProperty("groupCount").GetInt32());
        }

        [TestMethod]
        public async Task ResponseFormatIsStable()
        {
            this.Save("red", wine =>
            {
                wine.Color = Red;
                wine.Bottles = 12;
                wine.EstimatePrice = 10.5f;
            });
            this.Save("red-unpriced", wine =>
            {
                wine.Color = Red;
                wine.Bottles = 2;
            });

            Assert.AreEqual(
                "{\"groupBy\":[\"color\"],\"overlapping\":false,\"timeZone\":\"UTC\",\"phaseYear\":2025,\"currency\":\"EUR\","
                    + "\"total\":{\"wines\":4,\"bottles\":21,\"unracked\":18,\"estimateValue\":126,\"estimatedBottles\":12},\"groupCount\":3,\"groups\":["
                    + "{\"color\":{\"id\":\"8024\",\"name\":\"Red\",\"hex\":\"#c9193a\",\"ocValue\":\"red\"},\"wines\":2,\"bottles\":14,\"unracked\":14,\"estimateValue\":126,\"estimatedBottles\":12},"
                    + "{\"color\":{\"id\":\"8019\",\"name\":\"Other\",\"hex\":" + await this.GetHexAsync("8019") + ",\"ocValue\":\"misc\"},\"wines\":1,\"bottles\":6,\"unracked\":4,\"estimateValue\":null,\"estimatedBottles\":0},"
                    + "{\"color\":null,\"wines\":1,\"bottles\":1,\"unracked\":0,\"estimateValue\":null,\"estimatedBottles\":0}]}",
                (await this.GetAsync("stats/wines?groupBy=color&inStock=true")).GetRawText());
        }

        [TestMethod]
        [DataRow("wine")]
        [DataRow("country")]
        [DataRow("region")]
        [DataRow("appellation")]
        [DataRow("classification")]
        [DataRow("color")]
        [DataRow("vintage")]
        [DataRow("bottleFormat")]
        [DataRow("owner")]
        [DataRow("isFavorite")]
        [DataRow("phase")]
        [DataRow("color,phase")]
        [DataRow("vintage,region")]
        public async Task GroupsAddUpToTheTotal(string groupBy)
        {
            this.SaveSamples();
            JsonElement stats = await this.GetAsync(string.Concat("stats/wines?groupBy=", groupBy));

            Assert.AreEqual(stats.GetProperty("groupCount").GetInt32(), stats.GetProperty("groups").GetArrayLength());

            foreach (string measure in new[] { "wines", "bottles", "unracked", "estimateValue", "estimatedBottles" })
            {
                double sum = stats.GetProperty("groups").EnumerateArray().Select(group => group.GetProperty(measure)).Where(value => value.ValueKind != JsonValueKind.Null).Sum(value => value.GetDouble());
                Assert.AreEqual(stats.GetProperty("total").GetProperty(measure).GetDouble(), Math.Round(sum, 2), measure);
            }
        }

        [TestMethod]
        [DataRow("wine")]
        [DataRow("country")]
        [DataRow("region")]
        [DataRow("appellation")]
        [DataRow("classification")]
        [DataRow("color")]
        [DataRow("vintage")]
        [DataRow("bottleFormat")]
        [DataRow("owner")]
        [DataRow("isFavorite")]
        [DataRow("phase")]
        [DataRow("grape")]
        [DataRow("meal")]
        [DataRow("tag")]
        public async Task EveryGroupCanBeListed(string axis)
        {
            this.SaveSamples();

            foreach (JsonElement group in (await this.GetAsync(string.Concat("stats/wines?groupBy=", axis))).GetProperty("groups").EnumerateArray())
            {
                JsonElement key = group.GetProperty(axis);
                string value = key.ValueKind switch
                {
                    JsonValueKind.Null => "none",
                    JsonValueKind.Object => key.GetProperty("id").GetString(),
                    _ => key.ToString().Replace("True", "true").Replace("False", "false")
                };
                string filter = string.Concat(axis, "=", Uri.EscapeDataString(value));

                Assert.AreEqual(group.GetProperty("wines").GetInt32(), (await this.GetAsync(string.Concat("wines?", filter))).GetProperty("totalItems").GetInt32(), filter);
                Assert.AreEqual(group.GetProperty("bottles").GetInt32(), (await this.GetAsync(string.Concat("stats/wines?", filter))).GetProperty("total").GetProperty("bottles").GetInt32(), filter);
            }
        }

        [TestMethod]
        [DataRow(0, 0, 0, 0, 2025, null)]
        [DataRow(2020, 2030, 0, 0, 2019, "tooYoung")]
        [DataRow(2020, 2030, 0, 0, 2020, "ready")]
        [DataRow(2020, 2030, 0, 0, 2030, "ready")]
        [DataRow(2020, 2030, 0, 0, 2031, "past")]
        [DataRow(2020, 2030, 2024, 2026, 2024, "apogee")]
        [DataRow(2020, 2030, 2024, 2026, 2026, "apogee")]
        [DataRow(2020, 2030, 2024, 2026, 2027, "ready")]
        [DataRow(0, 0, 2030, 2035, 2026, "tooYoung")]
        [DataRow(0, 0, 2030, 2035, 2036, "past")]
        [DataRow(2020, 0, 0, 0, 2050, "ready")]
        [DataRow(2020, 0, 0, 0, 2019, "tooYoung")]
        [DataRow(0, 2030, 0, 0, 2000, "ready")]
        [DataRow(0, 2030, 0, 0, 2031, "past")]
        [DataRow(2020, 0, 2024, 0, 2025, "ready")]
        [DataRow(2020, 0, 2024, 2026, 2027, "past")]
        [DataRow(2030, 2020, 0, 0, 2025, null)]
        [DataRow(2020, 2030, 2026, 2024, 2025, null)]
        [DataRow(2035, 0, 2020, 2030, 2025, null)]
        [DataRow(-1, -1, -1, -1, 2025, null)]
        public async Task PhaseFollowsThePeriods(int drinkFrom, int drinkTo, int apogeeFrom, int apogeeTo, int year, string expected)
        {
            this.Save("phase", wine =>
            {
                wine.DrinkPeriodFrom = drinkFrom;
                wine.DrinkPeriodTo = drinkTo;
                wine.ApogeePeriodFrom = apogeeFrom;
                wine.ApogeePeriodTo = apogeeTo;
            });

            JsonElement stats = await this.GetAsync($"stats/wines?groupBy=phase&wine=phase&phaseYear={year}");

            Assert.AreEqual(year, stats.GetProperty("phaseYear").GetInt32());
            Assert.AreEqual(expected, stats.GetProperty("groups")[0].GetProperty("phase").GetString());
            Assert.AreEqual(1, (await this.GetAsync($"wines?wine=phase&phase={expected ?? "none"}&phaseYear={year}")).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        [DataRow("", 2025, "UTC")]
        [DataRow("?timeZone=Europe/Paris", 2026, "Europe/Paris")]
        [DataRow("?timeZone=America/New_York", 2025, "America/New_York")]
        public async Task CurrentYearDependsOnTheTimeZone(string query, int year, string timeZone)
        {
            JsonElement stats = await this.GetAsync(string.Concat("stats/wines", query));

            Assert.AreEqual(year, stats.GetProperty("phaseYear").GetInt32());
            Assert.AreEqual(timeZone, stats.GetProperty("timeZone").GetString());
        }

        [TestMethod]
        [DataRow("country")]
        [DataRow("region")]
        [DataRow("appellation")]
        [DataRow("classification")]
        [DataRow("color")]
        [DataRow("bottleFormat")]
        [DataRow("owner")]
        public async Task EveryReferenceReadsItsOwnField(string axis)
        {
            this.Save("references", wine =>
            {
                wine.Country = "id-country";
                wine.Region = "id-region";
                wine.Appellation = "id-appellation";
                wine.Classification = "id-classification";
                wine.Color = "id-color";
                wine.BottleFormat = "id-bottleFormat";
                wine.Owner = "id-owner";
            });

            JsonElement group = (await this.GetAsync(string.Concat("stats/wines?wine=references&groupBy=", axis))).GetProperty("groups")[0];

            Assert.AreEqual(string.Concat("id-", axis), group.GetProperty(axis).GetProperty("id").GetString());
        }

        [TestMethod]
        public async Task InStockSplitsTheWines()
        {
            this.SaveSamples();

            Assert.AreEqual((6, 1), (await this.GetWinesAsync("true"), await this.GetWinesAsync("false")));
        }

        [TestMethod]
        public async Task TwoAxesCanBeSorted()
        {
            this.SaveSamples();
            this.Execute("delete from wine where id in ('w1', 'w2', 'w''3', 'young')");

            JsonElement stats = await this.GetAsync("stats/wines?groupBy=vintage,phase&sort=bottles&limit=2");

            Assert.AreEqual(3, stats.GetProperty("groupCount").GetInt32());
            Assert.AreEqual("2010 apogee 8|2020 ready 7", string.Join("|", stats.GetProperty("groups").EnumerateArray().Select(group => $"{group.GetProperty("vintage")} {group.GetProperty("phase")} {group.GetProperty("bottles")}")));
        }

        [TestMethod]
        [DataRow("wines", "2020|2010|2018|")]
        [DataRow("unracked", "2020|2010|2018|")]
        [DataRow("estimatedBottles", "2020|2010|2018|")]
        public async Task EveryMeasureCanSort(string sort, string expected)
        {
            this.SaveSamples();
            this.SaveSample("more", Red, 2020, 30, 1, 0, 0);

            Assert.AreEqual(expected, string.Join("|", await this.GetKeysAsync(string.Concat("stats/wines?groupBy=vintage&sort=", sort), "vintage")));
        }

        [TestMethod]
        public async Task ValueIsRounded()
        {
            this.SaveSample("a", Red, 1990, 1, 0.1f, 0, 0);
            this.SaveSample("b", Red, 1990, 1, 0.2f, 0, 0);

            Assert.AreEqual("0.3", (await this.GetAsync("stats/wines?vintage=1990")).GetProperty("total").GetProperty("estimateValue").GetRawText());
        }

        [TestMethod]
        public async Task UnrackedIsNeverNegative()
        {
            this.Execute("update wine set bottles = 1 where id = 'w1'");

            Assert.AreEqual(0, (await this.GetAsync("stats/wines?wine=w1")).GetProperty("total").GetProperty("unracked").GetInt32());
        }

        [TestMethod]
        public async Task PercentagesStayInTags()
        {
            this.Save("percentage", wine => wine.Tags = "Promo 20%, 50% off");

            CollectionAssert.AreEquivalent(new[] { "Promo 20%", "50% off" }, await this.GetKeysAsync("stats/wines?wine=percentage&groupBy=tag", "tag"));
        }

        [TestMethod]
        public async Task DeletedReferencesAreNotMissingReferences()
        {
            JsonElement[] groups = (await this.GetAsync("stats/wines?groupBy=region")).GetProperty("groups").EnumerateArray().ToArray();

            Assert.AreEqual("{\"id\":\"2686\",\"name\":\"Bordeaux\"}", groups[0].GetProperty("region").GetRawText());
            Assert.AreEqual("{\"id\":\"gone\",\"name\":null}", groups[1].GetProperty("region").GetRawText());
            Assert.AreEqual(JsonValueKind.Null, groups[2].GetProperty("region").ValueKind);
        }

        [TestMethod]
        public async Task GroupsAreOrdered()
        {
            this.SaveSamples();

            CollectionAssert.AreEqual(new[] { "2010", "2018", "2020", "" }, await this.GetKeysAsync("stats/wines?groupBy=vintage", "vintage"));
            CollectionAssert.AreEqual(new[] { "tooYoung", "ready", "apogee", "past", "" }, await this.GetKeysAsync("stats/wines?groupBy=phase", "phase"));
            CollectionAssert.AreEqual(new[] { "2020", "2010", "2018", "" }, await this.GetKeysAsync("stats/wines?groupBy=vintage&sort=bottles", "vintage"));
            CollectionAssert.AreEqual(new[] { "2020", "2010" }, await this.GetKeysAsync("stats/wines?groupBy=vintage&sort=estimateValue&limit=2", "vintage"));
            Assert.AreEqual(4, (await this.GetAsync("stats/wines?groupBy=vintage&limit=2")).GetProperty("groupCount").GetInt32());
        }

        [TestMethod]
        public async Task EqualGroupsAreOrderedByName()
        {
            this.Execute("delete from wine");
            this.SaveTags("a", 1, "Zinc, école, Fût, Eau");
            this.SaveInRegion("b", "missing-b");
            this.SaveInRegion("c", "missing-a");
            this.SaveInRegion("d", CellarFixture.Bordeaux);

            Assert.AreEqual("Eau|école|Fût|Zinc|", string.Join("|", await this.GetKeysAsync("stats/wines?groupBy=tag&sort=wines", "tag")));
            Assert.AreEqual("Eau|école|Fût|Zinc", string.Join("|", await this.GetKeysAsync("stats/wines?groupBy=tag&wine=a", "tag")));
            Assert.AreEqual($"{CellarFixture.Bordeaux}|missing-a|missing-b|", await this.GetRegionsAsync("stats/wines?groupBy=region"));
        }

        [TestMethod]
        public async Task GroupsWithoutValueAreLastEvenWhenSorted()
        {
            this.Execute("delete from wine");
            this.SaveInRegion("a", null, 50);
            this.SaveInRegion("b", "small", 1);
            this.SaveInRegion("c", "large", 9);

            Assert.AreEqual("large|small|", await this.GetRegionsAsync("stats/wines?groupBy=region&sort=bottles"));
        }

        [TestMethod]
        [DataRow("", "2010 ready|2010 past|2020 tooYoung|2020 ready")]
        [DataRow("&sort=wines", "2010 ready|2010 past|2020 tooYoung|2020 ready")]
        public async Task SecondAxisIsOrderedInsideTheFirst(string sort, string expected)
        {
            this.Execute("delete from wine");
            this.SaveSample("a", Red, 2020, 1, 0, 2020, 2030);
            this.SaveSample("b", Red, 2020, 1, 0, 2030, 2040);
            this.SaveSample("c", Red, 2010, 1, 0, 2000, 2010);
            this.SaveSample("d", Red, 2010, 1, 0, 2020, 2030);

            JsonElement stats = await this.GetAsync(string.Concat("stats/wines?groupBy=vintage,phase", sort));

            Assert.AreEqual(expected, string.Join("|", stats.GetProperty("groups").EnumerateArray().Select(group => $"{group.GetProperty("vintage")} {group.GetProperty("phase")}")));
        }

        [TestMethod]
        public async Task FiltersAcceptSeveralValues()
        {
            this.SaveSamples();

            await this.AssertWinesAsync($"color={Red},{White}", "past", "peak", "ready", "w2");
            await this.AssertWinesAsync($"color={White},none", "w'3", "w2");
            await this.AssertWinesAsync("vintage=2010,2020", "past", "peak", "ready", "young");
            await this.AssertWinesAsync($"color={Red}&phase=apogee,past", "past", "peak");
            await this.AssertWinesAsync("color=unknown");
        }

        [TestMethod]
        [DataRow("stats/wines?groupBy=", "invalid_parameter", "groupBy")]
        [DataRow("stats/wines?groupBy=foo", "invalid_parameter", "groupBy")]
        [DataRow("stats/wines?groupBy=color,color", "invalid_parameter", "groupBy")]
        [DataRow("stats/wines?groupBy=color,region,vintage", "invalid_parameter", "groupBy")]
        [DataRow("stats/wines?groupBy=color&groupBy=region", "invalid_parameter", "groupBy")]
        [DataRow("stats/wines?sort=color", "invalid_parameter", "sort")]
        [DataRow("stats/wines?limit=0", "invalid_parameter", "limit")]
        [DataRow("stats/wines?inStock=yes", "invalid_parameter", "inStock")]
        [DataRow("stats/wines?phaseYear=0", "invalid_parameter", "phaseYear")]
        [DataRow("stats/wines?timeZone=", "invalid_parameter", "timeZone")]
        [DataRow("stats/wines?timeZone=Paris", "invalid_parameter", "timeZone")]
        [DataRow("stats/wines?timeZone=Romance%20Standard%20Time", "invalid_parameter", "timeZone")]
        [DataRow("stats/wines?timeZone=../../../etc/passwd", "invalid_parameter", "timeZone")]
        [DataRow("stats/wines?color=", "invalid_parameter", "color")]
        [DataRow("stats/wines?color=8024,", "invalid_parameter", "color")]
        [DataRow("stats/wines?color=8024&color=8020", "invalid_parameter", "color")]
        [DataRow("stats/wines?vintage=abc", "invalid_parameter", "vintage")]
        [DataRow("stats/wines?phase=old", "invalid_parameter", "phase")]
        [DataRow("stats/wines?isFavorite=none", "invalid_parameter", "isFavorite")]
        [DataRow("stats/wines?page=1", "unknown_parameter", "page")]
        [DataRow("stats/wines?pageSize=10", "unknown_parameter", "pageSize")]
        [DataRow("stats/wines?q=margaux", "unknown_parameter", "q")]
        [DataRow("stats/wines?include=orders", "unknown_parameter", "include")]
        [DataRow("wines?groupBy=color", "unknown_parameter", "groupBy")]
        [DataRow("stats/wines?groupBy=grape,tag", "invalid_parameter", "groupBy")]
        [DataRow("stats/wines?meal=pizza", "invalid_parameter", "meal")]
        [DataRow("stats/wines?tag=", "invalid_parameter", "tag")]
        [DataRow("wines?grape=Merlot,", "invalid_parameter", "grape")]
        [DataRow("wines?phase=old", "invalid_parameter", "phase")]
        [DataRow("racks?timeZone=UTC", "unknown_parameter", "timeZone")]
        [DataRow("racks?color=8024", "unknown_parameter", "color")]
        public async Task InvalidParametersAreRefused(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.SendAsync(query);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        [DataRow("87% Cabernet sauvignon, 12.5% Merlot, Petit verdot", "Cabernet sauvignon|Merlot|Petit verdot")]
        [DataRow("87,5% Merlot,12,5% Syrah", "Merlot|Syrah")]
        [DataRow("Merlot 60%, Syrah (40 %)", "Merlot|Syrah")]
        [DataRow("100% Merlot, merlot,  , 50%", "Merlot")]
        [DataRow("Cabernet   franc\nbio", "Cabernet franc bio")]
        [DataRow(" , ", "")]
        [DataRow(null, "")]
        public async Task GrapesAreReadFromTheText(string grapes, string expected)
        {
            this.Save("grapes", wine => wine.Grapes = grapes);

            Assert.AreEqual(expected, string.Join("|", (await this.GetKeysAsync("stats/wines?groupBy=grape&wine=grapes", "grape"))));
        }

        [TestMethod]
        public async Task SeveralValuesAreCountedInEachGroupButOnceInTheTotal()
        {
            this.Execute("delete from wine");
            this.SaveTags("a", 5, "Garde, cadeau");
            this.SaveTags("b", 3, "garde");
            this.SaveTags("c", 2, "garde,GARDE");
            this.SaveTags("d", 1, null);

            JsonElement stats = await this.GetAsync("stats/wines?groupBy=tag");

            Assert.IsTrue(stats.GetProperty("overlapping").GetBoolean());
            Assert.AreEqual(4, stats.GetProperty("total").GetProperty("wines").GetInt32());
            Assert.AreEqual(11, stats.GetProperty("total").GetProperty("bottles").GetInt32());
            CollectionAssert.AreEqual(new[] { "garde", "cadeau", "" }, await this.GetKeysAsync("stats/wines?groupBy=tag", "tag"));
            CollectionAssert.AreEqual(new[] { 10, 5, 1 }, stats.GetProperty("groups").EnumerateArray().Select(group => group.GetProperty("bottles").GetInt32()).ToArray());
        }

        [TestMethod]
        public async Task FilteredAxisOnlyReturnsTheRequestedGroups()
        {
            this.Execute("delete from wine");
            this.SaveTags("a", 5, "garde, cadeau");
            this.SaveTags("b", 3, "à boire");
            this.SaveTags("c", 1, null);

            CollectionAssert.AreEqual(new[] { "garde" }, await this.GetKeysAsync("stats/wines?groupBy=tag&tag=GARDE", "tag"));
            CollectionAssert.AreEqual(new[] { "garde", "à boire" }, await this.GetKeysAsync("stats/wines?groupBy=tag&tag=garde,a%20boire", "tag"));
            CollectionAssert.AreEqual(new[] { "" }, await this.GetKeysAsync("stats/wines?groupBy=tag&tag=none", "tag"));
            await this.AssertWinesAsync("tag=garde,none", "a", "c");
        }

        [TestMethod]
        public async Task TextsIgnoreCaseAccentsAndApostrophes()
        {
            this.Execute("delete from wine");
            this.SaveTags("a", 1, "Coup de cœur, L\u2019été, \ud83c\udf77");
            this.SaveTags("b", 1, "l'ete, \ud83c\udf81");

            CollectionAssert.AreEquivalent(new[] { "Coup de cœur", "L\u2019été", "\ud83c\udf77", "\ud83c\udf81" }, await this.GetKeysAsync("stats/wines?groupBy=tag", "tag"));
            await this.AssertWinesAsync("tag=L'ETE", "a", "b");
        }

        [TestMethod]
        public async Task MealsCanBeCrossedWithAnotherAxis()
        {
            JsonElement[] groups = (await this.GetAsync("stats/wines?groupBy=meal,isFavorite&meal=redMeat,cheese")).GetProperty("groups").EnumerateArray().ToArray();

            CollectionAssert.AreEqual(new[] { "cheese", "redMeat" }, groups.Select(group => group.GetProperty("meal").GetString()).ToArray());
            Assert.IsTrue(groups.All(group => group.GetProperty("isFavorite").GetBoolean() && group.GetProperty("bottles").GetInt32() == 6));
            await this.AssertWinesAsync("meal=redMeat&grape=petit%20verdot", "w1");
            await this.AssertWinesAsync("meal=none", "w'3", "w2");
        }

        [TestMethod]
        [DataRow("stats/unknown")]
        [DataRow("stats/documents")]
        [DataRow("stats")]
        public async Task OtherStatsAreUnknown(string query)
        {
            HttpResponseMessage response = await this.SendAsync(query);

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.AreEqual("{\"status\":\"error\",\"error\":\"unknown_type\"}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task StatsNeedAToken()
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, "v2/cellar/stats/wines", null);

            Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [TestMethod]
        public async Task EmptyCellarHasEmptyStats()
        {
            this.Execute("delete from wine");

            JsonElement stats = await this.GetAsync("stats/wines?groupBy=color,phase");

            Assert.AreEqual("{\"wines\":0,\"bottles\":0,\"unracked\":0,\"estimateValue\":null,\"estimatedBottles\":0}", stats.GetProperty("total").GetRawText());
            Assert.AreEqual(0, stats.GetProperty("groups").GetArrayLength());
        }

        [TestMethod]
        public async Task OldSchemaIsStillReadable()
        {
            this.Execute("alter table wine drop column estimateprice");
            this.Execute("alter table wine drop column apogeefrom");

            JsonElement stats = await this.GetAsync("stats/wines?groupBy=phase");

            Assert.AreEqual(3, stats.GetProperty("total").GetProperty("wines").GetInt32());
            Assert.AreEqual(JsonValueKind.Null, stats.GetProperty("total").GetProperty("estimateValue").ValueKind);
        }

        [TestMethod]
        public async Task ReadingNeverChangesTheCellar()
        {
            byte[] content = File.ReadAllBytes(this.path);

            await this.GetAsync("stats/wines?groupBy=wine,color&phase=ready,none");

            CollectionAssert.AreEqual(content, File.ReadAllBytes(this.path));
        }

        private async Task<int> GetWinesAsync(string inStock)
        {
            return (await this.GetAsync(string.Concat("stats/wines?inStock=", inStock))).GetProperty("total").GetProperty("wines").GetInt32();
        }

        private void SaveSamples()
        {
            this.SaveSample("young", null, 2020, 5, 10.125f, 2030, 2040);
            this.SaveSample("ready", Red, 2020, 7, 10.115f, 2020, 2030);
            this.SaveSample("peak", Red, 2010, 8, 0.335f, 2020, 2030, 2024, 2026);
            this.SaveSample("past", Red, 2010, 3, -5f, 2015, 2020);
        }

        private void SaveSample(string identifier, string color, int vintage, int bottles, float price, int drinkFrom, int drinkTo, int apogeeFrom = 0, int apogeeTo = 0)
        {
            this.Save(identifier, wine =>
            {
                wine.Color = color ?? "gone";
                wine.Vintage = vintage;
                wine.Bottles = bottles;
                wine.EstimatePrice = price;
                wine.BottleFormat = "7585";
                wine.DrinkPeriodFrom = drinkFrom;
                wine.DrinkPeriodTo = drinkTo;
                wine.ApogeePeriodFrom = apogeeFrom;
                wine.ApogeePeriodTo = apogeeTo;
            });
        }

        private void SaveInRegion(string identifier, string region, int bottles = 1)
        {
            this.Save(identifier, wine =>
            {
                wine.Region = region;
                wine.Bottles = bottles;
            });
        }

        private async Task<string> GetRegionsAsync(string query)
        {
            JsonElement stats = await this.GetAsync(query);

            return string.Join("|", stats.GetProperty("groups").EnumerateArray().Select(group => group.GetProperty("region")).Select(region => region.ValueKind == JsonValueKind.Null ? string.Empty : region.GetProperty("id").GetString()));
        }

        private void SaveTags(string identifier, int bottles, string tags)
        {
            this.Save(identifier, wine =>
            {
                wine.Bottles = bottles;
                wine.Tags = tags;
            });
        }

        private void Save(string identifier, Action<Wine> initialize)
        {
            CellarFixture.Save(new Cellar(this.path), identifier, identifier, initialize);
        }

        private void Execute(string sql)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private async Task<string> GetHexAsync(string color)
        {
            return (await this.GetAsync(string.Concat("colors/", color))).GetProperty("hex").GetRawText();
        }

        private async Task<string[]> GetKeysAsync(string query, string axis)
        {
            return (await this.GetAsync(query)).GetProperty("groups").EnumerateArray().Select(group => group.GetProperty(axis).ToString()).ToArray();
        }

        private async Task AssertWinesAsync(string filters, params string[] expected)
        {
            string[] identifiers = (await this.GetAsync(string.Concat("wines?", filters))).GetProperty("items").EnumerateArray()
                .Select(item => item.GetProperty("id").GetString())
                .Order(StringComparer.Ordinal)
                .ToArray();

            CollectionAssert.AreEqual(expected, identifiers, string.Join(", ", identifiers));
            Assert.AreEqual(expected.Length, (await this.GetAsync(string.Concat("stats/wines?", filters))).GetProperty("total").GetProperty("wines").GetInt32());
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.SendAsync(query);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
            Assert.IsTrue(response.Headers.CacheControl.NoStore);

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private Task<HttpResponseMessage> SendAsync(string query)
        {
            return this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar", query.Length == 0 ? string.Empty : "/", query), Account);
        }
    }
}
