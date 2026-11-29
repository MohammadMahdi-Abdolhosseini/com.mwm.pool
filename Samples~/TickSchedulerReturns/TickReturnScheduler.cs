using System;
using Mwm.Tick;

namespace Mwm.Pool.Samples
{
    public sealed class TickReturnScheduler : IPoolReturnScheduler
    {
        private const double MillisecondsPerSecond = 1000d;
        private readonly TickScheduler _scheduler;

        public TickReturnScheduler() { }

        public TickReturnScheduler(TickScheduler scheduler)
        {
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        }

        public IDisposable Schedule(float delaySeconds, Action callback)
        {
            var registration = new ReturnRegistration(_scheduler, callback);
            var intervalMilliseconds = delaySeconds * MillisecondsPerSecond;
            if (_scheduler != null)
                _scheduler.Register(registration, intervalMilliseconds, stagger: false);
            else
                GameTick.Register(registration, intervalMilliseconds, stagger: false,
                    priority: intervalMilliseconds > 0 ? TickPriority.Deferrable : TickPriority.Critical);
            return registration;
        }

        private sealed class ReturnRegistration : ITickable, IDisposable
        {
            private readonly TickScheduler _scheduler;
            private Action _callback;

            public ReturnRegistration(TickScheduler scheduler, Action callback)
            {
                _scheduler = scheduler;
                _callback = callback ?? throw new ArgumentNullException(nameof(callback));
            }

            public bool IsActive => _callback != null;

            public void Tick(float deltaTime)
            {
                var callback = _callback;
                Dispose();
                callback?.Invoke();
            }

            public void Dispose()
            {
                if (_callback == null)
                    return;

                _callback = null;
                if (_scheduler != null)
                    _scheduler.Unregister(this);
                else
                    GameTick.Unregister(this);
            }
        }
    }
}
