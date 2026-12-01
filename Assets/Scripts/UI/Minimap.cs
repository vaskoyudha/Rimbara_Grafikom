using Rimbara.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rimbara.UI
{
    // Kamera minimap mengikuti pemain seperti pada video Brackeys.
    // Kamera selalu menghadap lurus ke bawah dan ikut berputar bersama pemain.
    // Hasil render kamera ditampilkan oleh RawImage "Radar live image" di HUD.
    public class Minimap : MonoBehaviour
    {
        // Pemain yang diikuti kamera. Bisa diisi lewat Inspector.
        public Transform player;

        // Tinggi kamera dari tanah.
        public float height = 80f;

        private Camera minimapCamera;
        private bool fogWasOn;

        void Awake()
        {
            minimapCamera = GetComponent<Camera>();
        }

        void LateUpdate()
        {
            // Kalau belum diisi, cari pemain otomatis di scene.
            if (player == null)
            {
                VolunteerRig rig = FindFirstObjectByType<VolunteerRig>();
                if (rig != null) player = rig.transform;
                if (player == null) return;
            }

            // Samakan posisi X dan Z dengan pemain, tetapi tingginya tetap.
            Vector3 newPosition = player.position;
            newPosition.y = height;
            transform.position = newPosition;

            // Kamera melihat lurus ke bawah (X = 90) dan mengikuti arah hadap pemain.
            transform.rotation = Quaternion.Euler(90f, player.eulerAngles.y, 0f);
        }

        // Kabut di scene berakhir di jarak 50 meter, jadi kamera setinggi ini
        // hanya akan melihat kabut. Matikan kabut hanya saat kamera minimap render.
        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += HideFog;
            RenderPipelineManager.endCameraRendering += ShowFog;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= HideFog;
            RenderPipelineManager.endCameraRendering -= ShowFog;
            if (fogWasOn) RenderSettings.fog = true;
        }

        void HideFog(ScriptableRenderContext context, Camera camera)
        {
            if (camera != minimapCamera) return;
            fogWasOn = RenderSettings.fog;
            RenderSettings.fog = false;
        }

        void ShowFog(ScriptableRenderContext context, Camera camera)
        {
            if (camera != minimapCamera) return;
            RenderSettings.fog = fogWasOn;
            fogWasOn = false;
        }
    }
}
