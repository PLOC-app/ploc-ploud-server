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
            AssertNames<OccasionType>(CellarEnums.Occasion, "None=,Enjoy=enjoy,Party=party,Gift=gift,Sale=sale,Lost=lost,VINdredi=vindredi,Because=because,Inventory=inventory,EphemeralCovid=ephemeralCovid");
            AssertNames<MoodType>(CellarEnums.Mood, "None=,Nasty=nasty,Blah=blah,Angry=angry,Banal=banal,Surprised=surprised,Happy=happy,SuperStar=love,Undefined=");
            AssertNames<Meals>(value => string.Join('+', CellarEnums.MealsOf(value)), "None=,Aperitif=aperitif,Soup=soup,Entry=starter,PorkButchery=charcuterie,SeaFood=seafood,Fish=fish,WhiteMeat=whiteMeat,Game=game,Poultry=poultry,RedMeat=redMeat,DishAndVegetable=dishesAndVegetables,Cheese=cheese,Dessert=dessert");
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
            Assert.AreEqual(",word,excel,pdf,powerPoint,image,rtf,movie,html,text,sound,zip,folder,", string.Join(',', Enumerable.Range(0, 14).Select(CellarEnums.DocumentType)));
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
        [DataRow(0, 0, 0, null)]
        [DataRow(-1, -1, -1, null)]
        [DataRow(256, 0, 0, null)]
        [DataRow(1, 2, 255, "#0102ff")]
        public void TastingColorIsNullWhenItIsNotSet(int red, int green, int blue, string expected)
        {
            TastingNotesColorModel color = TastingNotesColorModel.From(red, green, blue);

            Assert.AreEqual(expected == null ? null : new TastingNotesColorModel(red, green, blue, expected), color);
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
