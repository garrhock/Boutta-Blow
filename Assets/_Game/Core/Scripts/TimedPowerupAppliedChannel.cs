using System;
using UnityEngine;

namespace Game.Core
{
    public sealed class TimedPowerupAppliedChannel : ScriptableObject
    {
        public const string ResourceName = "TimedPowerupApplied";

        public event Action<TimedPowerupKind, float> Raised;

        public void Raise(TimedPowerupKind kind, float expiresAt) => Raised?.Invoke(kind, expiresAt);
    }
}
