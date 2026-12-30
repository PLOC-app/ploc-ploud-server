using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesFieldsEditor
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private readonly string json;
        private readonly bool isNew;
        private readonly JsonArray nodes;
        private readonly IReadOnlyList<TastingNotesFieldEditor> fields;

        public TastingNotesFieldsEditor(string json, TastingNotesTemplate template)
        {
            this.json = json;
            this.nodes = Read(json);
            this.isNew = this.nodes.Count == 0;

            if (this.isNew)
            {
                this.nodes = template.CreateFields();
            }

            this.fields = this.nodes.OfType<JsonObject>()
                .SelectMany(ReadSection)
                .Where(field => field.Field != null)
                .DistinctBy(field => (field.Section, field.Field.Name))
                .ToList();
        }

        public IEnumerable<IGrouping<string, TastingNotesFieldEditor>> Sections
        {
            get { return this.fields.GroupBy(item => item.Section, StringComparer.Ordinal); }
        }

        public void SetDate(DateTime date)
        {
            JsonObject node = this.nodes.OfType<JsonObject>()
                .SelectMany(section => GetChildren(section).Prepend(section))
                .FirstOrDefault(item => (TastingNotesField.GetType(JsonSerializer.SerializeToElement(item)) & TastingNotesField.DateType) != 0);

            if (node != null)
            {
                TastingNotesFieldEditor.SetValues(node, JsonValue.Create(date.GetSecondsSince1970()));
            }
        }

        public void Clear()
        {
            foreach (TastingNotesFieldEditor field in this.fields)
            {
                field.Clear();
            }
        }

        public string ToJson()
        {
            return this.nodes.ToJsonString(Options);
        }

        public string GetJson(bool isDateChanged)
        {
            return this.fields.Any(field => field.IsChanged) || (isDateChanged && !this.isNew) ? this.ToJson() : this.json;
        }

        private static IEnumerable<TastingNotesFieldEditor> ReadSection(JsonObject node)
        {
            string section = TastingNotesField.GetSection(JsonSerializer.SerializeToElement(node));

            return GetChildren(node)
                .Select(child => new TastingNotesFieldEditor(section, child))
                .Prepend(new TastingNotesFieldEditor(TastingNotesField.DefaultSection, node));
        }

        private static IEnumerable<JsonObject> GetChildren(JsonObject node)
        {
            return (node[TastingNotesField.ChildrenProperty] as JsonArray ?? new JsonArray()).OfType<JsonObject>();
        }

        private static JsonArray Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new JsonArray();
            }

            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    return Copy(document.RootElement) as JsonArray ?? new JsonArray();
                }
            }
            catch (Exception exception) when (exception is JsonException or InvalidOperationException)
            {
                return new JsonArray();
            }
        }

        private static JsonNode Copy(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    JsonObject copy = new JsonObject();

                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        copy[property.Name] = Copy(property.Value);
                    }

                    return copy;
                case JsonValueKind.Array:
                    return new JsonArray(element.EnumerateArray().Select(Copy).ToArray());
                case JsonValueKind.String:
                    return JsonValue.Create(element.GetString());
                case JsonValueKind.Null:
                    return null;
                default:
                    return JsonValue.Create(element.Clone());
            }
        }
    }
}
