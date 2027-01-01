using System;

namespace Ploc.Ploud.Library
{
    public sealed class CellarCondition
    {
        private CellarCondition(CellarConditionType type, string column)
        {
            this.Type = type;
            this.Column = column;
        }

        public CellarConditionType Type { get; }

        public string Column { get; }

        public object Value { get; private init; }

        public Type RelatedType { get; private init; }

        public CellarCondition RelatedCondition { get; private init; }

        public static CellarCondition Equal(string column, object value)
        {
            return new CellarCondition(CellarConditionType.Equal, column) { Value = value };
        }

        public static CellarCondition Positive(string column, bool isPositive)
        {
            return new CellarCondition(isPositive ? CellarConditionType.Positive : CellarConditionType.NotPositive, column);
        }

        public static CellarCondition Related<T>(string column, CellarCondition condition) where T : IPloudObject
        {
            return new CellarCondition(CellarConditionType.Related, column)
            {
                RelatedType = typeof(T),
                RelatedCondition = condition
            };
        }
    }
}
