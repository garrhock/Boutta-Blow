using System;
using UnityEngine;

namespace Game.Core
{
    public sealed class GameStateRequestChannel : ScriptableObject
    {
        public event Action Raised;

        public void Raise() => Raised?.Invoke();
    }
}
