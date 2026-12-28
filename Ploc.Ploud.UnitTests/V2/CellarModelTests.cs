using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Library;
using System;
using System.Linq;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class CellarModelTests
    {
        [TestMethod]
        public void EnumerationsHaveStableNames()
        {
            AssertNames<OccasionType>(CellarEnums.Occasion, "None=,Enjoy=enjoy,Party=party,Gift=gift,Sale=sale,Lost=beurk,VINdredi=vindredi,Because=because,Inventory=inventory,EphemeralCovid=ephemeralCovid");
            AssertNames<MoodType>(CellarEnums.Mood, "None=,Nasty=nasty,Blah=blah,Angry=angry,Banal=banal,Surprised=surprised,Happy=happy,SuperStar=love,Undefined=");
            AssertNames<Meals>(value => string.Join('+', CellarEnums.MealsOf(value)), "None=,Aperitif=aperitif,Soup=soup,Entry=starter,PorkButchery=charcuterie,SeaFood=seafood,Fish=fish,WhiteMeat=whiteMeat,Game=game,Poultry=poultry,RedMeat=redMeat,DishAndVegetable=dishesAndVegetables,Cheese=cheese,Dessert=dessert,Spicy=spicy");
            AssertNames<RackItemType>(CellarEnums.RackItemShape, "Round=round,Square=square,Hexagon=hexagon,Box=box,Custom=custom");
            AssertNames<RackItemDisplayType>(CellarEnums.RackItemDisplay, "Default=default,Small=small,Large=large");
            AssertNames<RackItemContentAlignment>(CellarEnums.RackItemAlignment, "TopLeft=topLeft,TopCenter=topCenter,TopRight=topRight,MiddleLeft=middleLeft,MiddleCenter=middleCenter,MiddleRight=middleRight,BottomLeft=bottomLeft,BottomCenter=bottomCenter,BottomRight=bottomRight,NotSet=");
            AssertNames<RackLegendType>(CellarEnums.RackLegend, "None=none,BothLetter=bothLetter,BothNumeric=bothNumeric,LetterOnXNumericOnY=xLetterYNumber,NumericOnXLetterOnY=xNumberYLetter");
            AssertNames<RackNamingType>(CellarEnums.RackNaming, "Default=default,ReverseX=reverseX,ReverseY=reverseY,ReverseXY=reverseXY");
            AssertNames<RackIntervalType>(CellarEnums.RackInterval, "Row=row,Column=column");
        }

        [TestMethod]
        public void NumericTypesHaveStableNames()
        {
            Assert.AreEqual("automatic,manual,", string.Join(',', Enumerable.Range(0, 3).Select(CellarEnums.InventoryMode)));
            Assert.AreEqual(",me,professional,winery,plocr,paid", string.Join(',', new[] { 0, 1, 2, 4, 16, 32 }.Select(CellarEnums.TastingNotesSource)));
            Assert.AreEqual("red,white,rose,champagne,,misc,sweet,", string.Join(',', Enumerable.Range(0, 7).Append(255).Select(CellarEnums.ColorFamily)));
            Assert.AreEqual("simple,expert,whisky,simple,,", string.Join(',', new[] { "PLOC-010", "PLOC-001", "LAP-001", "ploc-010", "other", null }.Select(CellarEnums.TastingNotesTemplate)));
            Assert.AreEqual("none", CellarEnums.RackLegend(0));
            Assert.AreEqual(",word,excel,pdf,powerPoint,image,rtf,movie,html,text,sound,zip,folder,", string.Join(',', Enumerable.Range(0, 14).Select(CellarEnums.DocumentType)));
        }

        [TestMethod]
        public void RangeKeepsItsOnlyBound()
        {
            Assert.IsNull(RangeModel<int>.Create(null, null));
            Assert.AreEqual(new RangeModel<int>(2030, null), RangeModel<int>.Create(2030, null));
            Assert.AreEqual(new RangeModel<int>(null, 2040), RangeModel<int>.Create(null, 2040));
        }

        [TestMethod]
        [DataRow(null, "")]
        [DataRow("2-0;3-1;", "row:2,column:3")]
        [DataRow("2-0;x;3;4-1-2;a-1;-1-0;5-1", "row:2,column:5")]
        public void IntervalsIgnoreMalformedParts(string value, string expected)
        {
            Assert.AreEqual(expected, string.Join(',', RackIntervalModel.Parse(value).Select(interval => $"{interval.Type}:{interval.Value}")));
        }

        [TestMethod]
        [DataRow(0, 0, 0)]
        [DataRow(-1, -1, -1)]
        [DataRow(-1, 0, 0)]
        [DataRow(256, 0, 0)]
        [DataRow(1, 256, 0)]
        [DataRow(1, 0, -1)]
        public void TastingColorIsNullWhenItIsNotSet(int red, int green, int blue)
        {
            Assert.IsNull(TastingNotesColorModel.From(red, green, blue, 255));
            Assert.AreEqual(new TastingNotesColorModel(null, null, null, null, "white"), TastingNotesColorModel.From(red, green, blue, 1));
            Assert.AreEqual(new TastingNotesColorModel(1, 2, 255, "#0102ff", null), TastingNotesColorModel.From(1, 2, 255, 255));
            Assert.AreEqual(new TastingNotesColorModel(1, 2, 255, "#0102ff", "red"), TastingNotesColorModel.From(1, 2, 255, 0));
        }

        [TestMethod]
        [DataRow(RackLegendType.BothLetter, RackNamingType.Default, "D;H")]
        [DataRow(RackLegendType.BothNumeric, RackNamingType.Default, "4;8")]
        [DataRow(RackLegendType.LetterOnXNumericOnY, RackNamingType.Default, "4;H")]
        [DataRow(RackLegendType.NumericOnXLetterOnY, RackNamingType.Default, "D;8")]
        [DataRow(RackLegendType.BothLetter, RackNamingType.ReverseX, "D;AA")]
        [DataRow(RackLegendType.BothLetter, RackNamingType.ReverseY, "C;H")]
        [DataRow(RackLegendType.BothNumeric, RackNamingType.ReverseXY, "3;27")]
        [DataRow(RackLegendType.None, RackNamingType.Default, null)]
        [DataRow((RackLegendType)0, RackNamingType.Default, null)]
        public void CaptionIsTheSameAsInTheApps(RackLegendType legend, RackNamingType naming, string expected)
        {
            Rack rack = new Rack { Rows = 4, Columns = 30, CustomNamingX = 2, CustomNamingY = 1, Legend = legend, Naming = naming };
            string[] parts = expected?.Split(';');

            Assert.AreEqual(expected == null ? null : new RackCaptionModel(expected, parts[0], parts[1]), RackCaptionModel.From(rack, 2, 5));
        }

        [TestMethod]
        [DataRow(0, "A")]
        [DataRow(25, "Z")]
        [DataRow(26, "AA")]
        [DataRow(363, "MZ")]
        [DataRow(702, "AAA")]
        [DataRow(-1, null)]
        public void CaptionLettersContinueAfterZ(int column, string expected)
        {
            Rack rack = new Rack { Legend = RackLegendType.BothLetter, Naming = RackNamingType.Default };

            Assert.AreEqual(expected, RackCaptionModel.From(rack, 0, column)?.Column);
        }

        [TestMethod]
        [DataRow(14.5f, 6, 87.0)]
        [DataRow(12.1f, 6, 72.6)]
        [DataRow(0f, 6, null)]
        [DataRow(14.5f, 0, null)]
        [DataRow(-0.01f, 6, null)]
        public void AmountIsRoundedAndIgnoresNegativePrices(float unitPrice, int purchases, double? expected)
        {
            Assert.AreEqual(expected, CellarValues.Amount(unitPrice, purchases));
            Assert.IsNull(CellarValues.Price(-0.01f));
        }

        [TestMethod]
        [DataRow("tsintensity", "1=pale,2=medium,3=deep")]
        [DataRow("tslimpidity", "1=clear,2=veiled,3=hazy,4=cloudy")]
        [DataRow("tsshine", "1=dull,2=matt,3=bright,4=brilliant,5=crystalClear")]
        [DataRow("tsfluidity", "1=viscous,2=oily,3=thick,4=flowing,5=fluid")]
        [DataRow("tsfeeling", "1=defect,2=dubious,3=simple,4=clean,5=complex")]
        [DataRow("tsintensityv", "1=closed,2=discreet,3=aromatic,4=intense")]
        [DataRow("tsattaque", "1=weak,2=broad,3=clean,4=powerful")]
        [DataRow("tssugar", "1=dry,1b=offDry,2=soft,3=mediumSweet,4=sweet")]
        [DataRow("tsalcohol", "1=low,2=generous,3=rich,4=hot")]
        [DataRow("tsacidity", "1=flat,2=soft,3=fresh,4=crisp")]
        [DataRow("tstannin", "1=light,2=rough,3=firm,4=powerful")]
        [DataRow("tssalty", "1=absent,2=iodized,3=marine,4=seaweed")]
        [DataRow("tspersistence", "1=short,2=medium,3=long,4=lasting")]
        public void SheetOptionsHaveStableNames(string field, string expected)
        {
            foreach (string option in expected.Split(','))
            {
                string[] parts = option.Split('=');

                Assert.AreEqual(parts[1], TastingNotesOptions.GetName(field, string.Concat(field, parts[0])), option);
            }
        }

        [TestMethod]
        [DataRow("tslimpidity", "Limpide,Clear,Límpida,Klar,Limpida,limpide , CLEAR", "clear")]
        [DataRow("tssugar", "Liquoreux,Sweet,Dulce,Süß,Dolce,Doce", "sweet")]
        [DataRow("tssugar", "Moelleux,Medium sweet,Semidulce,Lieblich,Amabile,Meio-doce", "mediumSweet")]
        [DataRow("tsalcohol", "Échauffant,Hot,Ardiente,Hitzig,Alcolico,Caloroso", "hot")]
        [DataRow("tspersistence", "Longue,Long,Larga,Lang,Lunga,Longa", "long")]
        public void TranslatedOptionsGiveTheSameName(string field, string texts, string expected)
        {
            foreach (string text in texts.Split(','))
            {
                Assert.AreEqual(expected, TastingNotesOptions.GetName(field, text), text);
            }
        }

        [TestMethod]
        [DataRow("[{\"t\":64,\"l\":\"tslimpidity\",\"v\":[\"Presque clair\"]}]", "Presque clair")]
        [DataRow("[{\"t\":64,\"l\":\"tslimpidity\",\"v\":[{\"n\":\"Limpide\"}]}]", "clear")]
        [DataRow("[{\"t\":64,\"l\":\"tslimpidity\",\"v\":[{\"l\":\"tslimpidity9\"}]}]", null)]
        [DataRow("[{\"t\":64,\"l\":\"tslimpidity\",\"v\":[\"\"]}]", null)]
        [DataRow("[{\"t\":64,\"l\":\"tslimpidity\",\"v\":[3]}]", null)]
        [DataRow("[{\"t\":64,\"l\":\"tslimpidity\",\"o\":[{\"l\":\"tslimpidity1\"}]}]", null)]
        [DataRow("[{\"t\":4096,\"v\":[0]},{\"t\":1024,\"v\":[-3]},{\"t\":32768,\"v\":[1e999]}]", null)]
        [DataRow("[{\"t\":16384,\"v\":[{\"h\":\"#ffffff\"}, 3]}]", null)]
        [DataRow("[{\"t\":8192,\"v\":[\"\\ud800\"]}]", null)]
        public void SheetIgnoresUnexpectedContent(string json, string limpidity)
        {
            TastingNotesSheetModel sheet = TastingNotesFields.Parse(json).Sheet;

            Assert.AreEqual(limpidity == null ? null : new TastingNotesSheetModel(null, null, null, new TastingNotesVisualModel(null, limpidity, null, null), null, null), sheet);
        }

        [TestMethod]
        [DataRow("#A1b2C3", "#a1b2c3")]
        [DataRow("red", null)]
        [DataRow("#12345g", null)]
        [DataRow("1234567", null)]
        [DataRow("", null)]
        public void AromaColorIsNullWhenItIsNotValid(string color, string expected)
        {
            TastingNotesSheetModel sheet = TastingNotesFields.Parse($"[{{\"t\":16384,\"v\":[{{\"n\":\"cerise\",\"h\":\"{color}\"}}]}}]").Sheet;

            Assert.AreEqual(new AromaModel("cerise", expected), sheet.Nose.Aromas.Single());
        }

        [TestMethod]
        [DataRow(null, null)]
        [DataRow("", null)]
        [DataRow("not json", null)]
        [DataRow("[{\"t\":8192,\"v\":[\"cut", null)]
        [DataRow("{}", null)]
        [DataRow("[1, null, [], {\"t\":\"8192\",\"v\":[\"a\"]}]", null)]
        [DataRow("[{\"t\":8192}]", null)]
        [DataRow("[{\"t\":8192,\"v\":\"a\"}]", null)]
        [DataRow("[{\"t\":8192,\"v\":[null, \" \", {}, {\"n\":1}]}]", null)]
        [DataRow("[{\"t\":2,\"v\":[\"a\"]}]", null)]
        [DataRow("[{\"t\":8194,\"v\":[\"direct\"]}]", "direct")]
        [DataRow("[{\"t\":1,\"f\":[{\"t\":8192,\"v\":[\"first\"]},{\"t\":8192,\"v\":[\"second\"]}]}]", "first")]
        public void TastingFieldsIgnoreUnexpectedContent(string json, string expected)
        {
            TastingNotesFields fields = TastingNotesFields.Parse(json);

            Assert.AreEqual(expected, fields.Comments);
            Assert.IsNull(fields.Place);
            Assert.IsNull(fields.People);
            Assert.IsNull(fields.Meals);
        }

        private static void AssertNames<T>(Func<T, string> getName, string expected) where T : struct, Enum
        {
            Assert.AreEqual(expected, string.Join(',', Enum.GetValues<T>().Select(value => $"{value}={getName(value)}")));
        }
    }
}
