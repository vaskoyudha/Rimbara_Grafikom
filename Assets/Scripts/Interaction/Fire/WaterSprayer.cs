using Rimbara.Inventory;
using Rimbara.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Rimbara.Interaction
{
    public sealed class WaterSprayer : MonoBehaviour
    {
        [SerializeField] private VolunteerInput input;
        [SerializeField] private VolunteerActor actor;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform nozzle;
        [SerializeField] private ParticleSystem spray;
        [SerializeField] private LayerMask hitLayers;
        [SerializeField] private LayerMask obstructionLayers;
        [SerializeField] private VolunteerLoadout loadout;

        private VolunteerRig rig;
        private CinemachineThirdPersonAim aim;

        public FirePoint AimedFire { get; private set; }
        public RecoveryPlantingPoint AimedSeedling { get; private set; }
        public FinalPlantingPoint AimedFinalTree { get; private set; }
        public bool Spraying { get; private set; }
        public string AimHint { get; private set; }
        public Vector3 LastAimPoint { get; private set; }

        public void Configure(VolunteerInput controls, VolunteerActor volunteer, Camera camera,
            Transform sprayNozzle, ParticleSystem particles, LayerMask hits, LayerMask obstructions)
        {
            input = controls;
            actor = volunteer;
            viewCamera = camera;
            nozzle = sprayNozzle;
            spray = particles;
            hitLayers = hits;
            obstructionLayers = obstructions;
        }

        private void Awake()
        {
            if (loadout == null) loadout = GetComponent<VolunteerLoadout>();
        }

        private void Update()
        {
            if (!actor.State.SessionRunning)
            {
                ClearAim();
                return;
            }

            UpdateAim();

            bool equipped = HasExtinguisherEquipped();
            if (nozzle != null) nozzle.gameObject.SetActive(equipped);

            if (!equipped)
            {
                ShowWrongToolHint();
                return;
            }

            bool useTool = CanUseSpray();
            SetSpraying(useTool);
            if (useTool) ApplySpray(Time.deltaTime);
        }

        public void UpdateAim()
        {
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            RaycastHit hit;
            bool didHit = Physics.Raycast(ray, out hit, 100f, hitLayers, QueryTriggerInteraction.Collide);

            LastAimPoint = didHit ? hit.point : ray.GetPoint(30f);
            AimNozzle(LastAimPoint);
            FindAimedObjects(didHit, hit);
            UpdateAimHint();
        }

        public bool ApplySpray(float deltaTime)
        {
            if (AimedFinalTree != null) return WaterFinalTree(deltaTime);
            if (AimedSeedling != null) return WaterSeedling(deltaTime);
            return FightFire(deltaTime);
        }

        private void ClearAim()
        {
            SetSpraying(false);
            AimedFire = null;
            AimedSeedling = null;
            AimedFinalTree = null;
            AimHint = string.Empty;
        }

        private bool HasExtinguisherEquipped()
        {
            return loadout == null || loadout.ActiveItem == HeldItem.Extinguisher;
        }

        private bool CanUseSpray()
        {
            bool recoveryTool = actor.Missions.DisasterChapter != null
                && actor.Missions.DisasterChapter.Recovery != null
                && actor.Missions.DisasterChapter.Recovery.CanPlant;

            return input.SprayHeld
                && (actor.Missions.CanExtinguish || recoveryTool || (AimedFinalTree != null && AimedFinalTree.NeedsWater));
        }

        private void ShowWrongToolHint()
        {
            SetSpraying(false);
            bool toolAvailable = loadout == null || loadout.Bar.IsUnlocked(HeldItem.Extinguisher);
            bool targetNeedsWater = (AimedFire != null && !AimedFire.Extinguished)
                || (AimedSeedling != null && AimedSeedling.NeedsWater)
                || (AimedFinalTree != null && AimedFinalTree.NeedsWater);

            AimHint = toolAvailable && targetNeedsWater ? Rimbara.UI.IndonesianText.HandEquippedHint : string.Empty;
        }

        private void AimNozzle(Vector3 point)
        {
            if (nozzle == null) return;

            Vector3 target = ResolveNozzleTarget(point);
            nozzle.rotation = Quaternion.LookRotation((target - nozzle.position).normalized);
        }

        private void FindAimedObjects(bool didHit, RaycastHit hit)
        {
            AimedFire = didHit && hit.collider is SphereCollider && hit.collider.isTrigger
                ? hit.collider.GetComponent<FirePoint>()
                : null;
            AimedSeedling = didHit ? hit.collider.GetComponentInParent<RecoveryPlantingPoint>() : null;
            AimedFinalTree = didHit ? hit.collider.GetComponentInParent<FinalPlantingPoint>() : null;
        }

        private void UpdateAimHint()
        {
            AimHint = string.Empty;

            if (AimedFinalTree != null)
            {
                UpdateFinalTreeHint();
                return;
            }

            if (AimedSeedling != null)
            {
                UpdateSeedlingHint();
                return;
            }

            if (AimedFire == null || AimedFire.Extinguished) return;
            UpdateFireHint();
        }

        private void UpdateFinalTreeHint()
        {
            if (!AimedFinalTree.NeedsWater) return;
            if (!IsInSprayRange(AimedFinalTree.AimPosition))
            {
                AimHint = "Dekati bibit terakhir untuk menyiram";
                return;
            }
            if (IsPathBlocked(AimedFinalTree.AimPosition))
            {
                AimHint = "Aliran air terhalang / Cari posisi lain";
                return;
            }

            AimHint = "TAHAN KLIK KIRI  |  Siram bibit terakhir";
        }

        private void UpdateSeedlingHint()
        {
            if (!AimedSeedling.NeedsWater) return;
            if (!IsInSprayRange(AimedSeedling.AimPosition))
            {
                AimHint = "Dekati bibit untuk menyiram";
                return;
            }
            if (IsPathBlocked(AimedSeedling.AimPosition))
            {
                AimHint = "Aliran air terhalang / Cari posisi lain";
                return;
            }

            AimHint = Rimbara.UI.IndonesianText.SeedlingWaterAction;
        }

        private void UpdateFireHint()
        {
            if (!actor.Missions.CanExtinguish)
            {
                AimHint = actor.Missions.DisasterChapter != null
                    ? "Baca pengarahan darurat dan ambil perlengkapan pemadaman"
                    : "Selesaikan Benih Harapan sebelum menyemprot air";
                return;
            }
            if (!IsInSprayRange(LastAimPoint))
            {
                AimHint = "Dekati api  |  jangkauan " + actor.State.Profile.SprayRange.ToString("0") + " m";
                return;
            }
            if (IsPathBlocked(LastAimPoint))
            {
                AimHint = "Aliran air terhalang  |  cari posisi lain";
                return;
            }

            AimHint = Rimbara.UI.IndonesianText.WaterAction;
        }

        private Vector3 ResolveNozzleTarget(Vector3 fallback)
        {
            if (aim == null)
            {
                if (rig == null) rig = GetComponent<VolunteerRig>();
                if (rig != null) aim = rig.AimExtension;
            }

            if (aim != null && aim.isActiveAndEnabled)
            {
                Vector3 target = aim.AimTarget;
                if (target.sqrMagnitude > 0.0001f) return target;
            }

            return fallback;
        }

        private bool WaterFinalTree(float deltaTime)
        {
            if (!actor.State.SessionRunning || !AimedFinalTree.NeedsWater) return false;
            if (!IsInSprayRange(AimedFinalTree.AimPosition) || IsPathBlocked(AimedFinalTree.AimPosition)) return false;

            bool done = AimedFinalTree.ReceiveWater(deltaTime);
            if (done) actor.Report(new InteractionResult(true, "Bibit terakhir telah disiram. Datangi titik pandang hutan."));
            return done;
        }

        private bool WaterSeedling(float deltaTime)
        {
            if (!actor.State.SessionRunning || !AimedSeedling.NeedsWater) return false;
            if (!IsInSprayRange(AimedSeedling.AimPosition) || IsPathBlocked(AimedSeedling.AimPosition)) return false;

            bool watered = AimedSeedling.ReceiveWater(deltaTime);
            if (watered) actor.Report(new InteractionResult(true, "Bibit telah disiram. Beri waktu bagi akar muda untuk tumbuh."));
            return watered;
        }

        private bool FightFire(float deltaTime)
        {
            if (!actor.State.SessionRunning || !actor.Missions.CanExtinguish) return false;
            if (AimedFire == null || AimedFire.Extinguished) return false;
            if (!IsInSprayRange(LastAimPoint) || IsPathBlocked(LastAimPoint)) return false;

            bool extinguished = AimedFire.ReceiveWater(deltaTime);
            if (extinguished) actor.Report(new InteractionResult(true, "Api telah padam. Arunika dapat bernapas kembali."));
            return extinguished;
        }

        private bool IsInSprayRange(Vector3 target)
        {
            return Vector3.Distance(actor.transform.position + Vector3.up, target) <= actor.State.Profile.SprayRange;
        }

        private bool IsPathBlocked(Vector3 target)
        {
            if (nozzle == null) return false;
            return Physics.Linecast(nozzle.position, target, obstructionLayers, QueryTriggerInteraction.Ignore);
        }

        private void SetSpraying(bool value)
        {
            Spraying = value;
            if (spray == null) return;

            if (value && !spray.isPlaying) spray.Play();
            else if (!value && spray.isPlaying) spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void OnDisable()
        {
            SetSpraying(false);
        }
    }
}
