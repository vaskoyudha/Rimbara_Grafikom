using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Rimbara.UI
{
    // Presentation only. Hierarchy names, object IDs, input bindings and serialized
    // references stay stable; all future player-facing copy should be Indonesian.
    public static class IndonesianText
    {
        public const string WaterAction = "TAHAN KLIK KIRI  |  Padamkan api";
        public const string SeedlingWaterAction = "TAHAN KLIK KIRI  |  Siram bibit";
        public const string ChapterPending = "masih dalam pengembangan";
        public const string HandEquippedHint = "Pilih alat pemadam dengan tombol 2";
        public static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
        {
            { "Menu eyebrow", "ARUNIKA  <sprite name=\"diamond\" tint=1>  PROGRAM RELAWAN PEMULIHAN HUTAN" },
            { "RIMBARA title", "RIMBARA" },
            { "Game subtitle", "DARI ABU MENUJU KEHIDUPAN" },
            { "Menu story", "“Ketika kebakaran besar menghabiskan Hutan Arunika, seorang pemuda datang ke desa yang tinggal abu—bukan sebagai tentara, melainkan sebagai relawan terakhir.\nIa memadamkan bara yang masih menyala, menanam bibit asli di tanah yang hangus, membersihkan sungai yang tersumbat, dan mengembalikan tempat berlindung bagi satwa. Lima bab perjalanan, satu janji: bahwa dari abu, kehidupan bisa tumbuh lagi.”" },
            { "Menu scope", "5 BAB  <sprite name=\"diamond\" tint=1>  3 ZONA  <sprite name=\"diamond\" tint=1>  TANPA BATAS WAKTU" },
            { "Menu footer", "Setiap Pohon Menyimpan Cerita.\nRIMBARA  <sprite name=\"diamond\" tint=1>  VERSI TIGA ZONA" },
            { "Start restoration label", "MULAI PEMULIHAN" },
            { "Name entry eyebrow", "IDENTITAS RELAWAN" },
            { "Name entry title", "SIAPA NAMAMU?" },
            { "Name entry description", "Tulis nama relawan yang akan bertugas di Arunika. Nama ini tampil di kartu relawan." },
            { "Name entry placeholder", "Tulis namamu..." },
            { "Name entry confirm label", "LANJUTKAN" },
            { "Name entry back label", "KEMBALI" },
            { "Continue button label", "LANJUTKAN" },
            { "Controls button label", "CARA BERMAIN" },
            { "Menu quit label", "KELUAR" },
            { "Settings button label", "PENGATURAN" },
            { "Achievements button label", "PENCAPAIAN" },
            { "Achievements eyebrow", "REKAM JEJAK RELAWAN" },
            { "Achievements title", "PENCAPAIAN & LENCANA" },
            { "Achievements back label", "KEMBALI" },
            { "Badge unlocked label", "TERBUKA" },
            { "Badge locked label", "TERKUNCI" },
            { "Zone select eyebrow", "PILIH ZONA OPERASI" },
            { "Zone select title", "ZONA PEMULIHAN" },
            { "Zone A name", "HUTAN TERDAMPAK" },
            { "Zone A desc", "Zona awal. Periksa kerusakan dan kumpulkan bibit untuk memulai pemulihan." },
            { "Zone B name", "PEMULIHAN" },
            { "Zone B desc", "Tanam bibit dan pulihkan ekosistem hutan yang rusak." },
            { "Zone C name", "TITIK API" },
            { "Zone C desc", "Padamkan sisa api dan selamatkan area terakhir yang terdampak." },
            { "Zone locked label", "TERKUNCI" },
            { "Zone progress label", "PROGRES" },
            { "Zone select back label", "KEMBALI" },
            { "Zone begin label", "MASUK ZONA" },
            { "Settings eyebrow", "PENGATURAN  <sprite name=\"diamond\" tint=1>  PERMAINAN" },
            { "Settings title", "PENGATURAN" },
            { "Settings volume label", "VOLUME UTAMA" },
            { "Settings ambience label", "VOLUME AMBIENS" },
            { "Settings quality label", "KUALITAS GRAFIS" },
            { "Settings quality low", "RENDAH" },
            { "Settings quality med", "SEDANG" },
            { "Settings quality high", "TINGGI" },
            { "Settings controls header", "KONTROL" },
            { "Settings back label", "KEMBALI" },
            { "Briefing title", "HARI PERTAMAMU" },
            { "Briefing story", "Api sudah lewat, tetapi hutan belum pulih. Dari posko ini, ikuti penanda amber untuk memeriksa kerusakan. Lalu bawa bibit asli kembali ke lahan tanam dan padamkan sisa api." },
            { "Briefing steps", "01  KEDATANGAN  /  Periksa hutan\n02  TANAM MASA DEPAN  /  Kumpulkan dan tanam bibit\n03  PADAMKAN API  /  Bidik dan tahan klik kiri\n04  KEMBALIKAN KEHIDUPAN  /  Bersihkan sungai dan habitat\n05  JANJI UNTUK HUTAN  /  Bibit terakhir dan titik pandang" },
            { "Briefing targets", "5 BIBIT ASLI  <sprite name=\"diamond\" tint=1>  5 POHON  <sprite name=\"diamond\" tint=1>  10 TITIK API" },
            { "Enter Arunika label", "MASUK KE ARUNIKA" },
            { "Briefing back label", "KEMBALI" },
            { "Help eyebrow", "PANDUAN LAPANGAN" },
            { "Help title", "CARA BERMAIN" },
            { "Control list", "WASD  Bergerak\nMOUSE  Putar kamera\nSHIFT  Berlari\nSPASI  Melompat\nE  Bicara, ambil, gali, tanam, bersihkan\nKLIK KIRI  Tahan untuk menyiram api atau bibit\nESC  Jeda atau tutup dialog" },
            { "Help tip", "Ikuti penanda amber dan peta. Dekati objek untuk berinteraksi. Bidik api atau bibit sebelum menyiram; penghalang bisa menahan air." },
            { "Help back label", "KEMBALI KE MENU" },
            { "Controls text", "WASD gerak  /  SHIFT lari  /  SPASI lompat  /  E interaksi  /  KLIK KIRI air  /  ESC jeda" },
            { "Map title", "ARUNIKA  <sprite name=\"diamond\" tint=1>  PETA" },
            { "Pause eyebrow", "MENU" },
            { "Pause title", "PERMAINAN DIJEDA" },
            { "Pause description", "Progresmu aman. Lanjutkan saat kamu siap." },
            { "Volume label", "VOLUME UTAMA" },
            { "Ambience label", "VOLUME AMBIENS" },
            { "Pause settings header", "PENGATURAN" },
            { "Sensitivity label", "SENSITIVITAS KAMERA" },
            { "Resume mission label", "LANJUTKAN MISI" },
            { "Pause return menu label", "KEMBALI KE MENU" },
            { "Pause quit label", "KELUAR" },
            { "Volunteer name", "RELAWAN ARUNIKA" },
            { "Volunteer role", "PEMULIH HUTAN" },
            { "Quick slots label", "PERLENGKAPAN" },
            { "Quick slot 0 label", "TANGAN" },
            { "Quick slot 1 label", "PEMADAM AIR" },
            { "Quick slot 2 label", "BIBIT" },
            { "Victory eyebrow", "ZONA BENCANA  <sprite name=\"diamond\" tint=1>  BAB SELESAI" },
            { "Victory title", "AWAL YANG BERSIH" },
            { "Victory story", "Api telah padam. Lahan telah dibersihkan.\nBencana berhasil diatasi. Perjalanan pemulihan dimulai." },
            { "Play again label", "MAIN LAGI" },
            { "Victory return menu label", "MENU" },
            { "Victory quit label", "KELUAR" },
            { "Dialogue next label", "BERIKUTNYA" },
            { "Mission number", "PROLOG  <sprite name=\"diamond\" tint=1>  POSKO DARURAT" },
            { "Mission title", "KEDATANGAN" },
            { "Mission description", "Datangi koordinator di posko darurat. Ia membutuhkan bantuanmu untuk memulai misi pertama." },
            { "Seedling counter", "PERLENGKAPAN   BELUM DIAMBIL" },
            { "Tree counter", "PUING DIBERSIHKAN   0 / 4" },
            { "Fire counter", "API PADAM   0 / 10" },
            { "Restoration percent", "0% BAB BENCANA" },
            { "Waypoint instruction", "POSKO DARURAT" },
            { "Interaction text", "[E]  Berinteraksi" },
            { "Feedback text", "" },
            { "Mission results", "Zona Hutan Pulih masih dalam pengembangan." },
            { "Dialogue text", "KOORDINATOR MISI" },
            { "Ending subtitle", "" },
            { "Skip cinematic label", "LEWATI SINEMATIK" },
            { "Skip opening cinematic label", "LEWATI SINEMATIK" }
        };

        private static readonly Dictionary<string, string> WorldLabels = new Dictionary<string, string>
        {
            { "MISSION COORDINATOR", "TEMUI KOORDINATOR" },
            { "COLLECT EQUIPMENT", "AMBIL ALAT PEMADAM" },
            { "DESIGNATED DEBRIS", "BERSIHKAN PUING" },
            { "REMAINING FIRE", "PADAMKAN API" },
            { "EMERGENCY MISSION POST", "POSKO DARURAT" },
            { "INSPECT THE FOREST", "PERIKSA HUTAN TERBAKAR" },
            { "RETURN TO VOLUNTEER POST", "KEMBALI KE POSKO" },
            { "COLLECT SEEDLING", "AMBIL BIBIT POHON" },
            { "PLANT A TREE", "TANAM & SIRAM BIBIT" },
            { "A / DAMAGED FOREST", "A / HUTAN TERDAMPAK" },
            { "A / BURNED FOREST", "A / HUTAN TERBAKAR" },
            { "B / NEW ROOTS", "B / PEMULIHAN" },
            { "C / LAST FLAMES", "C / TITIK API" }
        };

        public static void ApplyStaticLabels(Transform canvas)
        {
            foreach (TMP_Text label in canvas.GetComponentsInChildren<TMP_Text>(true))
                if (Labels.TryGetValue(label.name, out string text))
                {
                    label.text = text;
                    label.enableAutoSizing = true;
                    label.fontSizeMax = Mathf.Max(label.fontSizeMax, label.fontSize);
                    label.fontSizeMin = Mathf.Min(label.fontSizeMax, 12f);
                    label.textWrappingMode = TextWrappingModes.Normal;
                }
        }

        public static string WorldLabel(string text) => WorldLabels.TryGetValue(text, out string translated) ? translated : text;

        /// <summary>
        /// Overlays authored catalog entries on top of the built-in defaults.
        /// Safe to call more than once; the catalog is the generated copy of
        /// these defaults, so a clean asset binds to identical text.
        /// </summary>
        public static void Bind(UiTextCatalog catalog)
        {
            if (catalog == null) return;
            foreach (UiTextCatalog.Entry entry in catalog.Entries)
                if (!string.IsNullOrEmpty(entry.Key) && entry.Value != null)
                    Labels[entry.Key] = entry.Value;
        }

        public static List<string> Validate()
        {
            var problems = new List<string>();
            foreach (KeyValuePair<string, string> pair in Labels)
                if (string.IsNullOrWhiteSpace(pair.Value) && pair.Key != "Feedback text" && pair.Key != "Ending subtitle")
                    problems.Add(pair.Key + " is empty");
            if (!Labels["Menu scope"].Contains(GameScope.Chapters.ToString()))
                problems.Add("Menu scope chapter count mismatch");
            if (!Labels["Briefing steps"].Contains("05"))
                problems.Add("Briefing steps missing chapter 05");
            return problems;
        }
    }
}
