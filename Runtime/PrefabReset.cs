using UnityEngine;

namespace Mwm.Pool
{
    internal static class PrefabReset
    {
        public static void Apply(GameObject instance, GameObject prefab)
        {
            var target = instance.transform;
            var source = prefab.transform;
            if (target is RectTransform rect && source is RectTransform prefabRect)
            {
                rect.anchorMin = prefabRect.anchorMin;
                rect.anchorMax = prefabRect.anchorMax;
                rect.pivot = prefabRect.pivot;
                rect.sizeDelta = prefabRect.sizeDelta;
                rect.anchoredPosition3D = prefabRect.anchoredPosition3D;
            }
            else
            {
                target.localPosition = source.localPosition;
            }

            target.localRotation = source.localRotation;
            target.localScale = source.localScale;

            if (instance.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            foreach (var particles in instance.GetComponentsInChildren<ParticleSystem>(true))
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);

            foreach (var trail in instance.GetComponentsInChildren<TrailRenderer>(true))
                trail.Clear();

            foreach (var poolable in instance.GetComponents<IPoolable>())
                poolable.OnReturn();
        }
    }
}
