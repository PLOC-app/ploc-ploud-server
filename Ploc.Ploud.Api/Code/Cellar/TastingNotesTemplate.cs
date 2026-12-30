using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesTemplate
    {
        public const int MaxNameLength = 50;

        public const int MaxFields = 100;

        public const int MaxOptions = 100;

        private const int MaxSliderColors = 2;

        private const int MaxTextLength = 255;

        public const string TypeName = "tastingNoteTemplate";

        public const string NameField = "name";

        private const string FieldsField = "fields";

        private const string TypeProperty = TastingNotesField.TypeProperty;

        private const string NameProperty = TastingNotesField.NameProperty;

        private const string KeyProperty = TastingNotesField.KeyProperty;

        private static readonly string[] RequiredKeys = { TastingNotesKeys.Date, TastingNotesKeys.Place };

        private static readonly Regex NamePattern = new Regex("\\A(?!(?:con|prn|aux|nul|com[0-9]|lpt[0-9])\\z)[a-z0-9]+(?:-[a-z0-9]+)*\\z", RegexOptions.CultureInvariant);

        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true
        };

        private TastingNotesTemplate(string name, JsonArray fields)
        {
            this.Name = name;
            this.Fields = JsonSerializer.SerializeToElement(fields);
        }

        public string Name { get; }

        public JsonElement Fields { get; }

        public static bool IsName(string name)
        {
            return name != null && name.Length <= MaxNameLength && NamePattern.IsMatch(name);
        }

        public static TastingNotesTemplate Parse(string name, JsonElement fields)
        {
            return Parse(name, CellarFields.Parse(JsonSerializer.SerializeToElement(new Dictionary<string, JsonElement> { [FieldsField] = fields })));
        }

        public static TastingNotesTemplate Parse(string name, CellarFields body)
        {
            IReadOnlyList<CellarFields> items = body.TakeObjects(FieldsField);
            body.RejectOthers();
            JsonArray sections = new JsonArray();
            HashSet<string> usedSections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> usedKeys = new HashSet<string>(StringComparer.Ordinal);
            int count = 0;

            foreach (CellarFields item in items ?? Array.Empty<CellarFields>())
            {
                JsonArray children = new JsonArray();
                HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                JsonObject section = ReadSection(item, usedSections);

                foreach (CellarFields child in item.TakeObjects(TastingNotesField.ChildrenProperty) ?? Array.Empty<CellarFields>())
                {
                    children.Add((JsonNode)ReadField(child, usedNames, usedKeys));
                    count++;
                }

                item.RejectOthers();

                if (children.Count == 0 || count > MaxFields)
                {
                    throw item.Invalid(TastingNotesField.ChildrenProperty);
                }

                section[TastingNotesField.ChildrenProperty] = children;
                sections.Add((JsonNode)section);
            }

            return RequiredKeys.All(usedKeys.Contains) ? new TastingNotesTemplate(name, sections) : throw body.Invalid(FieldsField);
        }

        public JsonArray CreateFields()
        {
            return JsonArray.Create(this.Fields);
        }

        public string ToJson()
        {
            return JsonSerializer.Serialize(this.Fields, Options);
        }

        private static JsonObject ReadSection(CellarFields item, HashSet<string> usedNames)
        {
            (JsonObject section, int type, string key, string name) = ReadProperties(item);

            if ((type & ~TastingNotesField.ShortcutType) != TastingNotesField.SectionType)
            {
                throw item.Invalid(TypeProperty);
            }

            if (key != null && !TastingNotesKeys.IsSection(key))
            {
                throw item.Invalid(KeyProperty);
            }

            CheckName(item, key, name ?? TastingNotesField.DefaultSection, usedNames);

            return section;
        }

        private static JsonObject ReadField(CellarFields item, HashSet<string> usedNames, HashSet<string> usedKeys)
        {
            (JsonObject field, int type, string key, string name) = ReadProperties(item);

            if (key != null)
            {
                int expectedType = TastingNotesKeys.GetType(key) ?? throw item.Invalid(KeyProperty);

                if (type != expectedType)
                {
                    throw item.Invalid(TypeProperty);
                }

                if (!usedKeys.Add(key))
                {
                    throw item.Invalid(KeyProperty);
                }
            }
            else if ((type & ~TastingNotesField.PrivateType) is not (TastingNotesField.TextType or TastingNotesField.DropDownType))
            {
                throw item.Invalid(TypeProperty);
            }

            CheckName(item, key, name, usedNames);

            if ((type & (TastingNotesField.DropDownType | TastingNotesField.SliderType)) != 0)
            {
                field[TastingNotesField.OptionsProperty] = ReadOptions(item, key, (type & TastingNotesField.SliderType) != 0);
            }

            item.RejectOthers();

            return field;
        }

        private static void CheckName(CellarFields item, string key, string name, HashSet<string> usedNames)
        {
            if (key == null && (name == null || TastingNotesKeys.Find(name) != null))
            {
                throw item.Invalid(NameProperty);
            }

            if (!usedNames.Add(key ?? name))
            {
                throw item.Invalid(key == null ? NameProperty : KeyProperty);
            }
        }

        private static JsonArray ReadOptions(CellarFields item, string field, bool isSlider)
        {
            IReadOnlyList<CellarFields> options = item.TakeObjects(TastingNotesField.OptionsProperty);
            JsonArray result = new JsonArray();
            HashSet<string> usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (CellarFields option in options ?? Array.Empty<CellarFields>())
            {
                result.Add((JsonNode)ReadOption(option, field, isSlider, usedNames));
            }

            bool hasTooManyColors = isSlider && result.Count(option => option[TastingNotesField.HexProperty] != null) > MaxSliderColors;

            if (result.Count > MaxOptions || hasTooManyColors || !usedNames.Any(name => name.Length > 0))
            {
                throw item.Invalid(TastingNotesField.OptionsProperty);
            }

            if (!usedNames.Contains(string.Empty))
            {
                result.Insert(0, new JsonObject { [TypeProperty] = isSlider ? 1 : 0, [NameProperty] = string.Empty, [KeyProperty] = string.Empty });
            }

            return result;
        }

        private static JsonObject ReadOption(CellarFields item, string field, bool isSlider, HashSet<string> usedNames)
        {
            int type = 0;
            string name = null;
            string key = null;
            string hex = null;
            item.Integer(TypeProperty, 0, 1, value => type = value);
            item.Text(NameProperty, MaxTextLength, value => name = value);
            item.Text(KeyProperty, MaxTextLength, value => key = value);
            item.Text(TastingNotesField.HexProperty, MaxTextLength, value => hex = value);
            item.RejectOthers();

            if (key != null && (field == null ? !TastingNotesOptions.IsKey(key) : TastingNotesOptions.FindKey(field, key) != key))
            {
                throw item.Invalid(KeyProperty);
            }

            if (hex != null && CellarValues.ParseColor(hex) == null)
            {
                throw item.Invalid(TastingNotesField.HexProperty);
            }

            if ((key == null && name != null && (field != null || TastingNotesOptions.IsKey(name))) || !usedNames.Add(key ?? name ?? string.Empty))
            {
                throw item.Invalid(key == null ? NameProperty : KeyProperty);
            }

            JsonObject option = new JsonObject { [TypeProperty] = isSlider ? 1 : type, [NameProperty] = name ?? string.Empty, [KeyProperty] = key ?? string.Empty };

            if (hex != null)
            {
                option[TastingNotesField.HexProperty] = hex;
            }

            return option;
        }

        private static (JsonObject Node, int Type, string Key, string Name) ReadProperties(CellarFields item)
        {
            int identifier = 0;
            int type = 0;
            string name = null;
            string key = null;
            string icon = null;
            item.Integer(TastingNotesField.IdentifierProperty, 0, int.MaxValue, value => identifier = value);
            item.RequiredInteger(TypeProperty, 1, int.MaxValue, value => type = value);
            item.Text(NameProperty, MaxTextLength, value => name = value);
            item.Text(KeyProperty, MaxTextLength, value => key = value);
            item.Text(TastingNotesField.IconProperty, MaxTextLength, value => icon = value);
            JsonObject node = new JsonObject
            {
                [TastingNotesField.IdentifierProperty] = identifier,
                [TypeProperty] = type,
                [NameProperty] = name ?? string.Empty,
                [KeyProperty] = key ?? string.Empty,
                [TastingNotesField.IconProperty] = icon ?? string.Empty
            };

            return (node, type, key, name);
        }
    }
}
