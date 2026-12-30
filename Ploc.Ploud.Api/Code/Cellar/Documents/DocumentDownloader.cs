using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class DocumentDownloader
    {
        public const string HttpClientName = "DocumentDownload";

        private const int MaxRedirections = 5;

        private const int BufferLength = 64 * 1024;

        private const int LocalIPv6PrefixLength = 64;

        private static readonly IPNetwork PublicIPv6Network = IPNetwork.Parse("2000::/3");

        private static readonly IReadOnlyList<IPNetwork> ReservedNetworks = new[]
        {
            "0.0.0.0/8",
            "10.0.0.0/8",
            "100.64.0.0/10",
            "127.0.0.0/8",
            "169.254.0.0/16",
            "172.16.0.0/12",
            "192.0.0.0/24",
            "192.0.2.0/24",
            "192.88.99.0/24",
            "192.168.0.0/16",
            "198.18.0.0/15",
            "198.51.100.0/24",
            "203.0.113.0/24",
            "224.0.0.0/3",
            "2001::/23",
            "2001:db8::/32",
            "2002::/16",
            "3fff::/20"
        }.Select(IPNetwork.Parse).ToList();

        private readonly IHttpClientFactory httpClientFactory;

        public DocumentDownloader(IHttpClientFactory httpClientFactory)
        {
            this.httpClientFactory = httpClientFactory;
        }

        public static SocketsHttpHandler CreateHandler(Func<IPAddress, bool> isAllowed)
        {
            return new SocketsHttpHandler
            {
                ActivityHeadersPropagator = null,
                MaxAutomaticRedirections = MaxRedirections,
                UseCookies = false,
                UseProxy = false,
                ConnectCallback = (context, cancellationToken) => ConnectAsync(context.DnsEndPoint, isAllowed, cancellationToken)
            };
        }

        public static bool IsAllowed(IPAddress address)
        {
            return IsPublic(address) && !IsLocal(address, GetLocalAddresses());
        }

        public static bool IsLocal(IPAddress address, IEnumerable<IPAddress> localAddresses)
        {
            IPAddress target = Normalize(address);

            return localAddresses.Select(Normalize).Any(localAddress => localAddress.AddressFamily == target.AddressFamily
                && (localAddress.Equals(target) || (target.AddressFamily == AddressFamily.InterNetworkV6 && IsSameNetwork(localAddress, target))));
        }

        public static bool IsPublic(IPAddress address)
        {
            IPAddress target = Normalize(address);

            return (target.AddressFamily == AddressFamily.InterNetwork || PublicIPv6Network.Contains(target))
                && !ReservedNetworks.Any(network => network.Contains(target));
        }

        public async Task<(byte[] Data, string ContentType)> DownloadAsync(Uri url, DocumentQuota quota)
        {
            using (HttpClient client = this.httpClientFactory.CreateClient(HttpClientName))
            using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, quota.CancellationToken))
            {
                response.EnsureSuccessStatusCode();

                if (response.Content.Headers.ContentLength > quota.Remaining)
                {
                    throw DocumentQuota.TooLarge();
                }

                using (Stream stream = await response.Content.ReadAsStreamAsync(quota.CancellationToken))
                {
                    return (await ReadAsync(stream, quota), response.Content.Headers.ContentType?.MediaType);
                }
            }
        }

        private static IPAddress Normalize(IPAddress address)
        {
            return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        }

        private static bool IsSameNetwork(IPAddress first, IPAddress second)
        {
            return first.GetAddressBytes().AsSpan(0, LocalIPv6PrefixLength / 8).SequenceEqual(second.GetAddressBytes().AsSpan(0, LocalIPv6PrefixLength / 8));
        }

        private static IEnumerable<IPAddress> GetLocalAddresses()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .SelectMany(networkInterface => networkInterface.GetIPProperties().UnicastAddresses)
                .Select(information => information.Address);
        }

        private static async Task<byte[]> ReadAsync(Stream stream, DocumentQuota quota)
        {
            using (MemoryStream data = new MemoryStream())
            {
                byte[] buffer = new byte[BufferLength];
                int length;

                while ((length = await stream.ReadAsync(buffer, quota.CancellationToken)) > 0)
                {
                    if (data.Length + length > quota.Remaining)
                    {
                        throw DocumentQuota.TooLarge();
                    }

                    data.Write(buffer, 0, length);
                }

                return data.ToArray();
            }
        }

        private static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, Func<IPAddress, bool> isAllowed, CancellationToken cancellationToken)
        {
            IPAddress[] addresses = (await Dns.GetHostAddressesAsync(endPoint.Host, cancellationToken)).Where(isAllowed).ToArray();

            if (addresses.Length == 0)
            {
                throw new HttpRequestException(HttpRequestError.ConnectionError);
            }

            Socket socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };

            try
            {
                await socket.ConnectAsync(addresses, endPoint.Port, cancellationToken);

                return new NetworkStream(socket, true);
            }
            catch
            {
                socket.Dispose();

                throw;
            }
        }
    }
}
