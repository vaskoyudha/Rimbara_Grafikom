using System;
using Rimbara.Inventory;
using Rimbara.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Rimbara.Editor
{
    /// <summary>
    /// One-time authoring pass that stores every HUD lookup as a serialized
    /// reference in RimbaraHud.prefab, so runtime code never searches by name.
    /// </summary>
    public static class HudReferenceWirer
    {
        private const string PrefabPath = "Assets/UI/RimbaraHud.prefab";

        [MenuItem("RIMBARA/UI/Wire HUD references")]
        public static void Wire()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Transform root = contents.transform;
                int wired = 0;
                foreach (RimbaraHud hud in contents.GetComponentsInChildren<RimbaraHud>(true))
                    wired += WireView(new SerializedObject(hud), root);
                foreach (DisasterHud hud in contents.GetComponentsInChildren<DisasterHud>(true))
                    wired += WireView(new SerializedObject(hud), root);
                foreach (WelcomeSequence welcome in contents.GetComponentsInChildren<WelcomeSequence>(true))
                    wired += WireView(new SerializedObject(welcome), root);
                foreach (QuickSlotHud slots in contents.GetComponentsInChildren<QuickSlotHud>(true))
                    wired += WireSlots(slots);
                wired += WireAudio(contents);
                wired += WireTextCatalog(contents);
                PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                Debug.Log("Wired " + wired + " HUD references in " + PrefabPath + ".");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static int WireView(SerializedObject owner, Transform root)
        {
            SerializedProperty view = owner.FindProperty("view");
            if (view == null) return 0;

            int wired = 0;
            wired += Set<TMP_Text>(view, "WaypointDistance", Find(root, "Waypoint distance"));
            wired += Set<RectTransform>(view, "DialoguePortraitFrame", Find(root, "Dialogue portrait frame"));
            wired += Set<RectTransform>(view, "DialogueDivider", Find(root, "Dialogue divider"));
            wired += Set<RectTransform>(view, "CrosshairHorizontal", Find(root, "Crosshair horizontal"));
            wired += Set<RectTransform>(view, "CrosshairVertical", Find(root, "Crosshair vertical"));
            wired += Set<RectTransform>(view, "EquipmentCard", Find(root, "Equipment card"));
            wired += Set<Slider>(view, "Volume", Find(root, "Volume slider"));
            wired += Set<TMP_Text>(view, "VolumeValue", Find(root, "Volume value"));
            wired += Set<Slider>(view, "Sensitivity", Find(root, "Sensitivity slider"));
            wired += Set<TMP_Text>(view, "SensitivityValue", Find(root, "Sensitivity value"));
            wired += Set<Slider>(view, "Ambience", Find(root, "Ambience slider"));
            wired += Set<TMP_Text>(view, "AmbienceValue", Find(root, "Ambience value"));
            wired += Set<TMP_InputField>(view, "NameInput", Find(root, "Name input"));
            wired += Set<Button>(view, "NameConfirm", Find(root, "Name confirm"));
            wired += Set<Button>(view, "NameBack", Find(root, "Name back"));
            wired += Set<TMP_Text>(view, "VolunteerName", Find(root, "Volunteer name"));
            wired += SetObject(view, "MissionStrip", Find(root, "Mission strip"));
            wired += SetObject(view, "MissionCard", Find(root, "Mission card"));
            wired += Set<TMP_Text>(view, "MissionCardNumber", Find(root, "Mission card number"));
            wired += Set<TMP_Text>(view, "MissionCardTitle", Find(root, "Mission card title"));
            wired += Set<TMP_Text>(view, "MissionCardDescription", Find(root, "Mission card description"));
            wired += SetObject(view, "ProgressPanel", Find(root, "Restoration counters"));
            wired += Set<TMP_Text>(view, "ProgressHeader", Find(root, "Progress header label"));
            wired += SetObject(view, "WelcomeLayer", Find(root, "Welcome layer"));
            wired += SetObject(view, "WelcomeScrim", Find(root, "Welcome scrim"));
            wired += Set<RectTransform>(view, "WelcomeCard", Find(root, "Welcome card"));
            wired += SetObject(view, "WelcomeGreetingGroup", Find(root, "Welcome greeting"));
            wired += Set<TMP_Text>(view, "WelcomeEyebrow", Find(root, "Welcome eyebrow"));
            wired += Set<TMP_Text>(view, "WelcomeTitle", Find(root, "Welcome title"));
            wired += Set<TMP_Text>(view, "WelcomeBody", Find(root, "Welcome body"));
            wired += SetObject(view, "WelcomeLogoGroup", Find(root, "Welcome logo"));
            wired += Set<TMP_Text>(view, "WelcomeLogoTitle", Find(root, "Welcome logo title"));
            wired += Set<TMP_Text>(view, "WelcomeLogoSubtitle", Find(root, "Welcome logo subtitle"));
            wired += Set<Button>(view, "WelcomeSkip", Find(root, "Welcome skip"));
            wired += Set<TMP_Text>(view, "WelcomeSkipLabel", Find(root, "Welcome skip label"));

            SerializedProperty nameEntry = view.FindPropertyRelative("NameEntry");
            Transform nameEntryRoot = Find(root, "Name entry screen");
            if (nameEntry != null)
            {
                nameEntry.objectReferenceValue = nameEntryRoot != null ? nameEntryRoot.gameObject : null;
                if (nameEntryRoot != null) wired++;
            }

            SerializedProperty choices = view.FindPropertyRelative("DialogueChoices");
            if (choices != null)
            {
                choices.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    Transform choice = Find(root, "Dialogue choice " + i);
                    choices.GetArrayElementAtIndex(i).objectReferenceValue =
                        choice != null ? choice.GetComponent<Button>() : null;
                    if (choice != null) wired++;
                }
            }

            owner.ApplyModifiedPropertiesWithoutUndo();
            return wired;
        }

        private static int WireSlots(QuickSlotHud hud)
        {
            var owner = new SerializedObject(hud);
            SerializedProperty icons = owner.FindProperty("icons");
            SerializedProperty selected = owner.FindProperty("selected");
            SerializedProperty locks = owner.FindProperty("locks");
            if (icons == null || selected == null || locks == null) return 0;

            int count = QuickSlotBar.Catalog.Count;
            icons.arraySize = count;
            selected.arraySize = count;
            locks.arraySize = count;
            int wired = 0;
            for (int i = 0; i < count; i++)
            {
                Transform slot = hud.transform.Find("Quick slot " + i);
                if (slot == null) continue;
                Transform icon = slot.Find("Quick slot " + i + " icon");
                Transform choice = slot.Find("Quick slot " + i + " selected");
                Transform locked = slot.Find("Quick slot " + i + " lock");
                icons.GetArrayElementAtIndex(i).objectReferenceValue =
                    icon != null ? icon.GetComponent<Image>() : null;
                selected.GetArrayElementAtIndex(i).objectReferenceValue =
                    choice != null ? choice.gameObject : null;
                locks.GetArrayElementAtIndex(i).objectReferenceValue =
                    locked != null ? locked.gameObject : null;
                wired++;
            }
            owner.ApplyModifiedPropertiesWithoutUndo();
            return wired;
        }

        private static int Set<T>(SerializedProperty parent, string name, Transform target)
            where T : Component
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property == null) return 0;
            T value = target != null ? target.GetComponent<T>() : null;
            property.objectReferenceValue = value;
            return value != null ? 1 : 0;
        }

        private static int SetObject(SerializedProperty parent, string name, Transform target)
        {
            SerializedProperty property = parent.FindPropertyRelative(name);
            if (property == null) return 0;
            property.objectReferenceValue = target != null ? target.gameObject : null;
            return target != null ? 1 : 0;
        }

        private static int WireAudio(GameObject contents)
        {
            UiAudio audio = contents.GetComponent<UiAudio>();
            if (audio == null) audio = contents.AddComponent<UiAudio>();
            var owner = new SerializedObject(audio);
            int wired = 0;
            wired += SetClip(owner, "click", "click");
            wired += SetClip(owner, "hover", "select");
            wired += SetClip(owner, "toggle", "toggle");
            wired += SetClip(owner, "open", "menu-open");
            wired += SetClip(owner, "close", "menu-close");
            wired += SetClip(owner, "tick", "slider-tick");
            owner.ApplyModifiedPropertiesWithoutUndo();
            return wired;
        }

        private static int SetClip(SerializedObject owner, string field, string file)
        {
            SerializedProperty property = owner.FindProperty(field);
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Resources/Audio/UI/" + file + ".wav");
            if (property == null || clip == null) return 0;
            property.objectReferenceValue = clip;
            return 1;
        }

        private static int WireTextCatalog(GameObject contents)
        {
            UiTextCatalog catalog = AssetDatabase.LoadAssetAtPath<UiTextCatalog>(
                UiTextCatalogBuilder.CatalogPath);
            if (catalog == null) return 0;
            TextCatalogBinding binding = contents.GetComponent<TextCatalogBinding>();
            if (binding == null) binding = contents.AddComponent<TextCatalogBinding>();
            var owner = new SerializedObject(binding);
            SerializedProperty property = owner.FindProperty("catalog");
            if (property == null) return 0;
            property.objectReferenceValue = catalog;
            owner.ApplyModifiedPropertiesWithoutUndo();
            return 1;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                if (transform.name == name) return transform;
            return null;
        }
    }
}
