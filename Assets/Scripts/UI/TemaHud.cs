using TMPro;
using UnityEngine;

namespace Rimbara.UI
{
    public enum PermukaanHud { Window, Parchment, Popup, Tooltip, Inset, Card, Map }

    public enum IsianHud { Restoration, Water }

    /// <summary>Visual weight of an action: one primary per screen.</summary>
    public enum PeranTombolHud { Primary, Secondary, Destructive }

    /// <summary>
    /// Runtime-safe HUD styling helpers. Authoring/builders live in the
    /// editor-only <c>Rimbara.Editor.PembangunTemaHud</c>.
    /// </summary>
    public static class TemaHud
    {
        /// <summary>Green tint for the new-game plate; keeps the shared gilded border.</summary>
        public static readonly Color StartButtonTint = new Color(0.60f, 1f, 0.60f, 1f);

        public static void ApplyReadableShadow(TMP_Text text, float outlineWidth = 0.25f)
        {
            if (text == null) return;
            Shader fullSdf = Shader.Find("TextMeshPro/Distance Field");
            Material mat = text.fontMaterial;
            if (mat == null) return;
            if (fullSdf != null && mat.shader != fullSdf) mat.shader = fullSdf;
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color32(10, 6, 3, 255));
            mat.EnableKeyword("UNDERLAY_ON");
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.95f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.9f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.9f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.45f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
        }
    }
}
