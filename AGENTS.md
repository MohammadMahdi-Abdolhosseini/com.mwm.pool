# com.mwm.pool

## Use in a game

Add `ScopedPrefabPool` and inject its `Pool`. In game code rent a prefab, configure it before activating `rental.Instance`, and call `rental.Return()` on completion. Use `ReturnAfter` with the optional Tick sample or a game scheduler. Use separate scene and persistent owners when lifetimes differ. See [README.md](README.md) and [package.json](package.json) for installation and dependencies.

## Functional gaps and adoption work

The new pool has owner-wide `Reset` and `Dispose` but lacks the legacy per-prefab `ClearPool` and `PrintStats`. Replace the legacy `clearOnLoad` choice with scope ownership and object-based returns with rental handles.

## Verify changes

Run the Play Mode suite and exercise scene unload, persistent instances, and an old delayed return after the same prefab is rented again.
