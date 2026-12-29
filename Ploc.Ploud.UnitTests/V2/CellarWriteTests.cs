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
        [DataRow("POST", "racks", "{}", HttpStatusCode.MethodNotAllowed, "type_not_writable", null)]
        [DataRow("POST", "rack-items", "{}", HttpStatusCode.MethodNotAllowed, "type_not_writable", null)]
        [DataRow("DELETE", "rack-items/ri4?timestamp=1", null, HttpStatusCode.MethodNotAllowed, "type_not_writable", null)]
        [DataRow("DELETE", "countries/2584?timestamp=1", null, HttpStatusCode.MethodNotAllowed, "type_not_writable", null)]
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
        [DataRow("{ \"action\": \"create\", \"type\": \"rack\", \"data\": {} }", HttpStatusCode.MethodNotAllowed, "type_not_writable", null)]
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
        [DataRow("POST", "rack-items")]
        [DataRow("DELETE", "rack-items/ri4?timestamp=1")]
        [DataRow("POST", "racks")]
        public async Task SlotStructureIsReadOnlyWithoutACellar(string method, string query)
        {
            File.Delete(this.path);
            HttpResponseMessage response = await this.SendAsync(new HttpMethod(method), query, method == "POST" ? "{}" : null);

            Assert.AreEqual(HttpStatusCode.MethodNotAllowed, response.StatusCode);
            Assert.AreEqual("type_not_writable", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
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

            foreach (string table in new[] { "wine", "io", "rackitem", "ploud" })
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
