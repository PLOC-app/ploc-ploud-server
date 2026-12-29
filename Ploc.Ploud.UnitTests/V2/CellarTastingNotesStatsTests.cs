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
    public class CellarTastingNotesStatsTests
    {
        private const string Account = "account";

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-tasting-stats-", Guid.NewGuid(), ".co"));
            CellarFixture.Create(template);
            ICellar cellar = new Cellar(template);
            CellarFixture.Save<TastingNotes>(cellar, "t3", null, notes =>
            {
                notes.Wine = "w1";
                notes.Note = 85;
                notes.Source = 1;
                notes.Mood = MoodType.Happy;
                notes.LocalTemplateIdentifier = "PLOC-010";
                notes.Vintage = 2015;
                notes.When = new DateTime(2026, 3, 10, 12, 0, 0, DateTimeKind.Utc);
                notes.Fields = GetFields("chez paul", "[\"anne\"]", "[{\"n\":\"cerise\"},{\"n\":\"Cuir\"},{\"n\":\"Cerise\"}]");
            });
            CellarFixture.Save<TastingNotes>(cellar, "t4", null, notes =>
            {
                notes.Wine = "w'3";
                notes.Note = 70;
                notes.Source = 1;
                notes.When = new DateTime(2025, 12, 31, 23, 30, 0, DateTimeKind.Utc);
                notes.Fields = GetFields("Lyon, quai 3", "[]", "[{\"n\":\"Cerise\"},{\"n\":\"Mûre, confite\"}]");
            });
            CellarFixture.Save<TastingNotes>(cellar, "t5", null, notes =>
            {
                notes.Wine = "deleted";
                notes.Note = 60;
                notes.Source = 99;
                notes.When = DateTime.UnixEpoch;
                notes.Fields = "{invalid";
            });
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
                "{\"groupBy\":[\"source\"],\"overlapping\":false,\"timeZone\":\"UTC\","
                    + "\"total\":{\"tastingNotes\":5,\"rated\":4,\"averageNote\":76.75,\"minNote\":60,\"maxNote\":92,\"lastDate\":\"2026-03-10T12:00:00Z\"},\"groupCount\":3,\"groups\":["
                    + "{\"source\":\"me\",\"tastingNotes\":2,\"rated\":2,\"averageNote\":77.5,\"minNote\":70,\"maxNote\":85,\"lastDate\":\"2026-03-10T12:00:00Z\"},"
                    + "{\"source\":\"professional\",\"tastingNotes\":1,\"rated\":1,\"averageNote\":92,\"minNote\":92,\"maxNote\":92,\"lastDate\":\"2024-05-01T12:30:00Z\"},"
                    + "{\"source\":null,\"tastingNotes\":2,\"rated\":1,\"averageNote\":60,\"minNote\":60,\"maxNote\":60,\"lastDate\":\"2024-05-02T12:30:00Z\"}]}",
                (await this.GetAsync("?groupBy=source")).GetRawText());
        }

        [TestMethod]
        [DataRow("?source=me", 2, 77.5)]
        [DataRow("?source=me,professional", 3, 82.33)]
        [DataRow("?mood=love", 1, 92d)]
        [DataRow("?mood=none", 3, 65d)]
        [DataRow("?template=simple", 1, 85d)]
        [DataRow("?tastingNoteVintage=2015", 1, 85d)]
        [DataRow("?wine=w2", 1, null)]
        [DataRow("?isFavorite=true", 2, 88.5)]
        [DataRow("?year=2025", 1, 70d)]
        [DataRow("?year=2025&timeZone=Europe/Paris", 0, null)]
        [DataRow("?month=2024-05", 2, 92d)]
        [DataRow("?from=2024-05-02&to=2026-03-10", 3, 77.5)]
        [DataRow("?place=CHEZ%20PAUL", 2, 88.5)]
        [DataRow("?place=Lyon,%20quai%203", 1, 70d)]
        [DataRow("?place=Lyon", 0, null)]
        [DataRow("?place=none", 2, 60d)]
        [DataRow("?person=anne", 2, 88.5)]
        [DataRow("?person=anne,marc", 2, 88.5)]
        [DataRow("?person=marc&source=professional", 1, 92d)]
        [DataRow("?aroma=cerise", 2, 77.5)]
        [DataRow("?aroma=cuir&person=anne", 1, 85d)]
        [DataRow("?aroma=mure,%20confite", 1, 70d)]
        [DataRow("?tastingNoteMeal=AGNEAU", 1, 92d)]
        [DataRow("?tastingNoteMeal=gratin,agneau", 1, 92d)]
        [DataRow("?tastingNoteMeal=none", 4, 71.67)]
        [DataRow("?phase=tooYoung", 1, 92d)]
        [DataRow("?phase=ready", 1, 85d)]
        public async Task FiltersAreApplied(string query, int count, double? average)
        {
            JsonElement total = (await this.GetAsync(query)).GetProperty("total");
            JsonElement averageNote = total.GetProperty("averageNote");

            Assert.AreEqual((count, average), (total.GetProperty("tastingNotes").GetInt32(), averageNote.ValueKind == JsonValueKind.Null ? null : averageNote.GetDouble()));
        }

        [TestMethod]
        [DataRow("?groupBy=year", "year", "2024|2025|2026|")]
        [DataRow("?groupBy=year&timeZone=Europe/Paris", "year", "2024|2026|")]
        [DataRow("?groupBy=mood", "mood", "happy|love|")]
        [DataRow("?groupBy=template", "template", "simple|")]
        [DataRow("?groupBy=tastingNoteVintage", "tastingNoteVintage", "2015|")]
        [DataRow("?groupBy=place", "place", "Chez Paul|Lyon, quai 3|")]
        [DataRow("?groupBy=person", "person", "Anne|Marc|")]
        [DataRow("?groupBy=person&person=marc", "person", "Marc")]
        [DataRow("?groupBy=aroma", "aroma", "Cerise|Cuir|Mûre, confite|")]
        [DataRow("?groupBy=tastingNoteMeal", "tastingNoteMeal", "Agneau|Gratin|")]
        [DataRow("?groupBy=tastingNoteMeal,wine&tastingNoteMeal=gratin", "tastingNoteMeal", "Gratin")]
        [DataRow("?groupBy=month", "month", "2024-05|2025-12|2026-03|")]
        [DataRow("?groupBy=month&timeZone=Europe/Paris", "month", "2024-05|2026-01|2026-03|")]
        [DataRow("?groupBy=phase&wine=w1", "phase", "tooYoung|ready")]
        [DataRow("?groupBy=wine&sort=averageNote", "wine", "w1|w'3|deleted|w2")]
        [DataRow("?groupBy=wine&sort=averageNote&limit=1", "wine", "w1")]
        [DataRow("?groupBy=phase&wine=deleted", "phase", "")]
        public async Task GroupsAreOrdered(string query, string axis, string expected)
        {
            string[] keys = (await this.GetAsync(query)).GetProperty("groups").EnumerateArray()
                .Select(group => group.GetProperty(axis))
                .Select(key => key.ValueKind == JsonValueKind.Object ? key.GetProperty("id").GetString() : key.ToString())
                .ToArray();

            Assert.AreEqual(expected, string.Join("|", keys));
        }

        [TestMethod]
        [DataRow("UTC", "tooYoung")]
        [DataRow("Europe/Paris", "ready")]
        public async Task PhaseFollowsTheTimeZone(string timeZone, string expected)
        {
            CellarFixture.Save<TastingNotes>(new Cellar(this.path), "new-year", null, notes =>
            {
                notes.Wine = "w1";
                notes.Mood = MoodType.Angry;
                notes.When = new DateTime(2024, 12, 31, 23, 30, 0, DateTimeKind.Utc);
            });

            await this.GroupsAreOrdered($"?groupBy=phase&mood=angry&timeZone={timeZone}", "phase", expected);
        }

        [TestMethod]
        [DataRow("place", false)]
        [DataRow("person", true)]
        [DataRow("tastingNoteMeal", true)]
        [DataRow("aroma", true)]
        public async Task OnlySeveralValuesOverlap(string axis, bool isOverlapping)
        {
            Assert.AreEqual(isOverlapping, (await this.GetAsync(string.Concat("?groupBy=", axis))).GetProperty("overlapping").GetBoolean());
        }

        [TestMethod]
        [DataRow("year")]
        [DataRow("month")]
        [DataRow("mood")]
        [DataRow("source")]
        [DataRow("template")]
        [DataRow("tastingNoteVintage")]
        [DataRow("place")]
        [DataRow("person")]
        [DataRow("tastingNoteMeal")]
        [DataRow("aroma")]
        [DataRow("wine")]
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

                Assert.AreEqual(group.GetProperty("tastingNotes").GetInt32(), (await this.GetItemsAsync(filter)).Length, filter);
            }
        }

        [TestMethod]
        [DataRow("person=anne", "t3|t1")]
        [DataRow("tastingNoteMeal=agneau", "t1")]
        [DataRow("from=2024-05-02&to=2026-03-10", "t3|t4|t2")]
        [DataRow("year=2026&timeZone=Europe/Paris", "t3|t4")]
        [DataRow("q=note&source=professional", "t1")]
        [DataRow("wine=w1,deleted", "t3|t1|t5")]
        public async Task ListAcceptsTheSameFilters(string query, string expected)
        {
            Assert.AreEqual(expected, string.Join("|", await this.GetItemsAsync(query)));
        }

        [TestMethod]
        [DataRow("limit=1", "unknown_parameter", "limit")]
        [DataRow("sort=x", "unknown_parameter", "sort")]
        [DataRow("groupBy=wine", "unknown_parameter", "groupBy")]
        [DataRow("person=", "invalid_parameter", "person")]
        [DataRow("direction=in", "unknown_parameter", "direction")]
        public async Task ListRefusesInvalidParameters(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/tasting-notes?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        [DataRow("source=other", "invalid_parameter", "source")]
        [DataRow("mood=Happy", "invalid_parameter", "mood")]
        [DataRow("template=PLOC-010", "invalid_parameter", "template")]
        [DataRow("tastingNoteVintage=abc", "invalid_parameter", "tastingNoteVintage")]
        [DataRow("place=", "invalid_parameter", "place")]
        [DataRow("person=anne,", "invalid_parameter", "person")]
        [DataRow("groupBy=person,aroma", "invalid_parameter", "groupBy")]
        [DataRow("groupBy=person,tastingNoteMeal", "invalid_parameter", "groupBy")]
        [DataRow("tastingNoteMeal=", "invalid_parameter", "tastingNoteMeal")]
        [DataRow("groupBy=person,grape", "invalid_parameter", "groupBy")]
        [DataRow("sort=orders", "invalid_parameter", "sort")]
        [DataRow("direction=in", "unknown_parameter", "direction")]
        [DataRow("phaseYear=2025", "unknown_parameter", "phaseYear")]
        [DataRow("comments=x", "unknown_parameter", "comments")]
        public async Task InvalidParametersAreRefused(string query, string error, string parameter)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/stats/tasting-notes?", query), Account);

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.AreEqual($"{{\"status\":\"error\",\"error\":\"{error}\",\"parameter\":\"{parameter}\"}}", await response.Content.ReadAsStringAsync());
        }

        [TestMethod]
        public async Task CellarWithoutTastingNotesHasEmptyStats()
        {
            this.Execute("delete from tastingnotes");

            JsonElement stats = await this.GetAsync("?groupBy=person");

            Assert.AreEqual("{\"tastingNotes\":0,\"rated\":0,\"averageNote\":null,\"minNote\":null,\"maxNote\":null,\"lastDate\":null}", stats.GetProperty("total").GetRawText());
            Assert.AreEqual(0, stats.GetProperty("groups").GetArrayLength());
        }

        [TestMethod]
        public async Task OldSchemaIsStillReadable()
        {
            this.Execute("alter table tastingnotes drop column mood");

            Assert.AreEqual(1, (await this.GetAsync("?groupBy=mood")).GetProperty("groupCount").GetInt32());
        }

        private static string GetFields(string place, string people, string aromas)
        {
            return $"[{{\"t\":2048,\"v\":[\"{place}\"]}},{{\"t\":512,\"v\":{people}}},{{\"t\":16384,\"v\":{aromas}}}]";
        }

        private async Task<string[]> GetItemsAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/tasting-notes?", query), Account);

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
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/stats/tasting-notes", query), Account);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }
    }
}
