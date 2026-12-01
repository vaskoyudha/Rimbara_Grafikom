using TMPro;
using UnityEngine;

namespace Rimbara.World
{
    /// <summary>
    /// Sizes a dark 9-sliced capsule behind a world-space label. The capsule is
    /// baked once into Marker.prefab, so every authored marker instance gets the
    /// same compact world-tier plate without per-instance scene edits.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class WorldLabelBacking : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private float horizontalPadding = 0.45f;
        [SerializeField] private float plateHeight = 0.62f;
        [SerializeField] private float depthOffset = 0.02f;

        private SpriteRenderer plate;

        private void Awake()
        {
            plate = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (label == null) return;
            if (plate == null) plate = GetComponent<SpriteRenderer>();
            if (plate == null) return;

            label.ForceMeshUpdate();
            float width = label.preferredWidth;
            if (width <= 0.01f) width = Mathf.Max(1.2f, label.text.Length * 0.18f);
            width = Mathf.Max(0.8f, width + horizontalPadding);

            plate.drawMode = SpriteDrawMode.Sliced;
            plate.size = new Vector2(width, plateHeight);
            transform.localPosition = new Vector3(0f, 0f, depthOffset);
        }
    }
}
