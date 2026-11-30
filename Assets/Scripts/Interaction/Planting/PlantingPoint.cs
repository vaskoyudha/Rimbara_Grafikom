using System.Collections;
using UnityEngine;

namespace Rimbara.Interaction
{
    public sealed class PlantingPoint : InteractableBehaviour
    {
        private const float GrowDuration = 1.8f;

        [SerializeField] private GameObject treePrefab;
        [SerializeField] private GameObject emptyBed;
        [SerializeField] private int slot;

        public bool Planted { get; private set; }
        public GameObject PlantedTree { get; private set; }
        public int Slot => slot;
        public override bool Available => !Planted && gameObject.activeInHierarchy;
        public override Vector3 FocusPosition => transform.position + Vector3.up * 0.12f;

        public void Configure(string id, GameObject tree, GameObject bed, GameObject ring, int index)
        {
            SetIdentity(id, ring);
            treePrefab = tree;
            emptyBed = bed;
            slot = index;
        }

        public override string GetPrompt(VolunteerActor actor)
        {
            if (!actor.Missions.CanCollectOrPlant) return "Ikuti misi aktif sebelum menanam";
            return actor.State.Snapshot.CarriedSeedlings > 0 ? "[E]  Tanam pohon lokal" : "Ambil bibit sebelum menanam";
        }

        public override InteractionResult Interact(VolunteerActor actor)
        {
            if (!Available || !InRange(actor)) return Failed("Dekati lahan tanam.");
            if (!actor.Missions.CanCollectOrPlant) return Failed("Penanaman dilakukan dalam misi Benih Harapan.");
            if (actor.State.Snapshot.CarriedSeedlings <= 0)
                return Failed("Kamu belum membawa bibit. Cari pot bibit di persemaian.");
            if (treePrefab == null) return Failed("Pohon untuk lahan tanam ini belum tersedia.");
            if (!actor.State.PlantTree(objectId)) return Failed("Lahan tanam ini sudah dipulihkan.");

            Planted = true;
            SetFocused(false);
            if (emptyBed != null) emptyBed.SetActive(false);

            PlantedTree = Instantiate(treePrefab, transform.position, Quaternion.Euler(0f, slot * 73f, 0f), transform);
            PlantedTree.name = "Restored native tree " + (slot + 1);
            StartCoroutine(GrowTree(PlantedTree.transform));
            return Succeeded("Akar mulai tumbuh. Satu pohon lagi kembali ke Arunika.");
        }

        private static IEnumerator GrowTree(Transform tree)
        {
            Vector3 targetScale = tree.localScale;
            float elapsed = 0f;

            while (elapsed < GrowDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / GrowDuration);
                float ease = t * t * (3f - 2f * t);
                tree.localScale = targetScale * Mathf.Lerp(0.12f, 1f, ease);
                yield return null;
            }

            tree.localScale = targetScale;
        }

        private static InteractionResult Failed(string message)
        {
            return new InteractionResult(false, message);
        }

        private static InteractionResult Succeeded(string message)
        {
            return new InteractionResult(true, message);
        }
    }
}
