# Changelog

## [0.1.0]

- Added scene and game ownership for prefab rent, return, prewarm, reset, and teardown.
- Added per-rental handles, default Unity component reset, and an `IPoolable` hook for prefab-specific state.
- Added cancellable timed return via an injected scheduler and an optional Tick Scheduler sample.
