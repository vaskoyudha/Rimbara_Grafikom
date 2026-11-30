using System.Collections.Generic;
using System.Linq;
using Rimbara.UI;
using UnityEngine;

namespace Rimbara.Editor
{
    /// <summary>
    /// Authoring map from the authored card names to their card style. This
    /// lives in the editor so the runtime theme no longer looks anything up by
    /// name; each card carries a HudSurfaceTag instead.
    /// </summary>
    public static class HudCardCatalog
    {
        public static readonly Dictionary<string, HudSurface> Cards = new Dictionary<string, HudSurface>
        {
            { "Volunteer card", HudSurface.Window },
            { "Equipment card", HudSurface.Window },
            { "Mission strip", HudSurface.Inset },
            { "Mission card", HudSurface.Window },
            { "Welcome card", HudSurface.Window },
            { "Restoration counters", HudSurface.Window },
            { "Interaction prompt", HudSurface.Tooltip },
            { "Feedback toast", HudSurface.Tooltip },
            { "Arunika field map", HudSurface.Window },
            { "Main menu card", HudSurface.Window },
            { "Zone select card", HudSurface.Window },
            { "Settings card", HudSurface.Window },
            { "Achievements card", HudSurface.Window },
            { "Volunteer briefing", HudSurface.Window },
            { "How to play card", HudSurface.Window },
            { "Pause card", HudSurface.Window },
            { "Restoration ending", HudSurface.Window },
            { "Coordinator dialogue", HudSurface.Window },
            { "Dialogue portrait frame", HudSurface.Inset },
            { "Coordinator nameplate 2D", HudSurface.Inset }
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
                    var tag = match.GetComponent<HudSurfaceTag>();
                    if (tag == null) tag = match.gameObject.AddComponent<HudSurfaceTag>();
                    tag.surface = pair.Value;
                    tagged++;
                }
            }
            return tagged;
        }
    }
}
