namespace Mwm.Pool
{
    /// <summary>Resets prefab-specific state after an instance is deactivated and parked.</summary>
    public interface IPoolable
    {
        /// <summary>Resets custom state. Leave activation and parenting to the next renter.</summary>
        void OnReturn();
    }
}
