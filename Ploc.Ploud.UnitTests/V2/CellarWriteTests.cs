using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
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
    public class CellarWriteTests
    {
        private const string Account = "account";

        private const string NotificationPath = "/v1/notifications/ploud/cellarchanged";

        private const string NewIdentifier = "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11";

        private static string template;
        private FakeTimeProvider time;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-write-", Guid.NewGuid(), ".co"));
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
            this.time = new FakeTimeProvider();
            this.server = new CellarTestServer();
            await this.server.StartAsync(timeProvider: this.time);
            this.server.Ploc.Respond(NotificationPath, 200);
            this.path = this.server.GetCellarPath(Account);
            File.Copy(template, this.path);
        }

        [TestCleanup]
        public async Task TestCleanup()
        {
            await this.server.DisposeAsync();
        }

        [TestMethod]
        public async Task CreatedWineIsReadable()
        {
            JsonElement saved = Saved(await this.WriteAsync(HttpMethod.Post, "wines", new { name = "Nouveau", appellation = CellarFixture.Margaux }, HttpStatusCode.Created), "wine");
            string identifier = saved.GetProperty("id").GetString();
            JsonElement wine = await this.GetAsync(string.Concat("wines/", identifier));

            Assert.IsTrue(Guid.TryParseExact(identifier, "D", out _));
            Assert.AreEqual("Nouveau", wine.GetProperty("name").GetString());
            Assert.AreEqual(CellarFixture.France, wine.GetProperty("country").GetProperty("id").GetString());
            Assert.AreEqual(CellarFixture.Bordeaux, wine.GetProperty("region").GetProperty("id").GetString());
            Assert.AreEqual(CellarFixture.Margaux, wine.GetProperty("appellation").GetProperty("id").GetString());
            Assert.AreEqual(0, wine.GetProperty("bottles").GetInt32());
            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeMilliseconds(), wine.GetProperty("timestamp").GetInt64());
            Assert.AreEqual(wine.GetProperty("timestamp").GetInt64(), saved.GetProperty("timestamp").GetInt64());

            Wine stored = this.Load<Wine>(identifier);
            Assert.AreEqual("ploud-v2", stored.DeviceIdentifier);
            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeSeconds(), stored.TimeCreated.GetSecondsSince1970());
            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeSeconds(), stored.TimeLastModified.GetSecondsSince1970());
        }

        [TestMethod]
        public async Task EveryWineFieldIsWritable()
        {
            const string Fields = """
                {
                  "id": "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11", "name": "L'été ; \"test\"", "cuvee": "Cuvée", "vintage": 2019,
                  "country": "2584", "region": "2686", "appellation": "2719", "color": "8020", "owner": "owner",
                  "grapes": "60% Merlot, Syrah", "inventoryMode": "blind", "isFavorite": true, "note": 88, "estimatePrice": 25.5, "degree": 13.5,
                  "drinkPeriod": { "from": 2025, "to": 2035 }, "apogee": { "from": 2028, "to": null }, "service": { "from": 14.5, "to": 16 },
                  "meals": ["cheese"], "comments": "Ligne 1\nLigne 2", "tags": "a,b", "reference": "R-1", "language": "fr",
                  "location": { "latitude": 45.1, "longitude": -0.5 }
                }
                """;
            string mode = CellarEnums.InventoryMode(1);
            string meal = CellarEnums.MealsOf(Meals.Cheese).Single();
            JsonElement body = JsonElement.Parse(Fields.Replace("\"blind\"", $"\"{mode}\"").Replace("\"cheese\"", $"\"{meal}\""));
            await this.WriteAsync(HttpMethod.Post, "wines", body, HttpStatusCode.Created);
            JsonElement wine = await this.GetAsync(string.Concat("wines/", NewIdentifier));

            foreach (JsonProperty expected in body.EnumerateObject())
            {
                JsonElement actual = wine.GetProperty(expected.Name);
                string text = expected.Name is "country" or "region" or "appellation" or "color" or "owner" ? actual.GetProperty("id").GetRawText() : actual.GetRawText();
                Assert.AreEqual(JsonSerializer.Serialize(expected.Value), JsonSerializer.Serialize(JsonElement.Parse(text)), expected.Name);
            }
        }

        [TestMethod]
        public async Task UpdateOnlyChangesSentFields()
        {
            Dictionary<string, object> before = this.Row("wine", "w1");
            this.time.Advance(TimeSpan.FromSeconds(5));
            await this.UpdateAsync("wines", "w1", "\"cuvee\": null, \"note\": 90, \"comments\": \"Bu avec Anne\"");
            Dictionary<string, object> after = this.Row("wine", "w1");

            CollectionAssert.AreEquivalent(new[] { "cuvee", "note", "comments", "tp", "tm", "sid" }, before.Keys.Where(name => !Equals(before[name], after[name])).ToArray());
            Assert.IsNull(this.Load<Wine>("w1").Cuvee);
            Assert.AreEqual("Bu avec Anne", this.Load<Wine>("w1").Comments);
            Assert.AreNotEqual("Bu avec Anne", after["comments"]);
        }

        [TestMethod]
        public async Task NullClearsOptionalFields()
        {
            await this.UpdateAsync("wines", "w1", "\"country\": null, \"region\": null, \"appellation\": null, \"color\": null, \"owner\": null, \"vintage\": null, \"grapes\": null, \"note\": null, \"degree\": null, \"drinkPeriod\": null, \"meals\": null, \"inventoryMode\": null, \"location\": null, \"service\": null");
            JsonElement wine = await this.GetAsync("wines/w1");

            foreach (string name in new[] { "country", "region", "appellation", "color", "owner", "vintage", "grapes", "note", "degree", "drinkPeriod", "location", "service" })
            {
                Assert.AreEqual(JsonValueKind.Null, wine.GetProperty(name).ValueKind, name);
            }

            Assert.AreEqual(0, wine.GetProperty("meals").GetArrayLength());
        }

        [TestMethod]
        [DataRow("{ \"from\": 2030 }", "{\"from\":2030,\"to\":2040}")]
        [DataRow("{ \"to\": 2045 }", "{\"from\":2025,\"to\":2045}")]
        [DataRow("{ \"from\": null }", "{\"from\":null,\"to\":2040}")]
        [DataRow("{}", "{\"from\":2025,\"to\":2040}")]
        public async Task PartialRangeKeepsTheOtherBound(string range, string expected)
        {
            await this.UpdateAsync("wines", "w1", $"\"drinkPeriod\": {range}");

            Assert.AreEqual(expected, (await this.GetAsync("wines/w1")).GetProperty("drinkPeriod").GetRawText());
        }

        [TestMethod]
        [DataRow("wines/w1", "{}")]
        [DataRow("wines/w1", "{ \"note\": 95, \"degree\": 13.5, \"country\": \"2584\", \"meals\": [\"cheese\", \"redMeat\"] }")]
        [DataRow("vendors/vendor", "{ \"name\": \"Caviste\", \"phone\": \"0102030405\", \"email\": null }")]
        [DataRow("owners/owner", "{ \"country\": \"2584\", \"city\": \"Margaux\", \"location\": null }")]
        [DataRow("countries/2584", "{}")]
        [DataRow("regions/2686", "{ \"country\": \"2584\" }")]
        [DataRow("appellations/2719", "{ \"region\": \"2686\" }")]
        [DataRow("colors/8024", "{ \"hex\": \"#C9193A\", \"ocValue\": \"red\" }")]
        [DataRow("bottle-formats/7585", "{ \"volume\": 0.75 }")]
        [DataRow("orders/o1", "{ \"purchases\": 6, \"unitPrice\": 14.5, \"date\": \"2024-05-01T12:30:00Z\" }")]
        public async Task UpdateWithoutChangeWritesNothing(string query, string data)
        {
            string before = this.Dump();
            long timestamp = await this.GetTimestampAsync(query);
            string body = data.Replace("{", $"{{ \"timestamp\": {timestamp}{(data == "{}" ? string.Empty : ",")}");
            JsonElement changes = await this.WriteAsync(HttpMethod.Patch, query, JsonElement.Parse(body));
            await this.server.StopAsync();

            Assert.AreEqual("{\"saved\":[],\"deleted\":[]}", changes.GetRawText());
            Assert.AreEqual(before, this.Dump());
            Assert.AreEqual(0, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        public async Task RenamingKeepsAnUnexplainedStock()
        {
            this.Save<Wine>("legacy", "Ancien", wine => wine.Bottles = 9);
            await this.UpdateAsync("wines", "legacy", "\"name\": \"Nouveau\"");

            Assert.AreEqual(9, this.Load<Wine>("legacy").Bottles);
        }

        [TestMethod]
        [DataRow("w1", "\"country\": \"2584\"", "2584", "2686", "2719")]
        [DataRow("w1", "\"country\": \"other\"", "other", null, null)]
        [DataRow("w1", "\"country\": null", null, null, null)]
        [DataRow("w1", "\"region\": null", "2584", null, null)]
        [DataRow("w1", "\"region\": \"other-region\"", "other", "other-region", null)]
        [DataRow("w1", "\"appellation\": null", "2584", "2686", null)]
        [DataRow("w1", "\"appellation\": \"other-appellation\"", "other", "other-region", "other-appellation")]
        [DataRow("w1", "\"appellation\": \"free-appellation\"", "2584", "2686", "free-appellation")]
        [DataRow("w2", "\"name\": \"x\"", "2584", "gone", null)]
        [DataRow("free", "\"country\": \"2584\"", "2584", null, "free-appellation")]
        public async Task PlacesStayConsistent(string identifier, string fields, string country, string region, string appellation)
        {
            this.SavePlaces();
            await this.UpdateAsync("wines", identifier, fields);
            Wine wine = this.Load<Wine>(identifier);

            Assert.AreEqual(country, wine.Country);
            Assert.AreEqual(region, wine.Region);
            Assert.AreEqual(appellation, wine.Appellation);
        }

        [TestMethod]
        [DataRow("\"country\": \"other\", \"region\": \"2686\"", "country")]
        [DataRow("\"country\": null, \"region\": \"2686\"", "country")]
        [DataRow("\"region\": \"other-region\", \"appellation\": \"2719\"", "region")]
        [DataRow("\"country\": \"other\", \"appellation\": \"2719\"", "country")]
        public async Task InconsistentPlacesAreRejected(string fields, string parameter)
        {
            this.SavePlaces();

            await this.AssertUpdateFailsAsync("wines", "w1", fields, HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        [DataRow("\"bottles\": 3", "unknown_parameter", "bottles")]
        [DataRow("\"timeCreated\": \"2024-01-01T00:00:00Z\"", "unknown_parameter", "timeCreated")]
        [DataRow("\"id\": \"x\"", "unknown_parameter", "id")]
        [DataRow("\"productUrl\": \"https://example.com\"", "unknown_parameter", "productUrl")]
        [DataRow("\"Name\": \"x\"", "unknown_parameter", "Name")]
        [DataRow("\"name\": null", "invalid_parameter", "name")]
        [DataRow("\"name\": \"  \"", "invalid_parameter", "name")]
        [DataRow("\"name\": 3", "invalid_parameter", "name")]
        [DataRow("\"name\": \"a\\u0000b\"", "invalid_parameter", "name")]
        [DataRow("\"name\": \"\\ud800\"", "invalid_parameter", "name")]
        [DataRow("\"country\": \"unknown\"", "invalid_parameter", "country")]
        [DataRow("\"country\": { \"id\": \"2584\" }", "invalid_parameter", "country")]
        [DataRow("\"owner\": \"vendor\"", "invalid_parameter", "owner")]
        [DataRow("\"vintage\": \"2018\"", "invalid_parameter", "vintage")]
        [DataRow("\"vintage\": 2018.5", "invalid_parameter", "vintage")]
        [DataRow("\"vintage\": 10000", "invalid_parameter", "vintage")]
        [DataRow("\"note\": 101", "invalid_parameter", "note")]
        [DataRow("\"note\": -1", "invalid_parameter", "note")]
        [DataRow("\"degree\": 101", "invalid_parameter", "degree")]
        [DataRow("\"degree\": \"x\"", "invalid_parameter", "degree")]
        [DataRow("\"estimatePrice\": 1e400", "invalid_parameter", "estimatePrice")]
        [DataRow("\"isFavorite\": null", "invalid_parameter", "isFavorite")]
        [DataRow("\"inventoryMode\": \"unknown\"", "invalid_parameter", "inventoryMode")]
        [DataRow("\"meals\": \"cheese\"", "invalid_parameter", "meals")]
        [DataRow("\"meals\": [\"unknown\"]", "invalid_parameter", "meals")]
        [DataRow("\"meals\": [null]", "invalid_parameter", "meals")]
        [DataRow("\"apogee\": { \"from\": 2030, \"to\": 2020 }", "invalid_parameter", "apogee")]
        [DataRow("\"apogee\": 2030", "invalid_parameter", "apogee")]
        [DataRow("\"apogee\": { \"from\": \"x\" }", "invalid_parameter", "apogee.from")]
        [DataRow("\"apogee\": { \"min\": 2030 }", "unknown_parameter", "apogee.min")]
        [DataRow("\"service\": { \"from\": 18, \"to\": 16 }", "invalid_parameter", "service")]
        [DataRow("\"location\": { \"latitude\": 45 }", "invalid_parameter", "location.longitude")]
        [DataRow("\"location\": { \"longitude\": 45 }", "invalid_parameter", "location.latitude")]
        [DataRow("\"drinkPeriod\": { \"to\": 2020 }", "invalid_parameter", "drinkPeriod")]
        [DataRow("\"location\": { \"latitude\": null, \"longitude\": 5 }", "invalid_parameter", "location.latitude")]
        [DataRow("\"location\": { \"latitude\": 91, \"longitude\": 0 }", "invalid_parameter", "location.latitude")]
        public async Task InvalidWineFieldsAreRejected(string fields, string error, string parameter)
        {
            await this.AssertUpdateFailsAsync("wines", "w1", fields, HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow("name", 255)]
        [DataRow("comments", 10000)]
        public async Task TextLengthIsLimited(string name, int maxLength)
        {
            await this.AssertUpdateFailsAsync("wines", "w1", $"\"{name}\": \"{new string('a', maxLength + 1)}\"", HttpStatusCode.BadRequest, "invalid_parameter", name);
            await this.UpdateAsync("wines", "w1", $"\"{name}\": \"{new string('a', maxLength)}\"");
        }

        [TestMethod]
        [DataRow("\"wine\": \"w2\"", "invalid_parameter", "wine")]
        [DataRow("\"wine\": null", "invalid_parameter", "wine")]
        [DataRow("\"vendor\": \"unknown\"", "invalid_parameter", "vendor")]
        [DataRow("\"purchases\": 0", "invalid_parameter", "purchases")]
        [DataRow("\"purchases\": -1", "invalid_parameter", "purchases")]
        [DataRow("\"consumptions\": 100001", "invalid_parameter", "consumptions")]
        [DataRow("\"unitPrice\": -0.01", "invalid_parameter", "unitPrice")]
        [DataRow("\"currency\": \"eur\"", "invalid_parameter", "currency")]
        [DataRow("\"currency\": \"€\"", "invalid_parameter", "currency")]
        [DataRow("\"occasion\": \"unknown\"", "invalid_parameter", "occasion")]
        [DataRow("\"date\": \"2024-01-01\"", "invalid_parameter", "date")]
        [DataRow("\"date\": \"2024-01-01T00:00:00\"", "invalid_parameter", "date")]
        [DataRow("\"date\": null", "invalid_parameter", "date")]
        [DataRow("\"date\": \"1960-01-01T00:00:00Z\"", "invalid_parameter", "date")]
        [DataRow("\"amount\": 12", "unknown_parameter", "amount")]
        public async Task InvalidOrderFieldsAreRejected(string fields, string error, string parameter)
        {
            await this.AssertUpdateFailsAsync("orders", "o1", fields, HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow("{}", "name")]
        [DataRow("{ \"name\": \"x\", \"id\": \"1\" }", "id")]
        [DataRow("{ \"name\": \"x\", \"id\": \"{0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11}\" }", "id")]
        [DataRow("{ \"name\": \"x\", \"id\": 1 }", "id")]
        public async Task InvalidCreationIsRejected(string body, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, "wines", body, HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        [DataRow("{ \"purchases\": 1 }", "wine")]
        [DataRow("{ \"wine\": \"w1\" }", "purchases")]
        public async Task OrderNeedsAWineAndAQuantity(string body, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, "orders", body, HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        public async Task OrdersUpdateTheStock()
        {
            JsonElement created = await this.WriteAsync(HttpMethod.Post, "orders", new { id = NewIdentifier, wine = "w1", purchases = 12, unitPrice = 9.9, currency = "EUR", vendor = "vendor", date = "2024-06-01T10:00:00+02:00", comments = "Promo" }, HttpStatusCode.Created);
            JsonElement order = Saved(created, "order");

            Assert.AreEqual(17, Saved(created, "wine").GetProperty("bottles").GetInt32());
            Assert.AreEqual(9.9f, order.GetProperty("unitPrice").GetSingle());
            Assert.AreEqual("vendor", order.GetProperty("vendor").GetProperty("id").GetString());
            Assert.AreEqual(new DateTime(2024, 6, 1, 8, 0, 0, DateTimeKind.Utc), order.GetProperty("date").GetDateTime().ToUniversalTime());

            JsonElement updated = await this.UpdateAsync("orders", NewIdentifier, "\"purchases\": 6");
            Assert.AreEqual(11, Saved(updated, "wine").GetProperty("bottles").GetInt32());

            JsonElement deleted = await this.DeleteAsync("orders", NewIdentifier);
            Assert.AreEqual(5, Saved(deleted, "wine").GetProperty("bottles").GetInt32());
            Assert.AreEqual("[{\"type\":\"order\",\"id\":\"" + NewIdentifier + "\"}]", deleted.GetProperty("deleted").GetRawText());

            JsonElement last = await this.DeleteAsync("orders", "o1");
            Assert.AreEqual(2, Saved(last, "wine").GetProperty("bottles").GetInt32());
        }

        [TestMethod]
        public async Task OrderIsDatedNowByDefault()
        {
            JsonElement created = await this.WriteAsync(HttpMethod.Post, "orders", new { wine = "w1", consumptions = 1 }, HttpStatusCode.Created);

            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeSeconds(), new DateTimeOffset(Saved(created, "order").GetProperty("date").GetDateTime().ToUniversalTime()).ToUnixTimeSeconds());
        }

        [TestMethod]
        public async Task OfferedPriceIsKeptWhenNotSent()
        {
            this.Save<Order>("offered", null, order =>
            {
                order.Wine = "w1";
                order.Purchases = 1;
                order.UnitPrice = -0.01f;
            });
            await this.UpdateAsync("orders", "offered", "\"comments\": \"Cadeau\"");

            Assert.AreEqual(-0.01f, this.Load<Order>("offered").UnitPrice);
        }

        [TestMethod]
        public async Task DeletedWineTakesItsContentAway()
        {
            JsonElement deleted = await this.DeleteAsync("wines", "w1");

            CollectionAssert.AreEquivalent(
                new[] { "wine/w1", "order/o1", "order/o2", "tastingNote/t1", "document/png", "document/svg", "document/html", "document/empty" },
                deleted.GetProperty("deleted").EnumerateArray().Select(item => string.Concat(item.GetProperty("type").GetString(), "/", item.GetProperty("id").GetString())).ToArray());
            CollectionAssert.AreEquivalent(
                new[] { "ri1", "ri2" },
                deleted.GetProperty("saved").EnumerateArray().Select(item => item.GetProperty("data").GetProperty("id").GetString()).ToArray());
            Assert.IsNull(this.Load<Wine>("w1"));
            Assert.IsNull(this.Load<Order>("o1"));
            Assert.IsNull(this.Load<Document>("svg"));
            Assert.IsNull(this.Load<RackItem>("ri1").Wine);
            Assert.IsNotNull(this.Load<Order>("o3"));
            Assert.AreEqual(8, new Cellar(this.path).GetAll<DeletedObject>().Count(deletedObject => deletedObject.DeviceIdentifier == "ploud-v2"));
        }

        [TestMethod]
        public async Task UsedIdentifiersAreRejected()
        {
            object body = new { id = NewIdentifier, name = "x" };
            string upperBody = JsonSerializer.Serialize(new { id = NewIdentifier.ToUpperInvariant(), name = "x" });
            await this.WriteAsync(HttpMethod.Post, "wines", body, HttpStatusCode.Created);
            await this.AssertFailsAsync(HttpMethod.Post, "wines", upperBody, HttpStatusCode.Conflict, "identifier_used", null);
            await this.AssertFailsAsync(HttpMethod.Post, "wines", JsonSerializer.Serialize(body), HttpStatusCode.Conflict, "identifier_used", null);

            await this.DeleteAsync("wines", NewIdentifier);
            await this.AssertFailsAsync(HttpMethod.Post, "wines", upperBody, HttpStatusCode.Conflict, "identifier_used", null);
            await this.AssertFailsAsync(HttpMethod.Post, "wines", JsonSerializer.Serialize(body), HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task StaleTimestampIsAConflict()
        {
            long timestamp = await this.GetTimestampAsync("wines/w1");
            await this.UpdateAsync("wines", "w1", "\"note\": 80");

            await this.AssertFailsAsync(HttpMethod.Patch, "wines/w1", $"{{ \"timestamp\": {timestamp}, \"note\": 70 }}", HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Delete, $"wines/w1?timestamp={timestamp}", null, HttpStatusCode.Conflict, "object_changed", null);
            Assert.AreEqual(80, this.Load<Wine>("w1").Note);
        }

        [TestMethod]
        public async Task TimestampAlwaysIncreases()
        {
            long future = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds();
            Execute(this.path, $"update wine set tp = {future} where id = 'w1'");
            await this.UpdateAsync("wines", "w1", "\"note\": 80");

            Assert.AreEqual(future + 1, await this.GetTimestampAsync("wines/w1"));
        }

        [TestMethod]
        public async Task SimultaneousUpdatesHaveOneWinner()
        {
            long timestamp = await this.GetTimestampAsync("wines/w1");
            HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(1, 8)
                .Select(note => this.SendAsync(HttpMethod.Patch, "wines/w1", $"{{ \"timestamp\": {timestamp}, \"note\": {note} }}")));

            Assert.AreEqual(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
            Assert.AreEqual(7, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        }

        [TestMethod]
        [DataRow("PATCH", "wines/w1", "{ \"note\": 1 }", HttpStatusCode.BadRequest, "invalid_parameter", "timestamp")]
        [DataRow("PATCH", "wines/w1", "{ \"timestamp\": \"1\" }", HttpStatusCode.BadRequest, "invalid_parameter", "timestamp")]
        [DataRow("DELETE", "wines/w1", null, HttpStatusCode.BadRequest, "invalid_parameter", "timestamp")]
        [DataRow("DELETE", "wines/w1?timestamp=x", null, HttpStatusCode.BadRequest, "invalid_parameter", "timestamp")]
        [DataRow("DELETE", "wines/w1?force=1", null, HttpStatusCode.BadRequest, "unknown_parameter", "force")]
        [DataRow("PATCH", "wines/none", "{ \"timestamp\": 1 }", HttpStatusCode.NotFound, "object_not_found", null)]
        [DataRow("DELETE", "wines/none?timestamp=1", null, HttpStatusCode.NotFound, "object_not_found", null)]
        [DataRow("POST", "unknown", "{}", HttpStatusCode.NotFound, "unknown_type", null)]
        [DataRow("PATCH", "documents/png", "{ \"timestamp\": 1 }", HttpStatusCode.MethodNotAllowed, "type_not_editable", null)]
        [DataRow("DELETE", "racks/rack-a?timestamp=1", null, HttpStatusCode.Conflict, "object_changed", null)]
        [DataRow("DELETE", "rack-items/ri4?timestamp=1", null, HttpStatusCode.Conflict, "object_changed", null)]
        [DataRow("POST", "wines", "{", HttpStatusCode.BadRequest, "invalid_body", null)]
        [DataRow("POST", "wines", "", HttpStatusCode.BadRequest, "invalid_body", null)]
        [DataRow("POST", "wines", "{ \"name\": \"a\", \"\\ud800\": 1 }", HttpStatusCode.BadRequest, "invalid_body", null)]
        [DataRow("POST", "wines", "[]", HttpStatusCode.BadRequest, "invalid_body", null)]
        [DataRow("POST", "wines", "{ \"name\": \"a\", \"name\": \"b\" }", HttpStatusCode.BadRequest, "invalid_body", null)]
        [DataRow("POST", "wines?name=x", "{ \"name\": \"a\" }", HttpStatusCode.BadRequest, "unknown_parameter", "name")]
        public async Task InvalidRequestsAreRejected(string method, string query, string body, HttpStatusCode statusCode, string error, string parameter)
        {
            await this.AssertFailsAsync(new HttpMethod(method), query, body, statusCode, error, parameter);
        }

        [TestMethod]
        public async Task BodyFormatAndSizeAreChecked()
        {
            HttpResponseMessage text = await this.server.SendAsync(HttpMethod.Post, "v2/cellar/wines", Account, PloudAccess.Write, content: new StringContent("{}"));
            Assert.AreEqual(HttpStatusCode.UnsupportedMediaType, text.StatusCode);

            await this.AssertFailsAsync(HttpMethod.Post, "wines", string.Concat("{ \"name\": \"", new string('a', CellarBody.MaxLength), "\" }"), HttpStatusCode.RequestEntityTooLarge, "body_too_large", null);
        }

        [TestMethod]
        [DataRow("POST", "wines")]
        [DataRow("PATCH", "wines/w1")]
        [DataRow("DELETE", "wines/w1")]
        [DataRow("PATCH", "rack-items/ri2")]
        [DataRow("POST", "racks")]
        [DataRow("DELETE", "racks/rack-a")]
        [DataRow("PATCH", "racks/rack-a")]
        [DataRow("POST", "rack-items")]
        [DataRow("DELETE", "rack-items/ri4")]
        [DataRow("POST", "racks/rack-a/duplicate")]
        [DataRow("POST", "vendors")]
        [DataRow("PATCH", "vendors/vendor")]
        [DataRow("DELETE", "vendors/vendor")]
        [DataRow("POST", "documents")]
        [DataRow("DELETE", "documents/png")]
        [DataRow("POST", "owners")]
        [DataRow("PATCH", "owners/owner")]
        [DataRow("DELETE", "owners/owner")]
        [DataRow("POST", "countries")]
        [DataRow("PATCH", "countries/2584")]
        [DataRow("DELETE", "countries/2584")]
        [DataRow("POST", "regions")]
        [DataRow("PATCH", "regions/2686")]
        [DataRow("DELETE", "regions/2686")]
        [DataRow("POST", "appellations")]
        [DataRow("PATCH", "appellations/2719")]
        [DataRow("DELETE", "appellations/2719")]
        [DataRow("POST", "colors")]
        [DataRow("PATCH", "colors/8024")]
        [DataRow("DELETE", "colors/8024")]
        [DataRow("POST", "grapes")]
        [DataRow("PATCH", "grapes/7599")]
        [DataRow("DELETE", "grapes/7599")]
        [DataRow("POST", "classifications")]
        [DataRow("PATCH", "classifications/8001")]
        [DataRow("DELETE", "classifications/8001")]
        [DataRow("POST", "bottle-formats")]
        [DataRow("PATCH", "bottle-formats/7585")]
        [DataRow("DELETE", "bottle-formats/7585")]
        [DataRow("POST", "batch")]
        [DataRow("POST", "optimize")]
        public async Task WriteTokenIsRequired(string method, string query)
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, (await this.SendAsync(new HttpMethod(method), query, "{}", PloudAccess.Read)).StatusCode);
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.server.SendAsync(new HttpMethod(method), string.Concat("v2/cellar/", query), null)).StatusCode);
        }

        [TestMethod]
        public async Task BatchAppliesEveryOperation()
        {
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "wine", id = NewIdentifier, data = new { name = "Lot" } },
                    new { action = "create", type = "order", data = new { wine = NewIdentifier, purchases = 6 } },
                    new { action = "create", type = "order", data = new { wine = NewIdentifier, consumptions = 2 } },
                    new { action = "update", type = "order", id = "o1", timestamp = await this.GetTimestampAsync("orders/o1"), data = new { purchases = 7 } },
                    new { action = "update", type = "wine", id = "w1", timestamp = await this.GetTimestampAsync("wines/w1"), data = new { note = 60 } },
                    new { action = "delete", type = "wine", id = "w2", timestamp = await this.GetTimestampAsync("wines/w2") }
                }
            });

            Assert.AreEqual(4, this.Load<Wine>(NewIdentifier).Bottles);
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
            Assert.AreEqual(60, this.Load<Wine>("w1").Note);
            Assert.IsNull(this.Load<Wine>("w2"));
            Assert.AreEqual(5, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual(3, changes.GetProperty("deleted").GetArrayLength());
        }

        [TestMethod]
        [DataRow("{ \"action\": \"delete\", \"type\": \"order\", \"id\": \"o2\", \"timestamp\": 1 }", HttpStatusCode.Conflict, "object_changed", null)]
        [DataRow("{ \"action\": \"delete\", \"type\": \"order\", \"id\": \"none\", \"timestamp\": 1 }", HttpStatusCode.NotFound, "object_not_found", null)]
        [DataRow("{ \"action\": \"create\", \"type\": \"order\", \"data\": { \"wine\": \"none\", \"purchases\": 1 } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.wine")]
        [DataRow("{ \"action\": \"create\", \"type\": \"wine\", \"id\": \"0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11\", \"data\": { \"name\": \"b\" } }", HttpStatusCode.BadRequest, "invalid_parameter", "id")]
        [DataRow("{ \"action\": \"create\", \"type\": \"wines\", \"data\": {} }", HttpStatusCode.NotFound, "unknown_type", null)]
        [DataRow("{ \"action\": \"create\", \"type\": \"rack\", \"data\": { \"name\": \"a\", \"rows\": 1, \"columns\": 1, \"rackItems\": [{ \"row\": 0, \"column\": 1 }] } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.rackItems[0].column")]
        [DataRow("{ \"action\": \"update\", \"type\": \"rackItem\", \"id\": \"ri2\", \"timestamp\": 1, \"data\": { \"wine\": null } }", HttpStatusCode.Conflict, "object_changed", null)]
        [DataRow("{ \"action\": \"create\", \"data\": {} }", HttpStatusCode.BadRequest, "invalid_parameter", "type")]
        [DataRow("{ \"action\": \"create\", \"type\": \"wine\" }", HttpStatusCode.BadRequest, "invalid_parameter", "data")]
        [DataRow("{ \"action\": \"create\", \"type\": \"wine\", \"data\": 1 }", HttpStatusCode.BadRequest, "invalid_parameter", "data")]
        [DataRow("{ \"action\": \"create\", \"type\": \"wine\", \"timestamp\": 1, \"data\": {} }", HttpStatusCode.BadRequest, "unknown_parameter", "timestamp")]
        [DataRow("{ \"action\": \"update\", \"type\": \"wine\", \"timestamp\": 1, \"data\": {} }", HttpStatusCode.BadRequest, "invalid_parameter", "id")]
        [DataRow("{ \"action\": \"replace\", \"type\": \"wine\" }", HttpStatusCode.BadRequest, "invalid_parameter", "action")]
        [DataRow("1", HttpStatusCode.BadRequest, "invalid_body", null)]
        public async Task FailedBatchChangesNothing(string operation, HttpStatusCode statusCode, string error, string parameter)
        {
            string first = $"{{ \"action\": \"create\", \"type\": \"wine\", \"id\": \"{NewIdentifier}\", \"data\": {{ \"name\": \"a\" }} }}";
            string second = $"{{ \"action\": \"delete\", \"type\": \"wine\", \"id\": \"w2\", \"timestamp\": {await this.GetTimestampAsync("wines/w2")} }}";
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{first}, {second}, {operation}] }}", statusCode, error, parameter);

            Assert.AreEqual(2, response.GetProperty("operation").GetInt32());
        }

        [TestMethod]
        [DataRow("{}", "operations")]
        [DataRow("{ \"operations\": [] }", "operations")]
        [DataRow("{ \"operations\": {} }", "operations")]
        public async Task BatchNeedsOperations(string body, string parameter)
        {
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", body, HttpStatusCode.BadRequest, "invalid_parameter", parameter);

            Assert.IsFalse(response.TryGetProperty("operation", out _));
        }

        [TestMethod]
        public async Task BatchSizeIsLimited()
        {
            string Batch(int count) => $"{{ \"operations\": [{string.Join(",", Enumerable.Range(0, count).Select(index => $"{{ \"action\": \"create\", \"type\": \"wine\", \"data\": {{ \"name\": \"{index}\" }} }}"))}] }}";

            await this.AssertFailsAsync(HttpMethod.Post, "batch", Batch(201), HttpStatusCode.BadRequest, "invalid_parameter", "operations");
            Assert.AreEqual(HttpStatusCode.OK, (await this.SendAsync(HttpMethod.Post, "batch", Batch(200))).StatusCode);
            Assert.AreEqual(203, (await this.GetAsync("wines?pageSize=1")).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task PhonesReceiveWritesThroughV1()
        {
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            long lastSyncTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            this.time.Advance(TimeSpan.FromMinutes(1));
            await this.WriteAsync(HttpMethod.Post, "orders", new { id = NewIdentifier, wine = "w'3", purchases = 3 }, HttpStatusCode.Created);
            await this.DeleteAsync("wines", "w1");

            foreach (string device in new[] { "device", "other" })
            {
                SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = device, LastSyncTime = lastSyncTime, Objects = new SyncObjects() }, settings);

                CollectionAssert.AreEqual(new[] { NewIdentifier }, response.Objects.Orders.Select(order => order.Identifier).ToArray());
                CollectionAssert.AreEqual(new[] { 3 }, response.Objects.Wines.Select(wine => wine.Bottles).ToArray());
                CollectionAssert.AreEquivalent(new[] { "ri1", "ri2" }, response.Objects.RackItems.Select(rackItem => rackItem.Identifier).ToArray());
                CollectionAssert.IsSubsetOf(new[] { "w1", "o1", "o2", "t1", "png", "svg", "html", "empty" }, response.Objects.DeletedObjects.Select(deletedObject => deletedObject.Identifier).ToArray());
            }
        }

        [TestMethod]
        public async Task ShortLockOnlyDelaysTheWrite()
        {
            SqliteLockFile lockFile = new SqliteLockFile(string.Concat(this.path, Library.Config.SqliteLockFileExtension));
            Assert.IsTrue(await lockFile.LockAsync(TimeSpan.FromSeconds(1)));
            Task<JsonElement> update = this.UpdateAsync("wines", "w1", "\"note\": 80");
            await Task.Delay(500);
            Assert.IsFalse(update.IsCompleted);
            lockFile.Unlock();
            await update;

            Assert.AreEqual(80, this.Load<Wine>("w1").Note);
        }

        [TestMethod]
        public async Task LongLockIsUnavailable()
        {
            using IDisposable ploudLock = await PloudLocks.AcquireAsync(this.path, TimeSpan.FromSeconds(1));

            await this.AssertUpdateFailsAsync("wines", "w1", "\"note\": 80", HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
        }

        [TestMethod]
        public async Task LongSyncFromAnotherProcessIsUnavailable()
        {
            SqliteLockFile lockFile = new SqliteLockFile(string.Concat(this.path, Library.Config.SqliteLockFileExtension));
            Assert.IsTrue(await lockFile.LockAsync(TimeSpan.FromSeconds(1)));

            try
            {
                await this.AssertUpdateFailsAsync("wines", "w1", "\"note\": 80", HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
            }
            finally
            {
                lockFile.Unlock();
            }
        }

        [TestMethod]
        public async Task MissingCellarIsNotCreated()
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/cellar/wines", "nobody", PloudAccess.Write, content: JsonContent.Create(new { name = "x" }));

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.IsFalse(Directory.Exists(this.server.GetCellarDirectory("nobody")));
        }

        [TestMethod]
        public async Task FailedCascadeIsRolledBack()
        {
            Execute(this.path, "create trigger refuse before delete on wine begin select raise(abort, 'refused'); end");

            await this.AssertFailsAsync(HttpMethod.Delete, $"wines/w1?timestamp={await this.GetTimestampAsync("wines/w1")}", null, HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
        }

        [TestMethod]
        public async Task OldSchemaIsStillWritable()
        {
            Execute(this.path, "alter table wine drop column producturl");
            await this.WriteAsync(HttpMethod.Post, "wines", new { id = NewIdentifier, name = "Nouveau" }, HttpStatusCode.Created);
            await this.UpdateAsync("wines", NewIdentifier, "\"note\": 80");

            Assert.AreEqual(80, (await this.GetAsync(string.Concat("wines/", NewIdentifier))).GetProperty("note").GetInt32());
        }

        [TestMethod]
        public async Task PlocIsNotifiedOnceAfterTheLastWrite()
        {
            await this.UpdateAsync("wines", "w1", "\"note\": 80");
            this.time.Advance(TimeSpan.FromSeconds(3));
            await this.UpdateAsync("wines", "w1", "\"note\": 81");
            this.time.Advance(TimeSpan.FromSeconds(3));
            Assert.AreEqual(0, this.server.Ploc.Count(NotificationPath));

            this.time.Advance(TimeSpan.FromSeconds(2));
            await this.server.StopAsync();
            await WaitAsync(() => this.server.Ploc.Count(NotificationPath) > 0);
            JsonElement body = JsonElement.Parse(this.server.Ploc.LastBody(NotificationPath));

            Assert.AreEqual(1, this.server.Ploc.Count(NotificationPath));
            Assert.AreEqual("fake-account-write", body.GetProperty("Token").GetString());
            Assert.IsTrue(Guid.TryParse(body.GetProperty("PublicKey").GetString(), out _));
        }

        [TestMethod]
        public async Task StoppingTheServerNotifiesPloc()
        {
            await this.UpdateAsync("wines", "w1", "\"note\": 80");
            await this.server.StopAsync();

            Assert.AreEqual(1, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        public async Task PlocIsNotifiedBeforeTheTokenIsRevoked()
        {
            int notifications = 0;
            this.server.Ploc.Respond(FakePlocServer.RevokePath, 200);
            this.server.Ploc.Received += path => notifications = path == FakePlocServer.RevokePath ? this.server.Ploc.Count(NotificationPath) : notifications;
            await this.UpdateAsync("wines", "w1", "\"note\": 80");
            using HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/token/revoke", Account, PloudAccess.Write);
            await this.server.StopAsync();

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual(1, notifications);
            Assert.AreEqual(1, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        public async Task FailedWriteIsNotNotified()
        {
            await this.AssertUpdateFailsAsync("wines", "w1", "\"note\": 101", HttpStatusCode.BadRequest, "invalid_parameter", "note");
            await this.server.StopAsync();

            Assert.AreEqual(0, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        public async Task TokenAndContentAreNotLogged()
        {
            this.server.Ploc.Respond(NotificationPath, 503);
            await this.UpdateAsync("wines", "w1", "\"name\": \"Confidentiel\", \"comments\": \"Confidentiel\"");
            await this.AssertUpdateFailsAsync("wines", "w1", "\"country\": \"Confidentiel\"", HttpStatusCode.BadRequest, "invalid_parameter", "country");
            Execute(this.path, "create trigger refuse before update on wine begin select raise(abort, 'refused'); end");
            await this.AssertUpdateFailsAsync("wines", "w1", "\"name\": \"Confidentiel 2\"", HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
            await this.server.StopAsync();

            Assert.IsTrue(this.server.Messages.Any(message => message.Contains("CellarChange.Send()")));
            Assert.IsFalse(this.server.Messages.Any(message => message.Contains("Confidentiel") || message.Contains("fake-") || message.Contains("w1")), string.Join("\n", this.server.Messages));
        }

        [TestMethod]
        public async Task OrderUpdateOnlyChangesSentFields()
        {
            Execute(this.path, "update io set app = 3, appsku = 'sku', apppid = 'pid' where id = 'o1'");
            Dictionary<string, object> before = this.Row("io", "o1");
            await this.UpdateAsync("orders", "o1", "\"comments\": \"Salon\"");
            Dictionary<string, object> after = this.Row("io", "o1");

            CollectionAssert.AreEquivalent(new[] { "comments", "tp", "tm", "sid" }, before.Keys.Where(name => !Equals(before[name], after[name])).ToArray());
            Assert.AreEqual("Salon", this.Load<Order>("o1").Comments);
            Assert.AreNotEqual("Salon", after["comments"]);
        }

        [TestMethod]
        public async Task NullClearsOptionalOrderFields()
        {
            await this.UpdateAsync("orders", "o1", "\"occasion\": \"gift\", \"comments\": \"Salon\", \"consumptions\": 1");
            await this.UpdateAsync("orders", "o1", "\"vendor\": null, \"unitPrice\": null, \"currency\": null, \"occasion\": null, \"comments\": null, \"consumptions\": null");
            JsonElement order = await this.GetAsync("orders/o1");

            foreach (string name in new[] { "vendor", "unitPrice", "currency", "occasion", "comments" })
            {
                Assert.AreEqual(JsonValueKind.Null, order.GetProperty(name).ValueKind, name);
            }

            Assert.AreEqual(6, order.GetProperty("purchases").GetInt32());
            Assert.AreEqual(0, order.GetProperty("consumptions").GetInt32());
        }

        [TestMethod]
        public async Task OrderWithoutWineStaysWritable()
        {
            this.Save<Order>("lost", null, order => order.Purchases = 1);
            await this.UpdateAsync("orders", "lost", "\"comments\": \"Perdu\"");
            JsonElement deleted = await this.DeleteAsync("orders", "lost");

            Assert.AreEqual(0, deleted.GetProperty("saved").GetArrayLength());
            Assert.IsNull(this.Load<Order>("lost"));
        }

        [TestMethod]
        public async Task DeletedObjectIsGone()
        {
            await this.DeleteAsync("orders", "o1");

            Assert.AreEqual(HttpStatusCode.NotFound, (await this.SendAsync(HttpMethod.Get, "orders/o1", null, PloudAccess.Read)).StatusCode);
            await this.AssertFailsAsync(HttpMethod.Patch, "orders/o1", "{ \"timestamp\": 0, \"purchases\": 1 }", HttpStatusCode.NotFound, "object_not_found", null);
            await this.AssertFailsAsync(HttpMethod.Delete, "orders/o1?timestamp=0", null, HttpStatusCode.NotFound, "object_not_found", null);
        }

        [TestMethod]
        [DataRow("deletedObject", "deleted-objects")]
        [DataRow("globalParameter", "global-parameters")]
        [DataRow("ploudSecret", "ploud-secrets")]
        [DataRow("ploud", "ploud")]
        [DataRow("mbw", "mbw")]
        public async Task InternalTypesAreUnknown(string singular, string plural)
        {
            string batch = $"{{ \"operations\": [{{ \"action\": \"delete\", \"type\": \"{singular}\", \"id\": \"{PloudSecret.GlobalIdentifier}\", \"timestamp\": 0 }}] }}";

            await this.AssertFailsAsync(HttpMethod.Post, "batch", batch, HttpStatusCode.NotFound, "unknown_type", null);
            await this.AssertFailsAsync(HttpMethod.Post, plural, "{ \"name\": \"x\" }", HttpStatusCode.NotFound, "unknown_type", null);
            await this.AssertFailsAsync(HttpMethod.Patch, $"{plural}/{PloudSecret.GlobalIdentifier}", "{ \"timestamp\": 0 }", HttpStatusCode.NotFound, "unknown_type", null);
            await this.AssertFailsAsync(HttpMethod.Delete, $"{plural}/{PloudSecret.GlobalIdentifier}?timestamp=0", null, HttpStatusCode.NotFound, "unknown_type", null);
        }

        [TestMethod]
        public async Task SimultaneousCreationsHaveOneWinner()
        {
            HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(1, 8)
                .Select(index => this.SendAsync(HttpMethod.Post, "wines", $"{{ \"id\": \"{NewIdentifier}\", \"name\": \"Vin {index}\" }}")));

            Assert.AreEqual(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.AreEqual(7, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
            Assert.AreEqual(4, (await this.GetAsync("wines?pageSize=1")).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task BatchTargetsAnObjectOnce()
        {
            long timestamp = await this.GetTimestampAsync("wines/w2");
            string update = $"{{ \"action\": \"update\", \"type\": \"wine\", \"id\": \"w2\", \"timestamp\": {timestamp}, \"data\": {{ \"note\": 50 }} }}";
            string delete = $"{{ \"action\": \"delete\", \"type\": \"wine\", \"id\": \"w2\", \"timestamp\": {timestamp} }}";
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{update}, {delete}] }}", HttpStatusCode.BadRequest, "invalid_parameter", "id");

            Assert.AreEqual(1, response.GetProperty("operation").GetInt32());
        }

        [TestMethod]
        public async Task BatchCanDeleteWhatItJustChanged()
        {
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "order", id = NewIdentifier, data = new { wine = "w1", purchases = 6 } },
                    new { action = "update", type = "order", id = "o1", timestamp = await this.GetTimestampAsync("orders/o1"), data = new { purchases = 7 } },
                    new { action = "delete", type = "wine", id = "w1", timestamp = await this.GetTimestampAsync("wines/w1") }
                }
            });
            string[] deleted = changes.GetProperty("deleted").EnumerateArray().Select(item => item.GetProperty("id").GetString()).ToArray();

            CollectionAssert.AreEquivalent(new[] { "rackItem", "rackItem" }, changes.GetProperty("saved").EnumerateArray().Select(item => item.GetProperty("type").GetString()).ToArray());
            CollectionAssert.AreEquivalent(new[] { NewIdentifier, "o1", "o2", "t1", "svg", "png", "html", "empty", "w1" }, deleted);
            Assert.IsNull(this.Load<Order>(NewIdentifier));
            CollectionAssert.AreEquivalent(deleted, new Cellar(this.path).GetAll<DeletedObject>().Select(deletedObject => deletedObject.Identifier).ToArray());
        }

        [TestMethod]
        public async Task BatchChecksTheTimestampsReadBeforeIt()
        {
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "update", type = "wine", id = "w1", timestamp = await this.GetTimestampAsync("wines/w1"), data = new { note = 60 } },
                    new { action = "delete", type = "order", id = "o1", timestamp = await this.GetTimestampAsync("orders/o1") },
                    new { action = "update", type = "order", id = "o2", timestamp = await this.GetTimestampAsync("orders/o2"), data = new { consumptions = 3 } }
                }
            });
            JsonElement wine = Saved(changes, "wine");

            Assert.AreEqual(60, wine.GetProperty("note").GetInt32());
            Assert.AreEqual(2, wine.GetProperty("bottles").GetInt32());
            Assert.AreEqual(wine.GetProperty("timestamp").GetInt64(), await this.GetTimestampAsync("wines/w1"));
            Assert.AreEqual(2, changes.GetProperty("saved").GetArrayLength());
        }

        [TestMethod]
        public async Task ChangedPlacesNeverContradictEachOther()
        {
            Dictionary<string, string> parents = new Dictionary<string, string>
            {
                [CellarFixture.Margaux] = CellarFixture.Bordeaux,
                [CellarFixture.Bordeaux] = CellarFixture.France,
                ["other-appellation"] = "other-region",
                ["other-region"] = "other"
            };
            string[][] choices =
            {
                new[] { "-", null, CellarFixture.France, "other" },
                new[] { "-", null, CellarFixture.Bordeaux, "other-region", "free-region" },
                new[] { "-", null, CellarFixture.Margaux, "other-appellation", "free-appellation" }
            };
            string[] names = { "country", "region", "appellation" };
            this.SavePlaces();
            this.Save<Region>("free-region", "Libre");

            foreach (string[] start in new[] { new[] { CellarFixture.France, CellarFixture.Bordeaux, CellarFixture.Margaux }, new[] { "other", "free-region", "free-appellation" } })
            {
                foreach (string[] sent in choices[0].SelectMany(country => choices[1].SelectMany(region => choices[2].Select(appellation => new[] { country, region, appellation }))))
                {
                    this.Save<Wine>("place", "Lieu", wine => (wine.Country, wine.Region, wine.Appellation, wine.Timestamp) = (start[0], start[1], start[2], 5));
                    string fields = string.Concat(Enumerable.Range(0, 3).Where(index => sent[index] != "-").Select(index => $", \"{names[index]}\": {JsonSerializer.Serialize(sent[index])}"));
                    HttpResponseMessage response = await this.SendAsync(HttpMethod.Patch, "wines/place", $"{{ \"timestamp\": 5{fields} }}");
                    Wine wine = this.Load<Wine>("place");
                    string[] stored = { wine.Country, wine.Region, wine.Appellation };
                    string label = $"{string.Join("/", start)} + {string.Join("/", sent)} = {string.Join("/", stored)}";

                    if (response.StatusCode == HttpStatusCode.BadRequest)
                    {
                        CollectionAssert.AreEqual(start, stored, label);

                        continue;
                    }

                    Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, label);

                    for (int index = 0; index < 3; index++)
                    {
                        Assert.IsTrue(sent[index] == "-" || sent[index] == stored[index], label);
                        Assert.IsTrue(index == 0 || stored[index] == null || !parents.ContainsKey(stored[index]) || parents[stored[index]] == stored[index - 1], label);
                    }
                }
            }
        }

        [TestMethod]
        public async Task PhoneCannotRestoreADeletedWine()
        {
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            await this.DeleteAsync("wines", "w1");
            Wine wine = new Wine { Identifier = "w1", Name = "Hors ligne", DeviceIdentifier = "device", Timestamp = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds() };
            SyncObjects objects = new SyncObjects { Wines = new PloudObjectCollection<Wine> { wine } };
            SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = 1, Objects = objects }, settings);

            Assert.IsNull(this.Load<Wine>("w1"));
            CollectionAssert.Contains(response.Objects.DeletedObjects.Select(deletedObject => deletedObject.Identifier).ToArray(), "w1");
        }

        [TestMethod]
        public async Task PhoneSyncAndWritesDoNotLoseEachOther()
        {
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            List<Task<SyncResponse>> syncs = new List<Task<SyncResponse>>();
            List<Task<HttpResponseMessage>> writes = new List<Task<HttpResponseMessage>>();

            for (int i = 0; i < 10; i++)
            {
                Wine wine = new Wine { Identifier = string.Concat("phone-", i), Name = "Téléphone", DeviceIdentifier = "device", Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
                SyncObjects objects = new SyncObjects { Wines = new PloudObjectCollection<Wine> { wine } };
                syncs.Add(Task.Run(() => service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = 1, Objects = objects }, settings)));
                writes.Add(this.SendAsync(HttpMethod.Post, "wines", $"{{ \"name\": \"API {i}\" }}"));
            }

            SyncResponse[] responses = await Task.WhenAll(syncs);
            HttpResponseMessage[] created = await Task.WhenAll(writes);

            Assert.IsTrue(responses.All(response => response != null));
            Assert.IsTrue(created.All(response => response.StatusCode == HttpStatusCode.Created));
            Assert.AreEqual(23, (await this.GetAsync("wines?pageSize=1")).GetProperty("totalItems").GetInt32());
        }

        [TestMethod]
        public async Task WriteStaysInTheCellarOfTheToken()
        {
            string other = this.server.GetCellarPath("other");
            File.Copy(template, other);
            byte[] before = File.ReadAllBytes(other);
            await this.UpdateAsync("wines", "w1", "\"note\": 80");
            await this.server.StopAsync();

            CollectionAssert.AreEqual(before, File.ReadAllBytes(other));
            Assert.AreEqual(80, this.Load<Wine>("w1").Note);
            Assert.AreEqual(1, this.server.Ploc.Count(NotificationPath));
            Assert.AreEqual("fake-account-write", JsonElement.Parse(this.server.Ploc.LastBody(NotificationPath)).GetProperty("Token").GetString());
        }

        [TestMethod]
        public async Task PlacedBottleKeepsTheStock()
        {
            JsonElement changes = await this.UpdateAsync("rack-items", "ri4", "\"wine\": \"w1\"");

            Assert.AreEqual("w1", Saved(changes, "rackItem").GetProperty("wine").GetProperty("id").GetString());
            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("w1", this.Load<RackItem>("ri4").Wine);
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task StockCoversPlacedBottles()
        {
            JsonElement changes = await this.UpdateAsync("rack-items", "ri4", "\"wine\": \"w'3\"");

            Assert.AreEqual(2, Saved(changes, "wine").GetProperty("bottles").GetInt32());
        }

        [TestMethod]
        [DataRow("{}", 1, 6)]
        [DataRow("{ \"purchases\": 6 }", 6, 11)]
        public async Task PlacedBottleCanBePurchased(string order, int purchases, int bottles)
        {
            JsonElement changes = await this.UpdateAsync("rack-items", "ri4", $"\"wine\": \"w1\", \"order\": {order}");
            JsonElement saved = Saved(changes, "order");

            Assert.AreEqual("w1", saved.GetProperty("wine").GetProperty("id").GetString());
            Assert.AreEqual(purchases, saved.GetProperty("purchases").GetInt32());
            Assert.AreEqual(0, saved.GetProperty("consumptions").GetInt32());
            Assert.AreEqual(bottles, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task ConsumedBottleLeavesItsSlot()
        {
            const string Order = "{ \"date\": \"2024-06-01T10:00:00Z\", \"occasion\": \"party\", \"unitPrice\": 12.5, \"currency\": \"EUR\", \"vendor\": \"vendor\", \"comments\": \"Bu\" }";
            JsonElement changes = await this.UpdateAsync("rack-items", "ri2", $"\"wine\": null, \"order\": {Order}");
            Order order = this.Load<Order>(Saved(changes, "order").GetProperty("id").GetString());

            Assert.AreEqual(JsonValueKind.Null, Saved(changes, "rackItem").GetProperty("wine").ValueKind);
            Assert.AreEqual(4, Saved(changes, "wine").GetProperty("bottles").GetInt32());
            Assert.AreEqual("w1", order.Wine);
            Assert.AreEqual(1, order.Consumptions);
            Assert.AreEqual(0, order.Purchases);
            Assert.AreEqual(OccasionType.Party, order.Occasion);
            Assert.AreEqual("vendor", order.Vendor);
            Assert.AreEqual("Bu", order.Comments);
            Assert.AreEqual(12.5f, order.UnitPrice);
            Assert.AreEqual(new DateTime(2024, 6, 1, 10, 0, 0, DateTimeKind.Utc), order.When.ToUniversalTime());
        }

        [TestMethod]
        public async Task ConsumedBottleLowersAFullyPlacedStock()
        {
            JsonElement changes = await this.UpdateAsync("rack-items", "ri3", "\"wine\": null, \"order\": {}");

            Assert.AreEqual(0, Saved(changes, "wine").GetProperty("bottles").GetInt32());
        }

        [TestMethod]
        public async Task RemovedBottleStaysInTheStock()
        {
            JsonElement changes = await this.UpdateAsync("rack-items", "ri2", "\"wine\": null");

            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task BottleMovesToAnotherSlot()
        {
            JsonElement changes = await this.UpdateAsync("rack-items", "ri2", "\"moveTo\": \"ri4\"");

            CollectionAssert.AreEquivalent(new[] { "ri2", "ri4" }, changes.GetProperty("saved").EnumerateArray().Select(item => item.GetProperty("data").GetProperty("id").GetString()).ToArray());
            Assert.IsNull(this.Load<RackItem>("ri2").Wine);
            Assert.AreEqual("w1", this.Load<RackItem>("ri4").Wine);
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        [DataRow("ri2", "\"wine\": \"w2\"", HttpStatusCode.Conflict, "slot_occupied", null)]
        [DataRow("ri2", "\"moveTo\": \"ri3\"", HttpStatusCode.Conflict, "slot_occupied", null)]
        [DataRow("ri2", "\"moveTo\": \"ri2\"", HttpStatusCode.BadRequest, "invalid_parameter", "moveTo")]
        [DataRow("ri2", "\"moveTo\": \"none\"", HttpStatusCode.BadRequest, "invalid_parameter", "moveTo")]
        [DataRow("ri2", "\"moveTo\": null", HttpStatusCode.BadRequest, "invalid_parameter", "moveTo")]
        [DataRow("ri2", "\"moveTo\": \"outside\"", HttpStatusCode.BadRequest, "invalid_parameter", "moveTo")]
        [DataRow("ri2", "\"moveTo\": \"lost\"", HttpStatusCode.BadRequest, "invalid_parameter", "moveTo")]
        [DataRow("ri4", "\"moveTo\": \"ri2\"", HttpStatusCode.BadRequest, "invalid_parameter", "moveTo")]
        [DataRow("ri2", "\"moveTo\": \"ri4\", \"wine\": null", HttpStatusCode.BadRequest, "invalid_parameter", "wine")]
        [DataRow("ri2", "\"moveTo\": \"ri4\", \"order\": {}", HttpStatusCode.BadRequest, "invalid_parameter", "order")]
        [DataRow("outside", "\"wine\": \"w1\"", HttpStatusCode.BadRequest, "invalid_parameter", "wine")]
        [DataRow("lost", "\"wine\": \"w1\"", HttpStatusCode.BadRequest, "invalid_parameter", "wine")]
        [DataRow("ri4", "\"wine\": \"none\"", HttpStatusCode.BadRequest, "invalid_parameter", "wine")]
        [DataRow("ri4", "\"wine\": null, \"order\": {}", HttpStatusCode.BadRequest, "invalid_parameter", "order")]
        [DataRow("ri4", "\"wine\": \"w1\", \"order\": null", HttpStatusCode.BadRequest, "invalid_parameter", "order")]
        [DataRow("ri4", "\"wine\": \"w1\", \"order\": { \"consumptions\": 1 }", HttpStatusCode.BadRequest, "invalid_parameter", "order.consumptions")]
        [DataRow("ri4", "\"wine\": \"w1\", \"order\": { \"purchases\": 0 }", HttpStatusCode.BadRequest, "invalid_parameter", "order.purchases")]
        [DataRow("ri4", "\"wine\": \"w1\", \"order\": { \"vendor\": \"none\" }", HttpStatusCode.BadRequest, "invalid_parameter", "order.vendor")]
        [DataRow("ri4", "\"wine\": \"w1\", \"order\": { \"wine\": \"w2\" }", HttpStatusCode.BadRequest, "unknown_parameter", "order.wine")]
        [DataRow("ri2", "\"wine\": null, \"order\": { \"purchases\": 1 }", HttpStatusCode.BadRequest, "invalid_parameter", "order.purchases")]
        [DataRow("ri2", "\"wine\": null, \"order\": { \"consumptions\": 0 }", HttpStatusCode.BadRequest, "invalid_parameter", "order.consumptions")]
        [DataRow("orphan", "\"wine\": null, \"order\": {}", HttpStatusCode.BadRequest, "invalid_parameter", "order")]
        [DataRow("ri4", "\"wine\": \"w1\", \"order\": {}, \"row\": 1", HttpStatusCode.BadRequest, "unknown_parameter", "row")]
        public async Task InvalidSlotChangesAreRejected(string identifier, string fields, HttpStatusCode statusCode, string error, string parameter)
        {
            this.Save<RackItem>("outside", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 4, 0));
            this.Save<RackItem>("lost", null, rackItem => rackItem.Rack = "none");
            this.Save<RackItem>("orphan", null, rackItem => (rackItem.Rack, rackItem.Wine) = ("rack-a", "gone"));

            await this.AssertUpdateFailsAsync("rack-items", identifier, fields, statusCode, error, parameter);
        }

        [TestMethod]
        public async Task BatchHandlesBottles()
        {
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "wine", id = NewIdentifier, data = new { name = "Lot" } },
                    new { action = "update", type = "rackItem", id = "ri2", timestamp = await this.GetTimestampAsync("rack-items/ri2"), data = new { wine = (string)null, order = new { occasion = "enjoy" } } },
                    new { action = "update", type = "rackItem", id = "ri3", timestamp = await this.GetTimestampAsync("rack-items/ri3"), data = new { moveTo = "ri2" } },
                    new { action = "update", type = "rackItem", id = "ri4", timestamp = await this.GetTimestampAsync("rack-items/ri4"), data = new { wine = NewIdentifier, order = new { purchases = 3 } } }
                }
            });

            Assert.AreEqual("w'3", this.Load<RackItem>("ri2").Wine);
            Assert.IsNull(this.Load<RackItem>("ri3").Wine);
            Assert.AreEqual(NewIdentifier, this.Load<RackItem>("ri4").Wine);
            Assert.AreEqual(4, this.Load<Wine>("w1").Bottles);
            Assert.AreEqual(3, this.Load<Wine>(NewIdentifier).Bottles);
            Assert.AreEqual(7, changes.GetProperty("saved").GetArrayLength());
        }

        [TestMethod]
        public async Task BatchSwapsTwoBottles()
        {
            object Move(string identifier, string target, long timestamp) => new { action = "update", type = "rackItem", id = identifier, timestamp, data = new { moveTo = target } };

            await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new[]
                {
                    Move("ri2", "ri4", await this.GetTimestampAsync("rack-items/ri2")),
                    Move("ri3", "ri2", await this.GetTimestampAsync("rack-items/ri3")),
                    Move("ri4", "ri3", await this.GetTimestampAsync("rack-items/ri4"))
                }
            });

            Assert.AreEqual("w'3", this.Load<RackItem>("ri2").Wine);
            Assert.AreEqual("w1", this.Load<RackItem>("ri3").Wine);
            Assert.IsNull(this.Load<RackItem>("ri4").Wine);
        }

        [TestMethod]
        public async Task DocumentUpdatesAreRejectedWithoutACellar()
        {
            File.Delete(this.path);
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Patch, "documents/png", "{ \"timestamp\": 1 }");

            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
            Assert.AreEqual("type_not_editable", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
        }

        [TestMethod]
        [DataRow("ri2", "\"order\": {}")]
        [DataRow("ri2", "\"wine\": \"w1\", \"order\": {}")]
        public async Task OrderNeedsASlotChange(string identifier, string fields)
        {
            await this.AssertUpdateFailsAsync("rack-items", identifier, fields, HttpStatusCode.BadRequest, "invalid_parameter", "order");
        }

        [TestMethod]
        public async Task FailedBatchKeepsTheBottle()
        {
            string consume = $"{{ \"action\": \"update\", \"type\": \"rackItem\", \"id\": \"ri2\", \"timestamp\": {await this.GetTimestampAsync("rack-items/ri2")}, \"data\": {{ \"wine\": null, \"order\": {{}} }} }}";
            string move = $"{{ \"action\": \"update\", \"type\": \"rackItem\", \"id\": \"ri3\", \"timestamp\": {await this.GetTimestampAsync("rack-items/ri3")}, \"data\": {{ \"moveTo\": \"ri1\" }} }}";
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{consume}, {move}] }}", HttpStatusCode.BadRequest, "invalid_parameter", "data.moveTo");

            Assert.AreEqual(1, response.GetProperty("operation").GetInt32());
        }

        [TestMethod]
        public async Task UnplacedBottleWithoutPurchaseIsLostByTheNextOrder()
        {
            await this.UpdateAsync("rack-items", "ri4", "\"wine\": \"w'3\"");
            await this.UpdateAsync("rack-items", "ri4", "\"wine\": null");
            Assert.AreEqual(2, this.Load<Wine>("w'3").Bottles);

            await this.UpdateAsync("rack-items", "ri3", "\"wine\": null, \"order\": {}");
            Assert.AreEqual(0, this.Load<Wine>("w'3").Bottles);
        }

        [TestMethod]
        public async Task BlankWineIsAnEmptySlot()
        {
            this.Save<RackItem>("blank", null, rackItem => (rackItem.Rack, rackItem.Wine) = ("rack-a", string.Empty));

            Assert.AreEqual(0, (await this.UpdateAsync("rack-items", "blank", "\"wine\": null")).GetProperty("saved").GetArrayLength());
            await this.UpdateAsync("rack-items", "ri2", "\"moveTo\": \"blank\"");
            Assert.AreEqual("w1", this.Load<RackItem>("blank").Wine);
        }

        [TestMethod]
        public async Task BatchDeletesTheWineItJustPlaced()
        {
            await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "update", type = "rackItem", id = "ri4", timestamp = await this.GetTimestampAsync("rack-items/ri4"), data = new { wine = "w1", order = new { } } },
                    new { action = "delete", type = "wine", id = "w1", timestamp = await this.GetTimestampAsync("wines/w1") }
                }
            });

            Assert.IsNull(this.Load<Wine>("w1"));
            Assert.IsNull(this.Load<RackItem>("ri4").Wine);
            Assert.IsFalse(new Cellar(this.path).GetAll<Order>().Any(order => order.Wine == "w1"));
        }

        [TestMethod]
        public async Task PhonesReceiveMovedBottles()
        {
            long source = this.Load<RackItem>("ri2").Timestamp;
            long target = this.Load<RackItem>("ri4").Timestamp;
            await this.UpdateAsync("rack-items", "ri2", "\"moveTo\": \"ri4\"");

            Assert.IsTrue(this.Load<RackItem>("ri2").Timestamp > source);
            Assert.IsTrue(this.Load<RackItem>("ri4").Timestamp > target);
            Assert.AreEqual("ploud-v2", this.Load<RackItem>("ri2").DeviceIdentifier);
            Assert.AreEqual("ploud-v2", this.Load<RackItem>("ri4").DeviceIdentifier);
        }

        [TestMethod]
        public async Task RackIsCreatedWithItsSlots()
        {
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "racks", new { name = "Nouveau", rows = 2, columns = 3, populateRackItems = true }, HttpStatusCode.Created);
            JsonElement[] saved = changes.GetProperty("saved").EnumerateArray().ToArray();
            JsonElement rack = saved[0].GetProperty("data");
            string identifier = rack.GetProperty("id").GetString();

            Assert.AreEqual("rack", saved[0].GetProperty("type").GetString());
            Assert.AreEqual("bothNumeric", rack.GetProperty("gridLabel").GetString());
            Assert.AreEqual("default", rack.GetProperty("gridDirection").GetString());
            Assert.AreEqual(7, saved.Length);

            RackItem[] rackItems = new Cellar(this.path).GetAll<RackItem>().Where(rackItem => rackItem.Rack == identifier).ToArray();
            CollectionAssert.AreEquivalent(new[] { (0, 0), (0, 1), (0, 2), (1, 0), (1, 1), (1, 2) }, rackItems.Select(rackItem => (rackItem.Row, rackItem.Column)).ToArray());

            foreach (RackItem rackItem in rackItems)
            {
                Assert.IsTrue(Guid.TryParseExact(rackItem.Identifier, "D", out _));
                Assert.IsNull(rackItem.Wine);
                Assert.AreEqual(RackItemType.Round, rackItem.Type);
                Assert.AreEqual(RackItemContentAlignment.MiddleCenter, rackItem.ContentAlignment);
                Assert.AreEqual("ploud-v2", rackItem.DeviceIdentifier);
                Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeMilliseconds(), rackItem.Timestamp);
            }

            await this.UpdateAsync("rack-items", rackItems[0].Identifier, "\"wine\": \"w1\"");
            Assert.AreEqual("w1", this.Load<RackItem>(rackItems[0].Identifier).Wine);
        }

        [TestMethod]
        public async Task RackIsCreatedWithTheSentSlots()
        {
            const string RackItemIdentifier = "5d0c2f0e-3d43-4d0b-8a5e-0d6f3c1b7a90";
            JsonElement body = JsonElement.Parse($$"""
                {
                  "id": "{{NewIdentifier}}", "name": "Étagère", "rows": 3, "columns": 4, "model": "M-1", "comments": "Au fond",
                  "gridLabel": "none", "gridDirection": "reverseXY", "gridCustomNaming": { "x": 2, "y": 1 },
                  "intervals": [{ "type": "row", "value": 2 }, { "type": "column", "value": 0 }],
                  "rackItems": [
                    { "id": "{{RackItemIdentifier}}", "row": 2, "column": 3, "shape": "round", "display": "large", "contentAlignment": "topLeft", "tags": "a,b", "qrCode": "QR", "wine": "w2" },
                    { "row": 0, "column": 0, "contentAlignment": null }
                  ]
                }
                """);
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "racks", body, HttpStatusCode.Created);
            JsonElement rack = await this.GetAsync(string.Concat("racks/", NewIdentifier));

            foreach (JsonProperty expected in body.EnumerateObject().Where(property => property.Name != "rackItems"))
            {
                Assert.AreEqual(JsonSerializer.Serialize(expected.Value), JsonSerializer.Serialize(rack.GetProperty(expected.Name)), expected.Name);
            }

            Assert.AreEqual("2-0;0-1;", this.Load<Rack>(NewIdentifier).Intervals);
            Assert.AreEqual(RackLegendType.None, this.Load<Rack>(NewIdentifier).Legend);

            JsonElement rackItem = await this.GetAsync(string.Concat("rack-items/", RackItemIdentifier));

            foreach (string name in new[] { "row", "column", "shape", "display", "contentAlignment", "tags", "qrCode" })
            {
                Assert.AreEqual(body.GetProperty("rackItems")[0].GetProperty(name).GetRawText(), rackItem.GetProperty(name).GetRawText(), name);
            }

            Assert.AreEqual(NewIdentifier, rackItem.GetProperty("rack").GetProperty("id").GetString());
            Assert.AreEqual("w2", rackItem.GetProperty("wine").GetProperty("id").GetString());
            Assert.AreEqual(1, this.Load<Wine>("w2").Bottles);
            Assert.AreEqual(4, changes.GetProperty("saved").GetArrayLength());

            RackItem other = new Cellar(this.path).GetAll<RackItem>().Single(item => item.Rack == NewIdentifier && item.Identifier != RackItemIdentifier);
            Assert.AreEqual(RackItemContentAlignment.MiddleCenter, other.ContentAlignment);
        }

        [TestMethod]
        [DataRow("\"rows\": 1, \"columns\": 1, \"populateRackItems\": true", "invalid_parameter", "name")]
        [DataRow("\"name\": \"a\", \"columns\": 1, \"populateRackItems\": true", "invalid_parameter", "rows")]
        [DataRow("\"name\": \"a\", \"rows\": 1, \"columns\": null, \"populateRackItems\": true", "invalid_parameter", "columns")]
        [DataRow("\"name\": \"a\", \"rows\": 0, \"columns\": 1, \"populateRackItems\": true", "invalid_parameter", "rows")]
        [DataRow("\"name\": \"a\", \"rows\": 1, \"columns\": 51, \"populateRackItems\": true", "invalid_parameter", "columns")]
        [DataRow("\"name\": \"a\", \"rows\": 51, \"columns\": 1, \"populateRackItems\": true", "invalid_parameter", "rows")]
        [DataRow("{0}", "invalid_parameter", "rackItems")]
        [DataRow("{0}, \"populateRackItems\": false", "invalid_parameter", "rackItems")]
        [DataRow("{0}, \"populateRackItems\": 1", "invalid_parameter", "populateRackItems")]
        [DataRow("{0}, \"populateRackItems\": true, \"rackItems\": [{ \"row\": 0, \"column\": 0 }]", "invalid_parameter", "rackItems")]
        [DataRow("{0}, \"rackItems\": []", "invalid_parameter", "rackItems")]
        [DataRow("{0}, \"rackItems\": null", "invalid_parameter", "rackItems")]
        [DataRow("{0}, \"rackItems\": [1]", "invalid_parameter", "rackItems[0]")]
        [DataRow("{0}, \"rackItems\": [{ \"column\": 0 }]", "invalid_parameter", "rackItems[0].row")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 2, \"column\": 0 }]", "invalid_parameter", "rackItems[0].row")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0 }, { \"row\": 0, \"column\": 0 }]", "invalid_parameter", "rackItems[1].column")]
        [DataRow("{0}, \"rackItems\": [{ \"id\": \"x\", \"row\": 0, \"column\": 0 }]", "invalid_parameter", "rackItems[0].id")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"wine\": \"none\" }]", "invalid_parameter", "rackItems[0].wine")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"shape\": \"star\" }]", "invalid_parameter", "rackItems[0].shape")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"shape\": \"square\" }]", "invalid_parameter", "rackItems[0].shape")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"shape\": \"hexagon\" }]", "invalid_parameter", "rackItems[0].shape")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"shape\": \"box\" }]", "invalid_parameter", "rackItems[0].shape")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"shape\": \"custom\" }]", "invalid_parameter", "rackItems[0].shape")]
        [DataRow("{0}, \"rackItems\": [{ \"row\": 0, \"column\": 0, \"order\": {} }]", "unknown_parameter", "rackItems[0].order")]
        [DataRow("{0}, \"populateRackItems\": true, \"gridLabel\": \"x\"", "invalid_parameter", "gridLabel")]
        [DataRow("{0}, \"populateRackItems\": true, \"gridCustomNaming\": { \"x\": 201 }", "invalid_parameter", "gridCustomNaming.x")]
        [DataRow("{0}, \"populateRackItems\": true, \"intervals\": [{ \"type\": \"row\", \"value\": 2 }]", "invalid_parameter", "intervals[0].value")]
        [DataRow("{0}, \"populateRackItems\": true, \"intervals\": [{ \"value\": 1 }]", "invalid_parameter", "intervals[0].type")]
        [DataRow("{0}, \"populateRackItems\": true, \"intervals\": [{ \"type\": \"row\", \"value\": 1 }, { \"type\": \"row\", \"value\": 1 }]", "invalid_parameter", "intervals[1].value")]
        [DataRow("{0}, \"populateRackItems\": true, \"sizeMode\": 1", "unknown_parameter", "sizeMode")]
        public async Task InvalidRacksAreRejected(string fields, string error, string parameter)
        {
            string body = fields.Replace("{0}", "\"name\": \"a\", \"rows\": 2, \"columns\": 2");

            await this.AssertFailsAsync(HttpMethod.Post, "racks", $"{{ {body} }}", HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        public async Task UsedSlotIdentifierIsAConflict()
        {
            string slot = $"{{ \"id\": \"{NewIdentifier}\", \"row\": 0, \"column\": 0 }}";
            string otherSlot = $"{{ \"id\": \"{NewIdentifier}\", \"row\": 0, \"column\": 1 }}";

            await this.AssertFailsAsync(HttpMethod.Post, "racks", $"{{ \"name\": \"a\", \"rows\": 1, \"columns\": 2, \"rackItems\": [{slot}, {otherSlot}] }}", HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task BatchLimitsTheCreatedSlots()
        {
            object Create(int rows, int columns) => new { action = "create", type = "rack", data = new { name = "Grand", rows, columns, populateRackItems = true } };

            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new { operations = Enumerable.Repeat(Create(RackEditor.MaxRows, RackEditor.MaxColumns), 4).ToArray() });
            Assert.AreEqual(10004, changes.GetProperty("saved").GetArrayLength());

            string body = JsonSerializer.Serialize(new { operations = Enumerable.Repeat(Create(RackEditor.MaxRows, RackEditor.MaxColumns), 4).Append(Create(1, 1)).ToArray() });
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", body, HttpStatusCode.BadRequest, "invalid_parameter", "data.populateRackItems");
            Assert.AreEqual(4, response.GetProperty("operation").GetInt32());
        }

        [TestMethod]
        [DataRow("racks", "rack-a", "\"name\": null", HttpStatusCode.BadRequest, "invalid_parameter", "name")]
        [DataRow("racks", "rack-a", "\"rows\": null", HttpStatusCode.BadRequest, "invalid_parameter", "rows")]
        [DataRow("racks", "rack-a", "\"columns\": 51", HttpStatusCode.BadRequest, "invalid_parameter", "columns")]
        [DataRow("racks", "rack-a", "\"columns\": 5", HttpStatusCode.Conflict, "slot_occupied", null)]
        [DataRow("racks", "rack-a", "\"rackItems\": []", HttpStatusCode.BadRequest, "unknown_parameter", "rackItems")]
        [DataRow("racks", "rack-a", "\"intervals\": [{ \"type\": \"row\", \"value\": 4 }]", HttpStatusCode.BadRequest, "invalid_parameter", "intervals[0].value")]
        [DataRow("rack-items", "ri4", "\"shape\": \"round\"", HttpStatusCode.BadRequest, "unknown_parameter", "shape")]
        [DataRow("rack-items", "ri4", "\"rack\": \"rack-b\"", HttpStatusCode.BadRequest, "unknown_parameter", "rack")]
        [DataRow("rack-items", "ri4", "\"display\": \"huge\"", HttpStatusCode.BadRequest, "invalid_parameter", "display")]
        [DataRow("racks", "rack-a", "\"rows\": 3, \"intervals\": [{ \"type\": \"row\", \"value\": 3 }]", HttpStatusCode.BadRequest, "invalid_parameter", "intervals[0].value")]
        [DataRow("rack-items", "ri4", "\"column\": 0", HttpStatusCode.BadRequest, "unknown_parameter", "column")]
        [DataRow("rack-items", "ri4", "\"row\": 1", HttpStatusCode.BadRequest, "unknown_parameter", "row")]
        public async Task InvalidRackChangesAreRejected(string type, string identifier, string fields, HttpStatusCode statusCode, string error, string parameter)
        {
            await this.AssertUpdateFailsAsync(type, identifier, fields, statusCode, error, parameter);
        }

        [TestMethod]
        public async Task RackUpdateOnlyChangesSentFields()
        {
            Dictionary<string, object> before = this.Row("rack", "rack-a");
            this.time.Advance(TimeSpan.FromSeconds(5));
            JsonElement changes = await this.UpdateAsync("racks", "rack-a", "\"model\": \"M-2\", \"gridCustomNaming\": { \"y\": 3 }");
            Dictionary<string, object> after = this.Row("rack", "rack-a");

            CollectionAssert.AreEquivalent(new[] { "model", "customnamingy", "tp", "tm", "sid" }, before.Keys.Where(name => !Equals(before[name], after[name])).ToArray());
            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());

            await this.UpdateAsync("racks", "rack-a", "\"model\": null, \"gridLabel\": null, \"gridDirection\": null, \"gridCustomNaming\": null, \"intervals\": null");
            Rack rack = this.Load<Rack>("rack-a");
            Assert.IsTrue(string.IsNullOrEmpty(rack.Model));
            Assert.IsTrue(string.IsNullOrEmpty(rack.Intervals));
            Assert.AreEqual(RackLegendType.BothNumeric, rack.Legend);
            Assert.AreEqual(RackNamingType.Default, rack.Naming);
            Assert.AreEqual((0, 0), (rack.CustomNamingX, rack.CustomNamingY));
        }

        [TestMethod]
        public async Task ReducedRackLosesItsEmptySlots()
        {
            this.Save<RackItem>("last", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 3, 0));
            await this.UpdateAsync("racks", "rack-a", "\"intervals\": [{ \"type\": \"row\", \"value\": 3 }, { \"type\": \"column\", \"value\": 3 }]");
            JsonElement changes = await this.UpdateAsync("racks", "rack-a", "\"rows\": 3");

            Assert.AreEqual("last", changes.GetProperty("deleted").EnumerateArray().Single().GetProperty("id").GetString());
            Assert.IsNull(this.Load<RackItem>("last"));
            Assert.IsNotNull(this.Load<RackItem>("ri4"));
            Assert.AreEqual(3, this.Load<Rack>("rack-a").Rows);
            Assert.AreEqual("3-1;", this.Load<Rack>("rack-a").Intervals);
        }

        [TestMethod]
        public async Task PopulateCreatesTheMissingSlots()
        {
            JsonElement changes = await this.UpdateAsync("racks", "rack-a", "\"rows\": 5, \"populateRackItems\": true");
            RackItem[] rackItems = new Cellar(this.path).GetAll<RackItem>().Where(rackItem => rackItem.Rack == "rack-a").ToArray();

            Assert.AreEqual(28, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual(30, rackItems.Select(rackItem => (rackItem.Row, rackItem.Column)).Distinct().Count());
            Assert.AreEqual(30, rackItems.Length);
            Assert.AreEqual("w1", this.Load<RackItem>("ri2").Wine);
            Assert.AreEqual(0, (await this.UpdateAsync("racks", "rack-a", "\"populateRackItems\": true")).GetProperty("saved").GetArrayLength());
        }

        [TestMethod]
        public async Task SlotIsCreatedInAnExistingRack()
        {
            await this.WriteAsync(HttpMethod.Post, "rack-items", new { id = NewIdentifier, rack = "rack-a", row = 1, column = 1, tags = "a", wine = "w2" }, HttpStatusCode.Created);
            RackItem rackItem = this.Load<RackItem>(NewIdentifier);

            Assert.AreEqual(("rack-a", 1, 1, "a", "w2"), (rackItem.Rack, rackItem.Row, rackItem.Column, rackItem.Tags, rackItem.Wine));
            Assert.AreEqual(RackItemContentAlignment.MiddleCenter, rackItem.ContentAlignment);
            Assert.AreEqual(1, this.Load<Wine>("w2").Bottles);
        }

        [TestMethod]
        [DataRow("\"row\": 0, \"column\": 0", "rack")]
        [DataRow("\"rack\": \"none\", \"row\": 0, \"column\": 0", "rack")]
        [DataRow("\"rack\": \"rack-a\", \"row\": 4, \"column\": 0", "row")]
        [DataRow("\"rack\": \"rack-a\", \"row\": 0", "column")]
        [DataRow("\"rack\": \"rack-a\", \"row\": 0, \"column\": 3", "column")]
        [DataRow("\"rack\": \"rack-a\", \"row\": 0, \"column\": 0, \"shape\": \"box\"", "shape")]
        [DataRow("\"rack\": \"rack-b\", \"row\": 0, \"column\": 0", "column")]
        public async Task InvalidSlotsAreRejected(string fields, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, "rack-items", $"{{ {fields} }}", HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        public async Task SlotDetailsAreWritable()
        {
            await this.UpdateAsync("rack-items", "ri2", "\"display\": \"small\", \"contentAlignment\": \"topLeft\", \"tags\": \"a,b\", \"qrCode\": \"QR\"");
            RackItem rackItem = this.Load<RackItem>("ri2");
            Assert.AreEqual((RackItemDisplayType.Small, RackItemContentAlignment.TopLeft, "a,b", "QR"), (rackItem.Display, rackItem.ContentAlignment, rackItem.Tags, rackItem.QrCode));
            Assert.AreEqual(("w1", RackItemType.Hexagon), (rackItem.Wine, rackItem.Type));

            await this.UpdateAsync("rack-items", "ri2", "\"moveTo\": \"ri4\", \"tags\": null, \"contentAlignment\": null");
            rackItem = this.Load<RackItem>("ri2");
            Assert.IsNull(rackItem.Wine);
            Assert.IsTrue(string.IsNullOrEmpty(rackItem.Tags));
            Assert.AreEqual(RackItemContentAlignment.MiddleCenter, rackItem.ContentAlignment);
            Assert.AreEqual("w1", this.Load<RackItem>("ri4").Wine);
        }

        [TestMethod]
        public async Task OnlyEmptySlotsAndRacksAreDeleted()
        {
            foreach (string query in new[] { "rack-items/ri2", "racks/rack-a" })
            {
                await this.AssertFailsAsync(HttpMethod.Delete, $"{query}?timestamp={await this.GetTimestampAsync(query)}", null, HttpStatusCode.Conflict, "slot_occupied", null);
            }

            await this.DeleteAsync("rack-items", "ri4");
            Assert.IsNull(this.Load<RackItem>("ri4"));

            await this.UpdateAsync("rack-items", "ri2", "\"wine\": null");
            await this.UpdateAsync("rack-items", "ri3", "\"wine\": null");
            JsonElement changes = await this.DeleteAsync("racks", "rack-a");

            CollectionAssert.AreEquivalent(new[] { "rack-a", "ri2", "ri3" }, changes.GetProperty("deleted").EnumerateArray().Select(item => item.GetProperty("id").GetString()).ToArray());
            Assert.IsNull(this.Load<Rack>("rack-a"));
            Assert.IsNotNull(this.Load<Rack>("rack-b"));
            Assert.IsNotNull(this.Load<RackItem>("ri1"));
        }

        [TestMethod]
        public async Task BatchConsumesTheBottlesOfADeletedRack()
        {
            async Task<object> ConsumeAsync(string identifier) => new { action = "update", type = "rackItem", id = identifier, timestamp = await this.GetTimestampAsync($"rack-items/{identifier}"), data = new { wine = (string)null, order = new { } } };

            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new[]
                {
                    await ConsumeAsync("ri2"),
                    await ConsumeAsync("ri3"),
                    new { action = "delete", type = "rack", id = "rack-a", timestamp = await this.GetTimestampAsync("racks/rack-a") }
                }
            });

            CollectionAssert.AreEquivalent(new[] { "rack/rack-a", "rackItem/ri2", "rackItem/ri3", "rackItem/ri4" }, Deleted(changes));
            Assert.IsFalse(changes.GetProperty("saved").EnumerateArray().Any(item => item.GetProperty("type").GetString() == "rackItem"));
            Assert.IsNull(this.Load<Rack>("rack-a"));
            Assert.IsNull(this.Load<RackItem>("ri2"));
            Assert.AreEqual(0, this.Load<Wine>("w'3").Bottles);
            Assert.AreEqual(4, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task DuplicatedRackHasNoWine()
        {
            await this.UpdateAsync("rack-items", "ri4", "\"tags\": \"a\", \"qrCode\": \"QR\", \"display\": \"large\", \"contentAlignment\": \"bottomRight\"");
            await this.UpdateAsync("racks", "rack-a", "\"model\": \"M-1\", \"comments\": \"Au fond\"");
            Execute(this.path, "update rack set sizemode = 2 where id = 'rack-a'");
            this.Save<RackItem>("outside", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 4, 0));
            this.Save<RackItem>("same-position", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column, rackItem.Type) = ("rack-a", 2, 1, RackItemType.Hexagon));
            Dictionary<string, object> source = this.Row("rack", "rack-a");
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "racks/rack-a/duplicate", null, HttpStatusCode.Created);
            string identifier = Saved(changes, "rack").GetProperty("id").GetString();
            Dictionary<string, object> copy = this.Row("rack", identifier);
            RackItem[] rackItems = new Cellar(this.path).GetAll<RackItem>().Where(rackItem => rackItem.Rack == identifier).ToArray();

            Assert.AreEqual("Mur #2", this.Load<Rack>(identifier).Name);
            CollectionAssert.IsSubsetOf(source.Keys.Where(name => !Equals(source[name], copy[name])).ToArray(), new[] { "id", "name", "tc", "tm", "tp", "sid" });
            Assert.AreEqual(4, changes.GetProperty("saved").GetArrayLength());
            CollectionAssert.AreEquivalent(new[] { (2, 5), (2, 1), (0, 3) }, rackItems.Select(rackItem => (rackItem.Row, rackItem.Column)).ToArray());
            Assert.IsTrue(rackItems.All(rackItem => rackItem.Wine == null && rackItem.Tags == null && rackItem.QrCode == null && rackItem.Type == RackItemType.Hexagon));
            Assert.AreEqual(RackItemDisplayType.Large, rackItems.Single(rackItem => rackItem.Row == 0).Display);
            Assert.AreEqual(RackItemContentAlignment.BottomRight, rackItems.Single(rackItem => rackItem.Row == 0).ContentAlignment);
            Assert.AreEqual(("M-1", "Au fond", RackSizeMode.Mooz), (this.Load<Rack>(identifier).Model, this.Load<Rack>(identifier).Comments, this.Load<Rack>(identifier).SizeMode));
            Assert.AreEqual("w1", this.Load<RackItem>("ri2").Wine);
            Assert.AreEqual("QR", this.Load<RackItem>("ri4").QrCode);
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task DuplicatedRacksAreNumbered()
        {
            async Task<Rack> DuplicateAsync(string identifier)
            {
                JsonElement changes = await this.WriteAsync(HttpMethod.Post, $"racks/{identifier}/duplicate", null, HttpStatusCode.Created);

                return this.Load<Rack>(Saved(changes, "rack").GetProperty("id").GetString());
            }

            Rack second = await DuplicateAsync("rack-a");
            Rack third = await DuplicateAsync("rack-a");
            Rack fourth = await DuplicateAsync(second.Identifier);

            CollectionAssert.AreEqual(new[] { "Mur #2", "Mur #3", "Mur #4" }, new[] { second.Name, third.Name, fourth.Name });
        }

        [TestMethod]
        [DataRow("Mur", "", "Mur #2")]
        [DataRow("Mur", "Mur|Mur #2|Mur #7", "Mur #8")]
        [DataRow("Mur #2", "Mur #2", "Mur #3")]
        [DataRow("Mur", "Mur|mur #2", "Mur #3")]
        [DataRow("Mur", "Mur|Mur nord #5", "Mur #2")]
        [DataRow("Mur #9999999", "Mur #9999999", "Mur #9999999 #2")]
        [DataRow("Mur n°3", "Mur n°3", "Mur n°3 #2")]
        [DataRow(null, "", "#2")]
        [DataRow("#2", "#2", "#3")]
        public void RackCopyNameIsNumbered(string name, string existingNames, string expected)
        {
            Assert.AreEqual(expected, RackCopyName.Next(name, existingNames.Split('|'), 255));
        }

        [TestMethod]
        public void LongRackCopyNameIsShortened()
        {
            string name = new string('a', 255);
            string second = string.Concat(new string('a', 252), " #2");

            Assert.AreEqual(second, RackCopyName.Next(name, new[] { name }, 255));
            Assert.AreEqual(string.Concat(new string('a', 252), " #3"), RackCopyName.Next(name, new[] { name, second }, 255));
            Assert.AreEqual(string.Concat(new string('a', 251), " #10"), RackCopyName.Next(name, new[] { name, string.Concat(new string('a', 252), " #9") }, 255));
            Assert.AreEqual(string.Concat(new string('a', 251), " #11"), RackCopyName.Next(name, new[] { name, string.Concat(new string('a', 251), " #10") }, 255));
            Assert.AreEqual(string.Concat(new string('a', 250), " #100"), RackCopyName.Next(name, new[] { name, string.Concat(new string('a', 251), " #99") }, 255));
            Assert.AreEqual(string.Concat(new string('a', 251), " #2"), RackCopyName.Next(string.Concat(new string('a', 251), " bbb"), Array.Empty<string>(), 255));
        }

        [TestMethod]
        public async Task LongRackNameWithEmojisIsDuplicated()
        {
            string emojis = string.Concat(Enumerable.Repeat("\U0001F377", 127));
            this.Save<Rack>("emojis", string.Concat("a", emojis), rack => (rack.Rows, rack.Columns) = (1, 1));
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "racks/emojis/duplicate", null, HttpStatusCode.Created);

            Assert.AreEqual(string.Concat("a", emojis[..250], " #2"), Saved(changes, "rack").GetProperty("name").GetString());
        }

        [TestMethod]
        public async Task PhonesReceiveDuplicatedRacks()
        {
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            long lastSyncTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            this.time.Advance(TimeSpan.FromMinutes(1));
            string identifier = Saved(await this.WriteAsync(HttpMethod.Post, "racks/rack-a/duplicate", null, HttpStatusCode.Created), "rack").GetProperty("id").GetString();
            SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = lastSyncTime, Objects = new SyncObjects() }, settings);

            CollectionAssert.AreEqual(new[] { identifier }, response.Objects.Racks.Select(rack => rack.Identifier).ToArray());
            CollectionAssert.AreEquivalent(this.RackItems(identifier).Select(rackItem => rackItem.Identifier).ToArray(), response.Objects.RackItems.Select(rackItem => rackItem.Identifier).ToArray());
            await this.server.StopAsync();
            Assert.AreEqual(1, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        [DataRow(60, 70, "Grand", "Grand #2")]
        [DataRow(0, 0, null, "#2")]
        public async Task ExistingRacksOfAnySizeAreDuplicated(int rows, int columns, string name, string expected)
        {
            this.Save<Rack>("existing", name, rack => (rack.Rows, rack.Columns) = (rows, columns));
            this.Save<RackItem>("corner", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("existing", 59, 69));
            string identifier = Saved(await this.WriteAsync(HttpMethod.Post, "racks/existing/duplicate", null, HttpStatusCode.Created), "rack").GetProperty("id").GetString();
            Rack rack = this.Load<Rack>(identifier);

            Assert.AreEqual((rows, columns, expected), (rack.Rows, rack.Columns, rack.Name));
            Assert.AreEqual(rows == 0 ? 0 : 1, this.RackItems(identifier).Length);
        }

        [TestMethod]
        public async Task ReducedRackLosesTheDocumentsOfItsSlots()
        {
            this.Save<RackItem>("last", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 3, 0));
            this.Save<Document>("photo", "photo", document => (document.Parent, document.ParentType) = ("last", (int)PloudObjectType.RackItem));

            await this.AssertUpdateFailsAsync("racks", "rack-a", "\"rows\": 2", HttpStatusCode.Conflict, "slot_occupied", null);
            Assert.IsNotNull(this.Load<Document>("photo"));

            CollectionAssert.AreEquivalent(new[] { "rackItem/last", "document/photo" }, Deleted(await this.UpdateAsync("racks", "rack-a", "\"rows\": 3")));
            Assert.IsNull(this.Load<Document>("photo"));
        }

        [TestMethod]
        public async Task NullResetsTheSlotDetails()
        {
            await this.UpdateAsync("rack-items", "ri4", "\"display\": \"large\", \"qrCode\": \"QR\"");
            await this.UpdateAsync("rack-items", "ri4", "\"display\": null, \"qrCode\": null");
            RackItem rackItem = this.Load<RackItem>("ri4");

            Assert.AreEqual(RackItemDisplayType.Default, rackItem.Display);
            Assert.IsTrue(string.IsNullOrEmpty(rackItem.QrCode));
        }

        [TestMethod]
        public async Task BatchUpdatesASlotCreatedWithItsRack()
        {
            await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "rack", data = new { name = "Lot", rows = 1, columns = 1, rackItems = new[] { new { id = NewIdentifier, row = 0, column = 0 } } } },
                    new { action = "update", type = "rackItem", id = NewIdentifier, timestamp = 0, data = new { wine = "w2" } }
                }
            });

            Assert.AreEqual("w2", this.Load<RackItem>(NewIdentifier).Wine);
        }

        [TestMethod]
        [DataRow("racks/none/duplicate", HttpStatusCode.NotFound, "object_not_found", null)]
        [DataRow("racks/rack-a/duplicate?name=x", HttpStatusCode.BadRequest, "unknown_parameter", "name")]
        public async Task InvalidDuplicationsAreRejected(string query, HttpStatusCode statusCode, string error, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, query, null, statusCode, error, parameter);
        }

        [TestMethod]
        public async Task PhonesReceiveDeletedRacks()
        {
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            await this.UpdateAsync("rack-items", "ri2", "\"wine\": null");
            await this.UpdateAsync("rack-items", "ri3", "\"wine\": null");
            await this.DeleteAsync("racks", "rack-a");
            DeletedObject[] deletedObjects = new Cellar(this.path).GetAll<DeletedObject>().Where(deletedObject => deletedObject.DeviceIdentifier == "ploud-v2").ToArray();

            CollectionAssert.AreEquivalent(
                new[] { ("rack-a", PloudObjectType.Rack), ("ri2", PloudObjectType.RackItem), ("ri3", PloudObjectType.RackItem), ("ri4", PloudObjectType.RackItem) },
                deletedObjects.Select(deletedObject => (deletedObject.Identifier, deletedObject.Type)).ToArray());

            RackItem rackItem = new RackItem { Identifier = "ri2", Rack = "rack-a", DeviceIdentifier = "device", Timestamp = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds() };
            SyncObjects objects = new SyncObjects { RackItems = new PloudObjectCollection<RackItem> { rackItem } };
            SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = 1, Objects = objects }, settings);

            Assert.IsNull(this.Load<RackItem>("ri2"));
            CollectionAssert.IsSubsetOf(new[] { "rack-a", "ri2", "ri3", "ri4" }, response.Objects.DeletedObjects.Select(deletedObject => deletedObject.Identifier).ToArray());
        }

        [TestMethod]
        public async Task DeletedRackIdentifiersAreNotReusable()
        {
            string slot = $"{{ \"id\": \"{NewIdentifier}\", \"rack\": \"rack-a\", \"row\": 0, \"column\": 0 }}";
            string rack = $"{{ \"id\": \"{NewIdentifier}\", \"name\": \"a\", \"rows\": 1, \"columns\": 1, \"populateRackItems\": true }}";
            string nested = $"{{ \"name\": \"a\", \"rows\": 1, \"columns\": 1, \"rackItems\": [{{ \"id\": \"{NewIdentifier}\", \"row\": 0, \"column\": 0 }}] }}";

            await this.WriteAsync(HttpMethod.Post, "rack-items", JsonElement.Parse(slot), HttpStatusCode.Created);
            await this.AssertFailsAsync(HttpMethod.Post, "racks", nested, HttpStatusCode.Conflict, "identifier_used", null);
            await this.DeleteAsync("rack-items", NewIdentifier);
            await this.AssertFailsAsync(HttpMethod.Post, "rack-items", slot, HttpStatusCode.Conflict, "identifier_used", null);
            await this.AssertFailsAsync(HttpMethod.Post, "racks", nested, HttpStatusCode.Conflict, "identifier_used", null);

            await this.WriteAsync(HttpMethod.Post, "racks", JsonElement.Parse(rack), HttpStatusCode.Created);
            await this.DeleteAsync("racks", NewIdentifier);
            await this.AssertFailsAsync(HttpMethod.Post, "racks", rack, HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task EnlargedRackKeepsItsSlots()
        {
            JsonElement changes = await this.UpdateAsync("racks", "rack-a", "\"rows\": 5, \"intervals\": [{ \"type\": \"row\", \"value\": 4 }, { \"type\": \"row\", \"value\": 2 }]");

            Assert.AreEqual(5, Saved(changes, "rack").GetProperty("rows").GetInt32());
            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("4-0;2-0;", this.Load<Rack>("rack-a").Intervals);
            Assert.AreEqual(3, this.RackItems("rack-a").Length);
        }

        [TestMethod]
        public async Task ResizedRackIsPopulated()
        {
            this.Save<RackItem>("last", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 3, 0));
            JsonElement changes = await this.UpdateAsync("racks", "rack-a", "\"rows\": 3, \"columns\": 7, \"populateRackItems\": true");
            RackItem[] rackItems = this.RackItems("rack-a");

            CollectionAssert.AreEqual(new[] { "rackItem/last" }, Deleted(changes));
            Assert.AreEqual(21, rackItems.Length);
            Assert.AreEqual(21, rackItems.Select(rackItem => (rackItem.Row, rackItem.Column)).Distinct().Count());
            Assert.IsTrue(rackItems.All(rackItem => rackItem.Row < 3 && rackItem.Column < 7));
        }

        [TestMethod]
        public async Task RemovedColumnsLoseTheirSlots()
        {
            await this.UpdateAsync("rack-items", "ri2", "\"moveTo\": \"ri4\"");
            JsonElement changes = await this.UpdateAsync("racks", "rack-a", "\"columns\": 4");

            CollectionAssert.AreEqual(new[] { "rackItem/ri2" }, Deleted(changes));
            Assert.AreEqual("w1", this.Load<RackItem>("ri4").Wine);
            Assert.AreEqual(4, this.Load<Rack>("rack-a").Columns);
        }

        [TestMethod]
        public async Task LargeExistingRackStaysEditable()
        {
            this.Save<Rack>("large", "Grand", rack => (rack.Rows, rack.Columns) = (60, 70));
            await this.UpdateAsync("racks", "large", "\"name\": \"Immense\", \"rows\": 60, \"columns\": 70");
            Assert.AreEqual("Immense", this.Load<Rack>("large").Name);

            await this.AssertUpdateFailsAsync("racks", "large", "\"rows\": 61", HttpStatusCode.BadRequest, "invalid_parameter", "rows");
            await this.AssertUpdateFailsAsync("racks", "large", "\"columns\": 71", HttpStatusCode.BadRequest, "invalid_parameter", "columns");
        }

        [TestMethod]
        public async Task PopulateIgnoresInconsistentSlots()
        {
            this.Save<RackItem>("double", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 0, 3));
            this.Save<RackItem>("outside", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 9, 9));
            await this.UpdateAsync("racks", "rack-a", "\"populateRackItems\": true");
            RackItem[] rackItems = this.RackItems("rack-a");

            Assert.IsNotNull(this.Load<RackItem>("outside"));
            Assert.AreEqual(26, rackItems.Length);
            Assert.AreEqual(25, rackItems.Select(rackItem => (rackItem.Row, rackItem.Column)).Distinct().Count());
        }

        [TestMethod]
        public async Task SlotOfALostWineIsOccupied()
        {
            this.Save<RackItem>("orphan", null, rackItem => (rackItem.Rack, rackItem.Wine) = ("rack-a", "gone"));
            await this.AssertFailsAsync(HttpMethod.Delete, $"rack-items/orphan?timestamp={await this.GetTimestampAsync("rack-items/orphan")}", null, HttpStatusCode.Conflict, "slot_occupied", null);

            await this.UpdateAsync("rack-items", "orphan", "\"wine\": null");
            await this.DeleteAsync("rack-items", "orphan");
            Assert.IsNull(this.Load<RackItem>("orphan"));
        }

        [TestMethod]
        public async Task DeletedRackTakesItsDocumentsAway()
        {
            foreach ((string identifier, string parent, PloudObjectType type) in new[] { ("d1", "ri4", PloudObjectType.RackItem), ("d2", "ri1", PloudObjectType.RackItem), ("d3", "rack-b", PloudObjectType.Rack), ("d4", "rack-a", PloudObjectType.Rack) })
            {
                this.Save<Document>(identifier, identifier, document => (document.Parent, document.ParentType) = (parent, (int)type));
            }

            CollectionAssert.AreEquivalent(new[] { "document/d1", "rackItem/ri4" }, Deleted(await this.DeleteAsync("rack-items", "ri4")));
            await this.UpdateAsync("rack-items", "ri1", "\"wine\": null");
            CollectionAssert.AreEquivalent(new[] { "document/d2", "document/d3", "rackItem/ri1", "rack/rack-b" }, Deleted(await this.DeleteAsync("racks", "rack-b")));
            Assert.IsNull(this.Load<Document>("d3"));
            Assert.IsNotNull(this.Load<Document>("d4"));
        }

        [TestMethod]
        [DataRow("order")]
        [DataRow("moveTo")]
        public async Task CreatedSlotOnlyAcceptsItsOwnFields(string field)
        {
            await this.AssertFailsAsync(HttpMethod.Post, "rack-items", $"{{ \"rack\": \"rack-a\", \"row\": 0, \"column\": 0, \"wine\": \"w1\", \"{field}\": {{}} }}", HttpStatusCode.BadRequest, "unknown_parameter", field);
        }

        [TestMethod]
        public async Task BatchChangesARackAndItsSlots()
        {
            this.Save<RackItem>("last", null, rackItem => (rackItem.Rack, rackItem.Row, rackItem.Column) = ("rack-a", 3, 0));
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "update", type = "rack", id = "rack-a", timestamp = await this.GetTimestampAsync("racks/rack-a"), data = new { rows = 3 } },
                    new { action = "create", type = "rackItem", id = NewIdentifier, data = new { rack = "rack-a", row = 1, column = 1 } },
                    new { action = "update", type = "rackItem", id = "ri2", timestamp = await this.GetTimestampAsync("rack-items/ri2"), data = new { tags = "garde" } },
                    new { action = "delete", type = "rackItem", id = "ri4", timestamp = await this.GetTimestampAsync("rack-items/ri4") }
                }
            });

            CollectionAssert.AreEquivalent(new[] { "rackItem/last", "rackItem/ri4" }, Deleted(changes));
            CollectionAssert.AreEquivalent(new[] { "ri2", "ri3", NewIdentifier }, this.RackItems("rack-a").Select(rackItem => rackItem.Identifier).ToArray());
            Assert.AreEqual(3, this.Load<Rack>("rack-a").Rows);
            Assert.AreEqual("garde", this.Load<RackItem>("ri2").Tags);
        }

        [TestMethod]
        public async Task BatchCompletesTheRackItJustCreated()
        {
            object[] Operations(int column) => new object[]
            {
                new { action = "create", type = "rack", id = NewIdentifier, data = new { name = "Lot", rows = 1, columns = 2, rackItems = new[] { new { row = 0, column = 0 } } } },
                new { action = "create", type = "rackItem", data = new { rack = NewIdentifier, row = 0, column } }
            };

            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", JsonSerializer.Serialize(new { operations = Operations(0) }), HttpStatusCode.BadRequest, "invalid_parameter", "data.column");
            Assert.AreEqual(1, response.GetProperty("operation").GetInt32());

            await this.WriteAsync(HttpMethod.Post, "batch", new { operations = Operations(1) });
            CollectionAssert.AreEquivalent(new[] { (0, 0), (0, 1) }, this.RackItems(NewIdentifier).Select(rackItem => (rackItem.Row, rackItem.Column)).ToArray());
        }

        [TestMethod]
        public async Task OccupiedRackCancelsTheBatch()
        {
            string body = JsonSerializer.Serialize(new
            {
                operations = new object[]
                {
                    new { action = "delete", type = "rackItem", id = "ri4", timestamp = await this.GetTimestampAsync("rack-items/ri4") },
                    new { action = "delete", type = "rack", id = "rack-a", timestamp = await this.GetTimestampAsync("racks/rack-a") }
                }
            });
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", body, HttpStatusCode.Conflict, "slot_occupied", null);

            Assert.AreEqual(1, response.GetProperty("operation").GetInt32());
            Assert.IsNotNull(this.Load<RackItem>("ri4"));
        }

        [TestMethod]
        [DataRow("{ \"action\": \"create\", \"type\": \"rack\", \"data\": { \"name\": \"a\", \"rows\": 1, \"columns\": 1, \"rackItems\": [{ \"row\": 0, \"column\": 0 }] } }", "data.rackItems")]
        [DataRow("{ \"action\": \"create\", \"type\": \"rackItem\", \"data\": { \"rack\": \"rack-a\", \"row\": 0, \"column\": 0 } }", "data.rack")]
        [DataRow("{ \"action\": \"update\", \"type\": \"rack\", \"id\": \"rack-a\", \"timestamp\": {0}, \"data\": { \"populateRackItems\": true } }", "data.populateRackItems")]
        public async Task EveryCreatedSlotCountsInTheBatch(string operation, string parameter)
        {
            string full = $"{{ \"action\": \"create\", \"type\": \"rack\", \"data\": {{ \"name\": \"a\", \"rows\": {RackEditor.MaxRows}, \"columns\": {RackEditor.MaxColumns}, \"populateRackItems\": true }} }}";
            string last = operation.Replace("{0}", (await this.GetTimestampAsync("racks/rack-a")).ToString());
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{string.Join(", ", Enumerable.Repeat(full, 4))}, {last}] }}", HttpStatusCode.BadRequest, "invalid_parameter", parameter);

            Assert.AreEqual(4, response.GetProperty("operation").GetInt32());
        }

        private static string[] Deleted(JsonElement changes)
        {
            return changes.GetProperty("deleted").EnumerateArray().Select(item => string.Concat(item.GetProperty("type").GetString(), "/", item.GetProperty("id").GetString())).ToArray();
        }

        private RackItem[] RackItems(string rack)
        {
            return new Cellar(this.path).GetAll<RackItem>().Where(rackItem => rackItem.Rack == rack).ToArray();
        }

        [TestMethod]
        [DataRow("vendors", "vendor")]
        [DataRow("owners", "owner")]
        public async Task EveryContactFieldIsWritable(string type, string singular)
        {
            const string Fields = """
                {
                  "id": "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11", "name": "L'été ; \"test\"", "country": "2584", "website": "https://example.com",
                  "contact": "Anne Exemple", "email": "anne@example.com", "phone": "0102030405", "mobilePhone": "0607080910", "fax": "0102030406",
                  "address1": "1 rue Exemple", "address2": "Bâtiment B", "postalCode": "33000", "city": "Bordeaux",
                  "location": { "latitude": 45.1, "longitude": -0.5 }, "comments": "Ligne 1\nLigne 2"
                }
                """;
            JsonElement body = JsonElement.Parse(Fields);
            JsonElement saved = Saved(await this.WriteAsync(HttpMethod.Post, type, body, HttpStatusCode.Created), singular);
            JsonElement contact = await this.GetAsync(string.Concat(type, "/", NewIdentifier));

            foreach (JsonProperty expected in body.EnumerateObject())
            {
                JsonElement actual = contact.GetProperty(expected.Name);
                Assert.AreEqual(JsonSerializer.Serialize(expected.Value), JsonSerializer.Serialize(expected.Name == "country" ? actual.GetProperty("id") : actual), expected.Name);
            }

            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeMilliseconds(), contact.GetProperty("timestamp").GetInt64());
            Assert.AreEqual(contact.GetProperty("timestamp").GetInt64(), saved.GetProperty("timestamp").GetInt64());

            Dictionary<string, object> row = this.Row(singular, NewIdentifier);
            Assert.AreEqual("ploud-v2", row["sid"]);
            Assert.AreEqual("0102030405", row["phone"]);

            foreach (string column in new[] { "contact", "email", "city", "country", "comments" })
            {
                Assert.IsFalse(string.IsNullOrEmpty(row[column] as string), column);
                Assert.IsFalse(Fields.Contains((string)row[column]), column);
            }
        }

        [TestMethod]
        [DataRow("vendors")]
        [DataRow("owners")]
        public async Task ContactOnlyNeedsAName(string type)
        {
            await this.WriteAsync(HttpMethod.Post, type, new { id = NewIdentifier, name = "Seul" }, HttpStatusCode.Created);
            JsonElement contact = await this.GetAsync(string.Concat(type, "/", NewIdentifier));

            Assert.AreEqual("Seul", contact.GetProperty("name").GetString());

            foreach (string name in new[] { "country", "website", "contact", "email", "phone", "mobilePhone", "fax", "address1", "address2", "postalCode", "city", "location", "comments" })
            {
                Assert.AreEqual(JsonValueKind.Null, contact.GetProperty(name).ValueKind, name);
            }

            await this.AssertFailsAsync(HttpMethod.Post, type, "{ \"email\": \"a@example.com\" }", HttpStatusCode.BadRequest, "invalid_parameter", "name");
            await this.AssertFailsAsync(HttpMethod.Post, type, "{ \"id\": \"x\", \"name\": \"a\" }", HttpStatusCode.BadRequest, "invalid_parameter", "id");
        }

        [TestMethod]
        public async Task ContactUpdateOnlyChangesSentFields()
        {
            Dictionary<string, object> before = this.Row("owner", "owner");
            this.time.Advance(TimeSpan.FromSeconds(5));
            JsonElement changes = await this.UpdateAsync("owners", "owner", "\"name\": \"Nouveau\", \"email\": null, \"phone\": \"0102030405\"");
            Dictionary<string, object> after = this.Row("owner", "owner");

            CollectionAssert.AreEquivalent(new[] { "name", "email", "phone", "tp", "tm", "sid" }, before.Keys.Where(name => !Equals(before[name], after[name])).ToArray());
            Assert.AreEqual("Nouveau", Saved(changes, "owner").GetProperty("name").GetString());
            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.IsNull(this.Load<Owner>("owner").Email);
            Assert.AreEqual("Jean Exemple", this.Load<Owner>("owner").ContactName);
            Assert.AreEqual("Nouveau", (await this.GetAsync("wines/w1")).GetProperty("owner").GetProperty("name").GetString());
        }

        [TestMethod]
        [DataRow("vendors", "vendor")]
        [DataRow("owners", "owner")]
        public async Task NullClearsOptionalContactFields(string type, string identifier)
        {
            string[] names = { "country", "website", "contact", "email", "phone", "mobilePhone", "fax", "address1", "address2", "postalCode", "city", "comments" };
            await this.UpdateAsync(type, identifier, string.Concat(string.Join(", ", names.Select(name => $"\"{name}\": \"{(name == "country" ? CellarFixture.France : "x")}\"")), ", \"location\": { \"latitude\": 1, \"longitude\": 2 }"));
            JsonElement filled = await this.GetAsync(string.Concat(type, "/", identifier));
            await this.UpdateAsync(type, identifier, string.Join(", ", names.Append("location").Select(name => $"\"{name}\": null")));
            JsonElement cleared = await this.GetAsync(string.Concat(type, "/", identifier));

            foreach (string name in names.Append("location"))
            {
                Assert.AreNotEqual(JsonValueKind.Null, filled.GetProperty(name).ValueKind, name);
                Assert.AreEqual(JsonValueKind.Null, cleared.GetProperty(name).ValueKind, name);
            }
        }

        [TestMethod]
        public async Task ContactKeepsAnUnknownCountry()
        {
            this.Save<Vendor>("legacy", "Ancien", vendor => vendor.Country = "gone");
            await this.UpdateAsync("vendors", "legacy", "\"city\": \"Bordeaux\"");

            Assert.AreEqual("gone", this.Load<Vendor>("legacy").Country);
            Assert.AreEqual("Bordeaux", this.Load<Vendor>("legacy").City);
        }

        [TestMethod]
        [DataRow("\"name\": null", "invalid_parameter", "name")]
        [DataRow("\"name\": \"  \"", "invalid_parameter", "name")]
        [DataRow("\"country\": \"unknown\"", "invalid_parameter", "country")]
        [DataRow("\"country\": { \"id\": \"2584\" }", "invalid_parameter", "country")]
        [DataRow("\"phone\": 102030405", "invalid_parameter", "phone")]
        [DataRow("\"email\": \"a\\u0000b\"", "invalid_parameter", "email")]
        [DataRow("\"location\": { \"latitude\": 45 }", "invalid_parameter", "location.longitude")]
        [DataRow("\"location\": { \"latitude\": 91, \"longitude\": 0 }", "invalid_parameter", "location.latitude")]
        [DataRow("\"location\": { \"latitude\": 0, \"longitude\": -181 }", "invalid_parameter", "location.longitude")]
        [DataRow("\"location\": { \"latitude\": 1, \"longitude\": 1, \"altitude\": 1 }", "unknown_parameter", "location.altitude")]
        [DataRow("\"mobile\": \"0607080910\"", "unknown_parameter", "mobile")]
        [DataRow("\"id\": \"x\"", "unknown_parameter", "id")]
        [DataRow("\"timeCreated\": \"2024-01-01T00:00:00Z\"", "unknown_parameter", "timeCreated")]
        public async Task InvalidContactFieldsAreRejected(string fields, string error, string parameter)
        {
            await this.AssertUpdateFailsAsync("vendors", "vendor", fields, HttpStatusCode.BadRequest, error, parameter);
            await this.AssertUpdateFailsAsync("owners", "owner", fields, HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow("name", 255)]
        [DataRow("website", 255)]
        [DataRow("contact", 255)]
        [DataRow("email", 255)]
        [DataRow("phone", 255)]
        [DataRow("mobilePhone", 255)]
        [DataRow("fax", 255)]
        [DataRow("address1", 255)]
        [DataRow("address2", 255)]
        [DataRow("postalCode", 255)]
        [DataRow("city", 255)]
        [DataRow("comments", 10000)]
        public async Task ContactTextLengthIsLimited(string name, int maxLength)
        {
            await this.AssertUpdateFailsAsync("vendors", "vendor", $"\"{name}\": \"{new string('a', maxLength + 1)}\"", HttpStatusCode.BadRequest, "invalid_parameter", name);
            await this.UpdateAsync("vendors", "vendor", $"\"{name}\": \"{new string('a', maxLength)}\"");

            Assert.AreEqual(maxLength, (await this.GetAsync("vendors/vendor")).GetProperty(name).GetString().Length);
        }

        [TestMethod]
        public async Task DeletedVendorLeavesItsOrders()
        {
            this.Save<Document>("card", "Carte", document => document.Parent = "vendor");
            this.Save<Vendor>("other-vendor", "Autre");
            this.Save<Order>("o4", null, order => (order.Wine, order.Vendor) = ("w2", "other-vendor"));
            JsonElement changes = await this.DeleteAsync("vendors", "vendor");

            CollectionAssert.AreEquivalent(new[] { "vendor/vendor", "document/card" }, Deleted(changes));
            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("o1", Saved(changes, "order").GetProperty("id").GetString());
            Assert.AreEqual(JsonValueKind.Null, Saved(changes, "order").GetProperty("vendor").ValueKind);
            Assert.IsNull(this.Load<Vendor>("vendor"));
            Assert.IsNull(this.Load<Order>("o1").Vendor);
            Assert.AreEqual(6, this.Load<Order>("o1").Purchases);
            Assert.AreEqual("other-vendor", this.Load<Order>("o4").Vendor);
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task DeletedOwnerLeavesItsWines()
        {
            this.Save<Document>("card", "Carte", document => document.Parent = "owner");
            this.Save<Owner>("other-owner", "Autre");
            this.Save<Wine>("w4", "Autre", wine => wine.Owner = "other-owner");
            JsonElement changes = await this.DeleteAsync("owners", "owner");

            CollectionAssert.AreEquivalent(new[] { "owner/owner", "document/card" }, Deleted(changes));
            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("w1", Saved(changes, "wine").GetProperty("id").GetString());
            Assert.AreEqual(JsonValueKind.Null, Saved(changes, "wine").GetProperty("owner").ValueKind);
            Assert.IsNull(this.Load<Owner>("owner"));
            Assert.IsNull(this.Load<Wine>("w1").Owner);
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
            Assert.AreEqual("other-owner", this.Load<Wine>("w4").Owner);
        }

        [TestMethod]
        [DataRow("vendors", "vendor")]
        [DataRow("owners", "owner")]
        public async Task FailedContactDeletionIsRolledBack(string type, string identifier)
        {
            this.Save<Document>("card", "Carte", document => document.Parent = identifier);
            Execute(this.path, $"create trigger refuse before delete on {identifier} begin select raise(abort, 'refused'); end");
            string query = string.Concat(type, "/", identifier);

            await this.AssertFailsAsync(HttpMethod.Delete, $"{query}?timestamp={await this.GetTimestampAsync(query)}", null, HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
            Assert.IsNotNull(this.Load<Document>("card"));
        }

        [TestMethod]
        public async Task DeletedContactKeepsTheDocumentsOfOtherTypes()
        {
            this.Save<Owner>("shared", "Domaine");
            this.Save<Vendor>("shared", "Caviste");

            foreach ((string identifier, int type) in new[] { ("owner-card", (int)PloudObjectType.Owner), ("vendor-card", (int)PloudObjectType.Vendor), ("unknown-card", 999) })
            {
                this.Save<Document>(identifier, identifier, document => (document.Parent, document.ParentType) = ("shared", type));
            }

            CollectionAssert.AreEquivalent(new[] { "vendor/shared", "document/vendor-card", "document/unknown-card" }, Deleted(await this.DeleteAsync("vendors", "shared")));
            Assert.IsNotNull(this.Load<Document>("owner-card"));
            Assert.IsNotNull(this.Load<Owner>("shared"));
            CollectionAssert.AreEquivalent(new[] { "owner/shared", "document/owner-card" }, Deleted(await this.DeleteAsync("owners", "shared")));
        }

        [TestMethod]
        [DataRow("vendors", "vendor")]
        [DataRow("owners", "owner")]
        public async Task StaleContactIsAConflict(string type, string identifier)
        {
            string query = string.Concat(type, "/", identifier);

            await this.AssertFailsAsync(HttpMethod.Patch, query, "{ \"timestamp\": 1, \"name\": \"a\" }", HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Delete, string.Concat(query, "?timestamp=1"), null, HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Delete, query, null, HttpStatusCode.BadRequest, "invalid_parameter", "timestamp");
            await this.AssertFailsAsync(HttpMethod.Delete, string.Concat(type, "/none?timestamp=1"), null, HttpStatusCode.NotFound, "object_not_found", null);
        }

        [TestMethod]
        [DataRow("vendors")]
        [DataRow("owners")]
        public async Task DeletedContactIdentifierIsNotReusable(string type)
        {
            string body = $"{{ \"id\": \"{NewIdentifier}\", \"name\": \"a\" }}";
            await this.WriteAsync(HttpMethod.Post, type, JsonElement.Parse(body), HttpStatusCode.Created);
            await this.AssertFailsAsync(HttpMethod.Post, type, body, HttpStatusCode.Conflict, "identifier_used", null);
            await this.DeleteAsync(type, NewIdentifier);
            await this.AssertFailsAsync(HttpMethod.Post, type, body, HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task PhonesReceiveContactChanges()
        {
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            long lastSyncTime = this.time.GetUtcNow().ToUnixTimeMilliseconds() - 1;
            await this.WriteAsync(HttpMethod.Post, "owners", new { id = NewIdentifier, name = "Nouveau", city = "Margaux" }, HttpStatusCode.Created);
            await this.DeleteAsync("vendors", "vendor");
            Vendor vendor = new Vendor { Identifier = "vendor", Name = "Hors ligne", DeviceIdentifier = "device", Timestamp = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds() };
            SyncObjects objects = new SyncObjects { Vendors = new PloudObjectCollection<Vendor> { vendor } };
            SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = lastSyncTime, Objects = objects }, settings);

            Assert.AreEqual("Margaux", response.Objects.Owners.Single(owner => owner.Identifier == NewIdentifier).City);
            Assert.IsNull(response.Objects.Orders.Single(order => order.Identifier == "o1").Vendor);
            Assert.AreEqual(PloudObjectType.Vendor, response.Objects.DeletedObjects.Single(deletedObject => deletedObject.Identifier == "vendor").Type);
            Assert.IsNull(this.Load<Vendor>("vendor"));
        }

        [TestMethod]
        public async Task BatchChangesContacts()
        {
            const string OtherIdentifier = "3f1b1f0e-2a53-4c55-8a0e-6b7f0a1d9c22";
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "vendor", id = NewIdentifier, data = new { name = "Nouveau caviste" } },
                    new { action = "create", type = "owner", id = OtherIdentifier, data = new { name = "Nouveau domaine" } },
                    new { action = "create", type = "order", data = new { wine = "w2", purchases = 3, vendor = NewIdentifier } },
                    new { action = "update", type = "vendor", id = "vendor", timestamp = await this.GetTimestampAsync("vendors/vendor"), data = new { city = "Bordeaux" } },
                    new { action = "update", type = "wine", id = "w2", timestamp = await this.GetTimestampAsync("wines/w2"), data = new { owner = OtherIdentifier } },
                    new { action = "delete", type = "owner", id = "owner", timestamp = await this.GetTimestampAsync("owners/owner") },
                    new { action = "update", type = "wine", id = "w1", timestamp = await this.GetTimestampAsync("wines/w1"), data = new { note = 60 } }
                }
            });

            Assert.AreEqual("Nouveau caviste", this.Load<Vendor>(NewIdentifier).Name);
            Assert.AreEqual(NewIdentifier, new Cellar(this.path).GetAll<Order>().Single(order => order.Wine == "w2" && order.Purchases == 3).Vendor);
            Assert.AreEqual("Bordeaux", this.Load<Vendor>("vendor").City);
            Assert.AreEqual(OtherIdentifier, this.Load<Wine>("w2").Owner);
            Assert.IsNull(this.Load<Owner>("owner"));
            Assert.IsNull(this.Load<Wine>("w1").Owner);
            Assert.AreEqual(60, this.Load<Wine>("w1").Note);
            Assert.AreEqual(6, changes.GetProperty("saved").GetArrayLength());
            CollectionAssert.AreEqual(new[] { "owner/owner" }, Deleted(changes));
        }

        [TestMethod]
        [DataRow("{ \"action\": \"create\", \"type\": \"vendor\", \"data\": {} }", HttpStatusCode.BadRequest, "invalid_parameter", "data.name")]
        [DataRow("{ \"action\": \"create\", \"type\": \"owner\", \"data\": { \"name\": \"a\", \"country\": \"none\" } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.country")]
        [DataRow("{ \"action\": \"create\", \"type\": \"vendors\", \"data\": { \"name\": \"a\" } }", HttpStatusCode.NotFound, "unknown_type", null)]
        [DataRow("{ \"action\": \"update\", \"type\": \"owner\", \"id\": \"owner\", \"timestamp\": 1, \"data\": { \"name\": \"a\" } }", HttpStatusCode.Conflict, "object_changed", null)]
        [DataRow("{ \"action\": \"create\", \"type\": \"order\", \"data\": { \"wine\": \"w1\", \"purchases\": 1, \"vendor\": \"vendor\" } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.vendor")]
        public async Task FailedBatchKeepsTheContacts(string operation, HttpStatusCode statusCode, string error, string parameter)
        {
            string first = $"{{ \"action\": \"create\", \"type\": \"owner\", \"id\": \"{NewIdentifier}\", \"data\": {{ \"name\": \"a\" }} }}";
            string second = $"{{ \"action\": \"delete\", \"type\": \"vendor\", \"id\": \"vendor\", \"timestamp\": {await this.GetTimestampAsync("vendors/vendor")} }}";
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{first}, {second}, {operation}] }}", statusCode, error, parameter);

            Assert.AreEqual(2, response.GetProperty("operation").GetInt32());
            Assert.IsNull(this.Load<Owner>(NewIdentifier));
            Assert.AreEqual("vendor", this.Load<Order>("o1").Vendor);
        }

        [TestMethod]
        [DataRow("countries", "country", "")]
        [DataRow("regions", "region", ", \"country\": \"2584\"")]
        [DataRow("appellations", "appellation", ", \"region\": \"2686\"")]
        [DataRow("colors", "color", ", \"hex\": \"#0a80ff\"")]
        [DataRow("grapes", "grape", "")]
        [DataRow("classifications", "classification", "")]
        [DataRow("bottle-formats", "bottleFormat", "")]
        public async Task ReferencesAreCreatedRenamedAndDeleted(string type, string singular, string fields)
        {
            string query = string.Concat(type, "/", NewIdentifier);
            string body = $"{{ \"id\": \"{NewIdentifier}\", \"name\": \"L'été ; \\\"test\\\"\"{fields} }}";
            JsonElement created = Saved(await this.WriteAsync(HttpMethod.Post, type, JsonElement.Parse(body), HttpStatusCode.Created), singular);

            Assert.AreEqual((await this.GetAsync(query)).GetRawText(), created.GetRawText());
            Assert.AreEqual("L'été ; \"test\"", created.GetProperty("name").GetString());
            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeMilliseconds(), created.GetProperty("timestamp").GetInt64());

            Dictionary<string, object> before = this.Row(singular, NewIdentifier);
            Assert.AreEqual("ploud-v2", before["sid"]);
            Assert.AreNotEqual("L'été ; \"test\"", before["name"]);

            this.time.Advance(TimeSpan.FromSeconds(5));
            JsonElement changes = await this.UpdateAsync(type, NewIdentifier, "\"name\": \"Nouveau\"");
            Dictionary<string, object> after = this.Row(singular, NewIdentifier);

            Assert.AreEqual("Nouveau", Saved(changes, singular).GetProperty("name").GetString());
            CollectionAssert.AreEquivalent(new[] { "name", "tp", "tm" }, before.Keys.Where(name => !Equals(before[name], after[name])).ToArray());

            changes = await this.DeleteAsync(type, NewIdentifier);

            CollectionAssert.AreEqual(new[] { string.Concat(singular, "/", NewIdentifier) }, Deleted(changes));
            Assert.AreEqual(0, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual(HttpStatusCode.NotFound, (await this.SendAsync(HttpMethod.Get, query, null)).StatusCode);
            await this.AssertFailsAsync(HttpMethod.Post, type, body, HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        [DataRow("countries", "")]
        [DataRow("regions", ", \"country\": \"2584\"")]
        [DataRow("appellations", ", \"region\": \"2686\"")]
        [DataRow("colors", ", \"hex\": \"#0a80ff\"")]
        [DataRow("grapes", "")]
        [DataRow("classifications", "")]
        [DataRow("bottle-formats", "")]
        public async Task InvalidReferencesAreRejected(string type, string fields)
        {
            string longName = new string('a', 256);

            await this.AssertFailsAsync(HttpMethod.Post, type, $"{{ \"timeCreated\": 1, \"name\": \"a\"{fields} }}", HttpStatusCode.BadRequest, "unknown_parameter", "timeCreated");
            await this.AssertFailsAsync(HttpMethod.Post, type, $"{{ \"id\": \"x\", \"name\": \"a\"{fields} }}", HttpStatusCode.BadRequest, "invalid_parameter", "id");
            await this.AssertFailsAsync(HttpMethod.Post, type, $"{{ {fields.TrimStart(',')} }}", HttpStatusCode.BadRequest, "invalid_parameter", "name");
            await this.AssertFailsAsync(HttpMethod.Post, type, $"{{ \"name\": \"  \"{fields} }}", HttpStatusCode.BadRequest, "invalid_parameter", "name");
            await this.AssertFailsAsync(HttpMethod.Post, type, $"{{ \"name\": \"{longName}\"{fields} }}", HttpStatusCode.BadRequest, "invalid_parameter", "name");
            await this.WriteAsync(HttpMethod.Post, type, JsonElement.Parse($"{{ \"id\": \"{NewIdentifier}\", \"name\": \"{longName[1..]}\"{fields} }}"), HttpStatusCode.Created);

            string query = string.Concat(type, "/", NewIdentifier);
            await this.AssertUpdateFailsAsync(type, NewIdentifier, "\"name\": null", HttpStatusCode.BadRequest, "invalid_parameter", "name");
            await this.AssertFailsAsync(HttpMethod.Patch, query, "{ \"timestamp\": 1, \"name\": \"a\" }", HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Delete, string.Concat(query, "?timestamp=1"), null, HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Delete, query, null, HttpStatusCode.BadRequest, "invalid_parameter", "timestamp");
            await this.AssertFailsAsync(HttpMethod.Delete, string.Concat(type, "/none?timestamp=1"), null, HttpStatusCode.NotFound, "object_not_found", null);
        }

        [TestMethod]
        [DataRow("regions", "2686", "\"country\": null", "country")]
        [DataRow("regions", "2686", "\"country\": \" \"", "country")]
        [DataRow("regions", "2686", "\"country\": \"none\"", "country")]
        [DataRow("regions", "2686", "\"country\": \"2686\"", "country")]
        [DataRow("appellations", "2719", "\"region\": null", "region")]
        [DataRow("appellations", "2719", "\"region\": \"2584\"", "region")]
        [DataRow("colors", "8024", "\"hex\": null", "hex")]
        [DataRow("colors", "8024", "\"hex\": \"\"", "hex")]
        [DataRow("colors", "8024", "\"hex\": \"c9193a\"", "hex")]
        [DataRow("colors", "8024", "\"hex\": \"c9193a0\"", "hex")]
        [DataRow("colors", "8024", "\"hex\": \"#c91\"", "hex")]
        [DataRow("colors", "8024", "\"hex\": \"#c9193g\"", "hex")]
        [DataRow("colors", "8024", "\"hex\": \"#c9193aff\"", "hex")]
        [DataRow("colors", "8024", "\"hex\": 1", "hex")]
        [DataRow("colors", "8024", "\"ocValue\": \"green\"", "ocValue")]
        [DataRow("colors", "8024", "\"ocValue\": 1", "ocValue")]
        [DataRow("bottle-formats", "7585", "\"volume\": -0.1", "volume")]
        [DataRow("bottle-formats", "7585", "\"volume\": 1000.1", "volume")]
        [DataRow("bottle-formats", "7585", "\"volume\": \"0.75\"", "volume")]
        public async Task InvalidReferenceFieldsAreRejected(string type, string identifier, string fields, string parameter)
        {
            await this.AssertUpdateFailsAsync(type, identifier, fields, HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        [DataRow("regions", "country")]
        [DataRow("appellations", "region")]
        [DataRow("colors", "hex")]
        public async Task RequiredReferenceFieldsAreChecked(string type, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, type, "{ \"name\": \"a\" }", HttpStatusCode.BadRequest, "invalid_parameter", parameter);
            await this.AssertFailsAsync(HttpMethod.Post, type, $"{{ \"name\": \"a\", \"{parameter}\": null }}", HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        [DataRow("appellations", "\"country\": \"2584\"", "country")]
        [DataRow("colors", "\"r\": 1", "r")]
        [DataRow("grapes", "\"color\": \"8024\"", "color")]
        public async Task ReadOnlyReferenceFieldsAreRejected(string type, string field, string parameter)
        {
            string identifier = type switch { "appellations" => CellarFixture.Margaux, "colors" => "8024", _ => "7599" };

            await this.AssertUpdateFailsAsync(type, identifier, field, HttpStatusCode.BadRequest, "unknown_parameter", parameter);
        }

        [TestMethod]
        public async Task ColorFieldsAreWritable()
        {
            JsonElement created = Saved(await this.WriteAsync(HttpMethod.Post, "colors", new { id = NewIdentifier, name = "Ambre", hex = "#0A80fF" }, HttpStatusCode.Created), "color");
            Color color = this.Load<Color>(NewIdentifier);

            Assert.AreEqual("#0a80ff", created.GetProperty("hex").GetString());
            Assert.AreEqual("misc", created.GetProperty("ocValue").GetString());
            Assert.AreEqual((10, 128, 255, 5), (color.Red, color.Green, color.Blue, color.OcColor));

            foreach ((string name, int value) in new[] { ("red", 0), ("white", 1), ("rose", 2), ("champagne", 3), ("sweet", 6), ("misc", 5) })
            {
                Assert.AreEqual(name, Saved(await this.UpdateAsync("colors", NewIdentifier, $"\"ocValue\": \"{name}\""), "color").GetProperty("ocValue").GetString());
                Assert.AreEqual(value, this.Load<Color>(NewIdentifier).OcColor);
            }

            await this.UpdateAsync("colors", "8024", "\"ocValue\": null, \"hex\": \"#000000\"");
            color = this.Load<Color>("8024");
            Assert.AreEqual((0, 0, 0, 5), (color.Red, color.Green, color.Blue, color.OcColor));
        }

        [TestMethod]
        public async Task RenamingAColorKeepsItsUnknownFamily()
        {
            this.Save<Color>("legacy", "Ancienne", color => (color.OcColor, color.Red) = (4, 300));
            await this.UpdateAsync("colors", "legacy", "\"name\": \"Nouvelle\"");

            Assert.AreEqual((4, 300), (this.Load<Color>("legacy").OcColor, this.Load<Color>("legacy").Red));
        }

        [TestMethod]
        public async Task BottleFormatVolumeIsWritable()
        {
            await this.WriteAsync(HttpMethod.Post, "bottle-formats", new { id = NewIdentifier, name = "Fût", volume = 1000 }, HttpStatusCode.Created);
            Assert.AreEqual(1000, this.Load<BottleFormat>(NewIdentifier).Volume);

            await this.UpdateAsync("bottle-formats", NewIdentifier, "\"volume\": 0.62");
            Assert.AreEqual(0.62, this.Load<BottleFormat>(NewIdentifier).Volume);

            await this.UpdateAsync("bottle-formats", NewIdentifier, "\"volume\": null");
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync(string.Concat("bottle-formats/", NewIdentifier))).GetProperty("volume").ValueKind);
        }

        [TestMethod]
        public async Task RenamingKeepsAMissingParent()
        {
            this.Save<Region>("free-region", "Libre");
            this.Save<Appellation>("free-appellation", "Libre", appellation => appellation.Region = "gone");
            await this.UpdateAsync("regions", "free-region", "\"name\": \"a\"");
            await this.UpdateAsync("appellations", "free-appellation", "\"name\": \"a\"");

            Assert.IsNull(this.Load<Region>("free-region").Country);
            Assert.AreEqual("gone", this.Load<Appellation>("free-appellation").Region);
        }

        [TestMethod]
        public async Task MovedRegionMovesItsWines()
        {
            this.SavePlaces();
            JsonElement changes = await this.UpdateAsync("regions", CellarFixture.Bordeaux, "\"country\": \"other\"");
            Wine wine = this.Load<Wine>("w1");

            Assert.AreEqual(2, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("other", Saved(changes, "region").GetProperty("country").GetProperty("id").GetString());
            Assert.AreEqual("other", Saved(changes, "wine").GetProperty("country").GetProperty("id").GetString());
            Assert.AreEqual(("other", CellarFixture.Bordeaux, CellarFixture.Margaux), (wine.Country, wine.Region, wine.Appellation));
            Assert.AreEqual(CellarFixture.France, this.Load<Wine>("w2").Country);
            Assert.AreEqual(CellarFixture.France, this.Load<Wine>("free").Country);
        }

        [TestMethod]
        public async Task MovedAppellationMovesItsWines()
        {
            this.SavePlaces();
            JsonElement changes = await this.UpdateAsync("appellations", CellarFixture.Margaux, "\"region\": \"other-region\"");
            Wine wine = this.Load<Wine>("w1");

            Assert.AreEqual(2, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("other", Saved(changes, "appellation").GetProperty("country").GetProperty("id").GetString());
            Assert.AreEqual(("other", "other-region", CellarFixture.Margaux), (wine.Country, wine.Region, wine.Appellation));
            Assert.AreEqual((CellarFixture.France, null), (this.Load<Wine>("free").Country, this.Load<Wine>("free").Region));
        }

        [TestMethod]
        public async Task AppellationMovedToARegionWithoutCountryKeepsTheCountryOfItsWines()
        {
            this.Save<Region>("free-region", "Libre");
            await this.UpdateAsync("appellations", CellarFixture.Margaux, "\"region\": \"free-region\"");

            Assert.AreEqual((CellarFixture.France, "free-region"), (this.Load<Wine>("w1").Country, this.Load<Wine>("w1").Region));
        }

        [TestMethod]
        [DataRow("regions", "2686")]
        [DataRow("appellations", "2719")]
        public async Task RenamingAPlaceKeepsMismatchedWines(string type, string identifier)
        {
            this.SavePlaces();
            this.Save<Wine>("mismatch", "Incohérent", wine => (wine.Country, wine.Region, wine.Appellation) = ("other", CellarFixture.Bordeaux, CellarFixture.Margaux));
            JsonElement changes = await this.UpdateAsync(type, identifier, "\"name\": \"Nouveau\"");

            Assert.AreEqual(1, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual("other", this.Load<Wine>("mismatch").Country);
        }

        [TestMethod]
        public async Task DeletedCountryDeletesItsPlacesAndLeavesTheRest()
        {
            this.SavePlaces();
            this.Save<Appellation>("second", "Seconde", appellation => appellation.Region = "other-region");
            this.Save<Wine>("moved", "Déplacé", wine => (wine.Country, wine.Region, wine.Appellation) = ("other", "other-region", "other-appellation"));
            this.Save<Wine>("country-only", "Pays", wine => wine.Country = "other");
            this.Save<Wine>("mismatch", "Incohérent", wine => (wine.Country, wine.Region) = (CellarFixture.France, "other-region"));
            this.Save<Owner>("other-owner", "Autre", owner => (owner.Country, owner.City) = ("other", "Ville"));
            this.Save<Vendor>("other-vendor", "Autre", vendor => vendor.Country = "other");

            foreach ((string parent, PloudObjectType type) in new[] { ("other", PloudObjectType.Country), ("other-region", PloudObjectType.Region), ("other-appellation", PloudObjectType.Appellation), (CellarFixture.France, PloudObjectType.Country) })
            {
                this.Save<Document>(string.Concat("card-", parent), "Carte", document => (document.Parent, document.ParentType) = (parent, (int)type));
            }

            JsonElement changes = await this.DeleteAsync("countries", "other");

            CollectionAssert.AreEquivalent(
                new[] { "country/other", "region/other-region", "appellation/other-appellation", "appellation/second", "document/card-other", "document/card-other-region", "document/card-other-appellation" },
                Deleted(changes));
            CollectionAssert.AreEquivalent(
                new[] { "moved", "country-only", "mismatch", "other-owner", "other-vendor" },
                changes.GetProperty("saved").EnumerateArray().Select(item => item.GetProperty("data").GetProperty("id").GetString()).ToArray());

            foreach (string identifier in new[] { "moved", "country-only" })
            {
                Wine wine = this.Load<Wine>(identifier);
                Assert.AreEqual((null, null, null), (wine.Country, wine.Region, wine.Appellation));
            }

            Assert.AreEqual((CellarFixture.France, null), (this.Load<Wine>("mismatch").Country, this.Load<Wine>("mismatch").Region));
            Assert.IsNull(this.Load<Owner>("other-owner").Country);
            Assert.AreEqual("Ville", this.Load<Owner>("other-owner").City);
            Assert.IsNull(this.Load<Vendor>("other-vendor").Country);
            Assert.AreEqual(CellarFixture.France, this.Load<Owner>("owner").Country);
            Assert.AreEqual((CellarFixture.France, CellarFixture.Bordeaux, CellarFixture.Margaux), (this.Load<Wine>("w1").Country, this.Load<Wine>("w1").Region, this.Load<Wine>("w1").Appellation));
            Assert.IsNotNull(this.Load<Appellation>("free-appellation"));
        }

        [TestMethod]
        public async Task CatalogCountryIsDeletedWithEveryPlace()
        {
            string[] regions = new Cellar(this.path).GetAll<Region>().Where(region => region.Country == CellarFixture.France).Select(region => region.Identifier).ToArray();
            string[] appellations = new Cellar(this.path).GetAll<Appellation>().Where(appellation => regions.Contains(appellation.Region)).Select(appellation => appellation.Identifier).ToArray();
            int remaining = new Cellar(this.path).GetAll<Appellation>().Count - appellations.Length;
            JsonElement changes = await this.DeleteAsync("countries", CellarFixture.France);
            JsonElement issues = await this.GetAsync("issues?code=broken-reference&type=region,appellation,owner,vendor");

            Assert.IsTrue(appellations.Length > 500);
            CollectionAssert.AreEquivalent(
                regions.Select(region => string.Concat("region/", region)).Concat(appellations.Select(appellation => string.Concat("appellation/", appellation))).Append("country/2584").ToArray(),
                Deleted(changes));
            Assert.AreEqual(remaining, new Cellar(this.path).GetAll<Appellation>().Count);
            Assert.AreEqual(0, issues.GetProperty("totalItems").GetInt32());
            Assert.AreEqual((null, null, null), (this.Load<Wine>("w1").Country, this.Load<Wine>("w1").Region, this.Load<Wine>("w1").Appellation));
            Assert.AreEqual(6, this.Load<Wine>("w1").Bottles);
        }

        [TestMethod]
        public async Task DeletedRegionKeepsTheCountryOfItsWines()
        {
            this.SavePlaces();
            this.Save<Wine>("moved", "Déplacé", wine => (wine.Country, wine.Region, wine.Appellation) = ("other", "other-region", "other-appellation"));
            JsonElement changes = await this.DeleteAsync("regions", "other-region");
            Wine wine = this.Load<Wine>("moved");

            CollectionAssert.AreEquivalent(new[] { "region/other-region", "appellation/other-appellation" }, Deleted(changes));
            Assert.AreEqual("moved", Saved(changes, "wine").GetProperty("id").GetString());
            Assert.AreEqual(("other", null, null), (wine.Country, wine.Region, wine.Appellation));
            Assert.IsNotNull(this.Load<Country>("other"));
        }

        [TestMethod]
        [DataRow("regions", "other-region", "other", "other-region", "2719", "other", null, null)]
        [DataRow("regions", "other-region", "other", "other-region", "free-appellation", "other", null, null)]
        [DataRow("regions", "other-region", "2584", "2686", "other-appellation", "2584", "2686", null)]
        [DataRow("countries", "other", "other", "2686", "2719", null, null, null)]
        [DataRow("countries", "other", "other", null, "free-appellation", null, null, null)]
        [DataRow("countries", "other", "2584", "other-region", "2719", "2584", null, null)]
        [DataRow("countries", "other", "2584", "2686", "other-appellation", "2584", "2686", null)]
        [DataRow("countries", "other", null, null, "other-appellation", null, null, null)]
        public async Task DeletedPlaceLeavesNoOrphanInMismatchedWines(string type, string identifier, string country, string region, string appellation, string expectedCountry, string expectedRegion, string expectedAppellation)
        {
            this.SavePlaces();
            this.Save<Wine>("mismatch", "Incohérent", wine => (wine.Country, wine.Region, wine.Appellation) = (country, region, appellation));
            JsonElement changes = await this.DeleteAsync(type, identifier);
            Wine wine = this.Load<Wine>("mismatch");

            Assert.AreEqual("mismatch", Saved(changes, "wine").GetProperty("id").GetString());
            Assert.AreEqual((expectedCountry, expectedRegion, expectedAppellation), (wine.Country, wine.Region, wine.Appellation));
        }

        [TestMethod]
        public async Task IdentifierDeletedWithItsCountryIsNotReusable()
        {
            this.SavePlaces();
            await this.WriteAsync(HttpMethod.Post, "regions", new { id = NewIdentifier, name = "a", country = "other" }, HttpStatusCode.Created);
            await this.DeleteAsync("countries", "other");

            await this.AssertFailsAsync(HttpMethod.Post, "regions", $"{{ \"id\": \"{NewIdentifier}\", \"name\": \"a\", \"country\": \"2584\" }}", HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task DeletedAppellationKeepsTheRegionOfItsWines()
        {
            JsonElement changes = await this.DeleteAsync("appellations", CellarFixture.Margaux);
            Wine wine = this.Load<Wine>("w1");

            CollectionAssert.AreEqual(new[] { "appellation/2719" }, Deleted(changes));
            Assert.AreEqual("w1", Saved(changes, "wine").GetProperty("id").GetString());
            Assert.AreEqual((CellarFixture.France, CellarFixture.Bordeaux, null), (wine.Country, wine.Region, wine.Appellation));
        }

        [TestMethod]
        [DataRow("colors", "color", "8024", PloudObjectType.Color)]
        [DataRow("classifications", "classification", "8001", PloudObjectType.Classification)]
        [DataRow("bottle-formats", "bottleFormat", "7585", PloudObjectType.BottleFormat)]
        public async Task DeletedReferenceLeavesItsWines(string type, string singular, string identifier, PloudObjectType objectType)
        {
            this.Save<Wine>("linked", "Lié", wine => (wine.Color, wine.Classification, wine.BottleFormat) = ("8024", "8001", "7585"));
            this.Save<Wine>("other", "Autre", wine => (wine.Color, wine.Classification, wine.BottleFormat) = ("8020", "8002", "7591"));
            this.Save<Document>("card", "Carte", document => (document.Parent, document.ParentType) = (identifier, (int)objectType));
            this.Save<Document>("other-card", "Carte", document => (document.Parent, document.ParentType) = (identifier, (int)PloudObjectType.Wine));
            JsonElement changes = await this.DeleteAsync(type, identifier);
            JsonElement wine = await this.GetAsync("wines/linked");

            CollectionAssert.AreEquivalent(new[] { string.Concat(singular, "/", identifier), "document/card" }, Deleted(changes));
            Assert.AreEqual("linked", Saved(changes, "wine").GetProperty("id").GetString());

            foreach (string name in new[] { "color", "classification", "bottleFormat" })
            {
                Assert.AreEqual(name == singular ? JsonValueKind.Null : JsonValueKind.Object, wine.GetProperty(name).ValueKind, name);
                Assert.AreEqual(JsonValueKind.Object, (await this.GetAsync("wines/other")).GetProperty(name).ValueKind, name);
            }
        }

        [TestMethod]
        public async Task GrapeChangesKeepTheTextOfTheWines()
        {
            this.Save<Grapes>("grape", "Syrah");
            this.Save<Document>("card", "Carte", document => (document.Parent, document.ParentType) = ("grape", (int)PloudObjectType.Grapes));
            JsonElement renamed = await this.UpdateAsync("grapes", "grape", "\"name\": \"Shiraz\"");
            JsonElement deleted = await this.DeleteAsync("grapes", "grape");

            Assert.AreEqual(1, renamed.GetProperty("saved").GetArrayLength());
            Assert.AreEqual(0, deleted.GetProperty("saved").GetArrayLength());
            CollectionAssert.AreEquivalent(new[] { "grape/grape", "document/card" }, Deleted(deleted));
            Assert.AreEqual("Syrah", this.Load<Wine>("w2").Grapes);
        }

        [TestMethod]
        [DataRow("countries", "2584", "country")]
        [DataRow("regions", "2686", "region")]
        [DataRow("appellations", "2719", "appellation")]
        [DataRow("colors", "8019", "color")]
        public async Task FailedReferenceDeletionIsRolledBack(string type, string identifier, string table)
        {
            Execute(this.path, $"create trigger refuse before delete on {table} begin select raise(abort, 'refused'); end");
            string query = string.Concat(type, "/", identifier);

            await this.AssertFailsAsync(HttpMethod.Delete, $"{query}?timestamp={await this.GetTimestampAsync(query)}", null, HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
        }

        [TestMethod]
        public async Task PhonesReceiveReferenceChanges()
        {
            this.SavePlaces();
            this.Save<Wine>("moved", "Déplacé", wine => (wine.Country, wine.Region, wine.Appellation) = ("other", "other-region", "other-appellation"));
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            long lastSyncTime = this.time.GetUtcNow().ToUnixTimeMilliseconds() - 1;
            await this.WriteAsync(HttpMethod.Post, "regions", new { id = NewIdentifier, name = "Nouvelle", country = CellarFixture.France }, HttpStatusCode.Created);
            await this.WriteAsync(HttpMethod.Post, "colors", new { id = NewIdentifier, name = "Ambre", hex = "#0a80ff", ocValue = "white" }, HttpStatusCode.Created);
            await this.DeleteAsync("countries", "other");
            SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = lastSyncTime, Objects = new SyncObjects() }, settings);
            Color color = response.Objects.Colors.Single(item => item.Identifier == NewIdentifier);

            Assert.AreEqual(CellarFixture.France, response.Objects.Regions.Single(region => region.Identifier == NewIdentifier).Country);
            Assert.AreEqual((10, 128, 255, 1), (color.Red, color.Green, color.Blue, color.OcColor));
            Assert.IsNull(response.Objects.Wines.Single(wine => wine.Identifier == "moved").Country);
            CollectionAssert.AreEquivalent(
                new[] { (PloudObjectType.Country, "other"), (PloudObjectType.Region, "other-region"), (PloudObjectType.Appellation, "other-appellation") },
                response.Objects.DeletedObjects.Select(deletedObject => (deletedObject.Type, deletedObject.Identifier)).ToArray());
        }

        [TestMethod]
        public async Task BatchCreatesAPlaceAndItsWine()
        {
            string[] identifiers = Enumerable.Range(0, 8).Select(index => Guid.NewGuid().ToString()).ToArray();
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "country", id = identifiers[0], data = new { name = "Pays" } },
                    new { action = "create", type = "region", id = identifiers[1], data = new { name = "Région", country = identifiers[0] } },
                    new { action = "create", type = "appellation", id = identifiers[2], data = new { name = "Appellation", region = identifiers[1] } },
                    new { action = "create", type = "color", id = identifiers[3], data = new { name = "Couleur", hex = "#0a80ff" } },
                    new { action = "create", type = "grape", id = identifiers[4], data = new { name = "Cépage" } },
                    new { action = "create", type = "classification", id = identifiers[5], data = new { name = "Classement" } },
                    new { action = "create", type = "bottleFormat", id = identifiers[6], data = new { name = "Format", volume = 3 } },
                    new { action = "create", type = "wine", id = identifiers[7], data = new { name = "Vin", appellation = identifiers[2], color = identifiers[3], classification = identifiers[5], bottleFormat = identifiers[6] } }
                }
            });
            Wine wine = this.Load<Wine>(identifiers[7]);

            Assert.AreEqual(8, changes.GetProperty("saved").GetArrayLength());
            Assert.AreEqual((identifiers[0], identifiers[1], identifiers[2]), (wine.Country, wine.Region, wine.Appellation));
            Assert.AreEqual((identifiers[3], identifiers[5], identifiers[6]), (wine.Color, wine.Classification, wine.BottleFormat));
            Assert.AreEqual("Cépage", this.Load<Grapes>(identifiers[4]).Name);
        }

        [TestMethod]
        public async Task BatchUpdatesAndDeletesReferences()
        {
            this.SavePlaces();
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "update", type = "region", id = CellarFixture.Bordeaux, timestamp = await this.GetTimestampAsync("regions/2686"), data = new { country = "other" } },
                    new { action = "update", type = "wine", id = "w1", timestamp = await this.GetTimestampAsync("wines/w1"), data = new { note = 60 } },
                    new { action = "update", type = "country", id = CellarFixture.France, timestamp = await this.GetTimestampAsync("countries/2584"), data = new { name = "Gaule" } },
                    new { action = "update", type = "appellation", id = CellarFixture.Margaux, timestamp = await this.GetTimestampAsync("appellations/2719"), data = new { name = "Nouvelle" } },
                    new { action = "update", type = "color", id = "8024", timestamp = await this.GetTimestampAsync("colors/8024"), data = new { ocValue = "rose" } },
                    new { action = "update", type = "bottleFormat", id = "7585", timestamp = await this.GetTimestampAsync("bottle-formats/7585"), data = new { volume = 0.7 } },
                    new { action = "update", type = "classification", id = "8002", timestamp = await this.GetTimestampAsync("classifications/8002"), data = new { name = "Classé" } },
                    new { action = "delete", type = "classification", id = "8001", timestamp = await this.GetTimestampAsync("classifications/8001") },
                    new { action = "delete", type = "color", id = "8019", timestamp = await this.GetTimestampAsync("colors/8019") },
                    new { action = "delete", type = "grape", id = "7599", timestamp = await this.GetTimestampAsync("grapes/7599") },
                    new { action = "delete", type = "bottleFormat", id = "7584", timestamp = await this.GetTimestampAsync("bottle-formats/7584") },
                    new { action = "delete", type = "region", id = "other-region", timestamp = await this.GetTimestampAsync("regions/other-region") }
                }
            });
            Wine wine = this.Load<Wine>("w1");

            Assert.AreEqual(("other", CellarFixture.Bordeaux, null, 60), (wine.Country, wine.Region, wine.Color, wine.Note));
            Assert.AreEqual("Gaule", this.Load<Country>(CellarFixture.France).Name);
            Assert.AreEqual("Nouvelle", this.Load<Appellation>(CellarFixture.Margaux).Name);
            Assert.AreEqual(2, this.Load<Color>("8024").OcColor);
            Assert.AreEqual(0.7, this.Load<BottleFormat>("7585").Volume);
            Assert.AreEqual("Classé", this.Load<Classification>("8002").Name);
            Assert.AreEqual(7, changes.GetProperty("saved").GetArrayLength());
            CollectionAssert.AreEquivalent(
                new[] { "classification/8001", "color/8019", "grape/7599", "bottleFormat/7584", "region/other-region", "appellation/other-appellation" },
                Deleted(changes));
        }

        [TestMethod]
        public async Task BatchReportsAPlaceCreatedThenDeletedOnce()
        {
            this.SavePlaces();
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", new
            {
                operations = new object[]
                {
                    new { action = "create", type = "region", id = NewIdentifier, data = new { name = "a", country = "other" } },
                    new { action = "delete", type = "country", id = "other", timestamp = await this.GetTimestampAsync("countries/other") }
                }
            });

            Assert.AreEqual(0, changes.GetProperty("saved").GetArrayLength());
            CollectionAssert.AreEquivalent(new[] { string.Concat("region/", NewIdentifier), "region/other-region", "appellation/other-appellation", "country/other" }, Deleted(changes));
        }

        [TestMethod]
        [DataRow("{ \"action\": \"create\", \"type\": \"country\", \"data\": {} }", HttpStatusCode.BadRequest, "invalid_parameter", "data.name")]
        [DataRow("{ \"action\": \"create\", \"type\": \"region\", \"data\": { \"name\": \"a\", \"country\": \"other\" } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.country")]
        [DataRow("{ \"action\": \"create\", \"type\": \"color\", \"data\": { \"name\": \"a\", \"hex\": \"red\" } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.hex")]
        [DataRow("{ \"action\": \"create\", \"type\": \"bottleFormat\", \"data\": { \"name\": \"a\", \"volume\": -1 } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.volume")]
        [DataRow("{ \"action\": \"create\", \"type\": \"grapes\", \"data\": { \"name\": \"a\" } }", HttpStatusCode.NotFound, "unknown_type", null)]
        [DataRow("{ \"action\": \"delete\", \"type\": \"region\", \"id\": \"other-region\", \"timestamp\": 1 }", HttpStatusCode.NotFound, "object_not_found", null)]
        [DataRow("{ \"action\": \"update\", \"type\": \"classification\", \"id\": \"8001\", \"timestamp\": 1, \"data\": { \"name\": \"a\" } }", HttpStatusCode.Conflict, "object_changed", null)]
        public async Task FailedBatchKeepsTheReferences(string operation, HttpStatusCode statusCode, string error, string parameter)
        {
            this.SavePlaces();
            string first = $"{{ \"action\": \"create\", \"type\": \"grape\", \"id\": \"{NewIdentifier}\", \"data\": {{ \"name\": \"a\" }} }}";
            string second = $"{{ \"action\": \"delete\", \"type\": \"country\", \"id\": \"other\", \"timestamp\": {await this.GetTimestampAsync("countries/other")} }}";
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{first}, {second}, {operation}] }}", statusCode, error, parameter);

            Assert.AreEqual(2, response.GetProperty("operation").GetInt32());
        }

        [TestMethod]
        public async Task OptimizingShrinksTheFileAndKeepsTheCellar()
        {
            Execute(this.path, "update document set content = randomblob(5000)");
            this.AddFreeSpace();
            File.SetLastWriteTimeUtc(this.path, CellarFixture.Date);
            string before = this.DumpAll();
            long size = new FileInfo(this.path).Length;
            JsonElement result = (await this.WriteAsync(HttpMethod.Post, "optimize", null)).GetProperty("size");
            long after = result.GetProperty("after").GetInt64();
            JsonElement summary = await this.GetAsync(string.Empty);
            await this.server.StopAsync();

            Assert.AreEqual(size, result.GetProperty("before").GetInt64());
            Assert.AreEqual(new FileInfo(this.path).Length, after);
            Assert.IsTrue(after <= size - 1000000);
            Assert.AreEqual(Math.Round((size - after) * 100.0 / size, 1), result.GetProperty("gain").GetDouble());
            Assert.AreEqual(new CellarSizeModel(size, after).Text, result.GetProperty("text").GetString());
            Assert.IsTrue(result.GetProperty("text").GetRawText().Contains(" -> "));
            Assert.AreEqual(after, summary.GetProperty("size").GetInt64());
            Assert.AreEqual(CellarFixture.Date, File.GetLastWriteTimeUtc(this.path));
            Assert.AreEqual(before, this.DumpAll());
            Assert.AreEqual(0, this.server.Ploc.Count(NotificationPath));
        }

        [TestMethod]
        [DataRow(48234496L, 31457280L, "48.2 MB -> 31.5 MB (-34.8%)")]
        [DataRow(48234496L, 48234496L, "48.2 MB (unchanged)")]
        [DataRow(1500000L, 750000L, "1.5 MB -> 750.0 KB (-50.0%)")]
        [DataRow(999999L, 4096L, "1.0 MB -> 4.1 KB (-99.6%)")]
        [DataRow(2500000000L, 2000000000L, "2.5 GB -> 2.0 GB (-20.0%)")]
        public void OptimizedSizeIsReadable(long before, long after, string expected)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
                Assert.AreEqual(expected, new CellarSizeModel(before, after).Text);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
            }
        }

        [TestMethod]
        public async Task OptimizingACompactCellarChangesNothing()
        {
            Execute(this.path, "vacuum");
            byte[] before = File.ReadAllBytes(this.path);
            JsonElement result = (await this.WriteAsync(HttpMethod.Post, "optimize", null)).GetProperty("size");

            Assert.AreEqual(before.LongLength, result.GetProperty("before").GetInt64());
            Assert.AreEqual(before.LongLength, result.GetProperty("after").GetInt64());
            Assert.AreEqual(0, result.GetProperty("gain").GetDouble());
            CollectionAssert.AreEqual(before, File.ReadAllBytes(this.path));
        }

        [TestMethod]
        public async Task OptimizingIgnoresASmallGain()
        {
            Execute(this.path, "vacuum");
            Execute(this.path, $"create table filler (content blob); insert into filler values (zeroblob({new FileInfo(this.path).Length / 20})); drop table filler;");
            byte[] before = File.ReadAllBytes(this.path);
            JsonElement result = (await this.WriteAsync(HttpMethod.Post, "optimize", null)).GetProperty("size");

            Assert.AreNotEqual(0, before[36] | before[37] | before[38] | before[39]);
            Assert.IsTrue(result.GetProperty("text").GetString().EndsWith(" (unchanged)"));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(this.path));
        }

        [TestMethod]
        public async Task OptimizingAnEmptyFileIsUnavailable()
        {
            File.WriteAllBytes(this.path, Array.Empty<byte>());
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Post, "optimize", null);

            Assert.AreEqual(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.AreEqual("cellar_unavailable", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public async Task OptimizingACorruptedCellarChangesNothing(bool hasFreeSpace)
        {
            Execute(this.path, "vacuum");

            if (hasFreeSpace)
            {
                this.AddFreeSpace();
            }

            using (FileStream file = File.Open(this.path, FileMode.Open, FileAccess.ReadWrite))
            {
                file.Position = 39;
                int value = file.ReadByte();
                file.Position = 39;
                file.WriteByte((byte)(value ^ 1));
            }

            byte[] before = File.ReadAllBytes(this.path);
            JsonElement result = await this.AssertFailsAsync(HttpMethod.Post, "optimize", null, HttpStatusCode.InternalServerError, "cellar_corrupted", null);

            Assert.AreEqual(1, result.GetProperty("count").GetInt32());
            Assert.IsFalse(result.GetRawText().Contains("freelist", StringComparison.OrdinalIgnoreCase));
            Assert.IsTrue(this.server.Messages.Any(message => message.Contains("Cellar.Corrupted()") && message.Contains("freelist", StringComparison.OrdinalIgnoreCase)));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(this.path));
        }

        [TestMethod]
        public async Task OptimizingALockedCellarIsUnavailable()
        {
            this.AddFreeSpace();
            long size = new FileInfo(this.path).Length;
            using IDisposable ploudLock = await PloudLocks.AcquireAsync(this.path, TimeSpan.FromSeconds(1));
            await this.AssertFailsAsync(HttpMethod.Post, "optimize", null, HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);

            Assert.AreEqual(size, new FileInfo(this.path).Length);
        }

        [TestMethod]
        public async Task OptimizingRejectsParameters()
        {
            await this.AssertFailsAsync(HttpMethod.Post, "optimize?force=true", null, HttpStatusCode.BadRequest, "unknown_parameter", "force");
        }

        [TestMethod]
        public async Task OptimizingAMissingCellarIsNotFound()
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Post, "v2/cellar/optimize", "nobody", PloudAccess.Write);

            Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
            Assert.IsFalse(Directory.Exists(this.server.GetCellarDirectory("nobody")));
        }

        private string DumpAll()
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            StringBuilder dump = new StringBuilder();
            List<string> tables = new List<string>();

            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "select name from sqlite_master where type = 'table' order by name";
                using SQLiteDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    tables.Add(reader.GetString(0));
                }
            }

            foreach (string table in tables)
            {
                using SQLiteCommand command = connection.CreateCommand();
                command.CommandText = $"select * from [{table}] order by 1";
                using SQLiteDataReader reader = command.ExecuteReader();
                dump.AppendLine(table);

                while (reader.Read())
                {
                    dump.AppendLine(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => reader.GetValue(i) is byte[] data ? Convert.ToHexString(data) : reader.GetValue(i))));
                }
            }

            return dump.ToString();
        }

        private void AddFreeSpace()
        {
            Execute(this.path, "create table filler (content blob); insert into filler values (zeroblob(2000000)); drop table filler;");
        }

        private static JsonElement Saved(JsonElement changes, string type)
        {
            return changes.GetProperty("saved").EnumerateArray().Single(item => item.GetProperty("type").GetString() == type).GetProperty("data");
        }

        private static async Task WaitAsync(Func<bool> condition)
        {
            for (int i = 0; i < 100 && !condition(); i++)
            {
                await Task.Delay(50);
            }
        }

        private static void Execute(string path, string sql)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }

        private Dictionary<string, object> Row(string table, string identifier)
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            using SQLiteCommand command = connection.CreateCommand();
            command.CommandText = $"select * from {table} where id = @id";
            command.Parameters.AddWithValue("@id", identifier);
            using SQLiteDataReader reader = command.ExecuteReader();
            reader.Read();

            return Enumerable.Range(0, reader.FieldCount).ToDictionary(reader.GetName, reader.GetValue);
        }

        private string Dump()
        {
            using SQLiteConnection connection = new SQLiteConnection(string.Concat("DataSource=", this.path));
            connection.Open();
            StringBuilder dump = new StringBuilder();

            foreach (string table in new[] { "wine", "io", "rack", "rackitem", "owner", "vendor", "country", "region", "appellation", "color", "grape", "classification", "bottleformat", "ploud" })
            {
                using SQLiteCommand command = connection.CreateCommand();
                command.CommandText = $"select * from {table} order by id";
                using SQLiteDataReader reader = command.ExecuteReader();

                while (reader.Read())
                {
                    dump.AppendLine(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(reader.GetValue)));
                }
            }

            return dump.ToString();
        }

        private void SavePlaces()
        {
            this.Save<Country>("other", "Autre");
            this.Save<Region>("other-region", "Autre", region => region.Country = "other");
            this.Save<Appellation>("other-appellation", "Autre", appellation => appellation.Region = "other-region");
            this.Save<Appellation>("free-appellation", "Libre");
            this.Save<Wine>("free", "Libre", wine =>
            {
                wine.Country = CellarFixture.France;
                wine.Appellation = "free-appellation";
            });
        }

        private T Load<T>(string identifier) where T : PloudObject
        {
            return new Cellar(this.path).Get<T>(identifier);
        }

        private void Save<T>(string identifier, string name, Action<T> initialize = null) where T : PloudObject
        {
            CellarFixture.Save(new Cellar(this.path), identifier, name, initialize);
        }

        private Task<HttpResponseMessage> SendAsync(HttpMethod method, string query, string body, string access = PloudAccess.Write)
        {
            StringContent content = body == null ? null : new StringContent(body, Encoding.UTF8, "application/json");

            return this.server.SendAsync(method, string.Concat("v2/cellar/", query), Account, access, content: content);
        }

        private async Task<JsonElement> WriteAsync(HttpMethod method, string query, object body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            HttpResponseMessage response = await this.SendAsync(method, query, body == null ? null : JsonSerializer.Serialize(body));
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);

            return JsonElement.Parse(content);
        }

        private async Task<JsonElement> UpdateAsync(string type, string identifier, string fields)
        {
            string query = string.Concat(type, "/", Uri.EscapeDataString(identifier));

            return await this.WriteAsync(HttpMethod.Patch, query, JsonElement.Parse($"{{ \"timestamp\": {await this.GetTimestampAsync(query)}, {fields} }}"));
        }

        private async Task<JsonElement> DeleteAsync(string type, string identifier)
        {
            string query = string.Concat(type, "/", identifier);

            return await this.WriteAsync(HttpMethod.Delete, $"{query}?timestamp={await this.GetTimestampAsync(query)}", null);
        }

        private async Task AssertUpdateFailsAsync(string type, string identifier, string fields, HttpStatusCode statusCode, string error, string parameter)
        {
            string query = string.Concat(type, "/", identifier);

            await this.AssertFailsAsync(HttpMethod.Patch, query, $"{{ \"timestamp\": {await this.GetTimestampAsync(query)}, {fields} }}", statusCode, error, parameter);
        }

        private async Task<JsonElement> AssertFailsAsync(HttpMethod method, string query, string body, HttpStatusCode statusCode, string error, string parameter)
        {
            string before = this.Dump();
            HttpResponseMessage response = await this.SendAsync(method, query, body);
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);
            JsonElement result = JsonElement.Parse(content);

            Assert.AreEqual(error, result.GetProperty("error").GetString());
            Assert.AreEqual(parameter, result.TryGetProperty("parameter", out JsonElement value) ? value.GetString() : null);
            Assert.AreEqual(before, this.Dump());

            return result;
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Get, query, null, PloudAccess.Read);
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, query);

            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        private async Task<long> GetTimestampAsync(string query)
        {
            return (await this.GetAsync(query)).GetProperty("timestamp").GetInt64();
        }
    }
}
