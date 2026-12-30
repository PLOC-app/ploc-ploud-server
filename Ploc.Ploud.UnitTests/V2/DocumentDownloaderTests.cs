using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ploc.Ploud.Api;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    [TestClass]
    public class DocumentDownloaderTests
    {
        [TestMethod]
        [DataRow("8.8.8.8", true)]
        [DataRow("172.32.0.1", true)]
        [DataRow("100.128.0.1", true)]
        [DataRow("2a00:1450:4007:80e::200e", true)]
        [DataRow("::ffff:8.8.8.8", true)]
        [DataRow("0.0.0.0", false)]
        [DataRow("10.1.2.3", false)]
        [DataRow("100.64.0.1", false)]
        [DataRow("127.0.0.1", false)]
        [DataRow("169.254.169.254", false)]
        [DataRow("172.16.0.1", false)]
        [DataRow("172.31.255.255", false)]
        [DataRow("192.168.1.10", false)]
        [DataRow("198.18.0.1", false)]
        [DataRow("224.0.0.1", false)]
        [DataRow("255.255.255.255", false)]
        [DataRow("::", false)]
        [DataRow("::1", false)]
        [DataRow("::ffff:192.168.1.10", false)]
        [DataRow("::ffff:127.0.0.1", false)]
        [DataRow("64:ff9b::c0a8:10a", false)]
        [DataRow("fd00::1", false)]
        [DataRow("fe80::1", false)]
        [DataRow("ff02::1", false)]
        [DataRow("2001::1", false)]
        [DataRow("2001:db8::1", false)]
        [DataRow("2002:c0a8:10a::1", false)]
        public void OnlyPublicAddressesAreAllowed(string address, bool isPublic)
        {
            Assert.AreEqual(isPublic, DocumentDownloader.IsPublic(IPAddress.Parse(address)));
        }

        [TestMethod]
        [DataRow("2a01:e0a:1:2::1", "2a01:e0a:1:2:3:4:5:6", true)]
        [DataRow("2a01:e0a:1:2::1", "2a01:e0a:1:2::1", true)]
        [DataRow("2a01:e0a:1:3::1", "2a01:e0a:1:2::1", false)]
        [DataRow("8.8.8.8", "8.8.8.8", true)]
        [DataRow("::ffff:8.8.8.8", "8.8.8.8", true)]
        [DataRow("8.8.8.9", "8.8.8.8", false)]
        [DataRow("8.8.8.8", "2a01:e0a:1:2::1", false)]
        public void AddressesOfTheServerNetworkAreLocal(string address, string localAddress, bool isLocal)
        {
            Assert.AreEqual(isLocal, DocumentDownloader.IsLocal(IPAddress.Parse(address), new[] { IPAddress.Loopback, IPAddress.Parse(localAddress) }));
        }

        [TestMethod]
        public void InterfacesOfTheServerAreRefused()
        {
            IPAddress[] addresses = NetworkInterface.GetAllNetworkInterfaces()
                .SelectMany(networkInterface => networkInterface.GetIPProperties().UnicastAddresses)
                .Select(information => information.Address)
                .ToArray();

            Assert.AreNotEqual(0, addresses.Length);
            Assert.IsFalse(addresses.Any(DocumentDownloader.IsAllowed));
            Assert.IsTrue(DocumentDownloader.IsAllowed(IPAddress.Parse("8.8.8.8")));
        }

        [TestMethod]
        [DataRow(5, true)]
        [DataRow(6, false)]
        public async Task RedirectionsAreLimited(int count, bool isSuccess)
        {
            int calls = 0;
            using IHost server = await StartAsync(context =>
            {
                if (calls++ < count)
                {
                    context.Response.Redirect("/");
                }

                return Task.CompletedTask;
            });
            using HttpClient client = new HttpClient(DocumentDownloader.CreateHandler(_ => true));
            using HttpResponseMessage response = await client.GetAsync(GetAddress(server));

            Assert.AreEqual(isSuccess, response.IsSuccessStatusCode);
            Assert.AreEqual(6, calls);
        }

        [TestMethod]
        public async Task RedirectionsAreCheckedToo()
        {
            int calls = 0;
            using IHost target = await StartAsync(context =>
            {
                calls++;

                return context.Response.WriteAsync("secret");
            });
            using IHost source = await StartAsync(context =>
            {
                context.Response.Redirect(GetAddress(target));

                return Task.CompletedTask;
            });
            int connections = 0;
            using HttpClient open = new HttpClient(DocumentDownloader.CreateHandler(_ => true));
            using HttpClient guarded = new HttpClient(DocumentDownloader.CreateHandler(_ => connections++ == 0));

            Assert.AreEqual("secret", await open.GetStringAsync(GetAddress(source)));
            Assert.AreEqual(1, calls);
            await Assert.ThrowsExceptionAsync<HttpRequestException>(() => guarded.GetStringAsync(GetAddress(source)));
            Assert.AreEqual(1, calls);
            Assert.AreEqual(2, connections);
        }

        [TestMethod]
        public async Task RefusedConnectionsFail()
        {
            using IHost server = await StartAsync(_ => Task.CompletedTask);
            string address = GetAddress(server);
            await server.StopAsync();
            using HttpClient client = new HttpClient(DocumentDownloader.CreateHandler(_ => true));

            await Assert.ThrowsExceptionAsync<HttpRequestException>(() => client.GetStringAsync(address));
        }

        public static async Task<IHost> StartAsync(RequestDelegate handle)
        {
            IHost host = new HostBuilder().ConfigureWebHost(web => web
                .UseKestrel()
                .UseUrls("http://127.0.0.1:0")
                .Configure(app => app.Run(handle))).Build();
            await host.StartAsync();

            return host;
        }

        public static string GetAddress(IHost host)
        {
            return host.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>().Addresses.Single();
        }
    }
}
