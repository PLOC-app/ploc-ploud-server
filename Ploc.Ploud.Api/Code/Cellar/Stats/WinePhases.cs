using Ploc.Ploud.Library;

namespace Ploc.Ploud.Api
{
    public static class WinePhases
    {
        public static WinePhase? Get(Wine wine, int year)
        {
            int? apogeeFrom = Year(wine.ApogeePeriodFrom);
            int? apogeeTo = Year(wine.ApogeePeriodTo);
            int? drinkFrom = Year(wine.DrinkPeriodFrom);
            int? drinkTo = Year(wine.DrinkPeriodTo);
            int? from = drinkFrom ?? apogeeFrom;
            int? to = drinkTo ?? apogeeTo;

            if ((from == null && to == null) || from > to || drinkFrom > drinkTo || apogeeFrom > apogeeTo)
            {
                return null;
            }

            if (year >= apogeeFrom && year <= apogeeTo)
            {
                return WinePhase.Apogee;
            }

            if (year < from)
            {
                return WinePhase.TooYoung;
            }

            return year > to ? WinePhase.Past : WinePhase.Ready;
        }

        private static int? Year(int value)
        {
            return value > 0 ? value : null;
        }
    }
}
