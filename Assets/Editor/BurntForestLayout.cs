using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rimbara.Editor
{
    public enum ForestVariant { None, Tree, Smoke, Bark, Timber }

    public enum ForestGroup { Standing, Fallen, Brushwood, Edge, Rock, House, Debris }

    [Serializable]
    public sealed class BurntForestEntry
    {
        public string name;
        public GameObject prefab;
        public Vector3 position;
        public Vector3 rotationEuler;
        public Vector3 scale = Vector3.one;
        public ForestVariant variant = ForestVariant.Tree;
        public ForestGroup group = ForestGroup.Standing;
    }

    [CreateAssetMenu(menuName = "RIMBARA/Burnt Forest Layout", fileName = "BurntForestLayout")]
    public sealed class BurntForestLayout : ScriptableObject
    {
        public List<BurntForestEntry> entries = new List<BurntForestEntry>();
    }
}
