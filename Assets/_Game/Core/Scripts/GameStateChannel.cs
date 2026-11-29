using System;
using UnityEngine;

namespace Game.Core
{
    public sealed class GameStateChannel : ScriptableObject
    {
        public event Action<GameState> Raised;

        internal void Raise(GameState state) => Raised?.Invoke(state);
    }
}
