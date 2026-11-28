using UnityEngine;

namespace Mwm.Pool
{
    /// <summary>A handle to one use of a pooled instance.</summary>
    public readonly struct PrefabRental
    {
        private readonly PrefabPool _pool;
        private readonly long _id;

        internal PrefabRental(PrefabPool pool, long id, GameObject instance)
        {
            _pool = pool;
            _id = id;
            Instance = instance;
        }

        public GameObject Instance { get; }

        /// <summary>Returns this rental once. A default, expired, or already returned handle yields false.</summary>
        public bool Return() => _pool?.Return(_id) ?? false;

        /// <summary>Schedules return for this rental. A rental can have one pending timer.</summary>
        public bool ReturnAfter(float delaySeconds, IPoolReturnScheduler scheduler) =>
            _pool?.ReturnAfter(_id, delaySeconds, scheduler) ?? false;
    }
}
