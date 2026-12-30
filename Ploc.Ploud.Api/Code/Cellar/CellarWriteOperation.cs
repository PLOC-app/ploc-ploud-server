using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Ploc.Ploud.Api
{
    public sealed record CellarWriteOperation(CellarWriteAction Action, ICellarResource Resource, string Identifier, long? Timestamp, CellarFields Fields)
    {
        public const int MaxOperations = 200;

        public const string IdentifierField = "id";

        public const string TimestampField = "timestamp";

        private const string OperationsField = "operations";

        private const string ActionField = "action";

        private const string TypeField = "type";

        private const string DataField = "data";

        public DocumentFile File { get; init; }

        public DocumentContent Content { get; init; }

        public static IReadOnlyList<CellarWriteOperation> ParseBatch(JsonElement body)
        {
            CellarFields fields = CellarFields.Parse(body);
            bool isPresent = fields.TryTake(OperationsField, out JsonElement operations);
            fields.RejectOthers();

            if (!isPresent || operations.ValueKind != JsonValueKind.Array || operations.GetArrayLength() is 0 or > MaxOperations)
            {
                throw fields.Invalid(OperationsField);
            }

            return operations.EnumerateArray().Select(ParseOperation).ToList();
        }

        private static CellarWriteOperation ParseOperation(JsonElement element, int index)
        {
            try
            {
                CellarFields fields = CellarFields.Parse(element);
                CellarWriteAction action = ParseAction(fields);
                ICellarResource resource = CellarResources.GetSingular(fields.TakeText(TypeField) ?? throw fields.Invalid(TypeField));
                string identifier = fields.TakeText(IdentifierField);
                long? timestamp = action == CellarWriteAction.Create ? null : fields.TakeTimestamp(TimestampField);
                CellarFields data = action == CellarWriteAction.Delete ? null : fields.TakeObject(DataField) ?? throw fields.Invalid(DataField);
                fields.RejectOthers();

                return new CellarWriteOperation(action, resource, identifier, timestamp, data);
            }
            catch (CellarException exception)
            {
                exception.Operation = index;

                throw;
            }
        }

        private static CellarWriteAction ParseAction(CellarFields fields)
        {
            return fields.TakeText(ActionField) switch
            {
                "create" => CellarWriteAction.Create,
                "update" => CellarWriteAction.Update,
                "delete" => CellarWriteAction.Delete,
                _ => throw fields.Invalid(ActionField)
            };
        }
    }
}
