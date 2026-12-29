using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Ploc.Ploud.Api
{
    public sealed class CellarIssueRequest
    {
        private const string CodeParameter = "code";

        private const string TypeParameter = "type";

        private const string SeverityParameter = "severity";

        private int page = 1;
        private int pageSize = CellarRequest.DefaultPageSize;
        private IReadOnlySet<string> codes;
        private IReadOnlySet<string> types;
        private IReadOnlySet<string> severities;

        private CellarIssueRequest()
        {
        }

        public static CellarIssueRequest Parse(IQueryCollection query)
        {
            CellarIssueRequest request = new CellarIssueRequest();

            foreach (string name in query.Keys)
            {
                request.Read(name, query[name].Count == 1 ? query[name][0] : null);
            }

            return request;
        }

        public CellarPageModel GetPage(IEnumerable<CellarIssueModel> issues)
        {
            List<CellarIssueModel> matches = issues
                .Where(this.IsMatch)
                .OrderBy(issue => CellarIssueCodes.Severities.TakeWhile(severity => severity != issue.Severity).Count())
                .ThenBy(issue => issue.Code, StringComparer.Ordinal)
                .ThenBy(issue => issue.Object.Type, StringComparer.Ordinal)
                .ThenBy(issue => issue.Object.Name == null)
                .ThenBy(issue => issue.Object.Name, CellarSearch.Comparer)
                .ThenBy(issue => issue.Object.Id, StringComparer.Ordinal)
                .ToList();
            long offset = (this.page - 1L) * this.pageSize;
            IReadOnlyList<object> items = offset >= matches.Count ? Array.Empty<object>() : matches.Skip((int)offset).Take(this.pageSize).ToList<object>();

            return new CellarPageModel(items, this.page, this.pageSize, matches.Count, (matches.Count + this.pageSize - 1) / this.pageSize);
        }

        private bool IsMatch(CellarIssueModel issue)
        {
            return this.codes?.Contains(issue.Code) != false
                && this.types?.Contains(issue.Object.Type) != false
                && this.severities?.Contains(issue.Severity) != false;
        }

        private void Read(string name, string value)
        {
            switch (name)
            {
                case CellarRequest.PageParameter:
                    this.page = CellarRequest.ParseNumber(name, value, int.MaxValue);
                    break;
                case CellarRequest.PageSizeParameter:
                    this.pageSize = CellarRequest.ParseNumber(name, value, CellarRequest.MaxPageSize);
                    break;
                case CodeParameter:
                    this.codes = ParseValues(name, value, CellarIssueCodes.SeverityByCode.ContainsKey);
                    break;
                case TypeParameter:
                    this.types = ParseValues(name, value, type => type == CellarIssueFinder.GlobalParameterType || CellarResources.IsSingularName(type));
                    break;
                case SeverityParameter:
                    this.severities = ParseValues(name, value, CellarIssueCodes.Severities.Contains);
                    break;
                default:
                    throw new CellarRequestException(CellarErrors.UnknownParameter, name);
            }
        }

        private static IReadOnlySet<string> ParseValues(string name, string value, Func<string, bool> isKnown)
        {
            string[] values = (value ?? string.Empty).Split(CellarValues.ListSeparator);

            return values.All(isKnown) ? values.ToHashSet(StringComparer.Ordinal) : throw new CellarRequestException(CellarErrors.InvalidParameter, name);
        }
    }
}
