using System;
using UnityEngine;

namespace Game.Core
{
    public sealed class ExtraTimeCollectedChannel : ScriptableObject
    {
        public const string ResourceName = "ExtraTimeCollected";

        public event Action Raised;

        public static ExtraTimeCollectedChannel Load() =>
            Resources.Load<ExtraTimeCollectedChannel>(ResourceName);

        public void Raise() => Raised?.Invoke();
    }
}
