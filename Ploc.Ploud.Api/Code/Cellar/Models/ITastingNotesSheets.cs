using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public interface ITastingNotesSheets
    {
        IEnumerable<IReadOnlyDictionary<string, IReadOnlyDictionary<string, object>>> Sheets { get; }

        IReadOnlyDictionary<string, string> Translations { get; set; }
    }
}
