---
name: mwm-pool
description: Use when reusing Unity prefabs with scene or persistent ownership, reset hooks, or timed returns.
---

# MWM Prefab Pool

## How to use

Add `ScopedPrefabPool` to a scene owner and inject its `Pool` into consumers. For objects that survive a Single-mode load, use a root the game explicitly preserves with `DontDestroyOnLoad`. A game with its own lifetime can construct `PrefabPool` and dispose it at teardown.

## Implementation

- Call `Rent(prefab)`, parent and configure the inactive instance, then activate it. Keep the `PrefabRental` and call `Return()` when playback, animation, or dismissal finishes.
- Put custom reset logic on a root `IPoolable` component. Use `Prewarm` for known busy prefabs and `ReturnAfter` with an `IPoolReturnScheduler` when an effect has a fixed lifetime. The optional **Tick Scheduler Returns** sample supplies one integration.

## Best practices

Capture the exact rental in late callbacks so returning an old activation cannot affect a new one. Use the main thread and choose one return path for each activation. A persistent pool's rental must also be parented under a persistent object if it needs to survive scene unload. `Reset` invalidates all rentals and permits new rents. `Dispose` permanently closes the pool.

## Verify

Exercise manual and timed return, reuse after a late callback, owner destruction, and scene change while an effect is active.

For exact dependencies and supported versions, check the installed package's README and package.json and match them to the project's manifest and lockfile.
