# com.mwm.pool

## Use in a game

Add `ScopedPrefabPool` and inject its `Pool`. In game code rent a prefab, configure it before activating `rental.Instance`, and call `rental.Return()` on completion. Use `ReturnAfter` with the optional Tick sample or a game scheduler. Use separate scene and persistent owners when lifetimes differ. See [README.md](README.md) and [package.json](package.json) for installation and dependencies.

## Current game implementations

Both projects still use `GenericPoolManager` and `AutoReturnToPool`. Cobal's `ParticleManager` obtains and returns instances through the singleton, and Deck-Fleet ships the same legacy pooling interface.

Source review of the Deck-Fleet checkout (Unity 6000.4.11f1) and the Cobal checkout (Unity 6000.0.25f1). Neither game lists this package in its UPM manifest or lockfile. Runtime behavior in those projects was not exercised.

## Functional gaps and adoption work

The new pool has owner-wide `Reset` and `Dispose` but lacks the legacy per-prefab `ClearPool` and `PrintStats`. Replace the legacy `clearOnLoad` choice with scope ownership and object-based returns with rental handles.

## Verify changes

Run the Play Mode suite and exercise scene unload, persistent instances, and an old delayed return after the same prefab is rented again.
