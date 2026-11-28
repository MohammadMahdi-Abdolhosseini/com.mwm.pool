using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Mwm.Pool
{
    /// <summary>Owns prefab instances, including rentals reparented by consumers.</summary>
    public sealed class PrefabPool : IDisposable
    {
        private readonly Transform _owner;
        private readonly Dictionary<GameObject, Queue<GameObject>> _available = new();
        private readonly Dictionary<long, Rental> _rented = new();
        private Transform _storage;
        private long _nextRentalId;
        private long _resetVersion;
        private bool _resetting;
        private bool _disposed;

        public PrefabPool(Transform owner)
        {
            if (!owner)
                throw new ArgumentNullException(nameof(owner));

            _owner = owner;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        /// <summary>Returns an inactive rental so the caller can configure it before activation.</summary>
        public PrefabRental Rent(GameObject prefab)
        {
            var bucket = GetBucket(prefab);
            GameObject instance = null;
            while (!instance && bucket.Count > 0)
                instance = bucket.Dequeue();
            if (!instance)
                instance = CreateInstance(prefab);

            var id = ++_nextRentalId;
            _rented.Add(id, new Rental(prefab, instance));
            instance.transform.SetParent(_owner, false);
            if (!_rented.ContainsKey(id))
                throw new InvalidOperationException("The pool was reset while renting an instance.");

            return new PrefabRental(this, id, instance);
        }

        /// <summary>Ensures at least count live, idle instances are available.</summary>
        public void Prewarm(GameObject prefab, int count)
        {
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count));

            var bucket = GetBucket(prefab);
            int existing = bucket.Count;
            for (int index = 0; index < existing; index++)
            {
                var instance = bucket.Dequeue();
                if (instance)
                    bucket.Enqueue(instance);
            }

            while (bucket.Count < count)
                bucket.Enqueue(CreateInstance(prefab));
        }

        internal bool Return(long id)
        {
            if (_resetting || !_rented.Remove(id, out var rental))
                return false;

            var instance = rental.Instance;
            long version = _resetVersion;
            bool stored = false;
            try
            {
                rental.Timer?.Dispose();
                if (!instance)
                    return false;

                instance.SetActive(false);
                if (!CanStore(rental, version))
                    return true;

                instance.transform.SetParent(_storage, false);
                if (!CanStore(rental, version))
                    return true;

                PrefabReset.Apply(instance, rental.Prefab);
                if (!CanStore(rental, version) || instance.transform.parent != _storage)
                    return true;

                _available[rental.Prefab].Enqueue(instance);
                stored = true;
                return true;
            }
            finally
            {
                if (!stored)
                    DestroyInstance(instance);
            }
        }

        internal bool ReturnAfter(long id, float delaySeconds, IPoolReturnScheduler scheduler)
        {
            if (_resetting || !_rented.TryGetValue(id, out var rental) || !rental.Instance || rental.Timer != null)
                return false;
            if (scheduler == null)
                throw new ArgumentNullException(nameof(scheduler));
            if (float.IsNaN(delaySeconds) || float.IsInfinity(delaySeconds) || delaySeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(delaySeconds));

            var timer = scheduler.Schedule(delaySeconds, () => Return(id))
                ?? throw new InvalidOperationException("The scheduler must return a cancellation handle.");
            if (!_rented.TryGetValue(id, out rental) || rental.Timer != null)
            {
                timer.Dispose();
                return false;
            }

            rental.Timer = timer;
            _rented[id] = rental;
            return true;
        }

        /// <summary>Invalidates rentals and destroys all instances. The pool can be used again.</summary>
        public void Reset()
        {
            if (!_disposed)
                ReleaseInstances();
        }

        /// <summary>Invalidates rentals and permanently closes the pool.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            ReleaseInstances();
        }

        private void OnSceneUnloaded(Scene scene)
        {
            if (_disposed || _resetting)
                return;
            if (!_owner)
            {
                Dispose();
                return;
            }

            List<long> destroyed = null;
            foreach (var pair in _rented)
            {
                if (!pair.Value.Instance)
                    (destroyed ??= new List<long>()).Add(pair.Key);
            }

            if (destroyed == null)
                return;

            foreach (long id in destroyed)
                Return(id);
        }

        private void ReleaseInstances()
        {
            if (_resetting)
                return;

            _resetting = true;
            _resetVersion++;
            try
            {
                foreach (var rental in _rented.Values)
                {
                    rental.Timer?.Dispose();
                    DestroyInstance(rental.Instance);
                }

                foreach (var bucket in _available.Values)
                {
                    foreach (var instance in bucket)
                        DestroyInstance(instance);
                }
            }
            finally
            {
                _rented.Clear();
                _available.Clear();
                _resetting = false;

                if (_disposed && _storage)
                    Object.Destroy(_storage.gameObject);
            }
        }

        private bool CanStore(Rental rental, long version) =>
            version == _resetVersion && _storage && rental.Instance && !rental.Instance.activeSelf && rental.Prefab;

        private Queue<GameObject> GetBucket(GameObject prefab)
        {
            EnsureUsable();
            if (!prefab)
                throw new ArgumentNullException(nameof(prefab));

            if (!_storage)
            {
                // Attaching storage can invoke the owner's hierarchy callbacks.
                var storage = new GameObject("Inactive Prefabs");
                storage.SetActive(false);
                _storage = storage.transform;
                _storage.SetParent(_owner, false);
                EnsureUsable();
            }

            if (!_available.TryGetValue(prefab, out var bucket))
            {
                bucket = new Queue<GameObject>();
                _available.Add(prefab, bucket);
            }

            return bucket;
        }

        private void EnsureUsable()
        {
            if (_disposed || !_owner)
                throw new ObjectDisposedException(nameof(PrefabPool));
            if (_resetting)
                throw new InvalidOperationException("The pool is resetting.");
        }

        private GameObject CreateInstance(GameObject prefab)
        {
            var instance = Object.Instantiate(prefab, _storage, false);
            instance.SetActive(false);
            return instance;
        }

        private static void DestroyInstance(GameObject instance)
        {
            if (!instance)
                return;

            instance.SetActive(false);
            Object.Destroy(instance);
        }

        private struct Rental
        {
            public Rental(GameObject prefab, GameObject instance)
            {
                Prefab = prefab;
                Instance = instance;
                Timer = null;
            }

            public GameObject Prefab { get; }
            public GameObject Instance { get; }
            public IDisposable Timer { get; set; }
        }
    }
}
