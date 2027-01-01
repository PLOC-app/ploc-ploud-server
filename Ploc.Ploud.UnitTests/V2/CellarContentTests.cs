using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Library;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarContentTests
    {
        private const string Account = "account";

        private const string Fields = """
            {
              "introduction": { "tscarafage": 2, "tsservice": 17.2, "tswhiskytype": "Single malt" },
              "tsvisual": { "tsintensity": "tsintensity3", "tslimpidity": "tslimpidity1", "tsshine": "tsshine5", "tsfluidity": "tsfluidity4" },
              "tsnose": { "tsfeeling": "tsfeeling5", "tsintensityv": "tsintensityv3", "tsaromas": [{ "name": "cerise", "hex": "#c9193a" }, { "name": "cuir", "hex": null }] },
              "tsstuffy": { "tsattaque": "tsattaque2", "tssugar": "tssugar1b", "tsalcohol": "tsalcohol2", "tsacidity": "tsacidity3", "tstannin": "tstannin3", "tssalty": "tssalty2", "tspersistence": "tspersistence3", "tscaudalie": 8 }
            }
            """;

        private const string FieldsWithKeys = """
            [
              { "i": 0, "t": 1, "f": [
                { "t": 4096, "l": "tscarafage", "m": "x", "v": [2] },
                { "t": 1024, "l": "tsservice", "v": [17.200000762939453] },
                { "t": 2, "l": "tswhiskytype", "v": ["Single malt"] }] },
              { "t": 262145, "l": "tsvisual", "f": [
                { "t": 32, "l": "tsintensity", "o": [{ "t": 1, "l": "tsintensity1" }], "v": [{ "t": 1, "l": "tsintensity3", "h": "#000000" }] },
                { "t": 64, "l": "tslimpidity", "v": [{ "t": 0, "l": "tslimpidity1" }] },
                { "t": 64, "l": "tsshine", "v": [{ "t": 0, "l": "tsshine5" }] },
                { "t": 64, "l": "tsfluidity", "v": [{ "t": 0, "l": "tsfluidity4" }] }] },
              { "t": 262145, "l": "tsnose", "f": [
                { "t": 64, "l": "tsfeeling", "v": [{ "t": 0, "l": "tsfeeling5" }] },
                { "t": 64, "l": "tsintensityv", "v": [{ "t": 0, "l": "tsintensityv3" }] },
                { "t": 81920, "l": "tsaromas", "v": [{ "t": 1, "n": "cerise", "h": "#C9193A" }, { "t": 1, "n": "cuir" }] }] },
              { "t": 262145, "l": "tsstuffy", "f": [
                { "t": 64, "l": "tsattaque", "v": [{ "t": 0, "l": "tsattaque2" }] },
                { "t": 64, "l": "tssugar", "v": [{ "t": 0, "l": "tssugar1b" }] },
                { "t": 64, "l": "tsalcohol", "v": [{ "t": 0, "l": "tsalcohol2" }] },
                { "t": 64, "l": "tsacidity", "v": [{ "t": 0, "l": "tsacidity3" }] },
                { "t": 64, "l": "tstannin", "v": [{ "t": 0, "l": "tstannin3" }] },
                { "t": 64, "l": "tssalty", "v": [{ "t": 0, "l": "tssalty2" }] },
                { "t": 64, "l": "tspersistence", "v": [{ "t": 0, "l": "tspersistence3" }] },
                { "t": 32768, "l": "tscaudalie", "v": [8] }] }
            ]
            """;

        private static readonly (string Key, string Text)[] FrenchTexts =
        {
            ("tsintensity3", "Intense"), ("tslimpidity1", "Limpide"), ("tsshine5", "Cristallin"), ("tsfluidity4", "Coulante"), ("tsfeeling5", "Complexe"),
            ("tsintensityv3", "Aromatique"), ("tsattaque2", "Ample"), ("tssugar1b", "Demi-Sec"), ("tsalcohol2", "Généreux"), ("tsacidity3", "Fraîche"),
            ("tstannin3", "Corsé"), ("tssalty2", "Iodé"), ("tspersistence3", "Longue")
        };

        private static string template;
        private CellarTestServer server;
        private string path;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            template = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-content-", Guid.NewGuid(), ".co"));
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
        public async Task WineValuesAreComplete()
        {
            this.Save<Classification>("class", "Grand cru");
            this.Save<Wine>("full", "Complet", wine =>
            {
                wine.Cuvee = "Cuvée";
                wine.Vintage = 2019;
                wine.Country = CellarFixture.France;
                wine.Region = CellarFixture.Bordeaux;
                wine.Appellation = CellarFixture.Margaux;
                wine.Classification = "class";
                wine.Color = "8019";
                wine.BottleFormat = "7585";
                wine.Owner = "owner";
                wine.Grapes = "Merlot";
                wine.Bottles = 12;
                wine.InventoryMode = 1;
                wine.Favorite = true;
                wine.SheetState = WineSheetState.Sending;
                wine.Note = 93;
                wine.EstimatePrice = 45.5f;
                wine.Degree = 13.5f;
                wine.DrinkPeriodFrom = 2021;
                wine.DrinkPeriodTo = 2031;
                wine.ApogeePeriodFrom = 2025;
                wine.ApogeePeriodTo = 2028;
                wine.TemperatureFrom = 16;
                wine.TemperatureTo = 18.5f;
                wine.Meals = Meals.RedMeat | Meals.Spicy;
                wine.Comments = "Commentaire";
                wine.Tags = "tag";
                wine.Reference = "REF-1";
                wine.ProductUrl = "https://example.com/vin";
                wine.Language = "fr";
                wine.Latitude = 45.5;
                wine.Longitude = -0.5;
                wine.Image = "i1";
                wine.ImageWidth = 801;
                wine.ImageHeight = 602;
                wine.CoverImage = "i2";
                wine.CoverImageWidth = 1203;
                wine.CoverImageHeight = 904;
            });
            this.Save<RackItem>("full-item", null, item =>
            {
                item.Wine = "full";
                item.Rack = "rack-a";
                item.Row = 1;
                item.Column = 3;
                item.Tags = "haut";
                item.QrCode = "QR-1";
            });
            this.Save<Order>("full-order", null, SetOrder);
            this.Save<TastingNotes>("full-notes", "Dégustation", SetTastingNotes);
            this.Save<Document>("full-document", "photo.jpg", SetDocument);

            await this.AssertContentAsync("wines/full", """
                {
                  "id": "full", "name": "Complet", "cuvee": "Cuvée", "vintage": 2019,
                  "country": { "id": "2584", "name": "France" },
                  "region": { "id": "2686", "name": "Bordeaux" },
                  "appellation": { "id": "2719", "name": "Margaux" },
                  "classification": { "id": "class", "name": "Grand cru" },
                  "color": COLOR,
                  "bottleFormat": FORMAT,
                  "owner": { "id": "owner", "name": "Domaine" },
                  "grapes": "Merlot", "bottles": 12, "inventoryMode": "manual", "isFavorite": true, "isPreSheet": true, "note": 93, "estimatePrice": 45.5, "degree": 13.5,
                  "drinkPeriod": { "from": 2021, "to": 2031 }, "apogee": { "from": 2025, "to": 2028 }, "service": { "from": 16, "to": 18.5 },
                  "meals": ["redMeat", "spicy"], "comments": "Commentaire", "tags": "tag", "reference": "REF-1", "productUrl": "https://example.com/vin", "language": "fr",
                  "location": { "latitude": 45.5, "longitude": -0.5 },
                  "image": { "id": "i1", "width": 801, "height": 602 }, "coverImage": { "id": "i2", "width": 1203, "height": 904 },
                  "rackItems": [{
                    "id": "full-item", "rack": { "id": "rack-a", "name": "Mur" }, "row": 1, "column": 3,
                    "caption": { "full": "4;F", "row": "4", "column": "F" }, "tags": "haut", "qrCode": "QR-1" }],
                  "orders": [{
                    "id": "full-order", "date": "2024-05-03T12:30:00Z", "purchases": 6, "consumptions": 2, "unitPrice": 12.1, "amount": 72.6, "currency": "CHF",
                    "occasion": "gift", "vendor": { "id": "vendor", "name": "Caviste" }, "comments": "Salon", "timestamp": 1714653000123 }],
                  "tastingNotes": [{
                    "id": "full-notes", "name": "Dégustation", "date": "2024-05-04T12:30:00Z", "note": 88, "vintage": 2017, "mood": "happy",
                    "color": { "r": 201, "g": 25, "b": 58, "hex": "#c9193a", "ocValue": "rose" }, "fields": null, "image": { "id": "i3", "width": 303, "height": 204 } }],
                  "documents": [{ "id": "full-document", "type": "pdf", "size": 1234, "width": 640, "height": 481, "timeCreated": "2024-05-01T12:30:00Z" }],
                  "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                }
                """
                .Replace("COLOR", await this.GetReferenceAsync("colors/8019"))
                .Replace("FORMAT", await this.GetReferenceAsync("bottle-formats/7585")));
        }

        [TestMethod]
        public async Task RackAndRackItemValuesAreComplete()
        {
            this.Save<Rack>("full", "Casier", rack =>
            {
                rack.Model = "Modèle";
                rack.Rows = 7;
                rack.Columns = 9;
                rack.Legend = RackLegendType.NumericOnXLetterOnY;
                rack.Naming = RackNamingType.ReverseX;
                rack.CustomNamingX = 3;
                rack.CustomNamingY = 2;
                rack.Intervals = "4-1;";
                rack.Comments = "Cave du bas";
            });
            this.Save<RackItem>("full-item", null, item =>
            {
                item.Rack = "full";
                item.Wine = "w1";
                item.Row = 5;
                item.Column = 1;
                item.Type = RackItemType.Box;
                item.Display = RackItemDisplayType.Large;
                item.ContentAlignment = RackItemContentAlignment.BottomLeft;
                item.Tags = "bas";
                item.QrCode = "QR-2";
            });

            await this.AssertContentAsync("racks/full", """
                {
                  "id": "full", "name": "Casier", "model": "Modèle", "rows": 7, "columns": 9, "gridLabel": "xNumberYLetter", "gridDirection": "reverseX",
                  "gridCustomNaming": { "x": 3, "y": 2 }, "intervals": [{ "type": "column", "value": 4 }], "comments": "Cave du bas",
                  "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                }
                """);
            await this.AssertContentAsync("rack-items/full-item", """
                {
                  "id": "full-item", "name": null, "rack": { "id": "full", "name": "Casier" }, "wine": { "id": "w1", "name": "Château Margaux" }, "row": 5, "column": 1,
                  "caption": { "full": "H;11", "row": "H", "column": "11" }, "shape": "box", "display": "large", "contentAlignment": "bottomLeft", "tags": "bas", "qrCode": "QR-2",
                  "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                }
                """);
        }

        [TestMethod]
        public async Task RackItemWithoutRackIsReadable()
        {
            this.Save<RackItem>("lost", null, item => item.Rack = "gone");
            this.Save<RackItem>("alone", null);

            JsonElement lost = await this.GetAsync("rack-items/lost");
            JsonElement alone = await this.GetAsync("rack-items/alone");

            Assert.AreEqual("{\"id\":\"gone\",\"name\":null}", lost.GetProperty("rack").GetRawText());
            Assert.AreEqual(JsonValueKind.Null, lost.GetProperty("caption").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, alone.GetProperty("rack").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, alone.GetProperty("caption").ValueKind);
        }

        [TestMethod]
        public async Task OrderValuesAreComplete()
        {
            this.Save<Order>("full", null, order =>
            {
                SetOrder(order);
                order.Wine = "w1";
            });
            this.Save<Order>("negative", null, order =>
            {
                order.Purchases = 3;
                order.UnitPrice = -0.01f;
            });

            await this.AssertContentAsync("orders/full", """
                {
                  "id": "full", "name": null, "wine": { "id": "w1", "name": "Château Margaux" }, "vendor": { "id": "vendor", "name": "Caviste" },
                  "date": "2024-05-03T12:30:00Z", "purchases": 6, "consumptions": 2, "unitPrice": 12.1, "amount": 72.6, "currency": "CHF", "occasion": "gift",
                  "comments": "Salon", "productUrl": "https://example.com/commande",
                  "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                }
                """);
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("orders/negative")).GetProperty("unitPrice").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("orders/negative")).GetProperty("amount").ValueKind);
        }

        [TestMethod]
        public async Task TastingNotesValuesAreComplete()
        {
            this.Save<TastingNotes>("full", "Dégustation", notes =>
            {
                SetTastingNotes(notes);
                notes.Wine = "w1";
                notes.Fields = FieldsWithKeys;
            });

            await this.AssertContentAsync("tasting-notes/full", """
                {
                  "id": "full", "name": "Dégustation", "wine": { "id": "w1", "name": "Château Margaux" }, "date": "2024-05-04T12:30:00Z", "note": 88, "vintage": 2017, "mood": "happy",
                  "color": { "r": 201, "g": 25, "b": 58, "hex": "#c9193a", "ocValue": "rose" },
                  "template": "expert", "fields": FIELDS, "source": "winery", "sourceName": "Guide", "language": "en",
                  "location": { "latitude": 44.5, "longitude": 1.5 }, "image": { "id": "i3", "width": 303, "height": 204 },
                  "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                }
                """.Replace("FIELDS", Fields));
        }

        [TestMethod]
        public async Task FieldsAreTheSameWithKeysAndTranslatedTexts()
        {
            string fields = FieldsWithKeys;

            foreach ((string key, string text) in FrenchTexts)
            {
                string value = key == "tsintensity3" ? $"{{ \"t\": 1, \"l\": \"{key}\", \"h\": \"#000000\" }}" : $"{{ \"t\": 0, \"l\": \"{key}\" }}";
                Assert.IsTrue(fields.Contains(value), key);
                fields = fields.Replace(value, $"\"{text}\"");
            }

            this.Save<TastingNotes>("keys", null, notes => notes.Fields = FieldsWithKeys);
            this.Save<TastingNotes>("texts", null, notes => notes.Fields = fields);

            Assert.AreEqual(Normalize(Fields), Normalize((await this.GetAsync("tasting-notes/keys")).GetProperty("fields").GetRawText()));
            Assert.AreEqual(Normalize(Fields), Normalize((await this.GetAsync("tasting-notes/texts")).GetProperty("fields").GetRawText()));
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("tasting-notes/t2")).GetProperty("fields").ValueKind);
            Assert.AreEqual(JsonValueKind.Null, (await this.GetAsync("tasting-notes/t1")).GetProperty("template").ValueKind);
        }

        [TestMethod]
        public async Task DocumentValuesAreComplete()
        {
            this.Save<Document>("full", "photo.jpg", document =>
            {
                SetDocument(document);
                document.Parent = "w1";
            });

            await this.AssertContentAsync("documents/full", """
                {
                  "id": "full", "name": "photo.jpg", "parent": { "type": "wine", "id": "w1", "name": "Château Margaux" }, "type": "pdf", "contentType": "application/pdf",
                  "size": 1234, "width": 640, "height": 481, "order": 4, "keywords": "mots", "tags": "étiquette",
                  "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                }
                """);
        }

        [TestMethod]
        public async Task ContactValuesAreComplete()
        {
            this.Save<Owner>("full", "Contact", SetContact);
            this.Save<Vendor>("full", "Contact", SetContact);

            foreach (string type in new[] { "owners", "vendors" })
            {
                await this.AssertContentAsync(string.Concat(type, "/full"), """
                    {
                      "id": "full", "name": "Contact", "contact": "Anne Exemple",
                      "email": "contact@example.com", "phone": "0102030401", "mobilePhone": "0102030402", "fax": "0102030403", "address1": "1 rue A", "address2": "Bâtiment B",
                      "postalCode": "33460", "city": "Margaux", "location": { "latitude": 45.25, "longitude": -0.75 }, "comments": "Sur rendez-vous",
                      "country": { "id": "2584", "name": "France" }, "website": "https://example.com/contact",
                      "timeCreated": "2024-05-01T12:30:00Z", "timeLastModified": "2024-05-02T12:30:00Z", "timestamp": 1714653000123
                    }
                    """);
            }
        }

        [TestMethod]
        public async Task ReferenceTypeValuesAreComplete()
        {
            const string Dates = "\"timeCreated\": \"2024-05-01T12:30:00Z\", \"timeLastModified\": \"2024-05-02T12:30:00Z\", \"timestamp\": 1714653000123";
            this.Save<Country>("full", "Pays");
            this.Save<Region>("full", "Région", region => region.Country = "full");
            this.Save<Appellation>("full", "Appellation", appellation => appellation.Region = "full");
            this.Save<Classification>("full", "Classement");
            this.Save<Grapes>("full", "Cépage");
            this.Save<BottleFormat>("full", "Magnum", format => format.Volume = 1.5);
            this.Save<Color>("full", "Teinte", color =>
            {
                color.Red = 1;
                color.Green = 2;
                color.Blue = 254;
                color.OcColor = 6;
            });

            await this.AssertContentAsync("countries/full", $"{{ \"id\": \"full\", \"name\": \"Pays\", {Dates} }}");
            await this.AssertContentAsync("regions/full", $"{{ \"id\": \"full\", \"name\": \"Région\", \"country\": {{ \"id\": \"full\", \"name\": \"Pays\" }}, {Dates} }}");
            await this.AssertContentAsync("appellations/full", $"{{ \"id\": \"full\", \"name\": \"Appellation\", \"region\": {{ \"id\": \"full\", \"name\": \"Région\" }}, \"country\": {{ \"id\": \"full\", \"name\": \"Pays\" }}, {Dates} }}");
            await this.AssertContentAsync("classifications/full", $"{{ \"id\": \"full\", \"name\": \"Classement\", {Dates} }}");
            await this.AssertContentAsync("grapes/full", $"{{ \"id\": \"full\", \"name\": \"Cépage\", {Dates} }}");
            await this.AssertContentAsync("bottle-formats/full", $"{{ \"id\": \"full\", \"name\": \"Magnum\", \"volume\": 1.5, {Dates} }}");
            await this.AssertContentAsync("colors/full", $"{{ \"id\": \"full\", \"name\": \"Teinte\", \"hex\": \"#0102fe\", \"ocValue\": \"sweet\", {Dates} }}");
        }

        private static void SetOrder(Order order)
        {
            order.Wine = "full";
            order.Vendor = "vendor";
            order.When = CellarFixture.Date.AddDays(2);
            order.Purchases = 6;
            order.Consumptions = 2;
            order.UnitPrice = 12.1f;
            order.Currency = "CHF";
            order.Occasion = OccasionType.Gift;
            order.Comments = "Salon";
            order.ProductUrl = "https://example.com/commande";
        }

        private static void SetTastingNotes(TastingNotes notes)
        {
            notes.Wine = "full";
            notes.When = CellarFixture.Date.AddDays(3);
            notes.Note = 88;
            notes.Vintage = 2017;
            notes.Mood = MoodType.Happy;
            notes.Red = 201;
            notes.Green = 25;
            notes.Blue = 58;
            notes.OcColor = 2;
            notes.LocalTemplateIdentifier = "PLOC-001";
            notes.Source = 4;
            notes.SourceName = "Guide";
            notes.Language = "en";
            notes.Latitude = 44.5;
            notes.Longitude = 1.5;
            notes.Image = "i3";
            notes.ImageWidth = 303;
            notes.ImageHeight = 204;
        }

        private static void SetDocument(Document document)
        {
            document.Parent = "full";
            document.ParentType = (int)PloudObjectType.Wine;
            document.Type = 3;
            document.ContentType = "application/pdf";
            document.Length = 1234;
            document.Width = 640;
            document.Height = 481;
            document.Order = 4;
            document.Keywords = "mots";
            document.Tags = "étiquette";
        }

        private static void SetContact(Contact contact)
        {
            contact.Country = CellarFixture.France;
            contact.Website = "https://example.com/contact";
            contact.ContactName = "Anne Exemple";
            contact.Email = "contact@example.com";
            contact.Phone = "0102030401";
            contact.Mobile = "0102030402";
            contact.Fax = "0102030403";
            contact.Address1 = "1 rue A";
            contact.Address2 = "Bâtiment B";
            contact.PostalCode = "33460";
            contact.City = "Margaux";
            contact.Latitude = 45.25;
            contact.Longitude = -0.75;
            contact.Comments = "Sur rendez-vous";
        }

        private static string Normalize(string json)
        {
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                return JsonSerializer.Serialize(document.RootElement);
            }
        }

        private void Save<T>(string identifier, string name, Action<T> initialize = null) where T : PloudObject
        {
            CellarFixture.Save<T>(new Cellar(this.path), identifier, name, ploudObject =>
            {
                ploudObject.TimeLastModified = CellarFixture.Date.AddDays(1);
                ploudObject.Timestamp = 1714653000123;
                initialize?.Invoke(ploudObject);
            });
        }

        private async Task<JsonElement> GetAsync(string query)
        {
            HttpResponseMessage response = await this.server.SendAsync(HttpMethod.Get, string.Concat("v2/cellar/", query), Account);
            string content = await response.Content.ReadAsStringAsync();

            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, content);

            return JsonSerializer.Deserialize<JsonElement>(content);
        }

        private async Task<string> GetReferenceAsync(string query)
        {
            JsonElement element = await this.GetAsync(query);

            return $"{{ \"id\": {element.GetProperty("id").GetRawText()}, \"name\": {element.GetProperty("name").GetRawText()} }}";
        }

        private async Task AssertContentAsync(string query, string expected)
        {
            JsonObject content = JsonNode.Parse((await this.GetAsync(query)).GetRawText()).AsObject();
            content.Remove("translations");

            Assert.AreEqual(Normalize(expected), Normalize(content.ToJsonString()));
        }
    }
}
