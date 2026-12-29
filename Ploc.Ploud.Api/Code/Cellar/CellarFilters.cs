using Ploc.Ploud.Library;
using System;

namespace Ploc.Ploud.Api
{
    public static class CellarFilters
    {
        public static Func<string, CellarCondition> Identifier(string column)
        {
            return value => CellarCondition.Equal(column, value);
        }

        public static Func<string, CellarCondition> Related<T>(string column, string relatedColumn) where T : IPloudObject
        {
            return value => CellarCondition.Related<T>(column, CellarCondition.Equal(relatedColumn, value));
        }

        public static Func<string, CellarCondition> Positive(string column)
        {
            return value => value switch
            {
                "true" => CellarCondition.Positive(column, true),
                "false" => CellarCondition.Positive(column, false),
                _ => null
            };
        }
    }
}
