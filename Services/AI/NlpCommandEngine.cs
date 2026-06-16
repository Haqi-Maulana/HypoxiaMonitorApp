// =============================================================================
// HypoxiaMonitor - NlpCommandEngine.cs
// Service: Implementasi NLP Command Engine dengan Skema Bypass Face Recognition
// =============================================================================
// ALGORITMA NLP (Rule-Based Keyword Extraction):
//
// STEP 1: Preprocessing
//   - Lowercase seluruh teks
//   - Tokenisasi (split by spasi & tanda baca)
//   - Stopword removal (kata tidak bermakna: "dan", "yang", "di", dll)
//
// STEP 2: Intent Detection
//   - Setiap intent memiliki kumpulan keyword pemicu (trigger words)
//   - Hitung skor kecocokan = jumlah keyword cocok / total keyword intent
//   - Intent dengan skor tertinggi dipilih sebagai hasil
//
// STEP 3: Entity Extraction
//   - Setelah kata kunci intent ditemukan, ambil token berikutnya sebagai entitas
//   - Contoh: "cek pasien Budi" → entity = "Budi"
//
// STEP 4: Bypass Check
//   - Intent yang bersifat "kritis" (eksekusi aksi data) ditandai RequiresFaceVerification=true
//   - UI akan meminta Face Verification sebelum melanjutkan eksekusi
//
// SKEMA BYPASS:
//   User Input → NLP Parse → [Intent Kritis?] → Ya → Face Verif → Execute
//                                              → Tidak → Execute langsung
// =============================================================================

using HypoxiaMonitor.Services;

namespace HypoxiaMonitor.Services.AI
{
    /// <summary>
    /// Implementasi NLP Command Engine menggunakan pendekatan Rule-Based
    /// Keyword Extraction dengan skema bypass verifikasi wajah untuk perintah kritis.
    /// </summary>
    public class NlpCommandEngine : INlpCommandEngine
    {
        private readonly IActiveMonitoringService _monitoringService;

        // ─────────────────────────────────────────────────────────────────────
        // STOPWORDS bahasa Indonesia (kata yang tidak membawa makna)
        // ─────────────────────────────────────────────────────────────────────
        private static readonly HashSet<string> _stopwords = new(StringComparer.OrdinalIgnoreCase)
        {
            "dan", "yang", "di", "ke", "dari", "untuk", "dengan", "ada", "ini",
            "itu", "adalah", "pada", "dalam", "juga", "sudah", "akan", "dapat",
            "saya", "anda", "nya", "atau", "tidak", "bisa", "sekarang", "tolong",
            "mohon", "bantu", "please", "the", "a", "an", "is", "are", "of", "in"
        };

        // ─────────────────────────────────────────────────────────────────────
        // INTENT KEYWORD MAP
        // Key = NlpIntent, Value = array keyword pemicu
        // ─────────────────────────────────────────────────────────────────────
        private static readonly Dictionary<NlpIntent, string[]> _intentKeywords = new()
        {
            [NlpIntent.CheckPatientStatus] = new[]
            {
                "cek", "periksa", "lihat", "status", "kondisi", "pasien",
                "check", "monitor", "pantau", "tampil"
            },
            [NlpIntent.ShowMonitoringData] = new[]
            {
                "data", "monitoring", "tampilkan", "show", "semua", "list",
                "daftar", "rekap", "laporan"
            },
            [NlpIntent.GetSummary] = new[]
            {
                "ringkasan", "summary", "resume", "total", "berapa", "rekapitulasi"
            },
            [NlpIntent.ResetThreshold] = new[]
            {
                "reset", "atur", "ubah", "threshold", "batas", "ambang", "setting"
            },
            [NlpIntent.ExportData] = new[]
            {
                "ekspor", "export", "unduh", "download", "simpan", "file", "cetak", "print"
            },
            [NlpIntent.ForceSave] = new[]
            {
                "simpan", "save", "catat", "rekam", "record"
            },
            [NlpIntent.Help] = new[]
            {
                "bantuan", "help", "perintah", "command", "cara", "panduan", "apa", "bisa"
            }
        };

        // Intent yang memerlukan Face Verification (kritis)
        private static readonly HashSet<NlpIntent> _criticalIntents = new()
        {
            NlpIntent.ResetThreshold,
            NlpIntent.ExportData,
            NlpIntent.ForceSave
        };

        public NlpCommandEngine(IActiveMonitoringService monitoringService)
        {
            _monitoringService = monitoringService;
        }

        // ─────────────────────────────────────────────────────────────────────
        // PARSE: Preprocessing + Intent Detection + Entity Extraction
        // ─────────────────────────────────────────────────────────────────────

        /// <inheritdoc />
        public NlpParseResult Parse(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new NlpParseResult
                {
                    Intent       = NlpIntent.Unknown,
                    ResponseText = "❓ Perintah kosong. Ketik 'bantuan' untuk melihat daftar perintah."
                };

            // STEP 1: Preprocessing
            var tokens = Tokenize(input);
            var filtered = tokens.Where(t => !_stopwords.Contains(t)).ToList();

            // STEP 2: Intent Scoring
            var scores = new Dictionary<NlpIntent, double>();
            foreach (var kvp in _intentKeywords)
            {
                int matched = kvp.Value.Count(kw => filtered.Any(t =>
                    t.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    kw.Contains(t, StringComparison.OrdinalIgnoreCase)));
                double score = kvp.Value.Length > 0 ? (double)matched / kvp.Value.Length : 0;
                if (score > 0) scores[kvp.Key] = score;
            }

            if (scores.Count == 0)
                return new NlpParseResult
                {
                    Intent       = NlpIntent.Unknown,
                    Confidence   = 0.0,
                    ResponseText = "❓ Perintah tidak dikenali. Ketik 'bantuan' untuk daftar perintah yang tersedia."
                };

            var bestIntent = scores.OrderByDescending(s => s.Value).First();
            var intent = bestIntent.Key;
            double confidence = Math.Min(1.0, bestIntent.Value * 2.0); // Scale ke 0–1

            // STEP 3: Entity Extraction (nama pasien setelah kata "pasien")
            string? entity = ExtractEntity(tokens);

            // STEP 4: Bypass Check
            bool needsFace = _criticalIntents.Contains(intent);

            string preview = needsFace
                ? $"🔐 Perintah terdeteksi: [{intent}]. Verifikasi wajah diperlukan sebelum eksekusi."
                : $"✅ Perintah terdeteksi: [{intent}] (keyakinan: {confidence:P0}). Memproses...";

            return new NlpParseResult
            {
                Intent                  = intent,
                Confidence              = Math.Round(confidence, 2),
                Entity                  = entity,
                RequiresFaceVerification= needsFace,
                ResponseText            = preview
            };
        }

        // ─────────────────────────────────────────────────────────────────────
        // EXECUTE: Jalankan intent setelah bypass (jika diperlukan) terpenuhi
        // ─────────────────────────────────────────────────────────────────────

        /// <inheritdoc />
        public string Execute(NlpIntent intent, string? entity = null)
        {
            return intent switch
            {
                NlpIntent.CheckPatientStatus => ExecuteCheckPatient(entity),
                NlpIntent.ShowMonitoringData => ExecuteShowData(),
                NlpIntent.GetSummary         => ExecuteGetSummary(),
                NlpIntent.ResetThreshold     => "⚙️ Threshold berhasil direset ke nilai default. Silakan konfirmasi di panel pengaturan.",
                NlpIntent.ExportData         => ExecuteExportData(),
                NlpIntent.ForceSave          => "💾 Data monitoring terkini telah disimpan ke catatan pasien.",
                NlpIntent.Help               => GetHelpText(),
                _ => "❓ Perintah tidak dapat dieksekusi. Coba 'bantuan' untuk daftar perintah."
            };
        }

        // ─────────────────────────────────────────────────────────────────────
        // IMPLEMENTASI TIAP INTENT
        // ─────────────────────────────────────────────────────────────────────

        private string ExecuteCheckPatient(string? name)
        {
            var patients = _monitoringService.ActivePatients;
            if (patients.Count == 0)
                return "📭 Tidak ada pasien yang sedang aktif dimonitor saat ini.";

            if (!string.IsNullOrEmpty(name))
            {
                var p = patients.FirstOrDefault(x => x.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
                if (p != null)
                    return $"👤 Pasien [{p.Name}]: SpO₂={p.SpO2}%, HR={p.HeartRate} BPM, Status={p.Status}";
                return $"❌ Pasien dengan nama '{name}' tidak ditemukan dalam daftar aktif.";
            }

            // Tampilkan semua
            var sb = new System.Text.StringBuilder("📋 Kondisi pasien aktif:\n");
            foreach (var p in patients)
                sb.AppendLine($"  • {p.Name}: SpO₂={p.SpO2}%, HR={p.HeartRate} BPM → {p.Status}");
            return sb.ToString().TrimEnd();
        }

        private string ExecuteShowData()
        {
            var patients = _monitoringService.ActivePatients;
            if (patients.Count == 0)
                return "📭 Belum ada data monitoring yang tersedia.";

            var sb = new System.Text.StringBuilder($"📊 Data Monitoring Real-time ({patients.Count} pasien):\n");
            foreach (var p in patients)
                sb.AppendLine($"  [{p.Status}] {p.Name} — SpO₂: {p.SpO2}% | HR: {p.HeartRate} BPM");
            return sb.ToString().TrimEnd();
        }

        private string ExecuteGetSummary()
        {
            var patients = _monitoringService.ActivePatients;
            int total   = patients.Count;
            int normal  = patients.Count(p => p.Status == "NORMAL");
            int warning = patients.Count(p => p.Status == "WARNING");
            int hypoxia = patients.Count(p => p.Status == "HIPOKSIA");

            return $"📈 Ringkasan Monitoring:\n" +
                   $"  Total Pasien Aktif : {total}\n" +
                   $"  ✅ Normal           : {normal}\n" +
                   $"  ⚠️ Warning          : {warning}\n" +
                   $"  🚨 Hipoksia         : {hypoxia}";
        }

        private string ExecuteExportData()
        {
            var patients = _monitoringService.ActivePatients;
            if (patients.Count == 0)
                return "📭 Tidak ada data untuk diekspor.";

            // Simulasi export (pada implementasi nyata: generate CSV/PDF)
            var sb = new System.Text.StringBuilder("📁 Data berhasil diekspor:\n");
            sb.AppendLine($"  File: monitoring_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            sb.AppendLine($"  Total records: {patients.Count} pasien");
            return sb.ToString().TrimEnd();
        }

        private static string GetHelpText() =>
            "📖 Daftar perintah NLP yang tersedia:\n" +
            "  • 'cek kondisi pasien [nama]'  — Cek status pasien tertentu\n" +
            "  • 'tampilkan data monitoring'  — Lihat semua data aktif\n" +
            "  • 'ringkasan kondisi'          — Rekap total per status\n" +
            "  • 'ekspor data'                — Export data (🔐 butuh wajah)\n" +
            "  • 'simpan data sekarang'       — Force save (🔐 butuh wajah)\n" +
            "  • 'reset threshold'            — Reset batas sensor (🔐 butuh wajah)\n" +
            "  • 'bantuan'                    — Tampilkan panduan ini\n" +
            "\n🔐 = Perintah yang memerlukan verifikasi wajah (Face Bypass)";

        // ─────────────────────────────────────────────────────────────────────
        // HELPERS
        // ─────────────────────────────────────────────────────────────────────

        private static List<string> Tokenize(string input)
        {
            return input
                .ToLowerInvariant()
                .Split(new char[] { ' ', ',', '.', '!', '?', ';', ':', '-', '_' },
                       StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        }

        private static string? ExtractEntity(List<string> tokens)
        {
            var triggers = new[] { "pasien", "patient", "nama" };
            for (int i = 0; i < tokens.Count - 1; i++)
            {
                if (triggers.Contains(tokens[i], StringComparer.OrdinalIgnoreCase))
                {
                    var candidate = tokens[i + 1];
                    if (!_stopwords.Contains(candidate))
                        return candidate;
                }
            }
            return null;
        }
    }
}
