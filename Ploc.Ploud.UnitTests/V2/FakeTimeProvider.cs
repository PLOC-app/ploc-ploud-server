using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Ploc.Ploud.UnitTests.V2
{
    public sealed class FakeTimeProvider : TimeProvider
    {
        private readonly List<FakeTimer> timers = new List<FakeTimer>();
        private DateTimeOffset now = DateTimeOffset.UtcNow;

        public override DateTimeOffset GetUtcNow()
        {
            return this.now;
        }

        public override ITimer CreateTimer(TimerCallback callback, object state, TimeSpan dueTime, TimeSpan period)
        {
            FakeTimer timer = new FakeTimer(this, () => callback(state));
            timer.Change(dueTime, period);
            this.timers.Add(timer);

            return timer;
        }

        public void Advance(TimeSpan duration)
        {
            this.now += duration;

            foreach (FakeTimer timer in this.timers.Where(timer => timer.Due <= this.now).ToArray())
            {
                timer.Fire();
            }
        }

        private sealed class FakeTimer : ITimer
        {
            private readonly FakeTimeProvider timeProvider;
            private readonly Action callback;

            public FakeTimer(FakeTimeProvider timeProvider, Action callback)
            {
                this.timeProvider = timeProvider;
                this.callback = callback;
            }

            public DateTimeOffset? Due { get; private set; }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                this.Due = dueTime == Timeout.InfiniteTimeSpan ? null : this.timeProvider.now + dueTime;

                return true;
            }

            public void Fire()
            {
                this.Due = null;
                this.callback();
            }

            public void Dispose()
            {
                this.Due = null;
            }

            public ValueTask DisposeAsync()
            {
                this.Dispose();

                return ValueTask.CompletedTask;
            }
        }
    }
}
