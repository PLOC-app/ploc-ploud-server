using Microsoft.Extensions.Caching.Memory;
using System;
using System.Security.Cryptography;
using System.Text;

namespace Ploc.Ploud.Api
{
    public sealed class PloudAccessCache : IDisposable
    {
        public static readonly TimeSpan MaxLifetime = TimeSpan.FromMinutes(2);

        private static readonly TimeSpan RevokedLifetime = MaxLifetime * 2;

        private const string RevokedPrefix = "revoked:";

        private readonly MemoryCache memoryCache = new MemoryCache(new MemoryCacheOptions());
        private readonly TimeProvider timeProvider;

        public PloudAccessCache(TimeProvider timeProvider)
        {
            this.timeProvider = timeProvider;
        }

        public PloudAccess Get(string token)
        {
            string key = GetKey(token);

            if (this.IsRevoked(key))
            {
                return null;
            }

            if (!this.memoryCache.TryGetValue(key, out Entry entry))
            {
                return null;
            }

            return entry.ValidUntil > this.timeProvider.GetUtcNow() ? entry.Access : null;
        }

        public void Set(string token, PloudAccess access)
        {
            string key = GetKey(token);

            if (this.IsRevoked(key))
            {
                return;
            }

            DateTimeOffset now = this.timeProvider.GetUtcNow();
            TimeSpan lifetime = access.Expires - now;

            if (lifetime <= TimeSpan.Zero)
            {
                return;
            }

            if (lifetime > MaxLifetime)
            {
                lifetime = MaxLifetime;
            }

            this.memoryCache.Set(key, new Entry(access, now + lifetime), lifetime);
        }

        public void Remove(string token)
        {
            this.memoryCache.Remove(GetKey(token));
        }

        public void Revoke(string token)
        {
            string key = GetKey(token);

            this.memoryCache.Set(string.Concat(RevokedPrefix, key), this.timeProvider.GetUtcNow() + RevokedLifetime, RevokedLifetime);
            this.memoryCache.Remove(key);
        }

        public void Dispose()
        {
            this.memoryCache.Dispose();
        }

        private bool IsRevoked(string key)
        {
            return this.memoryCache.TryGetValue(string.Concat(RevokedPrefix, key), out DateTimeOffset revokedUntil)
                && revokedUntil > this.timeProvider.GetUtcNow();
        }

        private static string GetKey(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }

        private sealed record Entry(PloudAccess Access, DateTimeOffset ValidUntil);
    }
}
