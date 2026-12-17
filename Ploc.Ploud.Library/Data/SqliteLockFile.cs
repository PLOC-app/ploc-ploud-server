using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Library
{
    public class SqliteLockFile
    {
        private readonly object gate = new object();
        private FileStream stream;
        private int depth;

        public SqliteLockFile(string lockFilePath)
        {
            this.LockFilePath = lockFilePath;
        }

        public string LockFilePath { get; private set; }

        public static TimeSpan DefaultTimeout
        {
            get
            {
                return TimeSpan.FromMilliseconds(Config.Data.MaxRetries * Config.Data.RetryDelay);
            }
        }

        public bool Lock()
        {
            return this.Lock(DefaultTimeout);
        }

        public bool Lock(TimeSpan timeout)
        {
            DateTime limit = DateTime.UtcNow + timeout;

            while (!this.TryLock(out bool unreachable))
            {
                if (unreachable || DateTime.UtcNow >= limit)
                {
                    return false;
                }

                Thread.Sleep(Config.Data.RetryDelay);
            }

            return true;
        }

        public async Task<bool> LockAsync(TimeSpan timeout)
        {
            DateTime limit = DateTime.UtcNow + timeout;

            while (!this.TryLock(out bool unreachable))
            {
                if (unreachable || DateTime.UtcNow >= limit)
                {
                    return false;
                }

                await Task.Delay(Config.Data.RetryDelay);
            }

            return true;
        }

        public void Unlock()
        {
            lock (this.gate)
            {
                if (this.depth == 0)
                {
                    return;
                }

                if (--this.depth > 0)
                {
                    return;
                }

                this.stream.Dispose();
                this.stream = null;
            }
        }

        private bool TryLock(out bool unreachable)
        {
            unreachable = false;

            lock (this.gate)
            {
                if (this.depth > 0)
                {
                    this.depth++;

                    return true;
                }

                try
                {
                    FileStream fileStream = new FileStream(this.LockFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);

                    this.WriteOwner(fileStream);
                    this.stream = fileStream;
                    this.depth = 1;

                    return true;
                }
                catch (DirectoryNotFoundException)
                {
                    unreachable = true;

                    return false;
                }
                catch (IOException)
                {
                    return false;
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
            }
        }

        private void WriteOwner(FileStream fileStream)
        {
            try
            {
                byte[] owner = System.Text.Encoding.UTF8.GetBytes(string.Format("{0};{1:o}", Environment.ProcessId, DateTime.UtcNow));
                fileStream.SetLength(0);
                fileStream.Write(owner, 0, owner.Length);
                fileStream.Flush();
            }
            catch (Exception)
            {
            }
        }
    }
}
