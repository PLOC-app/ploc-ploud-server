using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed class CellarFields
    {
        private static readonly char[] LineCharacters = { '\r', '\n', '\t' };

        private readonly Dictionary<string, JsonElement> values;
        private readonly string prefix;

        private CellarFields(JsonElement element, string prefix)
        {
            this.values = element.EnumerateObject().ToDictionary(property => property.Name, property => property.Value, StringComparer.Ordinal);
            this.prefix = prefix;
        }

        public static CellarFields Parse(JsonElement element)
        {
            return element.ValueKind == JsonValueKind.Object
                ? new CellarFields(element, string.Empty)
                : throw new CellarRequestException(CellarErrors.InvalidBody, null);
        }

        public bool Contains(string name)
        {
            return this.values.ContainsKey(name);
        }

        public bool TryTake(string name, out JsonElement value)
        {
            return this.values.Remove(name, out value);
        }

        public CellarFields TakeObject(string name)
        {
            return this.TryTake(name, out JsonElement value) ? this.ParseObject(name, value) : null;
        }

        public IReadOnlyList<CellarFields> TakeObjects(string name)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return null;
            }

            if (value.ValueKind == JsonValueKind.Null)
            {
                return Array.Empty<CellarFields>();
            }

            return value.ValueKind == JsonValueKind.Array
                ? value.EnumerateArray().Select((item, index) => this.ParseObject($"{name}[{index}]", item)).ToList()
                : throw this.Invalid(name);
        }

        public string TakeText(string name)
        {
            return this.TryTake(name, out JsonElement value) ? this.ReadText(name, value) : null;
        }

        public byte[] TakeBytes(string name)
        {
            return this.TryTake(name, out JsonElement value) && value.ValueKind == JsonValueKind.String && value.TryGetBytesFromBase64(out byte[] bytes)
                ? bytes
                : throw this.Invalid(name);
        }

        public long? TakeTimestamp(string name)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return null;
            }

            return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long timestamp) ? timestamp : throw this.Invalid(name);
        }

        public void RequiredText(string name, int maxLength, Action<string> set)
        {
            this.Text(name, maxLength, value => set(value ?? throw this.Invalid(name)));
        }

        public void Text(string name, int maxLength, Action<string> set)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return;
            }

            string text = value.ValueKind == JsonValueKind.Null ? null : this.ReadText(name, value);

            if (text != null && (text.Length > maxLength || text.Any(character => char.IsControl(character) && !LineCharacters.Contains(character))))
            {
                throw this.Invalid(name);
            }

            set(CellarValues.Text(text));
        }

        public void Integer(string name, int minValue, int maxValue, Action<int> set)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return;
            }

            if (value.ValueKind == JsonValueKind.Null)
            {
                set(0);
            }
            else if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) && number >= minValue && number <= maxValue)
            {
                set(number);
            }
            else
            {
                throw this.Invalid(name);
            }
        }

        public void RequiredInteger(string name, int minValue, int maxValue, Action<int> set)
        {
            if (!this.values.TryGetValue(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            {
                throw this.Invalid(name);
            }

            this.Integer(name, minValue, maxValue, set);
        }

        public void Number(string name, double minValue, double maxValue, Action<double> set)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return;
            }

            if (value.ValueKind == JsonValueKind.Null)
            {
                set(0);
            }
            else if (value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out double number) && number >= minValue && number <= maxValue)
            {
                set(number);
            }
            else
            {
                throw this.Invalid(name);
            }
        }

        public void RequiredNumber(string name, double minValue, double maxValue, Action<double> set)
        {
            if (!this.values.TryGetValue(name, out JsonElement value) || value.ValueKind == JsonValueKind.Null)
            {
                throw this.Invalid(name);
            }

            this.Number(name, minValue, maxValue, set);
        }

        public void Boolean(string name, Action<bool> set)
        {
            if (this.TryTake(name, out JsonElement value))
            {
                set(value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : throw this.Invalid(name));
            }
        }

        public void Date(string name, Action<DateTime> set)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return;
            }

            if (value.ValueKind != JsonValueKind.String || !value.TryGetDateTime(out DateTime date) || date.Kind == DateTimeKind.Unspecified)
            {
                throw this.Invalid(name);
            }

            DateTime utcDate = date.ToUniversalTime();
            set(utcDate > DateTime.UnixEpoch ? utcDate : throw this.Invalid(name));
        }

        public void Choice<T>(string name, Func<string, T?> parse, Action<T> set, T defaultValue = default) where T : struct
        {
            if (this.TryTake(name, out JsonElement value))
            {
                set(value.ValueKind == JsonValueKind.Null ? defaultValue : parse(this.ReadText(name, value)) ?? throw this.Invalid(name));
            }
        }

        public void Choices<T>(string name, Func<string, T?> parse, Action<IReadOnlyList<T>> set) where T : struct
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return;
            }

            if (value.ValueKind == JsonValueKind.Null)
            {
                set(Array.Empty<T>());
            }
            else if (value.ValueKind == JsonValueKind.Array)
            {
                set(value.EnumerateArray().Select(item => parse(this.ReadText(name, item)) ?? throw this.Invalid(name)).ToList());
            }
            else
            {
                throw this.Invalid(name);
            }
        }

        public void Range(string name, int minValue, int maxValue, int currentFrom, int currentTo, Action<int, int> set)
        {
            this.Object(name, () => set(0, 0), range =>
            {
                int from = currentFrom;
                int to = currentTo;
                range.Integer("from", minValue, maxValue, value => from = value);
                range.Integer("to", minValue, maxValue, value => to = value);
                set(from, from == 0 || to == 0 || from <= to ? to : throw this.Invalid(name));
            });
        }

        public void Range(string name, double minValue, double maxValue, double currentFrom, double currentTo, Action<double, double> set)
        {
            this.Object(name, () => set(0, 0), range =>
            {
                double from = currentFrom;
                double to = currentTo;
                range.Number("from", minValue, maxValue, value => from = value);
                range.Number("to", minValue, maxValue, value => to = value);
                set(from, from == 0 || to == 0 || from <= to ? to : throw this.Invalid(name));
            });
        }

        public void Object(string name, Action clear, Action<CellarFields> read)
        {
            if (!this.TryTake(name, out JsonElement value))
            {
                return;
            }

            if (value.ValueKind == JsonValueKind.Null)
            {
                clear();

                return;
            }

            CellarFields fields = this.ParseObject(name, value);
            read(fields);
            fields.RejectOthers();
        }

        public void RejectOthers()
        {
            foreach (string name in this.values.Keys)
            {
                throw new CellarRequestException(CellarErrors.UnknownParameter, string.Concat(this.prefix, name));
            }
        }

        public CellarRequestException Invalid(string name, string error = CellarErrors.InvalidParameter)
        {
            return new CellarRequestException(error, string.Concat(this.prefix, name));
        }

        private CellarFields ParseObject(string name, JsonElement value)
        {
            return value.ValueKind == JsonValueKind.Object
                ? new CellarFields(value, string.Concat(this.prefix, name, "."))
                : throw this.Invalid(name);
        }

        private string ReadText(string name, JsonElement value)
        {
            if (value.ValueKind != JsonValueKind.String)
            {
                throw this.Invalid(name);
            }

            try
            {
                return value.GetString();
            }
            catch (InvalidOperationException)
            {
                throw this.Invalid(name);
            }
        }
    }
}
