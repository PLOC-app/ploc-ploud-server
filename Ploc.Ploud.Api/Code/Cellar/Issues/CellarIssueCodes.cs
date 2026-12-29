using System.Collections.Generic;

namespace Ploc.Ploud.Api
{
    public static class CellarIssueCodes
    {
        public const string InvalidStock = "invalid-stock";

        public const string StockMismatch = "stock-mismatch";

        public const string UnsupportedInventoryMode = "unsupported-inventory-mode";

        public const string BrokenReference = "broken-reference";

        public const string MissingParent = "missing-parent";

        public const string EmptyOrder = "empty-order";

        public const string MissingName = "missing-name";

        public const string MissingRegion = "missing-region";

        public const string MissingCountry = "missing-country";

        public const string PlaceMismatch = "place-mismatch";

        public const string MissingImage = "missing-image";

        public const string EmptyImage = "empty-image";

        public const string InvalidImage = "invalid-image";

        public const string EmptyDocument = "empty-document";

        public const string DuplicatePosition = "duplicate-position";

        public const string OutsideRack = "outside-rack";

        public const string UnreadableObject = "unreadable-object";

        public const string DeletedObject = "deleted-object";

        public const string AmbiguousIdentifier = "ambiguous-identifier";

        public const string InvalidValue = "invalid-value";

        public const string ReversedPeriod = "reversed-period";

        public const string FutureTimestamp = "future-timestamp";

        public const string Unused = "unused";

        public const string Error = "error";

        public const string Warning = "warning";

        public const string Info = "info";

        public static IReadOnlyList<string> Severities { get; } = new[] { Error, Warning, Info };

        public static IReadOnlyDictionary<string, string> SeverityByCode { get; } = new Dictionary<string, string>
        {
            [InvalidStock] = Error,
            [StockMismatch] = Warning,
            [UnsupportedInventoryMode] = Info,
            [BrokenReference] = Error,
            [MissingParent] = Warning,
            [EmptyOrder] = Info,
            [MissingName] = Warning,
            [MissingRegion] = Warning,
            [MissingCountry] = Warning,
            [PlaceMismatch] = Warning,
            [MissingImage] = Error,
            [EmptyImage] = Error,
            [InvalidImage] = Warning,
            [EmptyDocument] = Warning,
            [DuplicatePosition] = Warning,
            [OutsideRack] = Warning,
            [UnreadableObject] = Error,
            [DeletedObject] = Error,
            [AmbiguousIdentifier] = Warning,
            [InvalidValue] = Warning,
            [ReversedPeriod] = Warning,
            [FutureTimestamp] = Warning,
            [Unused] = Info
        };
    }
}
