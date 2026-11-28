using UnityEngine;

namespace Mwm.Pool
{
    /// <summary>Owns a prefab pool for the lifetime of an active scene or game object.</summary>
    [DisallowMultipleComponent]
    public sealed class ScopedPrefabPool : MonoBehaviour
    {
        private PrefabPool _pool;

        public PrefabPool Pool => _pool ??= new PrefabPool(transform);

        private void OnDestroy() => _pool?.Dispose();
    }
}
