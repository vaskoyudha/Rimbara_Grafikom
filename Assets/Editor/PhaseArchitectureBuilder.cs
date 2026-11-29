using Rimbara.Mission;
using Rimbara.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rimbara.Editor
{
    // Authors the phase asset, controller and event channel from the open scene.
    public static class PhaseArchitectureBuilder
    {
        private const string Folder = "Assets/Settings/DisasterMap/Phases";
        private const string RestoredAssetPath = Folder + "/Phase_Restored.asset";
        private const string TransitionChannelPath = Folder + "/RestoredTransition.asset";
        private const string VolumeDisasterPath = Folder + "/Volume_Disaster.asset";
        private const string VolumeRecoveryPath = Folder + "/Volume_Recovery.asset";
        private const string VolumeRestoredPath = Folder + "/Volume_Restored.asset";

        [MenuItem("RIMBARA/Environment/Build phase architecture")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Stop Play Mode before building the phase architecture.");
                return;
            }

            RestoredEnvironment environment = Object.FindFirstObjectByType<RestoredEnvironment>(FindObjectsInactive.Include);
            if (environment == null)
            {
                Debug.LogError("No RestoredEnvironment found in the open scene.");
                return;
            }

            // Read every scene reference BEFORE any AssetDatabase write. Creating a
            // folder or asset refreshes the database and can invalidate scene-object
            // references held by this SerializedObject.
            var probe = new SerializedObject(environment);
            var visuals = probe.FindProperty("restoredVisuals").objectReferenceValue as GameObject;
            var sky = probe.FindProperty("sky").objectReferenceValue as Material;
            var sun = probe.FindProperty("sun").objectReferenceValue as Light;
            var smoke = probe.FindProperty("smoke").objectReferenceValue as ParticleSystem;
            var river = probe.FindProperty("river").objectReferenceValue as Renderer;
            var riverMaterial = probe.FindProperty("riverMaterial").objectReferenceValue as Material;
            var outer = probe.FindProperty("outerGround").objectReferenceValue as Renderer;
            var outerMaterial = probe.FindProperty("restoredOuterGround").objectReferenceValue as Material;

            EnsureFolder();
            PhaseDefinition definition = LoadOrCreate(RestoredAssetPath);

            var serializedDefinition = new SerializedObject(definition);
            serializedDefinition.FindProperty("phaseName").stringValue = "Restored";

            SetStringArray(serializedDefinition.FindProperty("enableRoots"), visuals != null ? visuals.name : null);

            SerializedProperty prefixes = serializedDefinition.FindProperty("hideNamePrefixes");
            prefixes.arraySize = 2;
            prefixes.GetArrayElementAtIndex(0).stringValue = "Beacon - ";
            prefixes.GetArrayElementAtIndex(1).stringValue = "Recovery beacon - ";

            serializedDefinition.FindProperty("skybox").objectReferenceValue = sky;

            serializedDefinition.FindProperty("applyFog").boolValue = true;
            serializedDefinition.FindProperty("fogColor").colorValue = new Color(0.66f, 0.78f, 0.72f);
            serializedDefinition.FindProperty("fogMode").intValue = (int)FogMode.ExponentialSquared;
            serializedDefinition.FindProperty("fogDensity").floatValue = 0.0015f;

            serializedDefinition.FindProperty("applyAmbient").boolValue = true;
            serializedDefinition.FindProperty("ambientSky").colorValue = new Color(0.54f, 0.67f, 0.62f);
            serializedDefinition.FindProperty("ambientEquator").colorValue = new Color(0.42f, 0.5f, 0.3f);

            serializedDefinition.FindProperty("sunName").stringValue = sun != null ? sun.name : string.Empty;
            serializedDefinition.FindProperty("sunIntensity").floatValue = 1.65f;
            serializedDefinition.FindProperty("sunColor").colorValue = new Color(1f, 0.96f, 0.83f);

            serializedDefinition.FindProperty("smokeName").stringValue = smoke != null ? smoke.name : string.Empty;

            BuildSwaps(serializedDefinition.FindProperty("rendererSwaps"), river, riverMaterial, outer, outerMaterial);
            serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            GameEventChannel transitionChannel = LoadOrCreateChannel(TransitionChannelPath, "RestoredTransition");

            var serializedEnvironment = new SerializedObject(environment);
            PhaseController controller = environment.GetComponent<PhaseController>();
            if (controller == null) controller = environment.gameObject.AddComponent<PhaseController>();
            serializedEnvironment.FindProperty("phaseController").objectReferenceValue = controller;
            serializedEnvironment.FindProperty("phase").objectReferenceValue = definition;
            serializedEnvironment.ApplyModifiedPropertiesWithoutUndo();

            GameEventListener listener = environment.GetComponent<GameEventListener>();
            if (listener == null) listener = environment.gameObject.AddComponent<GameEventListener>();
            var serializedListener = new SerializedObject(listener);
            serializedListener.FindProperty("channel").objectReferenceValue = transitionChannel;
            serializedListener.ApplyModifiedPropertiesWithoutUndo();
            if (listener.response.GetPersistentEventCount() == 0)
                UnityEventTools.AddVoidPersistentListener(listener.response, environment.Apply);

            EndingDirector ending = Object.FindFirstObjectByType<EndingDirector>(FindObjectsInactive.Include);
            if (ending != null)
            {
                var serializedEnding = new SerializedObject(ending);
                serializedEnding.FindProperty("transitionChannel").objectReferenceValue = transitionChannel;
                serializedEnding.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning("No EndingDirector found; the transition channel is left unwired.");
            }

            AssetDatabase.SaveAssets();
            BuildVolumes();
            EditorSceneManager.MarkSceneDirty(environment.gameObject.scene);
            EditorSceneManager.SaveScene(environment.gameObject.scene);

            Debug.Log($"Phase architecture authored: {RestoredAssetPath}, {TransitionChannelPath}");
        }

        private static void BuildVolumes()
        {
            VolumeProfile disasterProfile = LoadOrCreateProfile(VolumeDisasterPath, ConfigureDisaster);
            VolumeProfile recoveryProfile = LoadOrCreateProfile(VolumeRecoveryPath, ConfigureRecovery);
            VolumeProfile restoredProfile = LoadOrCreateProfile(VolumeRestoredPath, ConfigureRestored);

            GameObject host = GameObject.Find("Phase Volumes");
            if (host == null) host = new GameObject("Phase Volumes");

            Volume disaster = EnsureVolume(host.transform, "Disaster Volume", disasterProfile);
            Volume recovery = EnsureVolume(host.transform, "Recovery Volume", recoveryProfile);
            Volume restored = EnsureVolume(host.transform, "Restored Volume", restoredProfile);

            PhaseVolumeController controller = host.GetComponent<PhaseVolumeController>();
            if (controller == null) controller = host.AddComponent<PhaseVolumeController>();

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("disaster").objectReferenceValue =
                Object.FindFirstObjectByType<DisasterChapter>(FindObjectsInactive.Include);
            serialized.FindProperty("recovery").objectReferenceValue =
                Object.FindFirstObjectByType<RecoveryChapter>(FindObjectsInactive.Include);
            serialized.FindProperty("restored").objectReferenceValue =
                Object.FindFirstObjectByType<RestoredChapter>(FindObjectsInactive.Include);
            serialized.FindProperty("disasterVolume").objectReferenceValue = disaster;
            serialized.FindProperty("recoveryVolume").objectReferenceValue = recovery;
            serialized.FindProperty("restoredVolume").objectReferenceValue = restored;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Volume EnsureVolume(Transform parent, string name, VolumeProfile profile)
        {
            Transform child = parent.Find(name);
            GameObject go = child != null ? child.gameObject : new GameObject(name);
            if (child == null) go.transform.SetParent(parent, false);

            Volume volume = go.GetComponent<Volume>();
            if (volume == null) volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 0f;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        private static VolumeProfile LoadOrCreateProfile(string path, System.Action<VolumeProfile> configure)
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            configure(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void ConfigureDisaster(VolumeProfile profile)
        {
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(-0.05f);
            color.contrast.Override(12f);
            color.saturation.Override(-25f);
            color.colorFilter.Override(new Color(0.85f, 0.8f, 0.75f));
            AssetDatabase.AddObjectToAsset(color, profile);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.Neutral);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(0.15f);
            bloom.scatter.Override(0.6f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.35f);
            vignette.smoothness.Override(0.4f);
            AssetDatabase.AddObjectToAsset(vignette, profile);
        }

        private static void ConfigureRecovery(VolumeProfile profile)
        {
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(0f);
            color.contrast.Override(6f);
            color.saturation.Override(-5f);
            color.colorFilter.Override(Color.white);
            AssetDatabase.AddObjectToAsset(color, profile);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.Neutral);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.25f);
            bloom.scatter.Override(0.6f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.4f);
            AssetDatabase.AddObjectToAsset(vignette, profile);
        }

        private static void ConfigureRestored(VolumeProfile profile)
        {
            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(0.1f);
            color.contrast.Override(8f);
            color.saturation.Override(10f);
            color.colorFilter.Override(new Color(1f, 0.98f, 0.92f));
            AssetDatabase.AddObjectToAsset(color, profile);

            Tonemapping tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.Neutral);
            AssetDatabase.AddObjectToAsset(tonemapping, profile);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            AssetDatabase.AddObjectToAsset(bloom, profile);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.15f);
            vignette.smoothness.Override(0.4f);
            AssetDatabase.AddObjectToAsset(vignette, profile);
        }

        private static void BuildSwaps(SerializedProperty swaps, Renderer river, Material riverMaterial, Renderer outer, Material outerMaterial)
        {
            int count = 0;
            if (river != null && riverMaterial != null) count++;
            if (outer != null && outerMaterial != null) count++;

            swaps.arraySize = count;
            int index = 0;
            if (river != null && riverMaterial != null)
            {
                SerializedProperty swap = swaps.GetArrayElementAtIndex(index++);
                swap.FindPropertyRelative("rendererName").stringValue = river.name;
                swap.FindPropertyRelative("material").objectReferenceValue = riverMaterial;
            }
            if (outer != null && outerMaterial != null)
            {
                SerializedProperty swap = swaps.GetArrayElementAtIndex(index);
                swap.FindPropertyRelative("rendererName").stringValue = outer.name;
                swap.FindPropertyRelative("material").objectReferenceValue = outerMaterial;
            }
        }

        private static void SetStringArray(SerializedProperty property, string value)
        {
            if (string.IsNullOrEmpty(value)) { property.arraySize = 0; return; }
            property.arraySize = 1;
            property.GetArrayElementAtIndex(0).stringValue = value;
        }

        private static PhaseDefinition LoadOrCreate(string path)
        {
            PhaseDefinition definition = AssetDatabase.LoadAssetAtPath<PhaseDefinition>(path);
            if (definition != null) return definition;
            definition = ScriptableObject.CreateInstance<PhaseDefinition>();
            AssetDatabase.CreateAsset(definition, path);
            return definition;
        }

        private static GameEventChannel LoadOrCreateChannel(string path, string assetName)
        {
            GameEventChannel channel = AssetDatabase.LoadAssetAtPath<GameEventChannel>(path);
            if (channel != null) return channel;
            channel = ScriptableObject.CreateInstance<GameEventChannel>();
            channel.name = assetName;
            AssetDatabase.CreateAsset(channel, path);
            return channel;
        }

        private static void EnsureFolder()
        {
            if (AssetDatabase.IsValidFolder(Folder)) return;
            string parent = "Assets/Settings/DisasterMap";
            if (!AssetDatabase.IsValidFolder(parent)) AssetDatabase.CreateFolder("Assets/Settings", "DisasterMap");
            AssetDatabase.CreateFolder(parent, "Phases");
        }
    }
}
