using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    public sealed class FakePlocServer : IAsyncDisposable
    {
        public const string AccessPath = "/v1/authorization/ploud/access";

        public const string RenewPath = "/v1/authorization/ploud/access/renew";

        public const string RevokePath = "/v1/authorization/ploud/access/revoke";

        private readonly ConcurrentDictionary<string, (int StatusCode, string Body)> responses = new();
        private readonly ConcurrentQueue<(string Path, string Body)> calls = new();
        private IHost host;

        public event Action<string> Received;

        public Uri BaseAddress { get; private set; }

        public TimeSpan Delay { get; set; }

        public async Task StartAsync()
        {
            this.host = new HostBuilder().ConfigureWebHost(web => web
                .UseKestrel()
                .UseUrls("http://127.0.0.1:0")
                .Configure(app => app.Run(this.HandleAsync))).Build();

            await this.host.StartAsync();

            string address = this.host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses.Single();
            this.BaseAddress = new Uri(string.Concat(address, "/v1/"));
        }

        public void Respond(string path, int statusCode, string body = "{}")
        {
            this.responses[path] = (statusCode, body);
        }

        public void Accept(string access, DateTimeOffset expires, string folderName = "folder")
        {
            this.Respond(AccessPath, 200, string.Concat(
                "{\"IsAuthenticated\":true,\"FolderName\":\"", folderName, "\",\"FileName\":\"cellar.co\",\"Access\":\"", access,
                "\",\"Expires\":\"", expires.UtcDateTime.ToString("o"), "\"}"));
        }

        public int Count(string path)
        {
            return this.calls.Count(call => call.Path == path);
        }

        public string LastBody(string path)
        {
            return this.calls.Last(call => call.Path == path).Body;
        }

        public Task StopAsync()
        {
            return this.host.StopAsync();
        }

        public ValueTask DisposeAsync()
        {
            this.host.Dispose();

            return ValueTask.CompletedTask;
        }

        private async Task HandleAsync(HttpContext context)
        {
            using StreamReader reader = new StreamReader(context.Request.Body);
            this.calls.Enqueue((context.Request.Path, await reader.ReadToEndAsync()));
            this.Received?.Invoke(context.Request.Path);

            await Task.Delay(this.Delay, context.RequestAborted).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

            if (!this.responses.TryGetValue(context.Request.Path, out var response))
            {
                response = (404, "{}");
            }

            context.Response.StatusCode = response.StatusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(response.Body);
        }
    }
}
