using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarTastingNotesWriteTests
    {
        private const string Account = "account";

        private const string NotificationPath = "/v1/notifications/ploud/cellarchanged";

        private const string NewIdentifier = "0b0e7c1e-6f55-4a53-9d0f-2f4f6a6f2c11";

        private const string CustomFields = """
            "fields": [
              { "t": 1, "f": [{ "t": 65552, "l": "tsdate" }, { "t": 67586, "l": "tsplace" }, { "t": 73730, "l": "tscomments" }, { "t": 2, "n": "Verre INAO" }] },
              { "t": 262145, "l": "tsstuffy", "f": [{ "t": 64, "l": "tssalty", "o": [{ "l": "tssalty1" }, { "l": "tssalty3" }] }, { "t": 2, "n": "Remarque" }] },
              { "t": 1, "n": "Accords", "f": [{ "t": 64, "n": "Fromage", "o": [{ "n": "Comté" }, { "n": "Brie" }] }, { "t": 2, "n": "Remarque" }] }
            ]
            """;

        private static readonly JsonSerializerOptions Relaxed = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

        private static string template;
        private FakeTimeProvider time;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-tasting-write-", Guid.NewGuid(), ".co"));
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
        public async Task CreatedNoteTakesItsDefaultsFromTheWine()
        {
            JsonElement changes = await this.CreateAsync("\"wine\": \"w1\"");
            JsonElement saved = changes.GetProperty("saved").EnumerateArray().Single();
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");
            TastingNotes stored = this.Load<TastingNotes>(NewIdentifier);

            Assert.AreEqual("tastingNote", saved.GetProperty("type").GetString());
            AssertSameContent(note, saved.GetProperty("data"));
            Assert.AreEqual("Château Margaux", note.GetProperty("name").GetString());
            Assert.AreEqual("w1", note.GetProperty("wine").GetProperty("id").GetString());
            Assert.AreEqual(2018, note.GetProperty("vintage").GetInt32());
            Assert.AreEqual("simple", note.GetProperty("template").GetString());
            Assert.AreEqual("me", note.GetProperty("source").GetString());
            Assert.AreEqual(this.time.GetUtcNow().ToUnixTimeSeconds(), note.GetProperty("date").GetDateTimeOffset().ToUnixTimeSeconds());
            Assert.AreEqual(this.Load<Color>("8019").OcColor, stored.OcColor);
            Assert.AreEqual((-1, "PLOC-010", "ploud-v2"), (stored.Red, stored.LocalTemplateIdentifier, stored.DeviceIdentifier));
        }

        [TestMethod]
        public async Task NoteWithoutWineOnlyNeedsAName()
        {
            await this.CreateAsync("\"name\": \"Dégustation à l'aveugle\"");
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");

            foreach (string name in new[] { "wine", "vintage", "color", "note", "mood", "image", "location" })
            {
                Assert.AreEqual(JsonValueKind.Null, note.GetProperty(name).ValueKind, name);
            }

            Assert.AreEqual("{\"introduction\":{\"tsplace\":null,\"tspeople\":null,\"tsmeals\":null,\"tscomments\":null}}", note.GetProperty("fields").GetRawText());
            Assert.AreEqual(255, this.Load<TastingNotes>(NewIdentifier).OcColor);
        }

        [TestMethod]
        public async Task EveryFieldIsWritable()
        {
            const string Fields = """
                {
                  "name": "Verticale", "wine": "w1", "template": "expert", "date": "2024-06-01T10:00:00Z", "note": 91, "vintage": 2015, "mood": "love",
                  "source": "professional", "sourceName": "Guide", "language": "fr", "location": { "latitude": 45.1, "longitude": -0.5 },
                  "fields": {
                    "introduction": { "tsplace": "Chez Paul", "tspeople": "Anne, Marc", "tsmeals": "Agneau, Gratin", "tscarafage": 2, "tsservice": 17.5 },
                    "tsvisual": { "tsintensity": "tsintensity3", "tslimpidity": "tslimpidity1", "tsshine": "tsshine5", "tsfluidity": "tsfluidity5" },
                    "tsnose": { "tsfeeling": "tsfeeling5", "tsintensityv": "tsintensityv3", "tsaromas": [{ "name": "cerise", "hex": "#c9193a" }, { "name": "cuir", "hex": null }] },
                    "tsstuffy": { "tssugar": "tssugar1b", "tsalcohol": "tsalcohol2", "tsacidity": "tsacidity3", "tstannin": "tstannin3", "tspersistence": "tspersistence3", "tscaudalie": 8 },
                    "tsending": { "tscomments": "Ligne 1\nLigne \"2\" <é>" }
                  }
                }
                """;
            JsonElement body = JsonElement.Parse(Fields);
            await this.CreateAsync($"{Fields.Trim().TrimStart('{').TrimEnd('}')}, \"color\": {{ \"hex\": \"#80000A\", \"ocValue\": \"sweet\" }}");
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");

            foreach (JsonProperty expected in body.EnumerateObject())
            {
                JsonElement actual = expected.Name == "wine" ? note.GetProperty("wine").GetProperty("id") : note.GetProperty(expected.Name);
                Assert.AreEqual(JsonSerializer.Serialize(expected.Value), JsonSerializer.Serialize(actual), expected.Name);
            }

            Assert.AreEqual("{\"r\":128,\"g\":0,\"b\":10,\"hex\":\"#80000a\",\"ocValue\":\"sweet\"}", note.GetProperty("color").GetRawText());

            string roundTrip = string.Join(", ", body.EnumerateObject().Select(property => $"\"{property.Name}\": {property.Value.GetRawText()}"));
            Assert.AreEqual(0, (await this.UpdateAsync(NewIdentifier, roundTrip)).GetProperty("saved").GetArrayLength());
        }

        [TestMethod]
        public async Task PhonesReceiveACompleteSheet()
        {
            await this.CreateAsync("\"name\": \"a\", \"template\": \"expert\", \"date\": \"2024-06-01T10:00:00Z\", \"fields\": { \"introduction\": { \"tspeople\": \"Anne\" }, \"tsvisual\": { \"tsintensity\": \"tsintensity3\", \"tslimpidity\": \"tslimpidity1\" }, \"tsnose\": { \"tsaromas\": [{ \"name\": \"cerise\", \"hex\": \"#c9193a\" }] } }");
            SyncService service = new SyncService(NullLogger<ISyncService>.Instance);
            SyncSettings settings = new SyncSettings(Path.GetDirectoryName(this.path), this.path);
            SyncResponse response = await service.SynchronizeAsync(new SyncRequest { Device = "device", LastSyncTime = this.time.GetUtcNow().ToUnixTimeMilliseconds() - 1, Objects = new SyncObjects() }, settings);
            JsonElement[] sections = JsonElement.Parse(response.Objects.TastingNotes.Single().Fields).EnumerateArray().ToArray();
            Dictionary<string, JsonElement> fields = sections.SelectMany(section => section.GetProperty("f").EnumerateArray()).ToDictionary(field => field.GetProperty("l").GetString());

            CollectionAssert.AreEqual(new[] { "", "tsvisual", "tsnose", "tsstuffy", "tsending" }, sections.Select(section => section.GetProperty("l").GetString()).ToArray());
            CollectionAssert.AreEqual(
                new[] { "tsdate", "tsplace", "tspeople", "tsmeals", "tscarafage", "tsservice", "tscolor", "tsintensity", "tslimpidity", "tsshine", "tsfluidity", "tsfeeling", "tsintensityv", "tsaromas", "tssugar", "tsalcohol", "tsacidity", "tstannin", "tspersistence", "tscaudalie", "tscomments" },
                sections.SelectMany(section => section.GetProperty("f").EnumerateArray()).Select(field => field.GetProperty("l").GetString()).ToArray());
            Assert.AreEqual("[1717236000]", fields["tsdate"].GetProperty("v").GetRawText());
            Assert.AreEqual("[\"Anne\"]", fields["tspeople"].GetProperty("v").GetRawText());
            Assert.AreEqual(131586, fields["tspeople"].GetProperty("t").GetInt32());
            Assert.AreEqual("[{\"t\":1,\"n\":\"\",\"l\":\"tsintensity3\",\"h\":\"#000000\"}]", fields["tsintensity"].GetProperty("v").GetRawText());
            Assert.AreEqual("[{\"t\":0,\"n\":\"\",\"l\":\"tslimpidity1\"}]", fields["tslimpidity"].GetProperty("v").GetRawText());
            Assert.AreEqual(5, fields["tslimpidity"].GetProperty("o").GetArrayLength());
            Assert.AreEqual("[{\"t\":1,\"n\":\"cerise\",\"h\":\"#C9193A\"}]", fields["tsaromas"].GetProperty("v").GetRawText());
            Assert.IsFalse(fields["tscomments"].TryGetProperty("v", out _));
        }

        [TestMethod]
        [DataRow("{}", "invalid_parameter", "name")]
        [DataRow("{ \"name\": null, \"wine\": \"w1\" }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"a\", \"wine\": \"none\" }", "invalid_parameter", "wine")]
        [DataRow("{ \"name\": \"a\", \"template\": \"whisky\" }", "invalid_parameter", "template")]
        [DataRow("{ \"name\": \"a\", \"template\": \"none\" }", "invalid_parameter", "template")]
        [DataRow("{ \"name\": \"a\", \"template\": \"../simple\" }", "invalid_parameter", "template")]
        [DataRow("{ \"name\": \"a\", \"template\": null }", "invalid_parameter", "template")]
        [DataRow("{ \"name\": \"a\", \"fields\": { \"introduction\": { \"tscarafage\": 2 } } }", "unknown_parameter", "fields.introduction.tscarafage")]
        [DataRow("{ \"name\": \"a\", \"fields\": { \"tsvisual\": { \"tslimpidity\": \"tslimpidity1\" } } }", "unknown_parameter", "fields.tsvisual")]
        [DataRow("{ \"name\": \"a\", \"template\": \"expert\", \"fields\": { \"tsstuffy\": { \"tsattaque\": \"tsattaque1\" } } }", "unknown_parameter", "fields.tsstuffy.tsattaque")]
        [DataRow("{ \"name\": \"a\", \"fields\": { \"introduction\": { \"tsdate\": 3 } } }", "unknown_parameter", "fields.introduction.tsdate")]
        [DataRow("{ \"id\": \"x\", \"name\": \"a\" }", "invalid_parameter", "id")]
        public async Task InvalidCreationsAreRejected(string body, string error, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, "tasting-notes", body, HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow("\"name\": null", "invalid_parameter", "name")]
        [DataRow("\"wine\": \"none\"", "invalid_parameter", "wine")]
        [DataRow("\"template\": \"simple\"", "invalid_parameter", "template")]
        [DataRow("\"date\": null", "invalid_parameter", "date")]
        [DataRow("\"date\": \"2024-06-01\"", "invalid_parameter", "date")]
        [DataRow("\"note\": 101", "invalid_parameter", "note")]
        [DataRow("\"vintage\": 10000", "invalid_parameter", "vintage")]
        [DataRow("\"mood\": \"sad\"", "invalid_parameter", "mood")]
        [DataRow("\"source\": \"none\"", "invalid_parameter", "source")]
        [DataRow("\"language\": \"francais-fr\"", "invalid_parameter", "language")]
        [DataRow("\"location\": { \"latitude\": 91, \"longitude\": 0 }", "invalid_parameter", "location.latitude")]
        [DataRow("\"color\": \"red\"", "invalid_parameter", "color")]
        [DataRow("\"color\": { \"hex\": \"red\" }", "invalid_parameter", "color.hex")]
        [DataRow("\"color\": { \"hex\": \"#12345g\" }", "invalid_parameter", "color.hex")]
        [DataRow("\"color\": { \"hex\": \"#000000\" }", "invalid_parameter", "color.hex")]
        [DataRow("\"color\": { \"ocValue\": \"blue\" }", "invalid_parameter", "color.ocValue")]
        [DataRow("\"color\": { \"r\": 1 }", "unknown_parameter", "color.r")]
        [DataRow("\"comments\": \"a\"", "unknown_parameter", "comments")]
        [DataRow("\"place\": \"a\"", "unknown_parameter", "place")]
        [DataRow("\"people\": \"a\"", "unknown_parameter", "people")]
        [DataRow("\"meals\": \"a\"", "unknown_parameter", "meals")]
        [DataRow("\"sheet\": \"a\"", "unknown_parameter", "sheet")]
        [DataRow("\"image\": \"png\"", "unknown_parameter", "image")]
        [DataRow("\"fields\": []", "invalid_parameter", "fields")]
        [DataRow("\"fields\": { \"introduction\": 3 }", "invalid_parameter", "fields.introduction")]
        [DataRow("\"fields\": { \"tsending\": { \"tscomments\": 3 } }", "invalid_parameter", "fields.tsending.tscomments")]
        [DataRow("\"fields\": { \"introduction\": { \"tscomments\": \"a\" } }", "unknown_parameter", "fields.introduction.tscomments")]
        [DataRow("\"fields\": { \"introduction\": { \"TSPLACE\": \"a\" } }", "unknown_parameter", "fields.introduction.TSPLACE")]
        [DataRow("\"fields\": { \"introduction\": { \"Verre INAO\": \"a\" } }", "unknown_parameter", "fields.introduction.Verre INAO")]
        [DataRow("\"fields\": { \"tsvisual\": { \"tscolor\": \"a\" } }", "unknown_parameter", "fields.tsvisual.tscolor")]
        [DataRow("\"fields\": { \"other\": {} }", "unknown_parameter", "fields.other")]
        [DataRow("\"fields\": { \"introduction\": { \"tscarafage\": 49 } }", "invalid_parameter", "fields.introduction.tscarafage")]
        [DataRow("\"fields\": { \"introduction\": { \"tscarafage\": 0 } }", "invalid_parameter", "fields.introduction.tscarafage")]
        [DataRow("\"fields\": { \"introduction\": { \"tscarafage\": 1.5 } }", "invalid_parameter", "fields.introduction.tscarafage")]
        [DataRow("\"fields\": { \"introduction\": { \"tscarafage\": \"2\" } }", "invalid_parameter", "fields.introduction.tscarafage")]
        [DataRow("\"fields\": { \"introduction\": { \"tsservice\": 0 } }", "invalid_parameter", "fields.introduction.tsservice")]
        [DataRow("\"fields\": { \"introduction\": { \"tsservice\": 101 } }", "invalid_parameter", "fields.introduction.tsservice")]
        [DataRow("\"fields\": { \"tsvisual\": { \"tslimpidity\": \"Corsé\" } }", "invalid_parameter", "fields.tsvisual.tslimpidity")]
        [DataRow("\"fields\": { \"tsvisual\": { \"tslimpidity\": \"tslimpidity9\" } }", "invalid_parameter", "fields.tsvisual.tslimpidity")]
        [DataRow("\"fields\": { \"tsvisual\": { \"tslimpidity\": \"tsintensity1\" } }", "invalid_parameter", "fields.tsvisual.tslimpidity")]
        [DataRow("\"fields\": { \"tsstuffy\": { \"tscaudalie\": 37 } }", "invalid_parameter", "fields.tsstuffy.tscaudalie")]
        [DataRow("\"fields\": { \"tsnose\": { \"tsaromas\": \"cuir\" } }", "invalid_parameter", "fields.tsnose.tsaromas")]
        [DataRow("\"fields\": { \"tsnose\": { \"tsaromas\": [{ \"name\": \"cuir\" }, {}] } }", "invalid_parameter", "fields.tsnose.tsaromas[1].name")]
        [DataRow("\"fields\": { \"tsnose\": { \"tsaromas\": [{ \"name\": \"cuir\", \"hex\": \"brun\" }] } }", "invalid_parameter", "fields.tsnose.tsaromas[0].hex")]
        [DataRow("\"fields\": { \"tsnose\": { \"tsaromas\": [{ \"name\": \"cuir\", \"key\": 1 }] } }", "unknown_parameter", "fields.tsnose.tsaromas[0].key")]
        public async Task InvalidFieldsAreRejected(string fields, string error, string parameter)
        {
            await this.CreateAsync("\"name\": \"a\", \"template\": \"expert\", \"fields\": { \"tsending\": { \"tscomments\": \"b\" } }");
            long timestamp = await this.GetTimestampAsync(NewIdentifier);

            await this.AssertFailsAsync(HttpMethod.Patch, $"tasting-notes/{NewIdentifier}", $"{{ \"timestamp\": {timestamp}, {fields} }}", HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow("name", 255)]
        [DataRow("sourceName", 255)]
        public async Task TextLengthIsLimited(string name, int maxLength)
        {
            await this.UpdateAsync("t1", $"\"{name}\": \"{new string('a', maxLength)}\"");
            long timestamp = await this.GetTimestampAsync("t1");

            await this.AssertFailsAsync(HttpMethod.Patch, "tasting-notes/t1", $"{{ \"timestamp\": {timestamp}, \"{name}\": \"{new string('a', maxLength + 1)}\" }}", HttpStatusCode.BadRequest, "invalid_parameter", name);
        }

        [TestMethod]
        [DataRow("tsplace")]
        [DataRow("tspeople")]
        [DataRow("tsmeals")]
        [DataRow("tscomments")]
        public async Task FieldLengthIsLimited(string name)
        {
            await this.UpdateAsync("t1", $"\"fields\": {{ \"introduction\": {{ \"{name}\": \"{new string('a', 10000)}\" }} }}");
            long timestamp = await this.GetTimestampAsync("t1");

            await this.AssertFailsAsync(HttpMethod.Patch, "tasting-notes/t1", $"{{ \"timestamp\": {timestamp}, \"fields\": {{ \"introduction\": {{ \"{name}\": \"{new string('a', 10001)}\" }} }} }}", HttpStatusCode.BadRequest, "invalid_parameter", $"fields.introduction.{name}");
        }

        [TestMethod]
        public async Task AromasAreLimited()
        {
            string aromas = string.Join(",", Enumerable.Range(0, TastingNotesEditor.MaxAromas + 1).Select(i => $"{{ \"name\": \"a{i}\" }}"));

            await this.AssertFailsAsync(HttpMethod.Post, "tasting-notes", $"{{ \"name\": \"a\", \"template\": \"expert\", \"fields\": {{ \"tsnose\": {{ \"tsaromas\": [{aromas}] }} }} }}", HttpStatusCode.BadRequest, "invalid_parameter", "fields.tsnose.tsaromas");
        }

        [TestMethod]
        public async Task UpdateKeepsTheOtherFieldsOfThePhone()
        {
            await this.UpdateAsync("t1", "\"fields\": { \"introduction\": { \"tsplace\": \"Au bureau\" } }");
            JsonElement note = await this.GetAsync("tasting-notes/t1");
            JsonElement[] before = Children(CellarFixture.Fields);
            JsonElement[] after = Children(this.Load<TastingNotes>("t1").Fields);

            Assert.AreEqual("Au bureau", Value(note, "introduction", "tsplace").GetString());
            Assert.AreEqual("Anne, Marc", Value(note, "introduction", "tspeople").GetString());
            Assert.AreEqual("Agneau, Gratin", Value(note, "introduction", "tsmeals").GetString());
            Assert.AreEqual("Très « élégant »", Value(note, "introduction", "tscomments").GetString());
            Assert.AreEqual((92, "love", "professional"), (note.GetProperty("note").GetInt32(), note.GetProperty("mood").GetString(), note.GetProperty("source").GetString()));
            CollectionAssert.AreEqual(before.Skip(1).Select(field => JsonSerializer.Serialize(field)).ToArray(), after.Skip(1).Select(field => JsonSerializer.Serialize(field)).ToArray());
            Assert.AreEqual(67584, after[0].GetProperty("t").GetInt32());
        }

        [TestMethod]
        [DataRow(130, "\"v\":[{\"t\":0,\"n\":\"Agneau\"},{\"t\":0,\"n\":\"Gratin\"}]", "\"tsmeals\": \"Agneau, Gratin\"")]
        [DataRow(16384, "\"v\":[{\"t\":1,\"i\":7,\"n\":\"cerise\",\"l\":\"tsaroma12\",\"h\":\"#c9193a\",\"x\":{\"y\":[1]}},{\"t\":1,\"n\":\"\",\"l\":\"tsaroma99\"}]", "\"tsaromas\": [{ \"name\": \"cerise\", \"hex\": \"#c9193a\" }]")]
        [DataRow(64, "\"l\":\"tslimpidity\",\"v\":[{\"t\":0,\"l\":\"tslimpidity99\",\"x\":1}]", "\"tslimpidity\": \"tslimpidity99\"")]
        [DataRow(64, "\"l\":\"tslimpidity\",\"v\":[{\"t\":0,\"l\":\"tslimpidity1\",\"x\":1}]", "\"tslimpidity\": \"tslimpidity1\"")]
        [DataRow(64, "\"l\":\"tslimpidity\",\"v\":[\"Presque clair\",1]", "\"tslimpidity\": \"Presque clair\"")]
        [DataRow(4096, "\"v\":[1.50,\"x\"]", "\"tscarafage\": 1.5")]
        [DataRow(32768, "\"v\":[40,\"x\"]", "\"tscaudalie\": 40")]
        public async Task ResentValuesKeepTheirStoredForm(int type, string stored, string unchanged)
        {
            string field = $"{{\"t\":{type},{stored}}}";
            this.Save("custom", notes => notes.Fields = $"[{{\"t\":1,\"f\":[{field},{{\"t\":73730}}]}}]");
            await this.UpdateAsync("custom", $"\"fields\": {{ \"introduction\": {{ {unchanged}, \"tscomments\": \"Changé\" }} }}");

            Assert.AreEqual("Changé", Value(await this.GetAsync("tasting-notes/custom"), "introduction", "tscomments").GetString());
            Assert.AreEqual(field, Children(this.Load<TastingNotes>("custom").Fields)[0].GetRawText());
        }

        [TestMethod]
        public async Task SameDateIsNotAChange()
        {
            await this.UpdateAsync("t1", "\"date\": \"2024-06-01T10:00:00.500Z\"");

            Assert.AreEqual(0, (await this.UpdateAsync("t1", "\"date\": \"2024-06-01T10:00:00.500Z\"")).GetProperty("saved").GetArrayLength());
        }

        [TestMethod]
        public async Task SectionsAreMerged()
        {
            await this.CreateAsync("\"name\": \"a\", \"template\": \"expert\", \"fields\": { \"introduction\": { \"tscarafage\": 2 }, \"tsvisual\": { \"tslimpidity\": \"tslimpidity1\", \"tsfluidity\": \"tsfluidity2\" }, \"tsnose\": { \"tsfeeling\": \"tsfeeling4\", \"tsaromas\": [{ \"name\": \"cuir\" }] }, \"tsstuffy\": { \"tssugar\": \"tssugar1\" } }");
            await this.UpdateAsync(NewIdentifier, "\"fields\": { \"tsvisual\": { \"tslimpidity\": \"tslimpidity3\" }, \"tsnose\": { \"tsaromas\": null }, \"tsstuffy\": null }");
            await this.UpdateAsync(NewIdentifier, "\"fields\": { \"tsvisual\": { \"tsfluidity\": null }, \"tsnose\": { \"tsintensityv\": \"tsintensityv1\" } }");
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");

            Assert.AreEqual(2, Value(note, "introduction", "tscarafage").GetInt32());
            Assert.AreEqual("{\"tsintensity\":null,\"tslimpidity\":\"tslimpidity3\",\"tsshine\":null,\"tsfluidity\":null}", note.GetProperty("fields").GetProperty("tsvisual").GetRawText());
            Assert.AreEqual("{\"tsfeeling\":\"tsfeeling4\",\"tsintensityv\":\"tsintensityv1\",\"tsaromas\":null}", note.GetProperty("fields").GetProperty("tsnose").GetRawText());
            Assert.IsTrue(note.GetProperty("fields").GetProperty("tsstuffy").EnumerateObject().All(field => field.Value.ValueKind == JsonValueKind.Null));
        }

        [TestMethod]
        public async Task CustomFieldsAreNamedByTheirSection()
        {
            await this.CreateTemplateAsync("rapide");
            await this.CreateAsync("\"name\": \"a\", \"template\": \"rapide\", \"fields\": { \"introduction\": { \"Verre INAO\": \"Oui\" }, \"tsstuffy\": { \"tssalty\": \"tssalty3\", \"Remarque\": \"Long\" }, \"Accords\": { \"Fromage\": \"Comté\", \"Remarque\": \"Simple\" } }");
            string expected = "{\"introduction\":{\"tsplace\":null,\"tscomments\":null,\"Verre INAO\":\"Oui\"},\"tsstuffy\":{\"tssalty\":\"tssalty3\",\"Remarque\":\"Long\"},\"Accords\":{\"Fromage\":\"Comté\",\"Remarque\":\"Simple\"}}";
            Assert.AreEqual(expected, JsonSerializer.Serialize((await this.GetAsync($"tasting-notes/{NewIdentifier}")).GetProperty("fields"), Relaxed));

            await this.UpdateAsync(NewIdentifier, "\"fields\": { \"introduction\": { \"Verre INAO\": null }, \"Accords\": { \"Fromage\": \"Brie\" } }");
            Assert.AreEqual(expected.Replace("\"Oui\"", "null").Replace("Comté", "Brie"), JsonSerializer.Serialize((await this.GetAsync($"tasting-notes/{NewIdentifier}")).GetProperty("fields"), Relaxed));
            long timestamp = await this.GetTimestampAsync(NewIdentifier);
            await this.AssertFailsAsync(HttpMethod.Patch, $"tasting-notes/{NewIdentifier}", $"{{ \"timestamp\": {timestamp}, \"fields\": {{ \"Accords\": {{ \"Fromage\": \"Bleu\" }} }} }}", HttpStatusCode.BadRequest, "invalid_parameter", "fields.Accords.Fromage");
        }

        [TestMethod]
        public async Task CustomFieldsOfThePhoneAreWritable()
        {
            this.Save("custom", notes => notes.Fields = "[{\"t\":1,\"f\":[{\"t\":2,\"n\":\"Verre\",\"v\":[\"INAO\"]},{\"t\":2,\"n\":\"Verre\",\"v\":[\"Double\"]},{\"t\":524288,\"n\":\"Étoiles\",\"v\":[3]},{\"t\":2}]},{\"t\":1,\"n\":\"Ma section\",\"f\":[{\"t\":2,\"n\":\"Verre\"}]},{\"t\":1,\"f\":[{\"t\":2,\"n\":\"Suite\"}]}]");
            Assert.AreEqual("{\"introduction\":{\"Verre\":\"INAO\",\"Suite\":null},\"Ma section\":{\"Verre\":null}}", (await this.GetAsync("tasting-notes/custom")).GetProperty("fields").GetRawText());
            await this.UpdateAsync("custom", "\"fields\": { \"introduction\": { \"Verre\": \"Ballon\" } }");

            JsonElement[] fields = Children(this.Load<TastingNotes>("custom").Fields);
            Assert.AreEqual("[\"Ballon\"]", fields[0].GetProperty("v").GetRawText());
            Assert.AreEqual("[\"Double\"]", fields[1].GetProperty("v").GetRawText());
            Assert.AreEqual("[3]", fields[2].GetProperty("v").GetRawText());
        }

        [TestMethod]
        public async Task OtherChangesDoNotRewriteTheSheet()
        {
            await this.UpdateAsync("t1", "\"note\": 80, \"fields\": { \"introduction\": { \"tscomments\": \"Très « élégant »\" } }, \"date\": \"2024-05-01T12:30:00Z\"");

            Assert.AreEqual(80, this.Load<TastingNotes>("t1").Note);
            Assert.AreEqual(CellarFixture.Fields, this.Load<TastingNotes>("t1").Fields);
        }

        [TestMethod]
        [DataRow("t1", "\"name\": \"Première note\", \"wine\": \"w1\", \"fields\": { \"introduction\": { \"tspeople\": \"Anne, Marc\", \"tsmeals\": \"Agneau, Gratin\" } }, \"template\": null")]
        [DataRow("t1", "\"fields\": {}, \"location\": null, \"color\": { \"hex\": \"#800000\" }")]
        [DataRow("t2", "\"fields\": null, \"color\": { \"hex\": null }")]
        [DataRow("t2", "\"fields\": { \"introduction\": { \"tscomments\": null } }")]
        public async Task UpdateWithoutChangeWritesNothing(string identifier, string fields)
        {
            long timestamp = await this.GetTimestampAsync(identifier);
            string body = $"{{ \"timestamp\": {timestamp}, {fields} }}";
            HttpResponseMessage response = await this.SendAsync(HttpMethod.Patch, $"tasting-notes/{identifier}", body);

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.AreEqual(timestamp, await this.GetTimestampAsync(identifier));
        }

        [TestMethod]
        public async Task NullClearsOptionalFields()
        {
            await this.CreateAsync("\"wine\": \"w1\", \"template\": \"expert\", \"note\": 90, \"mood\": \"happy\", \"sourceName\": \"a\", \"language\": \"fr\", \"color\": { \"hex\": \"#010203\", \"ocValue\": \"rose\" }, \"location\": { \"latitude\": 1, \"longitude\": 2 }, \"fields\": { \"introduction\": { \"tsplace\": \"c\", \"tscarafage\": 1 }, \"tsvisual\": { \"tslimpidity\": \"tslimpidity1\" }, \"tsnose\": { \"tsaromas\": [{ \"name\": \"cuir\" }] } }");
            string[] names = { "wine", "note", "vintage", "mood", "source", "sourceName", "language", "color", "location" };
            await this.UpdateAsync(NewIdentifier, string.Join(", ", names.Append("fields").Select(name => $"\"{name}\": null")));
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");

            foreach (string name in names)
            {
                Assert.AreEqual(JsonValueKind.Null, note.GetProperty(name).ValueKind, name);
            }

            Assert.AreEqual((-1, 255), (this.Load<TastingNotes>(NewIdentifier).Red, this.Load<TastingNotes>(NewIdentifier).OcColor));
            Assert.IsTrue(note.GetProperty("fields").EnumerateObject().SelectMany(section => section.Value.EnumerateObject()).All(field => field.Value.ValueKind == JsonValueKind.Null));
            Assert.AreEqual(21, Children(this.Load<TastingNotes>(NewIdentifier).Fields).Length);
        }


        [TestMethod]
        public async Task ColorPartsAreIndependent()
        {
            await this.UpdateAsync("t1", "\"color\": { \"ocValue\": \"white\" }");
            Assert.AreEqual((128, 1), (this.Load<TastingNotes>("t1").Red, this.Load<TastingNotes>("t1").OcColor));
            await this.UpdateAsync("t1", "\"color\": { \"ocValue\": null }");
            Assert.AreEqual((128, 255), (this.Load<TastingNotes>("t1").Red, this.Load<TastingNotes>("t1").OcColor));
            await this.UpdateAsync("t1", "\"color\": { \"hex\": null }");
            Assert.AreEqual((-1, 255), (this.Load<TastingNotes>("t1").Red, this.Load<TastingNotes>("t1").OcColor));
        }

        [TestMethod]
        public async Task ChangedDateIsAlsoWrittenInTheSheet()
        {
            await this.CreateAsync("\"name\": \"a\"");
            await this.UpdateAsync(NewIdentifier, "\"date\": \"2024-06-01T12:00:00+02:00\"");

            Assert.AreEqual("[1717236000]", Children(this.Load<TastingNotes>(NewIdentifier).Fields)[0].GetProperty("v").GetRawText());
            Assert.AreEqual("2024-06-01T10:00:00Z", (await this.GetAsync($"tasting-notes/{NewIdentifier}")).GetProperty("date").GetString());
        }

        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("[]")]
        [DataRow("{}")]
        [DataRow("not json")]
        [DataRow("[{\"t\":8192,\"v\":[\"\\ud800\"]}]")]
        public async Task UnreadableSheetIsRebuiltWhenItIsFilled(string stored)
        {
            this.Save("custom", notes => (notes.Fields, notes.LocalTemplateIdentifier) = (stored, "PLOC-001"));
            await this.UpdateAsync("custom", "\"date\": \"2024-06-01T10:00:00Z\"");
            Assert.AreEqual(stored ?? string.Empty, this.Load<TastingNotes>("custom").Fields ?? string.Empty);
            await this.UpdateAsync("custom", "\"fields\": { \"introduction\": { \"tscarafage\": 1 }, \"tsending\": { \"tscomments\": \"Rempli\" } }");

            JsonElement note = await this.GetAsync("tasting-notes/custom");
            Assert.AreEqual("Rempli", Value(note, "tsending", "tscomments").GetString());
            Assert.AreEqual(1, Value(note, "introduction", "tscarafage").GetInt32());
            Assert.AreEqual(21, Children(this.Load<TastingNotes>("custom").Fields).Length);
        }

        [TestMethod]
        public async Task UnexpectedContentIsKept()
        {
            const string Kept = "{\"t\":2,\"l\":\"other\",\"v\":[1.50,true,null]},3,null,{\"t\":\"1\",\"f\":[]},{\"t\":1}";
            this.Save("custom", notes => notes.Fields = $"[{Kept},{{\"t\":8192}}]");
            await this.UpdateAsync("custom", "\"fields\": { \"introduction\": { \"tscomments\": \"Ajouté\" } }");

            Assert.AreEqual($"[{Kept},{{\"t\":8192,\"v\":[\"Ajouté\"]}}]", this.Load<TastingNotes>("custom").Fields);
        }

        [TestMethod]
        [DataRow("[{\"t\":64,\"l\":\"tsshine\",\"o\":[{\"t\":0,\"l\":\"tsshine1\"}],\"v\":[\"Terne\"]}]", "tsshine5", 2)]
        [DataRow("[{\"t\":64,\"l\":\"TSSHINE\",\"o\":[{\"t\":0,\"l\":\"tsshine5\"}]}]", "tsshine5", 1)]
        [DataRow("[{\"t\":64,\"l\":\"tsshine\"}]", "tsshine1", 0)]
        public async Task OptionIsKnownByTheField(string stored, string value, int options)
        {
            this.Save("custom", notes => notes.Fields = stored);
            await this.UpdateAsync("custom", $"\"fields\": {{ \"introduction\": {{ \"tsshine\": \"{value}\" }} }}");
            JsonElement field = JsonElement.Parse(this.Load<TastingNotes>("custom").Fields)[0];

            Assert.AreEqual(value, Value(await this.GetAsync("tasting-notes/custom"), "introduction", "tsshine").GetString());
            Assert.AreEqual(options, field.TryGetProperty("o", out JsonElement items) ? items.GetArrayLength() : 0);
        }

        [TestMethod]
        [DataRow("\"Presque clair\"")]
        [DataRow("{\"n\":\"Presque clair\"}")]
        public async Task UnrecognizedTextCanBeSentBack(string stored)
        {
            this.Save("custom", notes => notes.Fields = $"[{{\"t\":64,\"l\":\"tslimpidity\",\"v\":[{stored}]}}]");

            Assert.AreEqual(0, (await this.UpdateAsync("custom", "\"fields\": { \"introduction\": { \"tslimpidity\": \"Presque clair\" } }")).GetProperty("saved").GetArrayLength());
        }

        [TestMethod]
        public async Task WhiskyNoteStaysEditable()
        {
            this.Save("custom", notes => (notes.Fields, notes.LocalTemplateIdentifier) = ("[{\"t\":1,\"f\":[{\"t\":2,\"l\":\"tswhiskytype\"},{\"t\":64,\"l\":\"tssalty\"}]}]", "LAP-001"));
            await this.UpdateAsync("custom", "\"template\": \"whisky\", \"fields\": { \"introduction\": { \"tswhiskytype\": \"Single malt\", \"tssalty\": \"tssalty3\" } }");
            JsonElement note = await this.GetAsync("tasting-notes/custom");

            Assert.AreEqual("Single malt", Value(note, "introduction", "tswhiskytype").GetString());
            Assert.AreEqual("tssalty3", Value(note, "introduction", "tssalty").GetString());
        }

        [TestMethod]
        public async Task DeletedNoteTakesItsDocumentsAway()
        {
            CollectionAssert.AreEquivalent(new[] { "tastingNote/t1", "document/svg" }, Deleted(await this.DeleteAsync("t1")));
            Assert.IsNull(this.Load<TastingNotes>("t1"));
            Assert.IsNull(this.Load<Document>("svg"));
            Assert.IsNotNull(this.Load<Document>("png"));
            Assert.IsNotNull(this.Load<Wine>("w1"));

            Dictionary<string, PloudObjectType> deleted = new Cellar(this.path).GetAll<DeletedObject>().ToDictionary(item => item.Identifier, item => item.Type);
            Assert.AreEqual(PloudObjectType.TastingNotes, deleted["t1"]);
            Assert.AreEqual(PloudObjectType.Document, deleted["svg"]);
        }

        [TestMethod]
        public async Task StaleOrMissingNoteIsRejected()
        {
            await this.AssertFailsAsync(HttpMethod.Patch, "tasting-notes/t1", "{ \"timestamp\": 1, \"note\": 3 }", HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Patch, "tasting-notes/t1", "{ \"note\": 3 }", HttpStatusCode.BadRequest, "invalid_parameter", "timestamp");
            await this.AssertFailsAsync(HttpMethod.Delete, "tasting-notes/t1?timestamp=1", null, HttpStatusCode.Conflict, "object_changed", null);
            await this.AssertFailsAsync(HttpMethod.Delete, "tasting-notes/none?timestamp=1", null, HttpStatusCode.NotFound, "object_not_found", null);
        }

        [TestMethod]
        public async Task DeletedIdentifierIsNotReusable()
        {
            string body = $"{{ \"id\": \"{NewIdentifier}\", \"name\": \"a\" }}";
            await this.CreateAsync("\"name\": \"a\"");
            await this.AssertFailsAsync(HttpMethod.Post, "tasting-notes", body, HttpStatusCode.Conflict, "identifier_used", null);
            await this.DeleteAsync(NewIdentifier);
            await this.AssertFailsAsync(HttpMethod.Post, "tasting-notes", body, HttpStatusCode.Conflict, "identifier_used", null);
        }

        [TestMethod]
        public async Task BatchCreatesUpdatesAndDeletesNotes()
        {
            const string WineIdentifier = "3f1b1f0e-2a53-4c55-8a0e-6b7f0a1d9c22";
            await this.CreateTemplateAsync("rapide");
            JsonElement changes = await this.WriteAsync(HttpMethod.Post, "batch", $$"""
                { "operations": [
                  { "action": "create", "type": "wine", "id": "{{WineIdentifier}}", "data": { "name": "Nouveau", "vintage": 2020 } },
                  { "action": "create", "type": "tastingNote", "id": "{{NewIdentifier}}", "data": { "wine": "{{WineIdentifier}}", "template": "expert", "fields": { "introduction": { "tscarafage": 1 }, "tsending": { "tscomments": "Bu" } } } },
                  { "action": "create", "type": "tastingNote", "data": { "name": "Autre", "template": "rapide" } },
                  { "action": "update", "type": "tastingNote", "id": "t2", "timestamp": {{await this.GetTimestampAsync("t2")}}, "data": { "note": 70, "fields": { "introduction": { "tscomments": "Relu" } } } },
                  { "action": "delete", "type": "tastingNote", "id": "t1", "timestamp": {{await this.GetTimestampAsync("t1")}} }
                ] }
                """);
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");

            Assert.AreEqual(("Nouveau", 2020, "Bu"), (note.GetProperty("name").GetString(), note.GetProperty("vintage").GetInt32(), Value(note, "tsending", "tscomments").GetString()));
            Assert.AreEqual("Relu", Value(await this.GetAsync("tasting-notes/t2"), "introduction", "tscomments").GetString());
            Assert.AreEqual(4, changes.GetProperty("saved").GetArrayLength());
            CollectionAssert.AreEquivalent(new[] { "tastingNote/t1", "document/svg" }, Deleted(changes));
        }

        [TestMethod]
        [DataRow("{ \"action\": \"create\", \"type\": \"tastingNote\", \"data\": {} }", HttpStatusCode.BadRequest, "invalid_parameter", "data.name")]
        [DataRow("{ \"action\": \"create\", \"type\": \"tastingNote\", \"data\": { \"name\": \"a\", \"template\": \"none\" } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.template")]
        [DataRow("{ \"action\": \"create\", \"type\": \"tastingNote\", \"data\": { \"name\": \"a\", \"template\": \"expert\", \"fields\": { \"tsnose\": { \"tsfeeling\": \"x\" } } } }", HttpStatusCode.BadRequest, "invalid_parameter", "data.fields.tsnose.tsfeeling")]
        [DataRow("{ \"action\": \"update\", \"type\": \"tastingNote\", \"id\": \"t2\", \"timestamp\": 1, \"data\": { \"note\": 1 } }", HttpStatusCode.Conflict, "object_changed", null)]
        [DataRow("{ \"action\": \"create\", \"type\": \"tastingNoteTemplate\", \"data\": {} }", HttpStatusCode.NotFound, "unknown_type", null)]
        public async Task FailedBatchChangesNothing(string operation, HttpStatusCode statusCode, string error, string parameter)
        {
            string first = $"{{ \"action\": \"create\", \"type\": \"tastingNote\", \"id\": \"{NewIdentifier}\", \"data\": {{ \"name\": \"a\" }} }}";
            string second = $"{{ \"action\": \"delete\", \"type\": \"tastingNote\", \"id\": \"t1\", \"timestamp\": {await this.GetTimestampAsync("t1")} }}";
            JsonElement response = await this.AssertFailsAsync(HttpMethod.Post, "batch", $"{{ \"operations\": [{first}, {second}, {operation}] }}", statusCode, error, parameter);

            Assert.AreEqual(2, response.GetProperty("operation").GetInt32());
            Assert.IsNull(this.Load<TastingNotes>(NewIdentifier));
            Assert.IsNotNull(this.Load<Document>("svg"));
        }

        [TestMethod]
        [DataRow("POST", "tasting-notes")]
        [DataRow("PATCH", "tasting-notes/t1")]
        [DataRow("DELETE", "tasting-notes/t1")]
        [DataRow("POST", "tasting-note-templates")]
        [DataRow("DELETE", "tasting-note-templates/simple")]
        public async Task WriteTokenIsRequired(string method, string query)
        {
            Assert.AreEqual(HttpStatusCode.Forbidden, (await this.SendAsync(new HttpMethod(method), query, "{}", PloudAccess.Read)).StatusCode);
            Assert.AreEqual(HttpStatusCode.Unauthorized, (await this.server.SendAsync(new HttpMethod(method), string.Concat("v2/cellar/", query), null)).StatusCode);
        }

        [TestMethod]
        public async Task BuiltInTemplatesAreListed()
        {
            JsonElement[] templates = (await this.GetAsync("tasting-note-templates")).GetProperty("items").EnumerateArray().ToArray();

            CollectionAssert.AreEqual(new[] { "simple", "expert" }, templates.Select(item => item.GetProperty("name").GetString()).ToArray());
            Assert.IsTrue(templates.All(item => item.GetProperty("isBuiltIn").GetBoolean()));
            CollectionAssert.AreEqual(new[] { "tsdate", "tsplace", "tscolor", "tspeople", "tsmeals", "tscomments" }, templates[0].GetProperty("fields")[0].GetProperty("f").EnumerateArray().Select(field => field.GetProperty("l").GetString()).ToArray());
            Assert.AreEqual(5, (await this.GetAsync("tasting-note-templates/expert")).GetProperty("fields").GetArrayLength());
        }

        [TestMethod]
        public async Task CreatedTemplateIsAJsonFileUsableByItsName()
        {
            JsonElement saved = (await this.CreateTemplateAsync("rapide-2")).GetProperty("saved").EnumerateArray().Single();
            string file = Path.Combine(Path.GetDirectoryName(this.path), "rapide-2.json");
            JsonElement read = await this.GetAsync("tasting-note-templates/rapide-2");

            Assert.AreEqual("tastingNoteTemplate", saved.GetProperty("type").GetString());
            AssertSameContent(read, saved.GetProperty("data"));
            Assert.IsFalse(read.GetProperty("isBuiltIn").GetBoolean());
            Assert.IsTrue(JsonElement.DeepEquals(read.GetProperty("fields"), JsonElement.Parse(File.ReadAllText(file))));
            Assert.AreEqual("{\"i\":0,\"t\":2,\"n\":\"Verre INAO\",\"l\":\"\",\"m\":\"\"}", read.GetProperty("fields")[0].GetProperty("f")[3].GetRawText());
            Assert.AreEqual("{\"t\":0,\"n\":\"\",\"l\":\"\"}", read.GetProperty("fields")[2].GetProperty("f")[0].GetProperty("o")[0].GetRawText());
            Assert.AreEqual(3, (await this.GetAsync("tasting-note-templates")).GetProperty("items").GetArrayLength());

            await this.CreateAsync("\"name\": \"a\", \"template\": \"rapide-2\", \"fields\": { \"tsstuffy\": { \"tssalty\": \"tssalty3\" } }");
            Assert.AreEqual("PLOUD-rapide-2", this.Load<TastingNotes>(NewIdentifier).LocalTemplateIdentifier);
            JsonElement stats = await this.GetAsync("stats/tasting-notes?template=rapide-2");
            Assert.AreEqual(1, stats.GetProperty("total").GetProperty("tastingNotes").GetInt32());

            JsonElement changes = await this.WriteAsync(HttpMethod.Delete, "tasting-note-templates/rapide-2", null);
            CollectionAssert.AreEqual(new[] { "tastingNoteTemplate/rapide-2" }, Deleted(changes));
            Assert.IsFalse(File.Exists(file));
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");
            Assert.AreEqual("rapide-2", note.GetProperty("template").GetString());
            await this.UpdateAsync(NewIdentifier, "\"template\": \"rapide-2\", \"fields\": { \"introduction\": { \"Verre INAO\": \"Toujours modifiable\" }, \"tsstuffy\": { \"tssalty\": \"tssalty1\" } }");
            await this.AssertFailsAsync(HttpMethod.Post, "tasting-notes", "{ \"name\": \"a\", \"template\": \"rapide-2\" }", HttpStatusCode.BadRequest, "invalid_parameter", "template");
            await this.CreateTemplateAsync("rapide-2");
        }

        [TestMethod]
        [DataRow("{}", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"../a\", FIELDS }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"Rapide\", FIELDS }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"a.json\", FIELDS }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"a\\n\", FIELDS }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"nul\", FIELDS }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\", FIELDS }", "invalid_parameter", "name")]
        [DataRow("{ \"name\": \"a\" }", "invalid_parameter", "fields")]
        [DataRow("{ \"name\": \"a\", \"title\": \"x\", FIELDS }", "unknown_parameter", "title")]
        [DataRow("{ \"name\": \"a\", \"fields\": [] }", "invalid_parameter", "fields")]
        [DataRow("{ \"name\": \"a\", \"fields\": \"x\" }", "invalid_parameter", "fields")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }] }] }", "invalid_parameter", "fields")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"f\": [] }] }", "invalid_parameter", "fields[0].t")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 2, \"f\": [] }] }", "invalid_parameter", "fields[0].t")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1 }] }", "invalid_parameter", "fields[0].f")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [] }] }", "invalid_parameter", "fields[0].f")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": \"x\" }] }", "invalid_parameter", "fields[0].f")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"l\": \"tsplace\", \"f\": [] }] }", "invalid_parameter", "fields[0].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"n\": \"tsnose\", \"f\": [] }] }", "invalid_parameter", "fields[0].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"x\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }] }] }", "unknown_parameter", "fields[0].x")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }] }, { \"t\": 1, \"n\": \"Introduction\", \"f\": [] }] }", "invalid_parameter", "fields[1].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"l\": \"tsnose\", \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }] }, { \"t\": 1, \"l\": \"tsnose\", \"f\": [] }] }", "invalid_parameter", "fields[1].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }] }, { \"t\": 1, \"l\": \"tsnose\", \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }] }] }", "invalid_parameter", "fields[1].f[0].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"n\": \"a\" }] }] }", "invalid_parameter", "fields[0].f[0].t")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 2 }] }] }", "invalid_parameter", "fields[0].f[0].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 73730, \"n\": \"Verre INAO\" }] }] }", "invalid_parameter", "fields[0].f[0].t")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 32, \"n\": \"a\" }] }] }", "invalid_parameter", "fields[0].f[0].t")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 2, \"n\": \"TSPLACE\" }] }] }", "invalid_parameter", "fields[0].f[0].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 2, \"l\": \"other\" }] }] }", "invalid_parameter", "fields[0].f[0].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 2, \"l\": \"TSDATE\" }] }] }", "invalid_parameter", "fields[0].f[0].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 2, \"l\": \"tsdate\" }] }] }", "invalid_parameter", "fields[0].f[0].t")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\", \"v\": [1] }] }] }", "unknown_parameter", "fields[0].f[0].v")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 2, \"n\": \"a\" }, { \"t\": 2, \"n\": \"A\" }] }] }", "invalid_parameter", "fields[0].f[1].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\" }] }] }", "invalid_parameter", "fields[0].f[0].o")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{}] }] }] }", "invalid_parameter", "fields[0].f[0].o")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{ \"n\": \"b\" }, { \"n\": \"B\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[1].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{ \"l\": \"b\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[0].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{ \"l\": \"tssalty1\" }, { \"l\": \"tssalty1\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[1].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{ \"n\": \"tssalty1\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[0].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{ \"n\": \"b\", \"h\": \"red\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[0].h")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"n\": \"a\", \"o\": [{ \"n\": \"b\", \"x\": 1 }] }] }] }", "unknown_parameter", "fields[0].f[0].o[0].x")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"l\": \"tslimpidity\", \"o\": [{ \"l\": \"tsshine1\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[0].l")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 64, \"l\": \"tslimpidity\", \"o\": [{ \"n\": \"Limpide\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o[0].n")]
        [DataRow("{ \"name\": \"a\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 32, \"l\": \"tsintensity\", \"o\": [{ \"l\": \"tsintensity1\", \"h\": \"#111111\" }, { \"l\": \"tsintensity2\", \"h\": \"#222222\" }, { \"l\": \"tsintensity3\", \"h\": \"#333333\" }] }] }] }", "invalid_parameter", "fields[0].f[0].o")]
        public async Task InvalidTemplatesAreRejected(string body, string error, string parameter)
        {
            await this.AssertFailsAsync(HttpMethod.Post, "tasting-note-templates", body.Replace("FIELDS", CustomFields), HttpStatusCode.BadRequest, error, parameter);
        }

        [TestMethod]
        [DataRow(101, 1, "fields[0].f")]
        [DataRow(1, 101, "fields[0].f[0].o")]
        public async Task TemplateSizeIsLimited(int fields, int options, string parameter)
        {
            string choices = string.Join(",", Enumerable.Range(0, options).Select(i => $"{{ \"n\": \"o{i}\", \"h\": \"#ffffff\" }}"));
            string items = string.Join(",", Enumerable.Range(0, fields).Select(i => $"{{ \"t\": 64, \"n\": \"f{i}\", \"o\": [{choices}] }}"));

            await this.AssertFailsAsync(HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"a\", \"fields\": [{{ \"t\": 1, \"f\": [{items}] }}] }}", HttpStatusCode.BadRequest, "invalid_parameter", parameter);
        }

        [TestMethod]
        [DataRow("simple", new[]
        {
            "1 - -: 65552 tsdate e9f2, 67586 tsplace e900, 65544 tscolor e9ab, 131586 tspeople eae0, 130 tsmeals eade, 73730 tscomments e95a"
        })]
        [DataRow("expert", new[]
        {
            "1 - -: 65552 tsdate e9f2, 67586 tsplace e900, 131586 tspeople eae0, 130 tsmeals eade, 4096 tscarafage eadf, 1024 tsservice eae1",
            "262145 tsvisual eae2: 65544 tscolor e9ab, 32 tsintensity - [1#FFFFFF 1tsintensity1 1tsintensity2 1tsintensity3#000000], 64 tslimpidity - [0 0tslimpidity1 0tslimpidity2 0tslimpidity3 0tslimpidity4], 64 tsshine - [0 0tsshine1 0tsshine2 0tsshine3 0tsshine4 0tsshine5], 64 tsfluidity - [0 0tsfluidity1 0tsfluidity2 0tsfluidity3 0tsfluidity4 0tsfluidity5]",
            "262145 tsnose eae4: 64 tsfeeling - [0 0tsfeeling1 0tsfeeling2 0tsfeeling3 0tsfeeling4 0tsfeeling5], 64 tsintensityv - [0 0tsintensityv1 0tsintensityv2 0tsintensityv3 0tsintensityv4], 81920 tsaromas e9f6",
            "262145 tsstuffy eae3: 64 tssugar - [0 0tssugar1 0tssugar1b 0tssugar3 0tssugar4], 64 tsalcohol - [0 0tsalcohol1 0tsalcohol2 0tsalcohol3 0tsalcohol4], 64 tsacidity - [0 0tsacidity1 0tsacidity2 0tsacidity3 0tsacidity4], 64 tstannin - [0 0tstannin1 0tstannin2 0tstannin3 0tstannin4], 64 tspersistence - [0 0tspersistence1 0tspersistence2 0tspersistence3 0tspersistence4], 32768 tscaudalie eadd",
            "1 tsending -: 73730 tscomments e95a"
        })]
        public async Task BuiltInTemplatesAreThoseOfTheApps(string name, string[] expected)
        {
            JsonElement template = await this.GetAsync($"tasting-note-templates/{name}");

            CollectionAssert.AreEqual(expected, template.GetProperty("fields").EnumerateArray()
                .Select(section => $"{Describe(section)}: {string.Join(", ", section.GetProperty("f").EnumerateArray().Select(Describe))}")
                .ToArray());
        }

        [TestMethod]
        [DataRow("tsstuffy", "tstannin", "Corsé", "tstannin3")]
        [DataRow("tsstuffy", "tstannin", "Firm", "tstannin3")]
        [DataRow("tsstuffy", "tstannin", "Strukturiert", "tstannin3")]
        [DataRow("tsstuffy", "tstannin", " corsé ", "tstannin3")]
        [DataRow("tsstuffy", "tstannin", "TSTANNIN3", "tstannin3")]
        [DataRow("tsstuffy", "tssugar", "Doux", "tssugar2")]
        [DataRow("tsstuffy", "tssugar", "Dolce", "tssugar4")]
        [DataRow("tsvisual", "tsintensity", "Intense", "tsintensity3")]
        [DataRow("tsnose", "tsintensityv", "Intense", "tsintensityv4")]
        public async Task TextOfAChoiceIsStoredAsItsKey(string section, string field, string text, string key)
        {
            await this.CreateAsync("\"name\": \"a\", \"template\": \"expert\"");
            JsonElement saved = (await this.UpdateAsync(NewIdentifier, $"\"fields\": {{ \"{section}\": {{ \"{field}\": \"{text}\" }} }}")).GetProperty("saved");
            JsonElement stored = Children(this.Load<TastingNotes>(NewIdentifier).Fields).Single(item => item.GetProperty("l").GetString() == field);

            Assert.AreEqual(key, saved[0].GetProperty("data").GetProperty("fields").GetProperty(section).GetProperty(field).GetString());
            Assert.AreEqual(key, stored.GetProperty("v")[0].GetProperty("l").GetString());
            Assert.AreEqual(1, stored.GetProperty("o").EnumerateArray().Count(option => option.GetProperty("l").GetString() == key));
        }

        [TestMethod]
        [DataRow("Corsé")]
        [DataRow("Firm")]
        [DataRow("tstannin3")]
        public async Task TextStoredByAndroidIsKeptWhenTheChoiceIsTheSame(string text)
        {
            const string Sheet = "[{\"t\":1,\"l\":\"tsstuffy\",\"f\":[{\"t\":64,\"l\":\"tstannin\",\"v\":[\"Corsé\"]}]}]";
            this.Save("custom", notes => notes.Fields = Sheet);

            Assert.AreEqual(0, (await this.UpdateAsync("custom", $"\"fields\": {{ \"tsstuffy\": {{ \"tstannin\": \"{text}\" }} }}")).GetProperty("saved").GetArrayLength());
            Assert.AreEqual(Sheet, this.Load<TastingNotes>("custom").Fields);
        }

        [TestMethod]
        public async Task SliderOnlyHasColorOptions()
        {
            await this.WriteAsync(HttpMethod.Post, "tasting-note-templates", "{ \"name\": \"curseur\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }, { \"t\": 67586, \"l\": \"tsplace\" }, { \"t\": 32, \"l\": \"tsintensity\", \"o\": [{ \"l\": \"tsintensity1\" }, { \"t\": 0, \"l\": \"tsintensity2\" }] }] }] }", HttpStatusCode.Created);
            JsonElement template = Children(File.ReadAllText(Path.Combine(Path.GetDirectoryName(this.path), "curseur.json")))[2];
            Assert.AreEqual("32 tsintensity - [1 1tsintensity1 1tsintensity2]", Describe(template));

            await this.CreateAsync("\"name\": \"a\", \"template\": \"curseur\", \"fields\": { \"introduction\": { \"tsintensity\": \"tsintensity3\" } }");
            JsonElement field = Children(this.Load<TastingNotes>(NewIdentifier).Fields)[2];

            Assert.AreEqual("32 tsintensity - [1 1tsintensity1 1tsintensity2 1tsintensity3]", Describe(field));
            Assert.AreEqual(1, field.GetProperty("v")[0].GetProperty("t").GetInt32());
        }

        [TestMethod]
        public async Task ListCanHaveMoreThanTwoColors()
        {
            await this.WriteAsync(HttpMethod.Post, "tasting-note-templates", "{ \"name\": \"couleurs\", \"fields\": [{ \"t\": 1, \"f\": [{ \"t\": 65552, \"l\": \"tsdate\" }, { \"t\": 67586, \"l\": \"tsplace\" }, { \"t\": 64, \"n\": \"Reflet\", \"o\": [{ \"n\": \"Or\", \"h\": \"#D4AF37\" }, { \"n\": \"Vert\", \"h\": \"#008000\" }, { \"n\": \"Gris\", \"h\": \"#808080\" }] }] }] }", HttpStatusCode.Created);
        }

        [TestMethod]
        public async Task NullClearsAWholeSection()
        {
            await this.CreateAsync("\"name\": \"a\", \"template\": \"expert\", \"fields\": { \"tsstuffy\": { \"tssugar\": \"tssugar1\", \"tsacidity\": \"tsacidity2\", \"tscaudalie\": 3 } }");
            await this.UpdateAsync(NewIdentifier, "\"fields\": { \"tsstuffy\": null }");
            JsonElement note = await this.GetAsync($"tasting-notes/{NewIdentifier}");

            Assert.IsTrue(note.GetProperty("fields").GetProperty("tsstuffy").EnumerateObject().All(item => item.Value.ValueKind == JsonValueKind.Null));
        }

        [TestMethod]
        public async Task MissingColorAndUnknownTemplateAreKept()
        {
            this.Save("custom", notes => notes.LocalTemplateIdentifier = "PLOUD-../a");

            Assert.AreEqual(0, (await this.UpdateAsync("custom", "\"color\": { \"hex\": null }")).GetProperty("saved").GetArrayLength());
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("tasting-notes/custom")).GetProperty("template").ValueKind);
        }

        [TestMethod]
        public async Task PhoneSheetsCanBeSentBack()
        {
            string[] sheets =
            {
                "[{\"i\":0,\"t\":1,\"n\":\"\",\"l\":\"\",\"m\":\"\",\"f\":[{\"i\":0,\"t\":67586,\"n\":\"\",\"l\":\"tsplace\",\"m\":\"\",\"v\":[\"Rue de l\\/Église\"]},{\"i\":0,\"t\":131586,\"n\":\"\",\"l\":\"tspeople\",\"m\":\"\",\"v\":[\"\"]},{\"i\":0,\"t\":32,\"n\":\"\",\"l\":\"tsintensity\",\"m\":\"\",\"v\":[\"Intense\"],\"o\":[{\"t\":1,\"n\":\"\",\"l\":\"tsintensity3\",\"h\":\"#80000A\"}]}]}]",
                "[{\"i\":0,\"t\":1,\"f\":[{\"i\":0,\"l\":\"tsdate\",\"t\":65552,\"v\":[1714566600.5]},{\"t\":1024,\"l\":\"tsservice\",\"v\":[17]},{\"t\":64,\"l\":\"tslimpidity\",\"v\":[{\"n\":\"\",\"l\":\"tslimpidity2\",\"t\":0}],\"o\":[{\"n\":\"\",\"l\":\"tslimpidity2\",\"t\":0}]},{\"t\":81920,\"l\":\"tsaromas\",\"v\":[{\"n\":\"cerise\",\"l\":\"\",\"h\":\"#C9193A\",\"t\":1}]}]}]"
            };

            foreach (string sheet in sheets)
            {
                string identifier = Guid.NewGuid().ToString();
                this.Save(identifier, notes => notes.Fields = sheet);
                string fields = (await this.GetAsync($"tasting-notes/{identifier}")).GetProperty("fields").GetRawText();

                Assert.AreEqual(0, (await this.UpdateAsync(identifier, $"\"fields\": {fields}")).GetProperty("saved").GetArrayLength());
                Assert.AreEqual(sheet, this.Load<TastingNotes>(identifier).Fields);
            }
        }

        [TestMethod]
        public async Task BuiltInTemplatesCanBeCopied()
        {
            foreach (string name in new[] { "simple", "expert" })
            {
                string fields = (await this.GetAsync($"tasting-note-templates/{name}")).GetProperty("fields").GetRawText();
                await this.WriteAsync(HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"copie-{name}\", \"fields\": {fields} }}", HttpStatusCode.Created);

                Assert.AreEqual(fields, (await this.GetAsync($"tasting-note-templates/copie-{name}")).GetProperty("fields").GetRawText());
            }
        }

        [TestMethod]
        public async Task TemplateConflictsAreRejected()
        {
            await this.CreateTemplateAsync("rapide");

            foreach (string name in new[] { "rapide", "simple", "expert", "whisky" })
            {
                await this.AssertFailsAsync(HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"{name}\", {CustomFields} }}", HttpStatusCode.Conflict, "template_exists", null);
            }

            await this.AssertFailsAsync(HttpMethod.Delete, "tasting-note-templates/simple", null, HttpStatusCode.Conflict, "template_read_only", null);

            foreach (string name in new[] { "whisky", "none", "..%2Frapide", "RAPIDE" })
            {
                await this.AssertFailsAsync(HttpMethod.Delete, $"tasting-note-templates/{name}", null, HttpStatusCode.NotFound, "template_not_found", null);
                await this.AssertFailsAsync(HttpMethod.Get, $"tasting-note-templates/{name}", null, HttpStatusCode.NotFound, "template_not_found", null);
            }
        }

        [TestMethod]
        public async Task TemplatesAreLimited()
        {
            for (int i = 0; i < TastingNotesTemplates.MaxTemplates; i++)
            {
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(this.path), $"modele-{i}.json"), TemplateFile());
            }

            await this.AssertFailsAsync(HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"trop\", {CustomFields} }}", HttpStatusCode.Conflict, "too_many_templates", null);
        }

        [TestMethod]
        [DataRow("not json")]
        [DataRow("{ \"fields\": [] }")]
        [DataRow("[]")]
        public async Task DamagedTemplateIsIgnoredButDeletable(string content)
        {
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(this.path), "abime.json"), content);

            Assert.AreEqual(2, (await this.GetAsync("tasting-note-templates")).GetProperty("items").GetArrayLength());
            await this.AssertFailsAsync(HttpMethod.Get, "tasting-note-templates/abime", null, HttpStatusCode.NotFound, "template_not_found", null);
            await this.WriteAsync(HttpMethod.Delete, "tasting-note-templates/abime", null);
            Assert.IsFalse(File.Exists(Path.Combine(Path.GetDirectoryName(this.path), "abime.json")));
        }

        [TestMethod]
        public async Task LockedTemplateFileIsUnavailable()
        {
            await this.CreateTemplateAsync("rapide");

            using (new FileStream(Path.Combine(Path.GetDirectoryName(this.path), "rapide.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                await this.AssertFailsAsync(HttpMethod.Get, "tasting-note-templates/rapide", null, HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
            }
        }

        [TestMethod]
        public void OnlyTemplateFilesAreReachable()
        {
            string directory = Path.GetDirectoryName(this.path);
            string content = TemplateFile();
            string outside = Path.Combine(directory, "..", "dehors.json");
            string cellarPath = Path.Combine(directory, "cave.json");
            Directory.CreateDirectory(Path.Combine(directory, "sous"));
            string[] files = { outside, cellarPath, Path.Combine(directory, "sous", "autre.json"), Path.Combine(directory, "simple.json"), Path.Combine(directory, "whisky.json"), Path.Combine(directory, "Majuscule.json") };
            Array.ForEach(files, file => File.WriteAllText(file, content));
            TastingNotesTemplates templates = new TastingNotesTemplates(cellarPath);

            CollectionAssert.AreEqual(new[] { "simple", "expert" }, templates.GetAll().Select(item => item.Name).ToArray());
            Assert.AreEqual(1, templates.Get("simple").Fields.GetArrayLength());

            foreach (string name in new[] { "../dehors", "..\\dehors", "cave", "sous/autre", "whisky", "Majuscule", null })
            {
                Assert.IsNull(templates.Get(name), $"{name}");
                Assert.ThrowsException<CellarNotFoundException>(() => templates.Delete(name), $"{name}");
            }

            Assert.IsTrue(files.All(File.Exists));
        }

        [TestMethod]
        public async Task FailedTemplateCreationLeavesNoFile()
        {
            string directory = Path.GetDirectoryName(this.path);
            Directory.CreateDirectory(Path.Combine(directory, "dossier.json"));

            await this.AssertFailsAsync(HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"dossier\", {CustomFields} }}", HttpStatusCode.ServiceUnavailable, "cellar_unavailable", null);
            Assert.ThrowsException<CellarUnavailableException>(() => new TastingNotesTemplates(Path.Combine(directory, "none", "cellar.co")).GetAll());
        }

        [TestMethod]
        public async Task TemplatesNeedACellarAndRejectParameters()
        {
            await this.AssertFailsAsync(HttpMethod.Get, "tasting-note-templates?q=a", null, HttpStatusCode.BadRequest, "unknown_parameter", "q");
            await this.AssertFailsAsync(HttpMethod.Get, "tasting-note-templates/simple?q=a", null, HttpStatusCode.BadRequest, "unknown_parameter", "q");
            await this.AssertFailsAsync(HttpMethod.Delete, "tasting-note-templates/a?q=a", null, HttpStatusCode.BadRequest, "unknown_parameter", "q");
            File.Delete(this.path);

            foreach ((HttpMethod method, string query, string body) in new[]
            {
                (HttpMethod.Get, "tasting-note-templates", null),
                (HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"a\", {CustomFields} }}"),
                (HttpMethod.Delete, "tasting-note-templates/a", null)
            })
            {
                HttpResponseMessage response = await this.SendAsync(method, query, body);
                Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
                Assert.AreEqual("cellar_not_found", JsonElement.Parse(await response.Content.ReadAsStringAsync()).GetProperty("error").GetString());
            }
        }

        [TestMethod]
        public async Task ErasedAccountLosesItsTemplates()
        {
            await this.CreateTemplateAsync("rapide");
            string directory = Path.GetDirectoryName(this.path);

            Assert.IsTrue(await new SyncService(NullLogger<ISyncService>.Instance).EraseDataAsync(new EraseDataRequest(), new SyncSettings(directory, this.path)));
            Assert.IsFalse(Directory.Exists(directory));
        }

        [TestMethod]
        public async Task TemplateChangesDoNotNotifyPhones()
        {
            await this.CreateTemplateAsync("rapide");
            await this.WriteAsync(HttpMethod.Delete, "tasting-note-templates/rapide", null);
            await this.server.StopAsync();

            Assert.AreEqual(0, this.server.Ploc.Count(NotificationPath));
        }

        private static void AssertSameContent(JsonElement read, JsonElement saved)
        {
            JsonObject content = JsonNode.Parse(read.GetRawText()).AsObject();

            Assert.IsTrue(content.Remove("translations"));
            Assert.AreEqual(content.ToJsonString(Relaxed), JsonSerializer.Serialize(saved, Relaxed));
        }

        private static string Describe(JsonElement item)
        {
            string key = item.GetProperty("l").GetString();
            string icon = item.GetProperty("m").GetString();
            string options = item.TryGetProperty("o", out JsonElement choices)
                ? $" [{string.Join(" ", choices.EnumerateArray().Select(choice => $"{choice.GetProperty("t").GetInt32()}{choice.GetProperty("l").GetString()}{(choice.TryGetProperty("h", out JsonElement hex) ? hex.GetString() : null)}"))}]"
                : string.Empty;

            return $"{item.GetProperty("t").GetInt32()} {(key.Length == 0 ? "-" : key)} {(icon.Length == 0 ? "-" : ((int)icon[0]).ToString("x4"))}{options}";
        }

        private static string TemplateFile()
        {
            return JsonElement.Parse($"{{ {CustomFields} }}").GetProperty("fields").GetRawText();
        }

        private static JsonElement Value(JsonElement note, string section, string field)
        {
            return note.GetProperty("fields").GetProperty(section).GetProperty(field);
        }

        private static JsonElement[] Children(string json)
        {
            return JsonElement.Parse(json).EnumerateArray().SelectMany(section => section.GetProperty("f").EnumerateArray()).ToArray();
        }

        private static string[] Deleted(JsonElement changes)
        {
            return changes.GetProperty("deleted").EnumerateArray().Select(item => $"{item.GetProperty("type").GetString()}/{item.GetProperty("id").GetString()}").ToArray();
        }

        private T Load<T>(string identifier) where T : PloudObject
        {
            return new Cellar(this.path).Get<T>(identifier);
        }

        private void Save(string identifier, Action<TastingNotes> initialize)
        {
            CellarFixture.Save<TastingNotes>(new Cellar(this.path), identifier, "a", notes =>
            {
                notes.When = CellarFixture.Date;
                initialize(notes);
            });
        }

        private Task<JsonElement> CreateAsync(string fields)
        {
            return this.WriteAsync(HttpMethod.Post, "tasting-notes", $"{{ \"id\": \"{NewIdentifier}\", {fields} }}", HttpStatusCode.Created);
        }

        private Task<JsonElement> CreateTemplateAsync(string name)
        {
            return this.WriteAsync(HttpMethod.Post, "tasting-note-templates", $"{{ \"name\": \"{name}\", {CustomFields} }}", HttpStatusCode.Created);
        }

        private async Task<JsonElement> UpdateAsync(string identifier, string fields)
        {
            return await this.WriteAsync(HttpMethod.Patch, $"tasting-notes/{identifier}", $"{{ \"timestamp\": {await this.GetTimestampAsync(identifier)}, {fields} }}");
        }

        private async Task<JsonElement> DeleteAsync(string identifier)
        {
            return await this.WriteAsync(HttpMethod.Delete, $"tasting-notes/{identifier}?timestamp={await this.GetTimestampAsync(identifier)}", null);
        }

        private Task<HttpResponseMessage> SendAsync(HttpMethod method, string query, string body, string access = PloudAccess.Write)
        {
            StringContent content = body == null ? null : new StringContent(body, Encoding.UTF8, "application/json");

            return this.server.SendAsync(method, string.Concat("v2/cellar/", query), Account, access, content: content);
        }

        private async Task<JsonElement> WriteAsync(HttpMethod method, string query, string body, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            HttpResponseMessage response = await this.SendAsync(method, query, body);
            string content = await response.Content.ReadAsStringAsync();
            Assert.AreEqual(statusCode, response.StatusCode, content);

            return JsonElement.Parse(content);
        }

        private async Task<JsonElement> AssertFailsAsync(HttpMethod method, string query, string body, HttpStatusCode statusCode, string error, string parameter)
        {
            string before = this.Dump();
            JsonElement result = await this.WriteAsync(method, query, body, statusCode);

            Assert.AreEqual(error, result.GetProperty("error").GetString());
            Assert.AreEqual(parameter, result.TryGetProperty("parameter", out JsonElement value) ? value.GetString() : null);
            Assert.AreEqual(before, this.Dump());

            return result;
        }

        private Task<JsonElement> GetAsync(string query)
        {
            return this.WriteAsync(HttpMethod.Get, query, null);
        }

        private async Task<long> GetTimestampAsync(string identifier)
        {
            return (await this.GetAsync($"tasting-notes/{identifier}")).GetProperty("timestamp").GetInt64();
        }

        private string Dump()
        {
            ICellar cellar = new Cellar(this.path);
            string files = string.Join("|", Directory.GetFiles(Path.GetDirectoryName(this.path)).Order(StringComparer.Ordinal));

            return JsonSerializer.Serialize(new { files, Notes = cellar.GetAll<TastingNotes>(), Wines = cellar.GetAll<Wine>(), Documents = cellar.GetAll<Document>(), Deleted = cellar.GetAll<DeletedObject>() });
        }
    }
}
