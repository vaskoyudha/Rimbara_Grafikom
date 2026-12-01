using System.Collections.Generic;
using System.Linq;
using Rimbara.UI;
using UnityEngine;

namespace Rimbara.Editor
{
    /// <summary>
    /// Authoring map from the authored card names to their card style. This
    /// lives in the editor so the runtime theme no longer looks anything up by
    /// name; each card carries a TagPermukaanHud instead.
    /// </summary>
    public static class KatalogKartuHud
    {
        public static readonly Dictionary<string, PermukaanHud> Cards = new Dictionary<string, PermukaanHud>
        {
            { "Volunteer card", PermukaanHud.Window },
            { "Equipment card", PermukaanHud.Window },
            { "Mission strip", PermukaanHud.Inset },
            { "Restoration counters", PermukaanHud.Window },
            { "Interaction prompt", PermukaanHud.Tooltip },
            { "Feedback toast", PermukaanHud.Tooltip },
            { "Arunika field map", PermukaanHud.Map },
            { "Main menu card", PermukaanHud.Window },
            { "Zone select card", PermukaanHud.Window },
            { "Settings card", PermukaanHud.Window },
            { "Achievements card", PermukaanHud.Window },
            { "Volunteer briefing", PermukaanHud.Window },
            { "How to play card", PermukaanHud.Window },
            { "Pause card", PermukaanHud.Window },
            { "Restoration ending", PermukaanHud.Window },
            { "Coordinator dialogue", PermukaanHud.Window },
            { "Dialogue portrait frame", PermukaanHud.Inset },
            { "Coordinator nameplate 2D", PermukaanHud.Inset }
        };

        public static int Tag(Canvas canvas)
        {
            if (canvas == null) return 0;
            int tagged = 0;
            var byName = canvas.GetComponentsInChildren<Transform>(true)
                .GroupBy(t => t.name)
                .ToDictionary(g => g.Key, g => g.ToList());
            foreach (var pair in Cards)
            {
                if (!byName.TryGetValue(pair.Key, out var matches)) continue;
                foreach (Transform match in matches)
                {
                    var tag = match.GetComponent<TagPermukaanHud>();
                    if (tag == null) tag = match.gameObject.AddComponent<TagPermukaanHud>();
                    tag.surface = pair.Value;
                    tagged++;
                }
            }
            return tagged;
        }
    }
}
