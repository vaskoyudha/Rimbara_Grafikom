using Rimbara.Inventory;
using Rimbara.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.UI
{
    public sealed class HudSlotCepat : MonoBehaviour
    {
        [SerializeField] private Image[] icons;
        [SerializeField] private GameObject[] selected;
        [SerializeField] private GameObject[] locks;
        private VolunteerLoadout loadout;

        private void OnEnable()
        {
            loadout = FindFirstObjectByType<VolunteerLoadout>(FindObjectsInactive.Include);
            if (loadout != null)
            {
                loadout.Changed += Refresh;
                Refresh();
            }
        }

        private void OnDisable()
        {
            if (loadout != null) loadout.Changed -= Refresh;
        }

        private void Refresh()
        {
            if (loadout == null || icons == null || selected == null || locks == null) return;
            QuickSlotBar bar = loadout.Bar;
            for (int i = 0; i < bar.Count && i < icons.Length; i++)
            {
                bool unlocked = bar.IsUnlocked(i);
                bool active = i == bar.ActiveIndex;
                if (selected[i] != null) selected[i].SetActive(active);
                if (icons[i] != null)
                {
                    Color color = icons[i].color;
                    color.a = unlocked ? 1f : 0.28f;
                    icons[i].color = color;
                }
                if (locks[i] != null) locks[i].SetActive(!unlocked);
            }
        }
    }
}
