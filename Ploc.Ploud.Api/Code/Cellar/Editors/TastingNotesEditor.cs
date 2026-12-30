using Ploc.Ploud.Library;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class TastingNotesEditor : CellarEditor<TastingNotes>
    {
        public const int MaxDecanting = 48;

        public const int MaxCaudalies = 36;

        public const int MaxAromas = 100;

        private const int MaxLanguageLength = 10;

        private const int NoColor = -1;

        private const int DefaultSource = 1;

        private const string NameField = "name";

        private const string TemplateField = "template";

        private const string HexField = "hex";

        protected override async Task ReadAsync(CellarChanges changes, CellarFields fields, TastingNotes tastingNotes, bool isNew)
        {
            tastingNotes.Wine = await ReadReferenceAsync<Wine>(changes, fields, "wine", tastingNotes.Wine);

            if (isNew)
            {
                await SetDefaultsAsync(changes, tastingNotes);
            }

            fields.RequiredText(NameField, MaxTitleLength, value => tastingNotes.Name = value);

            if (isNew && CellarValues.Text(tastingNotes.Name) == null)
            {
                throw fields.Invalid(NameField);
            }

            TastingNotesTemplate template = ReadTemplate(changes, fields, tastingNotes, isNew);
            long date = tastingNotes.When.GetSecondsSince1970();
            fields.Date("date", value => tastingNotes.When = CellarValues.Seconds(value));
            fields.Integer("note", 1, WineEditor.MaxNote, value => tastingNotes.Note = value);
            fields.Integer("vintage", 1, WineEditor.MaxYear, value => tastingNotes.Vintage = value);
            fields.Choice<MoodType>("mood", CellarEnums.ParseMood, value => tastingNotes.Mood = value);
            fields.Choice<int>("source", CellarEnums.ParseTastingNotesSource, value => tastingNotes.Source = value);
            fields.Text("sourceName", MaxTitleLength, value => tastingNotes.SourceName = value);
            fields.Text("language", MaxLanguageLength, value => tastingNotes.Language = value);
            ReadLocation(fields, (latitude, longitude) => (tastingNotes.Latitude, tastingNotes.Longitude) = (latitude, longitude));
            ReadColor(fields, tastingNotes);

            TastingNotesFieldsEditor editor = new TastingNotesFieldsEditor(tastingNotes.Fields, template);

            if (CellarValues.Date(tastingNotes.When) != null)
            {
                editor.SetDate(tastingNotes.When);
            }

            ReadFields(fields, editor);
            tastingNotes.Fields = isNew ? editor.ToJson() : editor.GetJson(tastingNotes.When.GetSecondsSince1970() != date);
        }

        protected override Task OnDeletingAsync(CellarChanges changes, TastingNotes tastingNotes)
        {
            return DeleteDocumentsAsync<TastingNotes>(changes, new[] { tastingNotes.Identifier });
        }

        private static async Task SetDefaultsAsync(CellarChanges changes, TastingNotes tastingNotes)
        {
            Wine wine = await changes.Reader.GetAsync<Wine>(tastingNotes.Wine);
            Color color = await changes.Reader.GetAsync<Color>(wine?.Color);
            tastingNotes.Name = wine?.Name;
            tastingNotes.Vintage = wine?.Vintage ?? 0;
            tastingNotes.When = changes.Now;
            tastingNotes.Source = DefaultSource;
            tastingNotes.OcColor = color?.OcColor ?? CellarEnums.AnyColorFamily;
            SetColor(tastingNotes, (NoColor, NoColor, NoColor));
        }

        private static TastingNotesTemplate ReadTemplate(CellarChanges changes, CellarFields fields, TastingNotes tastingNotes, bool isNew)
        {
            string currentName = isNew ? TastingNotesTemplates.Default : CellarEnums.TastingNotesTemplate(tastingNotes.LocalTemplateIdentifier);
            string name = currentName;
            fields.Text(TemplateField, MaxTitleLength, value => name = value);

            if (isNew)
            {
                TastingNotesTemplate template = changes.Templates.Get(name) ?? throw fields.Invalid(TemplateField);
                tastingNotes.LocalTemplateIdentifier = CellarEnums.TastingNotesTemplateIdentifier(name);

                return template;
            }

            if (name != currentName)
            {
                throw fields.Invalid(TemplateField);
            }

            return changes.Templates.Get(currentName) ?? changes.Templates.Get(TastingNotesTemplates.Default);
        }

        private static void ReadColor(CellarFields fields, TastingNotes tastingNotes)
        {
            fields.Object("color", () =>
            {
                ClearColor(tastingNotes);
                ClearColorFamily(tastingNotes);
            }, color =>
            {
                color.Text(HexField, MaxTitleLength, value =>
                {
                    if (value == null)
                    {
                        ClearColor(tastingNotes);

                        return;
                    }

                    (int Red, int Green, int Blue) components = CellarValues.ParseColor(value) ?? throw color.Invalid(HexField);
                    SetColor(tastingNotes, components != default ? components : throw color.Invalid(HexField));
                });
                color.Choice<int>("ocValue", CellarEnums.ParseColorFamily, value =>
                {
                    if (value == CellarEnums.AnyColorFamily)
                    {
                        ClearColorFamily(tastingNotes);
                    }
                    else
                    {
                        tastingNotes.OcColor = value;
                    }
                }, CellarEnums.AnyColorFamily);
            });
        }

        private static void ClearColor(TastingNotes tastingNotes)
        {
            if (TastingNotesColorModel.From(tastingNotes.Red, tastingNotes.Green, tastingNotes.Blue, tastingNotes.OcColor)?.Hex != null)
            {
                SetColor(tastingNotes, (NoColor, NoColor, NoColor));
            }
        }

        private static void ClearColorFamily(TastingNotes tastingNotes)
        {
            if (CellarEnums.ColorFamily(tastingNotes.OcColor) != null)
            {
                tastingNotes.OcColor = CellarEnums.AnyColorFamily;
            }
        }

        private static void SetColor(TastingNotes tastingNotes, (int Red, int Green, int Blue) color)
        {
            (tastingNotes.Red, tastingNotes.Green, tastingNotes.Blue) = color;
        }

        private static void ReadFields(CellarFields fields, TastingNotesFieldsEditor editor)
        {
            fields.Object("fields", editor.Clear, sections =>
            {
                foreach (IGrouping<string, TastingNotesFieldEditor> section in editor.Sections)
                {
                    sections.Object(section.Key, () => section.ToList().ForEach(field => field.Clear()), values => section.ToList().ForEach(field => ReadField(values, field)));
                }
            });
        }

        private static void ReadField(CellarFields values, TastingNotesFieldEditor editor)
        {
            string name = editor.Field.Name;

            if (editor.Field.IsAromas)
            {
                ReadAromas(values, editor);
            }
            else if (editor.Field.IsNumber)
            {
                ReadNumber(values, editor);
            }
            else if (editor.Field.IsChoice)
            {
                values.Text(name, MaxTextLength, value =>
                {
                    if (!editor.TrySetOption(value))
                    {
                        throw values.Invalid(name);
                    }
                });
            }
            else
            {
                values.Text(name, MaxTextLength, value => editor.Set(value == null ? [] : [JsonValue.Create(value)]));
            }
        }

        private static void ReadNumber(CellarFields values, TastingNotesFieldEditor editor)
        {
            string name = editor.Field.Name;
            bool isInteger = !editor.Field.IsTypeOf(TastingNotesField.ServiceType);
            double maxValue = !isInteger ? WineEditor.MaxTemperature : editor.Field.IsTypeOf(TastingNotesField.CarafageType) ? MaxDecanting : MaxCaudalies;
            values.Number(name, double.Epsilon, float.MaxValue, value =>
            {
                if (!((float)value).Equals(editor.Field.Value) && (value > maxValue || (isInteger && value != Math.Floor(value))))
                {
                    throw values.Invalid(name);
                }

                editor.Set(value == 0 ? [] : [JsonValue.Create(value)]);
            });
        }

        private static void ReadAromas(CellarFields values, TastingNotesFieldEditor editor)
        {
            IReadOnlyList<CellarFields> aromas = values.TakeObjects(editor.Field.Name);

            if (aromas == null)
            {
                return;
            }

            if (aromas.Count > MaxAromas)
            {
                throw values.Invalid(editor.Field.Name);
            }

            editor.Set(aromas.Select(ReadAroma).ToArray());
        }

        private static JsonNode ReadAroma(CellarFields aroma)
        {
            string name = null;
            string hex = null;
            aroma.RequiredText(NameField, MaxTitleLength, value => name = value);
            aroma.Text(HexField, MaxTitleLength, value => hex = value == null || CellarValues.ParseColor(value) != null ? value : throw aroma.Invalid(HexField));
            aroma.RejectOthers();
            JsonObject node = new JsonObject
            {
                [TastingNotesField.TypeProperty] = 1,
                [TastingNotesField.NameProperty] = name ?? throw aroma.Invalid(NameField)
            };

            if (hex != null)
            {
                node[TastingNotesField.HexProperty] = hex.ToUpperInvariant();
            }

            return node;
        }
    }
}
