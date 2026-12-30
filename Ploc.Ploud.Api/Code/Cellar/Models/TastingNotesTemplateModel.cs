using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesTemplateModel
    {
        public TastingNotesTemplateModel(TastingNotesTemplate template)
        {
            this.Name = template.Name;
            this.IsBuiltIn = TastingNotesTemplates.IsReserved(template.Name);
            this.Fields = template.Fields;
        }

        public string Name { get; }

        public bool IsBuiltIn { get; }

        public JsonElement Fields { get; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, string> Translations { get; set; }
    }
}
