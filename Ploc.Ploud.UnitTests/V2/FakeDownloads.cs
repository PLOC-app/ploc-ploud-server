using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    public sealed class FakeDownloads : HttpMessageHandler
    {
        public Func<HttpRequestMessage, HttpResponseMessage> Respond { get; set; }

        public bool IsStalled { get; set; }

        public TaskCompletionSource Started { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Canceled { get; } = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<string> Urls { get; } = new List<string>();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            this.Urls.Add(request.RequestUri.OriginalString);

            if (this.IsStalled)
            {
                using CancellationTokenRegistration registration = cancellationToken.Register(() => this.Canceled.TrySetResult());
                this.Started.TrySetResult();
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return this.Respond(request);
        }
    }
}
