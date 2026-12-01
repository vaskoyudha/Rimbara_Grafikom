using NUnit.Framework;
using Rimbara.UI;
using UnityEngine;

namespace Rimbara.Tests
{
    public sealed class TataLetakHudTests
    {
        private static RectTransform NewRect()
        {
            var go = new GameObject("t", typeof(RectTransform));
            return go.GetComponent<RectTransform>();
        }

        [Test]
        public void TopLeftUsesTopLeftAnchorsAndMargin()
        {
            RectTransform rect = NewRect();
            TataLetakHud.TopLeft(rect, new Vector2(480f, 196f));
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(rect.pivot, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(TataLetakHud.Margin, -TataLetakHud.Margin)));
            Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(480f, 196f)));
            Object.DestroyImmediate(rect.gameObject);
        }

        [Test]
        public void BottomRightUsesBottomRightAnchors()
        {
            RectTransform rect = NewRect();
            TataLetakHud.BottomRight(rect, new Vector2(200f, 230f));
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(rect.pivot, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(-TataLetakHud.Margin, TataLetakHud.Margin)));
            Object.DestroyImmediate(rect.gameObject);
        }

        [Test]
        public void VolunteerCardIsTopLeft()
        {
            var go = new GameObject("Volunteer card", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            TataLetakHud.TopLeft(rect, new Vector2(484f, 250f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(TataLetakHud.Margin, -TataLetakHud.Margin)));
            Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(484f, 250f)));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void MissionStripSitsBelowTheWaypoint()
        {
            var go = new GameObject("Mission strip", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            TataLetakHud.TopCenter(rect, new Vector2(600f, 92f), new Vector2(0f, -160f));
            Assert.That(rect.anchoredPosition, Is.EqualTo(new Vector2(0f, -160f)));
            Assert.That(rect.sizeDelta, Is.EqualTo(new Vector2(600f, 92f)));
            Object.DestroyImmediate(go);
        }
    }
}
