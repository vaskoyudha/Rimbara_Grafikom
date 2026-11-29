using UnityEngine;
using UnityEngine.Events;

namespace Rimbara.Mission
{
    // Subscribes a UnityEvent to a channel; wire the response in the inspector.
    public sealed class GameEventListener : MonoBehaviour
    {
        public GameEventChannel channel;
        public UnityEvent response = new UnityEvent();

        private GameEventChannel subscribedChannel;

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        /// <summary>Subscribes to <see cref="channel"/>. Safe to call more than once.</summary>
        public void Subscribe()
        {
            if (subscribedChannel != null || channel == null) return;
            subscribedChannel = channel;
            subscribedChannel.Raised += OnRaised;
        }

        /// <summary>Unsubscribes from the channel it subscribed to. Safe to call more than once.</summary>
        public void Unsubscribe()
        {
            if (subscribedChannel == null) return;
            subscribedChannel.Raised -= OnRaised;
            subscribedChannel = null;
        }

        private void OnRaised() => response?.Invoke();
    }
}
