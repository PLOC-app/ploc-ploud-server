using Microsoft.AspNetCore.Http;
using System;
using System.Threading;

namespace Ploc.Ploud.Api
{
    public sealed class DocumentQuota : IDisposable
    {
        public const int MaxLength = 20 * 1024 * 1024;

        public static readonly TimeSpan DownloadTimeout = TimeSpan.FromSeconds(30);

        private readonly CancellationTokenSource timeout;
        private readonly CancellationTokenSource cancellation;

        public DocumentQuota(TimeProvider timeProvider, CancellationToken cancellationToken)
        {
            this.RequestCancellationToken = cancellationToken;
            this.timeout = new CancellationTokenSource(DownloadTimeout, timeProvider);
            this.cancellation = CancellationTokenSource.CreateLinkedTokenSource(this.timeout.Token, cancellationToken);
        }

        public int Remaining { get; private set; } = MaxLength;

        public CancellationToken RequestCancellationToken { get; }

        public CancellationToken CancellationToken
        {
            get
            {
                return this.cancellation.Token;
            }
        }

        public void Use(int length)
        {
            this.Remaining = length <= this.Remaining ? this.Remaining - length : throw TooLarge();
        }

        public void Dispose()
        {
            this.cancellation.Dispose();
            this.timeout.Dispose();
        }

        public static CellarException TooLarge()
        {
            return new CellarException(StatusCodes.Status413PayloadTooLarge, CellarErrors.DocumentTooLarge);
        }
    }
}
