---
name: mwm-pool
description: Use when using com.mwm.pool for Unity prefab reuse, scene or persistent ownership, or timed returns.
---

# MWM pool

## Implementations

Inject `ScopedPrefabPool.Pool`, rent the prefab, configure the instance while inactive, then activate it. Keep the `PrefabRental` and return by handle. Use `ReturnAfter` with the Tick sample or the game's scheduler.

## Best practices

Map each legacy `GenericPoolManager` use to scene or persistent ownership. Preserve callback behavior when replacing `AutoReturnToPool`. Use owner-wide reset only when the caller intends to clear the entire scope.

## Verify the integration

Run pool Play Mode tests and confirm a late callback cannot return a newer rental.

## Use cases

Reuse short-lived effects with timed returns. Scope rented objects to a scene and reclaim them when it unloads.

For complete setup and dependency details, read README.md and package.json from the installed package or its matching Git tag. Check the project manifest and lockfile for the revision actually in use.
