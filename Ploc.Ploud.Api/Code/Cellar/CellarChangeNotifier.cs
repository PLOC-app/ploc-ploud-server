using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.Api
{
    public sealed class CellarChangeNotifier : ICellarChangeNotifier, IHostedService
    {
        public static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(5);

        public static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(30);

        private readonly object gate = new object();
        private readonly Dictionary<string, PendingNotification> notifications = new Dictionary<string, PendingNotification>(StringComparer.OrdinalIgnoreCase);
        private readonly IPloudAccessService ploudAccessService;
        private readonly TimeProvider timeProvider;
        private readonly ILogger<CellarChangeNotifier> logger;

        public CellarChangeNotifier(IPloudAccessService ploudAccessService, TimeProvider timeProvider, ILogger<CellarChangeNotifier> logger)
        {
            this.ploudAccessService = ploudAccessService;
            this.timeProvider = timeProvider;
            this.logger = logger;
        }

        public void Notify(SyncSettings cellar, string token)
        {
            string key = cellar.PloudFilePath;
            DateTimeOffset now = this.timeProvider.GetUtcNow();

            lock (this.gate)
            {
                if (!this.notifications.TryGetValue(key, out PendingNotification notification))
                {
                    notification = new PendingNotification(now + MaxDelay);
                    notification.Timer = this.timeProvider.CreateTimer(_ => this.OnElapsed(key, notification), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                    this.notifications[key] = notification;
                }

                TimeSpan remaining = notification.Limit - now;
                TimeSpan delay = remaining < QuietPeriod ? remaining : QuietPeriod;
                notification.Token = token;
                notification.Timer.Change(delay > TimeSpan.Zero ? delay : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
            }
        }

        public Task FlushAsync(SyncSettings cellar)
        {
            PendingNotification notification;

            lock (this.gate)
            {
                if (!this.notifications.Remove(cellar.PloudFilePath, out notification))
                {
                    return Task.CompletedTask;
                }
            }

            return this.SendAsync(notification);
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            PendingNotification[] pendingNotifications;

            lock (this.gate)
            {
                pendingNotifications = this.notifications.Values.ToArray();
                this.notifications.Clear();
            }

            return Task.WhenAll(pendingNotifications.Select(this.SendAsync)).WaitAsync(cancellationToken);
        }

        private void OnElapsed(string key, PendingNotification notification)
        {
            lock (this.gate)
            {
                if (this.notifications.GetValueOrDefault(key) != notification)
                {
                    return;
                }

                this.notifications.Remove(key);
            }

            _ = this.SendAsync(notification);
        }

        private async Task SendAsync(PendingNotification notification)
        {
            notification.Timer.Dispose();

            try
            {
                PloudAccessStatus status = await this.ploudAccessService.NotifyCellarChangedAsync(notification.Token);

                if (status != PloudAccessStatus.Ok)
                {
                    this.logger.LogWarning("CellarChange.Send(), Status = {Status}", status);
                }
            }
            catch (Exception exception)
            {
                this.logger.LogError("CellarChange.Send(), Error = {Error}", exception.GetType().Name);
            }
        }

        private sealed class PendingNotification
        {
            public PendingNotification(DateTimeOffset limit)
            {
                this.Limit = limit;
            }

            public DateTimeOffset Limit { get; }

            public string Token { get; set; }

            public ITimer Timer { get; set; }
        }
    }
}
