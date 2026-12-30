using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesFieldEditor
    {
        private readonly JsonObject node;

        public TastingNotesFieldEditor(string section, JsonObject node)
        {
            this.node = node;
            this.Section = section;
            this.Field = Parse(node);
        }

        public string Section { get; }

        public TastingNotesField Field { get; }

        public bool IsChanged { get; private set; }

        public void Clear()
        {
            this.Set();
        }

        public void Set(params JsonNode[] values)
        {
            JsonObject updatedNode = this.node.DeepClone().AsObject();
            SetValues(updatedNode, values.Select(value => value.DeepClone()).ToArray());

            if (JsonSerializer.Serialize(this.Field.Value) != JsonSerializer.Serialize(Parse(updatedNode).Value))
            {
                SetValues(this.node, values);
                this.IsChanged = true;
            }
        }

        public bool TrySetOption(string value)
        {
            if (value == null)
            {
                this.Clear();

                return true;
            }

            string key = TastingNotesOptions.FindKey(this.Field.Key, value);
            value = key ?? value;

            if (value.Equals(this.Field.Value))
            {
                return true;
            }

            JsonArray options = this.node[TastingNotesField.OptionsProperty] as JsonArray;
            JsonNode option = options?.FirstOrDefault(item => this.Field.GetOption(JsonSerializer.SerializeToElement(item)) == value);

            if (option == null)
            {
                if (key == null)
                {
                    return false;
                }

                option = new JsonObject { [TastingNotesField.TypeProperty] = this.Field.IsTypeOf(TastingNotesField.SliderType) ? 1 : 0, [TastingNotesField.NameProperty] = string.Empty, [TastingNotesField.KeyProperty] = value };
                options?.Add(option.DeepClone());
            }

            this.Set(option.DeepClone());

            return true;
        }

        public static void SetValues(JsonObject node, params JsonNode[] values)
        {
            if (values.Length == 0)
            {
                node.Remove(TastingNotesField.ValuesProperty);
            }
            else
            {
                node[TastingNotesField.ValuesProperty] = new JsonArray(values);
            }
        }

        private static TastingNotesField Parse(JsonObject node)
        {
            return TastingNotesField.Parse(JsonSerializer.SerializeToElement(node));
        }
    }
}
