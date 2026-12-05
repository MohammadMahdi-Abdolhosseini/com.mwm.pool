# MWM Prefab Pool

Install `package.json` from disk in Unity Package Manager. Consumer assembly definitions reference `Mwm.Pool`. The package targets Unity 6000.0 and later.

## Own a pool at scene or game scope

For a scene pool, add `ScopedPrefabPool` to an active scene object and pass its `Pool` to consumers from the scene bootstrap. Destroying the owner, including during scene unload, disposes the pool and destroys every instance it owns.

For a game pool, use the same component on a root GameObject that your game bootstrap marks with `DontDestroyOnLoad`. Destroy that owner at game shutdown. This keeps audio and other game-lifetime consumers independent of scene loads, including additive loads.

Both scopes expose the same API. A game that owns its own lifetime can also construct `new PrefabPool(ownerTransform)` and call `Dispose()` at teardown.

## Rent, configure, and return

```csharp
using Mwm.Pool;
using UnityEngine;

static PrefabRental ShowEffect(PrefabPool pool, GameObject effectPrefab, Vector3 worldPosition)
{
    var rental = pool.Rent(effectPrefab);
    rental.Instance.transform.position = worldPosition;
    rental.Instance.SetActive(true);
    return rental;
}
```

Keep the `PrefabRental` for that activation. Call `rental.Return()` on completion. For a coroutine or completion callback, capture that rental locally so a late callback can only return the instance it originally received. Work with the instance only while you hold its current rental.

- Rent creates an instance when the prefab has no idle instances. Use `Prewarm(prefab, count)` to prepare a known number of idle instances.
- Rent yields an inactive object under the scope owner. You can reparent it before activation, for example under a Canvas. Keep a rental under a persistent parent if it must survive a scene unload. If a scene unload destroys a rental, its pool drops that rental and cancels its timer.
- Return deactivates the instance, reparents it to inactive storage, and restores its prefab root transform, including RectTransform settings. It clears root Rigidbody velocity and child particle systems and trails. Root components implementing `IPoolable` then reset any extra state, such as tweens, audio settings, or event handlers.
- `Reset()` cancels pending timers and destroys idle and rented instances. You can rent again after `Reset()`. `Dispose()` permanently closes the pool. Both invalidate existing rentals immediately. Unity completes destruction at the end of the frame.

Use the pool and its scheduler on the Unity main thread. `OnReturn` can run for a rental that was returned before activation.

## Timed return

Call `rental.ReturnAfter(lifetimeSeconds, returnScheduler)` after activation. The pool accepts one pending timer per rental and cancels it on manual return, reset, or disposal.

Install `com.mwm.tick` 0.3.0 and import **Tick Scheduler Returns** to use GameTick or a scene-local scheduler. The game can also implement `IPoolReturnScheduler` using its own main-thread scheduling. [Tick Scheduler Returns sample](Samples~/TickSchedulerReturns/README.md)

## Adopt in a Unity project

1. Replace `GenericPoolManager.Instance.Get(prefab)` with `scenePool.Rent(prefab)` for UI and effects. Replace `Get(prefab, false)` with a rent from the game pool for audio. Keep existing positioning, parenting, and activation logic.
2. Pass the rental to audio completion coroutines, UI dismissal logic, and particle completion callbacks. Replace `Return(gameObject)` with `rental.Return()`. Move any prefab-specific reset logic to `Mwm.Pool.IPoolable`.
3. For prefabs with legacy `AutoReturnToPool`, copy their serialized `lifeTime` to the game's effect or spawner configuration and schedule a return when the rental is activated. Remove the legacy component from migrated prefabs to avoid running both timers.
4. Update all script references and Inspector wiring in each consuming project before removing the legacy manager and scripts. The package ships with its own MonoScript GUIDs.

## Verification

On Windows, ten pool Play Mode tests and three imported sample integration tests passed in Unity 6000.4.11f1. The runtime and sample also compiled against Unity 6000.0.25f1 assemblies. Player builds remain unverified.

## Adoption guide

Capture the `PrefabRental` for each activation in completion callbacks. This keeps late callbacks from returning a newer activation of the same instance.

See the [package skill](.agents/skills/mwm-pool/SKILL.md) for implementation, migration, and verification guidance.
