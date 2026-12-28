using Ploc.Ploud.Library;
using System;
using System.Text;

namespace Ploc.Ploud.UnitTests.V2
{
    public static class CellarFixture
    {
        public const string France = "2584";

        public const string Bordeaux = "2686";

        public const string Margaux = "2719";

        public const string Svg = "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>";

        public const string Fields = """
            [
              { "i": 1, "t": 1, "n": "internal", "f": [
                { "i": 2, "t": 67584, "n": "internal", "v": ["Chez Paul"] },
                { "i": 3, "t": 131586, "n": "internal", "v": ["Anne, Marc"] },
                { "i": 4, "t": 130, "n": "internal", "v": [{ "t": 0, "n": "Agneau" }, { "t": 0, "n": "Gratin" }] },
                { "i": 5, "t": 32, "n": "internal", "v": [4] }
              ] },
              { "i": 6, "t": 1, "f": [{ "i": 7, "t": 73730, "v": ["Très « élégant »"] }] }
            ]
            """;

        public static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 };

        public static readonly DateTime Date = new DateTime(2024, 5, 1, 12, 30, 0, DateTimeKind.Utc);

        public static void Create(string path)
        {
            Shared.CopyDatabase(path);
            ICellar cellar = new Cellar(path);

            Save<Owner>(cellar, "owner", "Domaine", owner =>
            {
                owner.Country = France;
                owner.Email = "owner@example.com";
                owner.City = "Margaux";
                owner.ContactName = "Jean Exemple";
                owner.Mobile = "0607080910";
                owner.Website = "https://example.com";
            });
            Save<Vendor>(cellar, "vendor", "Caviste", vendor => vendor.Phone = "0102030405");
            Save<Rack>(cellar, "rack-a", "Mur", rack =>
            {
                rack.Rows = 4;
                rack.Columns = 6;
                rack.Legend = RackLegendType.LetterOnXNumericOnY;
                rack.Naming = RackNamingType.ReverseY;
                rack.CustomNamingX = 2;
                rack.CustomNamingY = 1;
                rack.Intervals = "2-0;3-1;";
            });
            Save<Rack>(cellar, "rack-b", "Armoire", rack => rack.Rows = 1);

            Save<Wine>(cellar, "w1", "Château Margaux", wine =>
            {
                wine.Country = France;
                wine.Region = Bordeaux;
                wine.Appellation = Margaux;
                wine.Color = "8019";
                wine.Owner = "owner";
                wine.Cuvee = "Pavillon d\u2019Or";
                wine.Vintage = 2018;
                wine.Bottles = 6;
                wine.Favorite = true;
                wine.Note = 95;
                wine.Degree = 13.5f;
                wine.DrinkPeriodFrom = 2025;
                wine.DrinkPeriodTo = 2040;
                wine.Meals = Meals.RedMeat | Meals.Cheese;
                wine.Grapes = "87% Cabernet sauvignon, 12.5% Merlot, Petit verdot";
                wine.Image = "png";
                wine.PlocIdentifier = "internal";
                wine.Sku = "internal";
            });
            Save<Wine>(cellar, "w2", "\u00c9toile du Sud", wine =>
            {
                wine.Country = France;
                wine.Region = "gone";
                wine.Color = "8020";
                wine.Vintage = 2018;
                wine.Grapes = "Syrah";
                wine.InventoryMode = 1;
            });
            Save<Wine>(cellar, "w'3", "bandol", wine =>
            {
                wine.Country = "o'country";
                wine.Bottles = 1;
            });

            Save<RackItem>(cellar, "ri1", null, item => SetPosition(item, "rack-b", "w1", 0, 0));
            Save<RackItem>(cellar, "ri2", null, item => SetPosition(item, "rack-a", "w1", 2, 5));
            Save<RackItem>(cellar, "ri3", null, item => SetPosition(item, "rack-a", "w'3", 2, 1));
            Save<RackItem>(cellar, "ri4", null, item => SetPosition(item, "rack-a", null, 0, 3));

            Save<Order>(cellar, "o1", null, order =>
            {
                order.Wine = "w1";
                order.Vendor = "vendor";
                order.Purchases = 6;
                order.UnitPrice = 14.5f;
                order.Currency = "EUR";
                order.When = Date;
            });
            Save<Order>(cellar, "o2", null, order =>
            {
                order.Wine = "w1";
                order.Consumptions = 1;
                order.Occasion = OccasionType.EphemeralCovid;
                order.When = Date.AddDays(1);
            });
            Save<Order>(cellar, "o3", null, order => order.Wine = "w2");

            Save<TastingNotes>(cellar, "t1", "Premi\u00e8re note", notes =>
            {
                notes.Wine = "w1";
                notes.Note = 92;
                notes.Source = 2;
                notes.Mood = MoodType.SuperStar;
                notes.Red = 128;
                notes.When = Date;
                notes.Fields = Fields;
            });
            Save<TastingNotes>(cellar, "t2", "Seconde note", notes =>
            {
                notes.Wine = "w2";
                notes.Red = -1;
                notes.Green = -1;
                notes.Blue = -1;
                notes.When = Date.AddDays(1);
            });

            SaveDocument(cellar, "png", "\u00c9tiquette.png", "image/png", Png, "w1", (int)PloudObjectType.Wine);
            SaveDocument(cellar, "svg", "dessin.svg", "image/svg+xml", Encoding.UTF8.GetBytes(Svg), "t1", (int)PloudObjectType.TastingNotes);
            SaveDocument(cellar, "html", "page \"1\"\r\n.html", "text/html", Encoding.UTF8.GetBytes("<p>"), "w1", (int)PloudObjectType.Wine);
            SaveDocument(cellar, "empty", "vide", "image/png", null, "w1", 999);
        }

        public static void Save<T>(ICellar cellar, string identifier, string name, Action<T> initialize = null) where T : PloudObject
        {
            T ploudObject = cellar.CreateObject<T>();
            ploudObject.Identifier = identifier;
            ploudObject.Name = name;
            ploudObject.DeviceIdentifier = "device";
            ploudObject.TimeCreated = Date;
            initialize?.Invoke(ploudObject);

            if (!ploudObject.Save())
            {
                throw new InvalidOperationException(identifier);
            }
        }

        private static void SetPosition(RackItem item, string rack, string wine, int row, int column)
        {
            item.Rack = rack;
            item.Wine = wine;
            item.Row = row;
            item.Column = column;
            item.Type = RackItemType.Hexagon;
            item.ContentAlignment = RackItemContentAlignment.NotSet;
        }

        private static void SaveDocument(ICellar cellar, string identifier, string name, string contentType, byte[] data, string parent, int parentType)
        {
            Save<Document>(cellar, identifier, name, document =>
            {
                document.ContentType = contentType;
                document.Data = data;
                document.Length = data == null ? 0 : data.Length;
                document.Parent = parent;
                document.ParentType = parentType;
                document.Type = 5;
                document.OriginalPath = "internal";
            });
        }
    }
}
