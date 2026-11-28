# Tick Scheduler Returns

Install `com.mwm.tick` 0.1.2 and import this sample through Unity Package Manager. Reference `Mwm.Pool.TickSample` from the game bootstrap assembly. A bootstrap that uses `FixedTickDriver` also references `Mwm.Tick.Unity`.

Create one adapter from the driver that owns the scope's clock and pass it to the same consumer that already holds a `PrefabRental`.

```csharp
IPoolReturnScheduler returnScheduler = new TickReturnScheduler(tickDriver.Scheduler);
var rental = ShowEffect(pool, effectPrefab, worldPosition);
rental.ReturnAfter(lifetimeSeconds, returnScheduler);
```

`IPoolReturnScheduler` lives in `Mwm.Pool`. `TickReturnScheduler` lives in `Mwm.Pool.Samples`. To use a game-owned scheduler, pass that implementation to the same `ReturnAfter` call. For manual-only use, call `rental.Return()` when the effect finishes.

The driver advances scaled simulation time. Positive delays become eligible on the first fixed step at or past their deadline, subject to the driver's interval callback cap. Zero seconds schedules return on the next fixed step. A disabled driver pauses pending timers. Use a scene driver for scene effects and a persistent driver for game-lifetime effects.
