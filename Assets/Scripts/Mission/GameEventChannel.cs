using System;
using UnityEngine;

namespace Rimbara.Mission
{
    // ScriptableObject event channel so producers and consumers stay decoupled.
    [CreateAssetMenu(menuName = "RIMBARA/Game Event Channel", fileName = "GameEventChannel")]
    public sealed class GameEventChannel : ScriptableObject
    {
        public event Action Raised;

        public void Raise() => Raised?.Invoke();
    }
}
