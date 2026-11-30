using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimbara.UI
{
    public static class HudLayout
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float Margin = 0f;
        public const float Gap = 16f;

        private static readonly Dictionary<string, Action<RectTransform>> Placements = new Dictionary<string, Action<RectTransform>>
        {
            { "Volunteer card", r => TopLeft(r, new Vector2(356f, 124f), new Vector2(18f, -18f)) },
            { "Equipment card", r => BottomCenter(r, new Vector2(296f, 98f), new Vector2(0f, 14f)) },
            { "Mission strip", r => TopCenter(r, new Vector2(600f, 92f), new Vector2(0f, -160f)) },
            { "Mission card", r => TopRight(r, new Vector2(428f, 116f), new Vector2(0f, -18f)) },
            { "Restoration counters", r => TopRight(r, new Vector2(428f, 214f), new Vector2(0f, -18f)) },
            { "Next destination", r => TopCenter(r, new Vector2(480f, 148f), new Vector2(0f, -6f)) },
            { "Interaction prompt", r => BottomCenter(r, new Vector2(580f, 54f), new Vector2(0f, 124f)) },
            { "Feedback toast", r => BottomCenter(r, new Vector2(840f, 60f), new Vector2(0f, 188f)) },
            { "Arunika field map", r => BottomRight(r, new Vector2(252f, 252f)) },
            { "Arunika tactical map", r => Center(r, new Vector2(680f, 720f)) },
            { "Crosshair horizontal", r => Center(r, new Vector2(14f, 2f)) },
            { "Crosshair vertical", r => Center(r, new Vector2(2f, 14f)) },
            { "Water contact progress", r => Center(r, new Vector2(160f, 8f), new Vector2(0f, -30f)) },
            { "Main menu card", r => Center(r, new Vector2(720f, 444f), new Vector2(0f, -68f)) },
            { "Zone select card", r => Center(r, new Vector2(1140f, 740f)) },
            { "Settings card", r => Center(r, new Vector2(700f, 680f)) },
            { "Achievements card", r => Center(r, new Vector2(980f, 720f)) },
            { "Volunteer briefing", r => Center(r, new Vector2(860f, 560f)) },
            { "How to play card", r => Center(r, new Vector2(800f, 680f)) },
            { "Pause card", r => Center(r, new Vector2(540f, 540f)) },
            { "Restoration ending", r => Center(r, new Vector2(840f, 660f)) },
            { "Coordinator dialogue", r => BottomCenter(r, new Vector2(1180f, 300f), new Vector2(0f, 48f)) }
        };

        public static void Apply(Canvas canvas)
        {
            foreach (Transform node in canvas.GetComponentsInChildren<Transform>(true))
                if (node is RectTransform rect && Placements.TryGetValue(node.name, out Action<RectTransform> place))
                    place(rect);
        }

        public static void TopLeft(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(Margin, -Margin) + offset, size);

        public static void TopRight(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-Margin, -Margin) + offset, size);

        public static void TopCenter(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -Margin) + offset, size);

        public static void BottomCenter(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Margin) + offset, size);

        public static void BottomLeft(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(Margin, Margin) + offset, size);

        public static void BottomRight(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Margin, Margin) + offset, size);

        public static void Center(RectTransform r, Vector2 size, Vector2 offset = default) =>
            Place(r, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), offset, size);

        private static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = position;
            r.sizeDelta = size;
        }
    }
}
