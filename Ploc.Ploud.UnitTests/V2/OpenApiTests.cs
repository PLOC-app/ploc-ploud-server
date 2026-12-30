using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using Ploc.Ploud.Api.Controllers.V2;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class OpenApiTests
    {
        private const string Account = "account";

        private const string CellarPath = "/v2/cellar/";

        private const string JsonContentType = "application/json";

        private static readonly string[] GroupParameters = { StatsParameters.GroupBy, StatsParameters.Sort, StatsParameters.Limit };

        private static readonly IReadOnlyDictionary<string, StatsSource> Stats = new Dictionary<string, StatsSource>
        {
            ["wines"] = WineStats.Source,
            ["orders"] = OrderStats.Source,
            ["racks"] = RackStats.Source,
            ["tasting-notes"] = TastingNotesStats.Source
        };

        private static readonly IReadOnlyDictionary<string, string> Identifiers = new Dictionary<string, string>
        {
            ["r1"] = "rack-a"
        };

        private static readonly IReadOnlyList<ICellarResource> Resources = typeof(ICellarResource).Assembly.GetTypes()
            .Where(type => typeof(ICellarResource).IsAssignableFrom(type) && !type.IsAbstract)
            .Select(type => (ICellarResource)Activator.CreateInstance(type))
            .ToList();

        private static ReadResult result;

        public static IEnumerable<object[]> ResourceNames
        {
            get
            {
                return Resources.Select(resource => new object[] { resource.Name });
            }
        }

        public static IEnumerable<object[]> StatsNames
        {
            get
            {
                return Stats.Keys.Select(name => new object[] { name });
            }
        }

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            OpenApiReaderSettings settings = new OpenApiReaderSettings();
            settings.AddYamlReader();
            result = OpenApiDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "openapi-v2.yaml")), "yaml", settings);
        }

        [TestMethod]
        public void DocumentIsValid()
        {
            Assert.AreEqual(string.Empty, string.Join(Environment.NewLine, result.Diagnostic.Errors));
            Assert.AreEqual(string.Empty, string.Join(Environment.NewLine, result.Diagnostic.Warnings));
        }

        [TestMethod]
        public void RoutesMatchTheControllers()
        {
            IEnumerable<string> documented = result.Document.Paths.SelectMany(path => path.Value.Operations.Keys.Select(method => string.Concat(method.Method, " ", path.Key)));

            AssertSame(GetRoutes(), documented);
        }

        [TestMethod]
        [DynamicData(nameof(ResourceNames))]
        public void ListParametersMatchTheResource(string name)
        {
            ICellarResource resource = Resources.Single(resource => resource.Name == name);
            List<string> expected = new List<string> { CellarRequest.PageParameter, CellarRequest.PageSizeParameter };
            expected.AddRange(resource.Filters.Keys);

            if (resource.SearchColumns.Count > 0)
            {
                expected.Add("q");
            }

            if (resource.Includes.Count > 0)
            {
                expected.Add("include");
            }

            if (resource.Stats != null)
            {
                expected.AddRange(resource.Stats.Axes.Select(axis => axis.Name));
                expected.AddRange(resource.Stats.Parameters.Except(GroupParameters));
            }

            if (resource.HasTastingNotes(resource.Includes))
            {
                expected.Add(TranslationLanguage.Parameter);
            }

            AssertSame(expected.Distinct(), GetQuery(string.Concat(CellarPath, name)).Keys);
        }

        [TestMethod]
        [DynamicData(nameof(StatsNames))]
        public void StatsParametersMatchTheSource(string name)
        {
            StatsSource source = Stats[name];
            IReadOnlyDictionary<string, IOpenApiParameter> parameters = GetQuery(string.Concat(CellarPath, "stats/", name));
            IEnumerable<string> axes = source.Axes.Select(axis => axis.Name);

            AssertSame(source.Parameters.Concat(axes), parameters.Keys);
            AssertSame(axes, GetValues(parameters[StatsParameters.GroupBy].Schema.Items));
            AssertSame(source.Measures.Where(measure => measure.IsSortable).Select(measure => measure.Name), GetValues(parameters[StatsParameters.Sort].Schema));
        }

        [TestMethod]
        public void ErrorsAndIssuesMatchTheCode()
        {
            IEnumerable<string> errors = typeof(CellarErrors).GetFields().Select(field => (string)field.GetValue(null)).Append("translations_not_found");

            AssertSame(errors, GetValues(result.Document.Components.Schemas["Error"].Properties["error"]));
            AssertSame(CellarIssueCodes.SeverityByCode.Keys, GetValues(result.Document.Components.Schemas["IssueCode"]));
            AssertSame(CellarIssueCodes.Severities, GetValues(result.Document.Components.Schemas["IssueSeverity"]));
            AssertSame(Resources.Select(resource => resource.SingularName), GetValues(result.Document.Components.Schemas["ObjectType"]));
            AssertSame(Resources.Select(resource => resource.SingularName).Append(CellarIssueFinder.GlobalParameterType), GetValues(result.Document.Components.Schemas["IssueObjectType"]));
        }

        [TestMethod]
        [DynamicData(nameof(ResourceNames))]
        public async Task FieldsMatchTheServer(string name)
        {
            await using CellarTestServer server = new CellarTestServer();
            await server.StartAsync();
            string path = server.GetCellarPath(Account);
            string template = string.Concat(path, ".template");
            CellarFixture.Create(template);
            File.Copy(template, path);

            string singularName = Resources.Single(resource => resource.Name == name).SingularName;
            string listPath = string.Concat(CellarPath, name);
            string objectPath = string.Concat(listPath, "/{id}");
            OpenApiMediaType creation = GetBody(listPath, HttpMethod.Post);
            JsonObject example = Localize(creation.Example);
            JsonObject created = await SendAsync(server, HttpMethod.Post, listPath, example, HttpStatusCode.Created);
            JsonObject saved = created["saved"].AsArray().First(item => item["type"].GetValue<string>() == singularName)["data"].AsObject();
            string savedPath = string.Concat(listPath, "/", saved["id"].GetValue<string>());
            JsonObject detail = await SendAsync(server, HttpMethod.Get, savedPath, null, HttpStatusCode.OK);
            IReadOnlyList<string> properties = GetProperties(((OpenApiMediaType)result.Document.Paths[objectPath].Operations[HttpMethod.Get].Responses["200"].Content[JsonContentType]).Schema).ToList();

            AssertSame(properties, detail.Select(property => property.Key));

            if (result.Document.Paths[objectPath].Operations.ContainsKey(HttpMethod.Patch))
            {
                OpenApiMediaType update = GetBody(objectPath, HttpMethod.Patch);

                if (update.Example != null)
                {
                    JsonObject body = Localize(update.Example);
                    body["timestamp"] = detail["timestamp"].DeepClone();
                    await SendAsync(server, HttpMethod.Patch, savedPath, body, HttpStatusCode.OK);
                }

                await AssertFieldsAsync(update.Schema, properties, async field =>
                {
                    JsonObject current = await SendAsync(server, HttpMethod.Get, savedPath, null, HttpStatusCode.OK);

                    return await SendAsync(server, HttpMethod.Patch, savedPath, new JsonObject { ["timestamp"] = current["timestamp"].DeepClone(), [field] = null });
                });
            }

            await AssertFieldsAsync(creation.Schema, properties, field =>
            {
                File.Copy(template, path, true);
                JsonObject body = example.DeepClone().AsObject();
                body[field] = null;

                return SendAsync(server, HttpMethod.Post, listPath, body);
            });
        }

        [TestMethod]
        public async Task TemplateExampleIsAccepted()
        {
            await using CellarTestServer server = new CellarTestServer();
            await server.StartAsync();
            CellarFixture.Create(server.GetCellarPath(Account));
            string path = string.Concat(CellarPath, "tasting-note-templates");

            await SendAsync(server, HttpMethod.Post, path, Localize(GetBody(path, HttpMethod.Post).Example), HttpStatusCode.Created);
        }

        private static IEnumerable<string> GetRoutes()
        {
            foreach (Type controller in typeof(V2ControllerBase).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(V2ControllerBase))))
            {
                string prefix = controller.GetCustomAttribute<RouteAttribute>().Template;

                foreach (HttpMethodAttribute route in controller.GetMethods().SelectMany(method => method.GetCustomAttributes<HttpMethodAttribute>()))
                {
                    string path = route.Template == null ? string.Concat("/", prefix) : string.Concat("/", prefix, "/", route.Template);
                    string method = route.HttpMethods.Single();
                    IEnumerable<string> types = path.Contains("/stats/") ? Stats.Keys : Resources.Select(resource => resource.Name);

                    foreach (string type in path.Contains("{type}") ? types : new[] { string.Empty })
                    {
                        if (method != "PATCH" || type != "documents")
                        {
                            yield return string.Concat(method, " ", path.Replace("{type}", type));
                        }
                    }
                }
            }
        }

        private static IReadOnlyDictionary<string, IOpenApiParameter> GetQuery(string path)
        {
            return result.Document.Paths[path].Operations[HttpMethod.Get].Parameters
                .Where(parameter => parameter.In == ParameterLocation.Query)
                .ToDictionary(parameter => parameter.Name);
        }

        private static IEnumerable<string> GetValues(IOpenApiSchema schema)
        {
            return schema.Enum.Select(value => value.GetValue<string>());
        }

        private static IEnumerable<string> GetProperties(IOpenApiSchema schema)
        {
            return (schema.Properties?.Keys ?? Enumerable.Empty<string>())
                .Concat((schema.AllOf ?? Array.Empty<IOpenApiSchema>()).SelectMany(GetProperties))
                .Distinct();
        }

        private static OpenApiMediaType GetBody(string path, HttpMethod method)
        {
            return (OpenApiMediaType)result.Document.Paths[path].Operations[method].RequestBody.Content[JsonContentType];
        }

        private static JsonObject Localize(JsonNode example)
        {
            string json = example.ToJsonString();

            foreach (KeyValuePair<string, string> identifier in Identifiers)
            {
                json = json.Replace(string.Concat("\"", identifier.Key, "\""), string.Concat("\"", identifier.Value, "\""));
            }

            return JsonNode.Parse(json).AsObject();
        }

        private static async Task AssertFieldsAsync(IOpenApiSchema schema, IEnumerable<string> properties, Func<string, Task<JsonObject>> sendAsync)
        {
            IReadOnlyList<string> documented = GetProperties(schema).Where(field => field != "timestamp").ToList();

            foreach (string field in documented.Union(properties).Where(field => field != "timestamp"))
            {
                JsonObject response = await sendAsync(field);
                string message = string.Concat(field, " ", response.ToJsonString());

                if (documented.Contains(field))
                {
                    Assert.AreNotEqual(CellarErrors.UnknownParameter, response["error"]?.GetValue<string>(), message);
                }
                else
                {
                    Assert.AreEqual(field, response["parameter"]?.GetValue<string>(), message);
                }
            }
        }

        private static async Task<JsonObject> SendAsync(CellarTestServer server, HttpMethod method, string path, JsonObject body, HttpStatusCode? expectedStatus = null)
        {
            using StringContent content = body == null ? null : new StringContent(body.ToJsonString(), Encoding.UTF8, MediaTypeHeaderValue.Parse(JsonContentType));
            using HttpResponseMessage response = await server.SendAsync(method, path, Account, PloudAccess.Write, content: content);
            string json = await response.Content.ReadAsStringAsync();

            if (expectedStatus != null)
            {
                Assert.AreEqual(expectedStatus, response.StatusCode, json);
            }

            return JsonNode.Parse(json).AsObject();
        }

        private static void AssertSame(IEnumerable<string> expected, IEnumerable<string> actual)
        {
            Assert.AreEqual(string.Join(Environment.NewLine, expected.Order(StringComparer.Ordinal)), string.Join(Environment.NewLine, actual.Order(StringComparer.Ordinal)));
        }
    }
}
