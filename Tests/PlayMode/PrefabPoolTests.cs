using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Mwm.Pool.Tests
{
    public sealed class PrefabPoolTests
    {
        private GameObject _owner;
        private GameObject _prefab;
        private ScopedPrefabPool _scope;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject("Pool owner");
            _scope = _owner.AddComponent<ScopedPrefabPool>();
            _prefab = new GameObject("Template");
            _prefab.AddComponent<PoolProbe>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_owner);
            Object.Destroy(_prefab);
            yield return null;
        }

        [Test]
        public void RentIsInactiveAndReturnResetsTheInstanceBeforeReuse()
        {
            var initialScale = new Vector3(2, 3, 4);
            _prefab.transform.localScale = initialScale;
            var pool = _scope.Pool;
            pool.Prewarm(_prefab, 1);

            var rental = pool.Rent(_prefab);
            var instance = rental.Instance;
            var probe = instance.GetComponent<PoolProbe>();
            Assert.That(instance.activeSelf, Is.False);
            Assert.That(probe.Enables, Is.Zero);
            instance.SetActive(true);
            instance.transform.localScale = Vector3.one;
            Assert.That(probe.Enables, Is.EqualTo(1));

            Assert.That(rental.Return(), Is.True);
            Assert.That(instance.activeSelf, Is.False);
            Assert.That(probe.Returns, Is.EqualTo(1));
            var nextRental = pool.Rent(_prefab);
            Assert.That(nextRental.Instance, Is.SameAs(instance));
            Assert.That(nextRental.Instance.transform.localScale, Is.EqualTo(initialScale));
            Assert.That(rental.Return(), Is.False);
            Assert.That(nextRental.Return(), Is.True);
        }

        [Test]
        public void ScopePoolIsAvailableWhenStorageIsAttached()
        {
            PrefabPool observedPool = null;
            var listener = _owner.AddComponent<PoolProbe>();
            listener.ChildrenChanged = () =>
            {
                listener.ChildrenChanged = null;
                observedPool = _scope.Pool;
            };

            var pool = _scope.Pool;
            pool.Rent(_prefab);

            Assert.That(observedPool, Is.SameAs(pool));
        }

        [Test]
        public void ManualReturnCancelsTheTimerAndItsLateCallbackCannotReturnTheNextRental()
        {
            var scheduler = new TestScheduler();
            var pool = _scope.Pool;
            var rental = pool.Rent(_prefab);
            Assert.That(rental.ReturnAfter(1f, scheduler), Is.True);
            Assert.That(rental.ReturnAfter(1f, scheduler), Is.False);
            Assert.That(rental.Return(), Is.True);
            Assert.That(scheduler.Cancelled, Is.True);

            var nextRental = pool.Rent(_prefab);
            nextRental.Instance.SetActive(true);
            scheduler.Fire();
            Assert.That(nextRental.Instance.activeSelf, Is.True);
            Assert.That(nextRental.Return(), Is.True);
        }

        [Test]
        public void TimerReturnsItsRentalAndARepeatedCallbackIsHarmless()
        {
            var scheduler = new TestScheduler();
            var pool = _scope.Pool;
            var rental = pool.Rent(_prefab);
            rental.Instance.SetActive(true);

            Assert.That(rental.ReturnAfter(1f, scheduler), Is.True);
            scheduler.Fire();
            scheduler.Fire();

            Assert.That(rental.Instance.activeSelf, Is.False);
            Assert.That(rental.Instance.GetComponent<PoolProbe>().Returns, Is.EqualTo(1));
            Assert.That(pool.Rent(_prefab).Instance, Is.SameAs(rental.Instance));
        }

        [UnityTest]
        public IEnumerator ResetInsideReturnDoesNotReinsertTheReturningInstance()
        {
            var pool = _scope.Pool;
            var rental = pool.Rent(_prefab);
            rental.Instance.GetComponent<PoolProbe>().Returned = pool.Reset;

            Assert.That(rental.Return(), Is.True);
            yield return null;

            Assert.That(rental.Instance == null, Is.True);
            Assert.That(pool.Rent(_prefab).Instance != null, Is.True);
        }

        [UnityTest]
        public IEnumerator ResetDestroysIdleAndRentedObjectsAndLeavesThePoolUsable()
        {
            var scheduler = new TestScheduler();
            var pool = _scope.Pool;
            var active = pool.Rent(_prefab);
            var idle = pool.Rent(_prefab);
            active.Instance.transform.SetParent(_prefab.transform, false);
            active.Instance.SetActive(true);
            active.ReturnAfter(1f, scheduler);
            idle.Return();

            pool.Reset();
            Assert.That(scheduler.Cancelled, Is.True);
            Assert.That(active.Instance.activeSelf, Is.False);
            Assert.That(active.Return(), Is.False);
            yield return null;

            Assert.That(active.Instance == null, Is.True);
            Assert.That(idle.Instance == null, Is.True);
            Assert.That(pool.Rent(_prefab).Instance != null, Is.True);
        }

        [UnityTest]
        public IEnumerator SceneUnloadDisposesItsPoolIncludingRentalsParentedInAnotherScene()
        {
            var scene = SceneManager.CreateScene("Pool test scene");
            SceneManager.MoveGameObjectToScene(_owner, scene);
            var scheduler = new TestScheduler();
            var pool = _scope.Pool;
            var rental = pool.Rent(_prefab);
            rental.Instance.transform.SetParent(_prefab.transform, false);
            rental.ReturnAfter(1f, scheduler);

            yield return SceneManager.UnloadSceneAsync(scene);
            yield return null;

            Assert.That(rental.Instance == null, Is.True);
            Assert.That(scheduler.Cancelled, Is.True);
            Assert.Throws<ObjectDisposedException>(() => pool.Rent(_prefab));
        }

        [UnityTest]
        public IEnumerator PersistentOwnerKeepsItsPoolAcrossSceneUnload()
        {
            var scene = SceneManager.CreateScene("Game pool test scene");
            SceneManager.MoveGameObjectToScene(_owner, scene);
            Object.DontDestroyOnLoad(_owner);
            var pool = _scope.Pool;
            var rental = pool.Rent(_prefab);

            yield return SceneManager.UnloadSceneAsync(scene);

            Assert.That(rental.Return(), Is.True);
            Assert.That(pool.Rent(_prefab).Instance, Is.SameAs(rental.Instance));
        }

        [UnityTest]
        public IEnumerator PersistentPoolCancelsTimersForRentalsDestroyedBySceneUnload()
        {
            Object.DontDestroyOnLoad(_owner);
            var scene = SceneManager.CreateScene("Temporary rental scene");
            var sceneParent = new GameObject("Scene parent");
            SceneManager.MoveGameObjectToScene(sceneParent, scene);
            var destroyedTimer = new TestScheduler();
            var survivingTimer = new TestScheduler();
            var pool = _scope.Pool;
            var destroyed = pool.Rent(_prefab);
            destroyed.Instance.transform.SetParent(sceneParent.transform, false);
            destroyed.ReturnAfter(1f, destroyedTimer);
            pool.Rent(_prefab).ReturnAfter(1f, survivingTimer);

            yield return SceneManager.UnloadSceneAsync(scene);

            Assert.That(destroyed.Instance == null, Is.True);
            Assert.That(destroyedTimer.Cancelled, Is.True);
            Assert.That(survivingTimer.Cancelled, Is.False);
        }

        [UnityTest]
        public IEnumerator DestroyedIdleInstancesAreSkipped()
        {
            var pool = _scope.Pool;
            var rental = pool.Rent(_prefab);
            rental.Return();
            Object.Destroy(rental.Instance);
            yield return null;

            Assert.That(pool.Rent(_prefab).Instance != null, Is.True);
        }

        private sealed class TestScheduler : IPoolReturnScheduler, IDisposable
        {
            private Action _callback;
            public bool Cancelled { get; private set; }

            public IDisposable Schedule(float delaySeconds, Action callback)
            {
                _callback = callback;
                return this;
            }

            public void Fire() => _callback();

            public void Dispose() => Cancelled = true;
        }
    }
}
