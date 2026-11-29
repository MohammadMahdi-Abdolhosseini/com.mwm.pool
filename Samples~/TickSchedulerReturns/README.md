# Tick Scheduler Returns

Install `com.mwm.tick` 0.3.0 and import this sample through Unity Package Manager. Reference `Mwm.Pool.TickSample` from the game bootstrap assembly. The sample uses the automatically started game-wide scheduler by default.

Create one adapter and pass it to the consumer that holds a `PrefabRental`.

```csharp
IPoolReturnScheduler returnScheduler = new TickReturnScheduler();
var rental = ShowEffect(pool, effectPrefab, worldPosition);
rental.ReturnAfter(lifetimeSeconds, returnScheduler);
```

`IPoolReturnScheduler` lives in `Mwm.Pool`. `TickReturnScheduler` lives in `Mwm.Pool.Samples`. To use a game-owned scheduler, pass that implementation to the same `ReturnAfter` call. For manual-only use, call `rental.Return()` when the effect finishes.

The driver advances scaled simulation time. Positive delays become eligible on the first fixed step at or past their deadline, subject to the frame budget and interval callback cap. Zero seconds schedules return on the next fixed step. For a scene-local clock, reference `Mwm.Tick.Unity` from the bootstrap assembly and use `new TickReturnScheduler(tickDriver.Scheduler)`. Disabling that driver pauses pending timers.
