using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Ploc.Ploud.Library
{
    public sealed class LinuxCryptoServiceProvider : ICryptoServiceProvider
    {
        private static readonly RSAEncryptionPadding RSAEncryptionPadding = RSAEncryptionPadding.OaepSHA256;
        private static readonly object WriteGate = new object();
        private readonly string rsaFilePath;
        private RSA rsa;

        public LinuxCryptoServiceProvider(int keySize)
            : this(keySize, GetRsaFilePath())
        {
        }

        public LinuxCryptoServiceProvider(int keySize, string rsaFilePath)
        {
            this.rsaFilePath = rsaFilePath;
            this.Initialize(keySize);
        }

        private void Initialize(int keySize)
        {
            this.rsa = RSA.Create(keySize);

            if (!File.Exists(this.rsaFilePath) && this.SaveKey(false))
            {
                return;
            }

            this.rsa.FromXmlString(File.ReadAllText(this.rsaFilePath, Encoding.UTF8));
        }

        private bool SaveKey(bool replaceExisting)
        {
            lock (WriteGate)
            {
                if (!replaceExisting && File.Exists(this.rsaFilePath))
                {
                    return false;
                }

                string temporaryFilePath = this.WriteTemporaryFile();

                try
                {
                    return this.PublishKey(temporaryFilePath, replaceExisting);
                }
                finally
                {
                    File.Delete(temporaryFilePath);
                }
            }
        }

        private bool PublishKey(string temporaryFilePath, bool replaceExisting)
        {
            SqliteLockFile lockFile = new SqliteLockFile(string.Concat(this.rsaFilePath, Config.SqliteLockFileExtension));

            if (!lockFile.Lock())
            {
                throw new IOException("The encryption key file could not be locked.");
            }

            try
            {
                bool exists = File.Exists(this.rsaFilePath);

                if (exists && !replaceExisting)
                {
                    return false;
                }

                if (exists && !OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(temporaryFilePath, File.GetUnixFileMode(this.rsaFilePath));
                }

                File.Move(temporaryFilePath, this.rsaFilePath, replaceExisting);

                return true;
            }
            finally
            {
                lockFile.Unlock();
            }
        }

        private string WriteTemporaryFile()
        {
            byte[] data = Encoding.UTF8.GetBytes(this.Export());
            string temporaryFilePath = string.Concat(this.rsaFilePath, ".", Guid.NewGuid().ToString("N"), ".tmp");

            try
            {
                using (FileStream fileStream = new FileStream(temporaryFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    fileStream.Write(data, 0, data.Length);
                    fileStream.Flush(true);
                }
            }
            catch
            {
                File.Delete(temporaryFilePath);

                throw;
            }

            return temporaryFilePath;
        }

        public string Encrypt(byte[] data)
        {
            byte[] cypherText = this.rsa.Encrypt(data, RSAEncryptionPadding);
            string encryptedValue = Convert.ToBase64String(cypherText);
            
            return encryptedValue;
        }

        public byte[] Decrypt(string value)
        {
            byte[] data = Convert.FromBase64String(value);
            
            return this.rsa.Decrypt(data, RSAEncryptionPadding);
        }

        public string Export()
        {
            return this.rsa.ToXmlString(true);
        }

        public void Import(string data)
        {
            this.rsa.FromXmlString(data);

            this.SaveKey(true);
        }

        private static string GetRsaFilePath()
        {
            string assemblyLocation = typeof(ICryptoProvider).Assembly.Location;
            string appDirectory = Path.GetDirectoryName(assemblyLocation);
            string configDirectory = Path.Combine(appDirectory, "config");
            
            if (!Directory.Exists(configDirectory))
            {
                Directory.CreateDirectory(configDirectory);
            }
            
            return Path.Combine(configDirectory, "ploud.bin");
        }

        public void Dispose()
        {
            if (this.rsa != null)
            {
                this.rsa.Dispose();
                this.rsa = null;
            }
        }
    }
}
