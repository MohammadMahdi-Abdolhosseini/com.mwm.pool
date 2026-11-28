using System;
using UnityEngine;

namespace Mwm.Pool.Tests
{
    public sealed class PoolProbe : MonoBehaviour, IPoolable
    {
        public int Enables { get; private set; }
        public int Returns { get; private set; }
        public Action Returned { get; set; }
        public Action ChildrenChanged { get; set; }

        private void OnEnable() => Enables++;

        private void OnTransformChildrenChanged() => ChildrenChanged?.Invoke();

        public void OnReturn()
        {
            Returns++;
            Returned?.Invoke();
        }
    }
}
