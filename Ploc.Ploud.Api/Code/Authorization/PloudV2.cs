using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class PloudV2
    {
        public const string RoutePrefix = "v2";

        public const string ReadPolicy = "PloudRead";

        public const string WritePolicy = "PloudWrite";

        public const string DenyPolicy = "PloudDeny";

        public const string CorsPolicy = "PloudV2";

        private const string DownloadUserAgent = "PLOUD";

        private static readonly TimeSpan UpstreamTimeout = TimeSpan.FromSeconds(10);

        private static readonly TimeSpan PreflightMaxAge = TimeSpan.FromMinutes(10);

        public static IServiceCollection AddPloudV2(this IServiceCollection services)
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<PloudAccessCache>();
            services.AddSingleton<IPloudAccessService, PloudAccessService>();
            services.AddSingleton<ICellarService, CellarService>();
            services.AddSingleton<DocumentDownloader>();
            services.AddSingleton<DocumentLoader>();
            services.AddSingleton<ICellarWriteService, CellarWriteService>();
            services.AddSingleton<CellarChangeNotifier>();
            services.AddSingleton<ICellarChangeNotifier>(provider => provider.GetRequiredService<CellarChangeNotifier>());
            services.AddHostedService(provider => provider.GetRequiredService<CellarChangeNotifier>());
            services.AddSingleton<ITranslationService>(new TranslationService());
            services.AddSingleton<ITelemetryInitializer, PloudV2TelemetryInitializer>();
            services.AddOptions<PloudSettings>().PostConfigure<IWebHostEnvironment>((ploudSettings, webHostEnvironment) =>
            {
                ploudSettings.Directory = Path.Combine(webHostEnvironment.ContentRootPath, Config.Folders.Data);
            });
            services.AddHttpClient(PloudAccessService.HttpClientName, client =>
            {
                client.BaseAddress = new Uri(Config.ApiUrl);
                client.Timeout = UpstreamTimeout;
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false,
                UseCookies = false
            });

            services.AddHttpClient(DocumentDownloader.HttpClientName, client =>
            {
                client.Timeout = Timeout.InfiniteTimeSpan;
                client.DefaultRequestHeaders.UserAgent.ParseAdd(DownloadUserAgent);
            }).ConfigurePrimaryHttpMessageHandler(() => DocumentDownloader.CreateHandler(DocumentDownloader.IsAllowed)).RemoveAllLoggers();

            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, PloudAccessHandler>(PloudAccessHandler.SchemeName, null);

            services.AddAuthorization(options =>
            {
                options.AddPolicy(ReadPolicy, policy => policy
                    .AddAuthenticationSchemes(PloudAccessHandler.SchemeName)
                    .RequireClaim(PloudAccessHandler.AccessClaimType, PloudAccess.Read, PloudAccess.Write));
                options.AddPolicy(WritePolicy, policy => policy
                    .AddAuthenticationSchemes(PloudAccessHandler.SchemeName)
                    .RequireClaim(PloudAccessHandler.AccessClaimType, PloudAccess.Write));
                options.AddPolicy(DenyPolicy, policy => policy
                    .AddAuthenticationSchemes(PloudAccessHandler.SchemeName)
                    .RequireAssertion(context => false));
            });

            services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
                .AllowAnyOrigin()
                .AllowAnyMethod()
                .WithHeaders(HeaderNames.Authorization, HeaderNames.ContentType, TranslationLanguage.Header)
                .WithExposedHeaders(HeaderNames.ContentDisposition)
                .SetPreflightMaxAge(PreflightMaxAge)));

            return services;
        }

        public static void UsePloudV2Errors(this IApplicationBuilder app)
        {
            app.UseWhen(IsV2, v2 =>
            {
                v2.UseExceptionHandler(errors => errors.Run(WriteErrorAsync));
                v2.UseStatusCodePages(context => WriteErrorAsync(context.HttpContext));
            });
        }

        public static void UsePloudV2Cors(this IApplicationBuilder app)
        {
            app.UseWhen(IsV2, v2 => v2.UseCors(CorsPolicy));
        }

        public static void UsePloudFeatures(this IApplicationBuilder app)
        {
            PloudFeatures features = app.ApplicationServices.GetRequiredService<PloudSettings>().Features;

            if (features.IsApiEnabled)
            {
                return;
            }

            if (features.IsWebEnabled)
            {
                app.ApplicationServices.GetRequiredService<ILogger<PloudFeatures>>()
                    .LogWarning("The web front end is disabled because it requires Ploud:Features:Api.");
            }

            app.MapWhen(IsV2, v2 => v2.Run(context =>
            {
                context.Features.Set(new ApiDisabledFeature());
                context.Response.StatusCode = StatusCodes.Status404NotFound;

                return Task.CompletedTask;
            }));
        }

        public static void SecurePloudV2(this IEndpointConventionBuilder endpoints)
        {
            endpoints.Add(endpoint =>
            {
                if (endpoint is not RouteEndpointBuilder route || !IsV2(route.RoutePattern.RawText))
                {
                    return;
                }

                if (!endpoint.Metadata.Any(metadata => metadata is PloudReadAttribute or PloudWriteAttribute or IAllowAnonymous))
                {
                    endpoint.Metadata.Add(new AuthorizeAttribute(DenyPolicy));
                }
            });
        }

        private static Task WriteErrorAsync(HttpContext context)
        {
            context.Response.Headers.CacheControl = "no-store";

            return context.Features.Get<ApiDisabledFeature>() == null
                ? context.Response.WriteAsJsonAsync(new { Status = Config.Error })
                : context.Response.WriteAsJsonAsync(new { Status = Config.Error, Error = CellarErrors.ApiDisabled });
        }

        private static bool IsV2(HttpContext context)
        {
            return context.Request.Path.StartsWithSegments(string.Concat("/", RoutePrefix));
        }

        private static bool IsV2(string pattern)
        {
            string path = pattern?.TrimStart('/');

            return string.Equals(path, RoutePrefix, StringComparison.OrdinalIgnoreCase)
                || (path != null && path.StartsWith(string.Concat(RoutePrefix, "/"), StringComparison.OrdinalIgnoreCase));
        }

        private sealed class ApiDisabledFeature
        {
        }
    }
}
