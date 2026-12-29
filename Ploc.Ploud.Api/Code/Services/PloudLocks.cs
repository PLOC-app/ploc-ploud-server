using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public static class PloudLocks
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        public static async Task<IDisposable> AcquireAsync(string ploudFilePath, TimeSpan timeout)
        {
            SemaphoreSlim ploudLock = Locks.GetOrAdd(Path.GetFullPath(ploudFilePath), _ => new SemaphoreSlim(1, 1));

            return await ploudLock.WaitAsync(timeout) ? new PloudLock(ploudLock) : null;
        }

        private sealed class PloudLock : IDisposable
        {
            private readonly SemaphoreSlim semaphore;

            public PloudLock(SemaphoreSlim semaphore)
            {
                this.semaphore = semaphore;
            }

            public void Dispose()
            {
                this.semaphore.Release();
            }
        }
    }
}
