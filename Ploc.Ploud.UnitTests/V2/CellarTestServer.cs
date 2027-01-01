using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Ploc.Ploud.Api;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    public sealed class CellarTestServer : IAsyncDisposable, ILoggerProvider, ILogger
    {
        private readonly FakePlocServer ploc = new FakePlocServer();
        private IHost host;
        private HttpClient client;

        public FakePlocServer Ploc
        {
            get
            {
                return this.ploc;
            }
        }

        public string Directory { get; } = Path.Combine(Path.GetTempPath(), string.Concat("ploud-v2-cellar-", Guid.NewGuid()));

        public Uri BaseAddress
        {
            get
            {
                return this.client.BaseAddress;
            }
        }

        public ConcurrentQueue<string> Messages { get; } = new ConcurrentQueue<string>();

        public IServiceProvider Services
        {
            get
            {
                return this.host.Services;
            }
        }

        public async Task StartAsync(string configuredDirectory = null, ITranslationService translations = null, IDictionary<string, string> settings = null, TimeProvider timeProvider = null, HttpMessageHandler downloads = null, bool isListening = false)
        {
            System.IO.Directory.CreateDirectory(this.Directory);
            await this.ploc.StartAsync();

            this.host = Program.CreateHostBuilder(Array.Empty<string>())
                .UseContentRoot(this.Directory)
                .ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string>
                {
                    ["Ploud:PublicKey"] = Guid.NewGuid().ToString(),
                    ["Ploud:Directory"] = configuredDirectory,
                    ["Logging:LogLevel:Default"] = "Information",
                    ["Logging:LogLevel:Microsoft"] = "Warning"
                }).AddInMemoryCollection(settings ?? new Dictionary<string, string>()))
                .ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddProvider(this);
                })
                .ConfigureWebHost(web => (isListening ? web.UseUrls("http://127.0.0.1:0") : web.UseTestServer()).ConfigureServices(services =>
                {
                    services.AddHttpClient(PloudAccessService.HttpClientName, http => http.BaseAddress = this.ploc.BaseAddress);

                    if (downloads != null)
                    {
                        services.AddHttpClient(DocumentDownloader.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => downloads);
                    }

                    if (translations != null)
                    {
                        services.AddSingleton(translations);
                    }

                    if (timeProvider != null)
                    {
                        services.AddSingleton(timeProvider);
                    }
                }))
                .Build();

            await this.host.StartAsync();
            this.client = isListening ? new HttpClient() : this.host.GetTestClient();
            this.client.BaseAddress = isListening
                ? new Uri(this.host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses.Single())
                : new Uri("https://localhost/");
        }

        public int CountAccessCalls()
        {
            return this.ploc.Count(FakePlocServer.AccessPath);
        }

        public string GetCellarDirectory(string account)
        {
            return Path.Combine(this.Directory, "data", account);
        }

        public string GetCellarPath(string account)
        {
            string directory = this.GetCellarDirectory(account);
            System.IO.Directory.CreateDirectory(directory);

            return Path.Combine(directory, "cellar.co");
        }

        public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string account, string access = PloudAccess.Read, string acceptLanguage = null, IDictionary<string, string> headers = null, HttpContent content = null, CancellationToken cancellationToken = default)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, path) { Content = content };

            if (account != null)
            {
                this.ploc.Accept(access, DateTimeOffset.UtcNow.AddHours(1), account);
                request.Headers.TryAddWithoutValidation("Authorization", string.Concat("Bearer fake-", account, "-", access));
            }

            if (acceptLanguage != null)
            {
                request.Headers.TryAddWithoutValidation("Accept-Language", acceptLanguage);
            }

            foreach (KeyValuePair<string, string> header in headers ?? new Dictionary<string, string>())
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            return await this.client.SendAsync(request, cancellationToken);
        }

        public Task StopAsync()
        {
            return this.host.StopAsync();
        }

        public ILogger CreateLogger(string categoryName)
        {
            return this;
        }

        public IDisposable BeginScope<TState>(TState state)
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            this.Messages.Enqueue(string.Concat(formatter(state, exception), exception));
        }

        public void Dispose()
        {
        }

        public async ValueTask DisposeAsync()
        {
            this.client.Dispose();
            await this.host.StopAsync();
            this.host.Dispose();
            await this.ploc.DisposeAsync();
            System.IO.Directory.Delete(this.Directory, true);
        }
    }
}
