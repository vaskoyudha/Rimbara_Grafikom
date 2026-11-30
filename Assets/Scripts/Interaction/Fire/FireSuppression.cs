using System;

namespace Rimbara.Interaction
{
    public sealed class FireSuppression
    {
        public float RequiredSeconds { get; }
        public float ContactSeconds { get; private set; }
        public float Fraction => Math.Min(1f, ContactSeconds / RequiredSeconds);
        public bool IsOut => ContactSeconds >= RequiredSeconds;

        public FireSuppression(float requiredSeconds)
        {
            if (!IsPositiveFinite(requiredSeconds)) throw new ArgumentOutOfRangeException(nameof(requiredSeconds));
            RequiredSeconds = requiredSeconds;
        }

        public bool ApplyWater(float dt)
        {
            if (!IsPositiveFinite(dt) || IsOut) return false;

            ContactSeconds = Math.Min(RequiredSeconds, ContactSeconds + dt);
            return IsOut;
        }

        private static bool IsPositiveFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
        }
    }
}
