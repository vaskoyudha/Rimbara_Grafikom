using System.Collections.Generic;

namespace Rimbara.UI
{
    public readonly struct DialogueOption
    {
        public readonly string Prompt;
        public readonly string NpcReaction;

        public DialogueOption(string prompt, string npcReaction)
        {
            Prompt = prompt;
            NpcReaction = npcReaction;
        }
    }

    /// <summary>
    /// A short conversation used when a coordinator has nothing new to assign.
    /// Pages and options are indexed together; a null options row means the
    /// page simply advances.
    /// </summary>
    public readonly struct DialogueConversation
    {
        public readonly string[] Pages;
        public readonly DialogueOption[][] Options;
        public readonly string Narration;

        public DialogueConversation(string[] pages, DialogueOption[][] options, string narration)
        {
            Pages = pages;
            Options = options;
            Narration = narration;
        }

        public bool IsValid => Pages != null && Pages.Length > 0;
    }

    public static class DialogueCopy
    {
        public const string CoordinatorName = "BIMA PRATAMA";
        public const string CoordinatorSpeaker = "KOORDINATOR MISI";
        public static string CoordinatorHeader => CoordinatorName + "  <sprite name=\"diamond\" tint=1>  " + CoordinatorSpeaker;
        public const string RangerSpeaker = "PETUGAS HUTAN";
        public const string ElderSpeaker = "TETUA DESA";
        public const string NarratorSpeaker = "NARATOR";
        public const string VillagerSpeaker = "WARGA DESA";

        public static readonly string[] OpeningSpeakers =
        {
            NarratorSpeaker,
            VillagerSpeaker,
            CoordinatorName + "  —  " + CoordinatorSpeaker,
            NarratorSpeaker
        };

        public static readonly string[] OpeningLines =
        {
            "Kebakaran hebat telah melanda Hutan Arunika. Yang tersisa kini hanya abu, batang hangus, dan titik api yang masih menolak padam.",
            "Asapnya belum benar-benar hilang di ujung hutan... Banyak warga terpaksa meninggalkan rumah, berharap ada yang datang membantu.",
            "Relawan baru sudah tiba? Bagus. Segera datangi posko darurat di depan sana—kita harus memadamkan sisa api sebelum menyebar lagi.",
            "Kamu datang bukan untuk berperang, melainkan untuk memulihkan. Setiap langkah kecil berarti. Setiap pohon menyimpan cerita."
        };

        public static string FormatOpeningSubtitle(int shotIndex)
        {
            int index = shotIndex < 0 ? 0 : (shotIndex >= OpeningLines.Length ? OpeningLines.Length - 1 : shotIndex);
            return "<color=#C99A3F><b>" + OpeningSpeakers[index] + "</b></color>\n" + OpeningLines[index];
        }

        public static readonly string[] CoordinatorBriefing =
        {
            "Selamat datang di posko darurat Arunika, Relawan. Udara di sini masih pekat oleh bau kayu hangus, dan warga menatap bukit dengan cemas. Terima kasih sudah datang saat hutan ini hampir kehabisan waktu.",
            "Api utama memang sudah mereda, tetapi bara masih bersembunyi di balik semak kering dan tunggul kayu. Jika angin malam bertiup kencang, hutan ini bisa terbakar lagi. Tugas pertamamu adalah memadamkan semua titik api yang tersisa.",
            "Ambil alat pemadam di samping posko, lalu dekati setiap titik api bertanda, arahkan bidikan, dan tahan KLIK KIRI hingga padam. Setelah kawasan ini aman dan puingnya bersih, barulah kita bisa menanam kehidupan baru."
        };

        public static readonly string[] CoordinatorDebrief =
        {
            "Lihatlah sekelilingmu—asap tebal itu akhirnya berhenti mengepul. Tanahnya masih kelabu dan gersang, tetapi untuk pertama kalinya sejak kebakaran, Arunika terasa tenang kembali.",
            "Memadamkan api hanyalah awal dari pemulihan. Sekarang saatnya menumbuhkan harapan baru. Temui Petugas Hutan di area persemaian; ia telah menyiapkan bibit asli Arunika dan menunggumu di sana."
        };

        public static readonly string[] RangerBriefing =
        {
            "Selamat datang di persemaian, Relawan. Bima sudah mengabarkan kerja kerasmu memadamkan sisa api. Namun hutan bukan sekadar deretan batang kayu—ia adalah rumah bagi burung, serangga, dan mata air desa.",
            "Kita harus mengembalikan denyut kehidupan itu perlahan-lahan. Ambil bibit di persemaian ini, gali lubang di lahan bertanda, tanam setiap bibit dengan hati-hati, lalu sirami agar akarnya kuat mencengkeram tanah."
        };

        public static string[] RangerPlantingDebrief(int wasteGoal) => new[]
        {
            "Barisan tunas hijau itu tampak kokoh di atas tanah yang dulu hangus. Setiap bibit yang kamu tanam dan sirami hari ini adalah janji bagi generasi mendatang bahwa Arunika akan kembali rimbun.",
            "Namun pekerjaan kita belum selesai—aliran sungai di lembah masih tersumbat sisa sampah dan puing. Kumpulkan " + wasteGoal + " sampah di kedua tepian sungai, seberangi jembatan, lalu pulihkan tempat berlindung satwa dan tanaman penutupnya."
        };

        public static string[] RangerEcosystemDebrief(bool restoredExists) => new[]
        {
            "Dengarkan suara airnya... sungai kembali mengalir jernih, tunas-tunas muda mulai meninggi, dan jejak satwa kecil mulai terlihat lagi di tepian. Kerja kerasmu memberi hutan ini kesempatan kedua.",
            restoredExists
                ? "Pemulihan sejati membutuhkan kesabaran dan kepedulian bersama. Musim demi musim akan menyembuhkan luka tanah ini. Temuilah Tetua Desa di kawasan yang telah pulih untuk melihat buah dari harapan yang kamu tanam."
                : "Zona Pemulihan telah selesai dengan baik. Zona Hutan Pulih masih dalam tahap pengembangan."
        };

        public static readonly string[] ElderBriefing =
        {
            "Lihatlah ke sekelilingmu, anak muda. Dulu langit desa kami tertutup jelaga, dan setiap malam kami tidur dalam ketakutan akan kehilangan tanah kelahiran ini. Kini kicau burung kembali terdengar di antara dedaunan.",
            "Pepohonan tumbuh kembali, udara terasa sejuk, dan anak-anak mulai berani bermain di tepi hutan lagi. Terima kasih—kamu bukan hanya menyelamatkan pepohonan, tetapi juga menghidupkan kembali harapan seluruh warga desa.",
            "Sebagai penutup perjalanan ini, bawalah bibit terakhir ini ke lahan pemulihan desa. Tanam dan sirami sebagai janji abadi untuk menjaga hutan, lalu naiklah ke titik pandang untuk menyaksikan apa yang telah kita pulihkan bersama."
        };

        public static readonly DialogueOption[][] CoordinatorBriefingOptions =
        {
            new[]
            {
                new DialogueOption("Saya siap membantu, Pak Bima. Bagaimana situasinya sekarang?", string.Empty),
                new DialogueOption("Bagaimana kondisi warga yang mengungsi di posko?", "Warga sudah kami evakuasi ke tenda aman di balik posko. Mereka terus menatap ke arah bukit—berharap api benar-benar padam sebelum angin malam turun.")
            },
            new[]
            {
                new DialogueOption("Di mana saya bisa mengambil perlengkapan pemadam?", string.Empty),
                new DialogueOption("Seberapa cepat bara yang tersisa bisa menyebar lagi?", "Dalam kondisi tanah sekering ini, satu hembusan angin saja bisa menyulut kobaran baru. Karena itu setiap titik api bertanda harus dipadamkan tuntas.")
            },
            new[]
            {
                new DialogueOption("Baik, saya ambil perlengkapan dan langsung bergerak!", string.Empty),
                new DialogueOption("Mengerti, saya akan pastikan semuanya padam.", string.Empty)
            }
        };

        public static readonly DialogueOption[][] CoordinatorDebriefOptions =
        {
            new[]
            {
                new DialogueOption("Syukurlah kawasan ini aman. Apa langkah kita berikutnya?", string.Empty),
                new DialogueOption("Apakah tanah yang hangus ini masih bisa ditanami?", "Lapisan abunya justru bisa menyuburkan tanah jika dibersihkan dengan benar. Petugas Hutan di persemaian sudah menyiapkan bibit asli Arunika untukmu.")
            },
            new[]
            {
                new DialogueOption("Baik, saya segera menemui Petugas Hutan.", string.Empty),
                new DialogueOption("Siap, saya menuju persemaian sekarang!", string.Empty)
            }
        };

        public static readonly DialogueOption[][] RangerBriefingOptions =
        {
            new[]
            {
                new DialogueOption("Apa yang paling dibutuhkan hutan ini agar pulih?", string.Empty),
                new DialogueOption("Apakah satwa liar akan kembali setelah pohon ditanam?", "Perlahan-lahan mereka pasti pulang. Saat tunas mulai rindang dan air bersih mengalir, burung dan satwa kecil akan berani kembali bersarang di sini.")
            },
            new[]
            {
                new DialogueOption("Saya ambil bibitnya dan mulai menanam sekarang!", string.Empty),
                new DialogueOption("Dimengerti, akan saya rawat setiap tunasnya.", string.Empty)
            }
        };

        public static readonly DialogueOption[][] RangerPlantingDebriefOptions =
        {
            new[]
            {
                new DialogueOption("Senang melihat bibitnya tumbuh. Apa tugas berikutnya?", string.Empty),
                new DialogueOption("Mengapa kebersihan sungai sangat penting bagi hutan?", "Sungai adalah nadi hutan ini. Jika alirannya tersumbat sampah dan puing, akar pohon muda takkan mendapat air bersih dan satwa takkan bertahan.")
            },
            new[]
            {
                new DialogueOption("Baik, saya bersihkan sungai dan pulihkan habitatnya!", string.Empty),
                new DialogueOption("Saya segera menyeberangi jembatan untuk bekerja.", string.Empty)
            }
        };

        public static readonly DialogueOption[][] RangerEcosystemDebriefOptions =
        {
            new[]
            {
                new DialogueOption("Lega rasanya melihat kehidupan mulai kembali di sini.", string.Empty),
                new DialogueOption("Apakah ekosistem Arunika sudah benar-benar stabil?", "Tanda-tandanya sangat baik—air mulai jernih dan burung sudah singgah. Namun hutan ini tetap butuh penjaga agar terus lestari dari musim ke musim.")
            },
            new[]
            {
                new DialogueOption("Saya akan menemui Tetua Desa sekarang.", string.Empty),
                new DialogueOption("Terima kasih atas bimbingannya selama ini.", string.Empty)
            }
        };

        public static readonly DialogueOption[][] ElderBriefingOptions =
        {
            new[]
            {
                new DialogueOption("Saya ikut bahagia melihat desa ini hidup kembali.", string.Empty),
                new DialogueOption("Bagaimana perasaan warga melihat hutan mulai menghijau?", "Air mata haru tak henti mengalir di desa kami. Kini warga kembali percaya bahwa alam selalu memberi kesempatan kedua bagi siapa saja yang mau merawatnya.")
            },
            new[]
            {
                new DialogueOption("Pemulihan ini adalah hasil kerja kita semua.", string.Empty),
                new DialogueOption("Apa pesan terakhir Tetua untuk menjaga hutan ini?", "Jangan pernah lupakan bau tanah basah setelah hujan pertama, dan ajarkan generasi berikutnya bahwa menjaga hutan berarti menjaga kehidupan kita sendiri.")
            },
            new[]
            {
                new DialogueOption("Saya akan menanam bibit terakhir itu sekarang.", string.Empty),
                new DialogueOption("Dengan penuh hormat, saya terima amanah ini.", string.Empty)
            }
        };

        public static readonly DialogueOption[] ReactionFollowUpOptions =
        {
            new DialogueOption("Saya mengerti. Mari lanjutkan pembicaraan.", string.Empty),
            new DialogueOption("Terima kasih penjelasannya, mari lanjut.", string.Empty)
        };

        public static readonly DialogueOption[] ReminderOptions =
        {
            new DialogueOption("Baik, saya segera laksanakan tugas ini.", string.Empty),
            new DialogueOption("Terima kasih atas pengingatnya!", string.Empty)
        };

        public static readonly DialogueConversation[] CoordinatorIdle =
        {
            new DialogueConversation(
                new[]
                {
                    "Bima merapikan peta di meja posko. \"Dulu aku juga pernah tersesat di hutan ini selama dua hari. Sejak itu aku hafal setiap jalur pulang,\" katanya sambil tersenyum tipis.",
                    "Ia menunjuk termos tua di sudut meja. \"Kopi ini selalu kubawa ke posko. Relawan yang tenang bekerja lebih cepat daripada yang tergesa-gesa,\" ujarnya."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Sejak kapan Bapak menjadi koordinator di sini?", "Sudah sebelas tahun, sejak kebakaran besar pertama. Aku tidak pernah tega meninggalkan desa ini."),
                        new DialogueOption("Apa yang paling Bapak rindukan dari hutan ini?", "Suara burung saat pagi. Dulu itu alarm alami kami; sekarang terlalu sunyi.")
                    },
                    new[]
                    {
                        new DialogueOption("Terima kasih sudah berbagi cerita, Pak.", string.Empty),
                        new DialogueOption("Saya akan bekerja dengan tenang seperti saran Bapak.", string.Empty)
                    }
                },
                "Bima Pratama menutup peta dan menyandarkan punggung, sejenak melupakan asap di luar posko."),
            new DialogueConversation(
                new[]
                {
                    "Bima tertawa kecil. \"Relawan sebelumnya mengira aku galak. Padahal aku hanya khawatir mereka kelelahan di tengah lahan,\" katanya.",
                    "\"Kalau kamu lelah, duduk dulu. Hutan tidak akan ke mana-mana. Yang penting kamu pulang dengan selamat,\" tambahnya sambil menuangkan air ke cangkir."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Bapak selalu menyiapkan air untuk relawan?", "Sejak dulu. Kadang hal kecil seperti segelas air lebih menenangkan daripada seribu instruksi."),
                        new DialogueOption("Apa yang membuat Bapak tetap bertahan di posko ini?", "Warga di desa ini seperti keluargaku. Selama mereka masih di sini, aku juga di sini.")
                    },
                    new[]
                    {
                        new DialogueOption("Saya akan beristirahat sebentar sebelum lanjut.", string.Empty),
                        new DialogueOption("Terima kasih, Bapak. Saya lanjut bekerja.", string.Empty)
                    }
                },
                "Bima Pratama mendorong cangkir ke arahmu dan kembali memeriksa catatan di meja."),
            new DialogueConversation(
                new[]
                {
                    "Di dinding posko tergantung foto lama: Bima muda berdiri di antara barisan pohon. \"Itu pohon pertama yang kutanam. Sekarang sudah tinggi, walau tidak terlihat dari sini,\" kenangnya.",
                    "\"Mungkin nanti, setelah semua ini selesai, kita lihat bersama. Kamu berhak melihat hasil kerja kerasmu,\" katanya sambil membersihkan debu di bingkai foto."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Berapa lama Bapak merawat pohon itu?", "Lebih dari sepuluh tahun. Setiap musim kemarau aku datang memastikan akarnya masih kuat."),
                        new DialogueOption("Kenapa Bapak menyimpan foto itu di posko?", "Supaya setiap relawan tahu untuk apa kita bekerja. Bukan sekadar memadamkan api.")
                    },
                    new[]
                    {
                        new DialogueOption("Saya ingin melihatnya nanti.", string.Empty),
                        new DialogueOption("Saya akan menyelesaikan tugas ini dengan baik.", string.Empty)
                    }
                },
                "Bima Pratama tersenyum, lalu menggantung kembali foto itu dengan hati-hati.")
        };

        public static readonly DialogueConversation[] RangerIdlePlanting =
        {
            new DialogueConversation(
                new[]
                {
                    "Petugas Hutan memeriksa baris bibit sambil berjongkok. \"Tanah ini sudah lama tidak menahan air. Kalau bibitnya bertahan musim ini, sisanya akan lebih mudah,\" katanya.",
                    "Ia menunjukkan buku catatan penuh sketsa daun. \"Setiap bibit punya karakter. Ada yang cepat tumbuh, ada yang butuh sabar. Sama seperti manusia,\" ujarnya sambil tersenyum."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Apa yang membuat Bapak memilih merawat hutan?", "Dulu aku penebang kayu. Setelah melihat tanah longsor, aku sadar pekerjaanku harus berubah."),
                        new DialogueOption("Bagaimana cara Bapak tahu bibit itu sehat?", "Dari warna daun dan bau tanah. Kalau akarnya bahagia, hutan akan bercerita sendiri.")
                    },
                    new[]
                    {
                        new DialogueOption("Saya akan sabar merawat setiap bibit.", string.Empty),
                        new DialogueOption("Terima kasih atas pelajarannya, Pak.", string.Empty)
                    }
                },
                "Petugas Hutan menutup buku catatannya dan mengangguk pelan."),
            new DialogueConversation(
                new[]
                {
                    "\"Dulu persemaian ini hanya tenda kecil. Sekarang sudah ada ratusan bibit yang menunggu ditanam,\" kata Petugas Hutan sambil menyiram polibag.",
                    "\"Setiap bibit yang kamu tanam akan mengundang kehidupan lain. Serangga, burung, lalu tanah yang kembali subur,\" jelasnya."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Apakah Bapak mengenal setiap bibit di sini?", "Tidak semuanya, tapi aku tahu mana yang perlu perhatian lebih. Sama seperti tetangga."),
                        new DialogueOption("Berapa lama bibit ini sampai siap ditanam?", "Tiga sampai enam bulan, tergantung jenisnya. Kesabaran adalah alat terpenting di persemaian.")
                    },
                    new[]
                    {
                        new DialogueOption("Saya akan memperlakukan bibit ini dengan hati-hati.", string.Empty),
                        new DialogueOption("Saya siap melanjutkan penanaman.", string.Empty)
                    }
                },
                "Petugas Hutan menyerahkan satu polibag dan memeriksa akarnya bersamamu.")
        };

        public static readonly DialogueConversation[] RangerIdleEcosystem =
        {
            new DialogueConversation(
                new[]
                {
                    "Petugas Hutan duduk di tepi sungai, mendengarkan aliran air. \"Dulu suara ini tenggelam oleh mesin dan sampah. Sekarang aku bisa mendengarnya lagi,\" katanya.",
                    "\"Burung-burung mulai berani turun. Itu tanda terbaik bahwa hutan percaya kepada kita lagi,\" tambahnya sambil menunjuk ke arah dahan."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Apa yang paling Bapak tunggu setelah ini?", "Musim hujan pertama. Kalau tunas muda bertahan, hutan ini akan pulih dengan sendirinya."),
                        new DialogueOption("Apakah sungai ini dulu sering dikunjungi warga?", "Setiap sore. Anak-anak mandi di sini, dan para ibu mencuci di hilir. Sekarang mereka mulai kembali.")
                    },
                    new[]
                    {
                        new DialogueOption("Semoga hutan ini terus pulih.", string.Empty),
                        new DialogueOption("Saya akan menjaga kebersihan sungai.", string.Empty)
                    }
                },
                "Petugas Hutan melepas sepatu botnya dan membiarkan air sungai menyentuh kakinya."),
            new DialogueConversation(
                new[]
                {
                    "\"Lihat jejak kecil di pasir itu. Itu tapak burung air yang baru kembali,\" kata Petugas Hutan sambil menunjuk tepi sungai.",
                    "\"Kita tidak bisa memaksa alam pulih. Kita hanya bisa menyiapkan tempat agar ia mau kembali,\" ujarnya."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Apakah Bapak mencatat semua hewan yang kembali?", "Hanya yang terlihat. Yang lain biasanya datang diam-diam, lalu tinggal lebih lama."),
                        new DialogueOption("Apa yang bisa saya lakukan untuk menjaga sungai ini?", "Jangan tinggalkan sampah, dan ajak orang lain melakukan hal yang sama.")
                    },
                    new[]
                    {
                        new DialogueOption("Saya akan menjaga sungai ini.", string.Empty),
                        new DialogueOption("Terima kasih sudah menunjukkan jejaknya.", string.Empty)
                    }
                },
                "Petugas Hutan tersenyum dan mengajakmu menyusuri tepian sungai sebentar.")
        };

        public static readonly DialogueConversation[] ElderIdle =
        {
            new DialogueConversation(
                new[]
                {
                    "Tetua Desa duduk di bawah pohon yang baru berdaun. \"Dulu aku takut pohon ini tidak akan pernah berbunga lagi. Sekarang aku menunggu buahnya matang,\" katanya.",
                    "\"Anak-anak sudah bertanya kapan mereka boleh bermain di tepi hutan lagi. Aku bilang, tunggu sampai relawan kita selesai,\" tambahnya sambil tertawa kecil."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Pohon apa yang Bapak tunggu buahnya?", "Pohon asam. Dulu buahnya jadi camilan anak-anak setiap musim. Rasanya asam, tapi kenangannya manis."),
                        new DialogueOption("Apa yang paling berubah dari desa ini?", "Sekarang warga berani membuka jendela lagi. Dulu asap membuat mereka takut keluar rumah.")
                    },
                    new[]
                    {
                        new DialogueOption("Semoga buahnya segera matang.", string.Empty),
                        new DialogueOption("Saya akan menyelesaikan tugas ini sebaik mungkin.", string.Empty)
                    }
                },
                "Tetua Desa menepuk bangku kosong di sampingnya, mengajakmu duduk sebentar."),
            new DialogueConversation(
                new[]
                {
                    "\"Dulu aku menyimpan biji pohon ini di kantong setiap kali berjalan ke hutan. Sekarang biji itu sudah menjadi pohon,\" kata Tetua Desa sambil menatap dahan di atasnya.",
                    "\"Kamu tidak perlu menjadi pahlawan besar. Cukup jaga apa yang sudah kamu tanam, dan ajarkan kepada yang lebih muda,\" pesannya."
                },
                new[]
                {
                    new[]
                    {
                        new DialogueOption("Kenapa Bapak menyimpan biji pohon?", "Karena aku percaya suatu hari tanah ini akan subur lagi. Biji itu adalah harapanku."),
                        new DialogueOption("Apa yang harus saya ajarkan kepada generasi berikutnya?", "Bahwa hutan bukan warisan untuk dijual, melainkan titipan untuk dijaga.")
                    },
                    new[]
                    {
                        new DialogueOption("Saya akan mengingat pesan itu.", string.Empty),
                        new DialogueOption("Terima kasih, Tetua.", string.Empty)
                    }
                },
                "Tetua Desa menutup matanya sebentar, menikmati angin yang membawa aroma daun basah.")
        };

        /// <summary>
        /// Rotates through a conversation pool without repeating the previous
        /// entry. Start the cursor at -1 so the first pick is index 0.
        /// </summary>
        public static DialogueConversation PickConversation(DialogueConversation[] pool, ref int cursor)
        {
            if (pool == null || pool.Length == 0) return default;
            cursor = (cursor + 1) % pool.Length;
            return pool[cursor];
        }

        /// <summary>Choice buttons show the option text alone; the digits are hidden.</summary>
        public static string FormatChoiceLabel(DialogueOption option) => option.Prompt;

        private static IEnumerable<DialogueConversation> AllIdleConversations()
        {
            foreach (DialogueConversation conversation in CoordinatorIdle) yield return conversation;
            foreach (DialogueConversation conversation in RangerIdlePlanting) yield return conversation;
            foreach (DialogueConversation conversation in RangerIdleEcosystem) yield return conversation;
            foreach (DialogueConversation conversation in ElderIdle) yield return conversation;
        }

        public static IEnumerable<string> AllPages(int wasteGoal)
        {
            foreach (string line in OpeningLines) yield return line;
            foreach (string page in CoordinatorBriefing) yield return page;
            foreach (string page in CoordinatorDebrief) yield return page;
            foreach (string page in RangerBriefing) yield return page;
            foreach (string page in RangerPlantingDebrief(wasteGoal)) yield return page;
            foreach (string page in RangerEcosystemDebrief(true)) yield return page;
            foreach (string page in RangerEcosystemDebrief(false)) yield return page;
            foreach (string page in ElderBriefing) yield return page;
            foreach (DialogueOption[][] group in new[] { CoordinatorBriefingOptions, CoordinatorDebriefOptions, RangerBriefingOptions, RangerPlantingDebriefOptions, RangerEcosystemDebriefOptions, ElderBriefingOptions })
                foreach (DialogueOption[] row in group)
                    foreach (DialogueOption opt in row)
                    {
                        yield return opt.Prompt;
                        if (!string.IsNullOrEmpty(opt.NpcReaction)) yield return opt.NpcReaction;
                    }
            foreach (DialogueOption opt in ReactionFollowUpOptions) yield return opt.Prompt;
            foreach (DialogueOption opt in ReminderOptions) yield return opt.Prompt;
            foreach (DialogueConversation conversation in AllIdleConversations())
            {
                foreach (string page in conversation.Pages) yield return page;
                if (conversation.Options == null) continue;
                foreach (DialogueOption[] row in conversation.Options)
                {
                    if (row == null) continue;
                    foreach (DialogueOption opt in row)
                    {
                        yield return opt.Prompt;
                        if (!string.IsNullOrEmpty(opt.NpcReaction)) yield return opt.NpcReaction;
                    }
                }
            }
        }
    }
}
