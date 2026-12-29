using Ploc.Ploud.Library;
using System;

namespace Ploc.Ploud.Api
{
    public sealed record StatsRow(Wine Wine, int? Year)
    {
        public bool IsWineMissing { get; init; }

        public int RackedBottles { get; init; }

        public Order Order { get; init; }

        public TastingNotes TastingNotes { get; init; }

        public TastingNotesFields TastingNotesFields { get; init; }

        public DateTime? Date { get; init; }

        public DateTime? LocalDate { get; init; }

        public int Purchases { get; init; }

        public int Consumptions { get; init; }

        public StatsSlot Slot { get; init; }
    }
}
