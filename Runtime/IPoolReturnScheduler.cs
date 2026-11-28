using System;

namespace Mwm.Pool
{
    /// <summary>Schedules cancellable one-shot work on the Unity main thread.</summary>
    public interface IPoolReturnScheduler
    {
        /// <summary>
        /// Schedules the callback for a later update. The returned handle cancels the callback
        /// and must support disposal during callback dispatch, without throwing.
        /// </summary>
        IDisposable Schedule(float delaySeconds, Action callback);
    }
}
