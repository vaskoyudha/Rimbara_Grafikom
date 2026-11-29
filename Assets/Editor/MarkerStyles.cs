using UnityEngine;

namespace Rimbara.Editor
{
    public enum MarkerFrame
    {
        Diamond,
        Circle,
        Plaque
    }

    /// <summary>
    /// Which of the project's two authored typefaces a world label uses:
    /// Cinzel-Bold for mission objectives (inscription-like caps) and
    /// EB Garamond for natural resource pickups (softer serif).
    /// </summary>
    public enum MarkerFont
    {
        Objective,
        Resource
    }

    public enum MarkerKind
    {
        Equipment,
        Debris,
        Road,
        Seedling,
        Planting,
        Water,
        Habitat,
        Ranger,
        Coordinator,
        Inspect,
        ReturnPost,
        EmergencyPost,
        Viewpoint,
        Fire,
        Generic
    }

    /// <summary>
    /// Authored look for one objective type: its icon, badge frame, accent
    /// colour and the Indonesian label shown in the world. Icons come from the
    /// project's own UI icon set so markers match the rest of the HUD.
    /// </summary>
    public sealed class MarkerStyle
    {
        public readonly MarkerKind Kind;
        public readonly MarkerFrame Frame;
        public readonly Color Color;
        public readonly string IconPath;
        public readonly string Label;
        public readonly MarkerFont Font;

        public MarkerStyle(MarkerKind kind, MarkerFrame frame, Color color, string icon, string label,
            MarkerFont font = MarkerFont.Objective)
        {
            Kind = kind;
            Frame = frame;
            Color = color;
            IconPath = icon;
            Label = label;
            Font = font;
        }
    }

    public static class MarkerStyles
    {
        private const string Icons = "Assets/Art/UI/Icons/";

        private static readonly Color Amber = new Color(1f, 0.73f, 0.25f);
        private static readonly Color Ember = new Color(1f, 0.52f, 0.20f);
        private static readonly Color Spring = new Color(0.46f, 0.86f, 0.42f);
        private static readonly Color Leaf = new Color(0.34f, 0.74f, 0.44f);
        private static readonly Color Cyan = new Color(0.36f, 0.82f, 0.90f);
        private static readonly Color DeepGreen = new Color(0.30f, 0.66f, 0.34f);
        private static readonly Color Forest = new Color(0.55f, 0.78f, 0.38f);
        private static readonly Color AmberGreen = new Color(0.72f, 0.78f, 0.36f);

        public static readonly MarkerStyle Equipment = new MarkerStyle(
            MarkerKind.Equipment, MarkerFrame.Diamond, Amber, Icons + "Icon_Hand.png", "AMBIL ALAT PEMADAM");

        public static readonly MarkerStyle Debris = new MarkerStyle(
            MarkerKind.Debris, MarkerFrame.Circle, Ember, Icons + "Icon_Rubble.png", "BERSIHKAN PUING",
            MarkerFont.Resource);

        public static readonly MarkerStyle Road = new MarkerStyle(
            MarkerKind.Road, MarkerFrame.Plaque, new Color(0.92f, 0.58f, 0.22f), Icons + "Icon_Rubble.png", "BERSIHKAN JALAN");

        public static readonly MarkerStyle Seedling = new MarkerStyle(
            MarkerKind.Seedling, MarkerFrame.Diamond, Spring, Icons + "Icon_Seedling.png", "AMBIL BIBIT POHON",
            MarkerFont.Resource);

        public static readonly MarkerStyle Planting = new MarkerStyle(
            MarkerKind.Planting, MarkerFrame.Circle, Leaf, Icons + "Icon_Seedling.png", "TANAM & SIRAM BIBIT",
            MarkerFont.Resource);

        public static readonly MarkerStyle Water = new MarkerStyle(
            MarkerKind.Water, MarkerFrame.Circle, Cyan, Icons + "Icon_Water.png", "BERSIHKAN SAMPAH SUNGAI",
            MarkerFont.Resource);

        public static readonly MarkerStyle Habitat = new MarkerStyle(
            MarkerKind.Habitat, MarkerFrame.Circle, DeepGreen, Icons + "Icon_Tree.png", "PULIHKAN HABITAT SATWA",
            MarkerFont.Resource);

        public static readonly MarkerStyle Ranger = new MarkerStyle(
            MarkerKind.Ranger, MarkerFrame.Plaque, Forest, Icons + "Icon_Zone.png", "TEMUI PETUGAS HUTAN");

        public static readonly MarkerStyle Coordinator = new MarkerStyle(
            MarkerKind.Coordinator, MarkerFrame.Plaque, Amber, Icons + "Icon_Zone.png", "TEMUI KOORDINATOR");

        public static readonly MarkerStyle Inspect = new MarkerStyle(
            MarkerKind.Inspect, MarkerFrame.Plaque, AmberGreen, Icons + "Icon_Tree.png", "PERIKSA HUTAN TERBAKAR");

        public static readonly MarkerStyle ReturnPost = new MarkerStyle(
            MarkerKind.ReturnPost, MarkerFrame.Plaque, Amber, Icons + "Icon_Zone.png", "KEMBALI KE POSKO");

        public static readonly MarkerStyle EmergencyPost = new MarkerStyle(
            MarkerKind.EmergencyPost, MarkerFrame.Circle, Amber, Icons + "Icon_Zone.png", "POSKO DARURAT");

        public static readonly MarkerStyle Viewpoint = new MarkerStyle(
            MarkerKind.Viewpoint, MarkerFrame.Plaque, Cyan, Icons + "Icon_Zone.png", "TITIK PANDANG HUTAN");

        public static readonly MarkerStyle Fire = new MarkerStyle(
            MarkerKind.Fire, MarkerFrame.Circle, Ember, Icons + "Icon_Fire.png", "PADAMKAN API");

        public static readonly MarkerStyle Generic = new MarkerStyle(
            MarkerKind.Generic, MarkerFrame.Plaque, Amber, Icons + "Icon_Hand.png", "TUJUAN MISI");

        public static MarkerStyle Resolve(string token)
        {
            string key = (token ?? string.Empty).ToUpperInvariant();

            if (key.Contains("PERLENGKAPAN") || key.Contains("EQUIPMENT") || key.Contains("ALAT PEMADAM")) return Equipment;
            if (key.Contains("PUING") || key.Contains("DEBRIS")) return Debris;
            if (key.Contains("JALAN") || key.Contains("ROAD")) return Road;
            if (key.Contains("TANAM") || key.Contains("PLANT")) return Planting;
            if (key.Contains("BIBIT") || key.Contains("SEEDLING")) return Seedling;
            if (key.Contains("HABITAT") || key.Contains("PULIHKAN")) return Habitat;
            if (key.Contains("SAMPAH") || key.Contains("SUNGAI") || key.Contains("AIR")
                || key.Contains("WASTE") || key.Contains("WATER") || key.Contains("RIVER")) return Water;
            if (key.Contains("PETUGAS") || key.Contains("RANGER")) return Ranger;
            if (key.Contains("KOORDINATOR") || key.Contains("COORDINATOR")) return Coordinator;
            if (key.Contains("PERIKSA") || key.Contains("INSPECT")) return Inspect;
            if (key.Contains("KEMBALI") || key.Contains("RETURN")) return ReturnPost;
            if (key.Contains("POSKO") || key.Contains("EMERGENCY")) return EmergencyPost;
            if (key.Contains("PANDANG") || key.Contains("VIEWPOINT")) return Viewpoint;
            if (key.Contains("API") || key.Contains("FIRE")) return Fire;
            return Generic;
        }
    }
}
