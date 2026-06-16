// =============================================================================
// HypoxiaMonitor - AnnPredictor.cs
// Service: Implementasi Artificial Neural Network untuk prediksi risiko hipoksia
// =============================================================================
// ARSITEKTUR JARINGAN SARAF:
//
// INPUT LAYER (4 neuron):
//   x1 = SpO2 ternormalisasi           [0.0–1.0]  (SpO2/100)
//   x2 = HeartRate ternormalisasi      [0.0–1.0]  (HR/200)
//   x3 = Tren SpO2 (slope rata-rata)   [-1.0–1.0] (turun=negatif=bahaya)
//   x4 = Variabilitas HR               [0.0–1.0]  (std dev / 50)
//
// HIDDEN LAYER (6 neuron, aktivasi Sigmoid):
//   Weights W1[4][6] dikalibrasi berdasarkan domain medis
//
// OUTPUT LAYER (1 neuron, aktivasi Sigmoid):
//   Weights W2[6][1] dikalibrasi
//   Output: skor risiko 0.0 (aman) – 1.0 (kritis)
//
// KALIBRASI WEIGHTS:
//   - SpO2 rendah → neuron risiko aktif kuat (bobot negatif besar)
//   - Tren SpO2 turun → meningkatkan risiko
//   - HR ekstrem → meningkatkan risiko
//   - Variabilitas HR tinggi → meningkatkan risiko
// =============================================================================

using HypoxiaMonitor.Services.AI;

namespace HypoxiaMonitor.Services.AI
{
    /// <summary>
    /// Implementasi Feedforward Artificial Neural Network untuk prediksi
    /// risiko hipoksia pasien 5 menit ke depan.
    /// </summary>
    public class AnnPredictor : IAnnPredictor
    {
        // ─────────────────────────────────────────────────────────────────────
        // WEIGHTS LAYER 1: Input → Hidden (4 input, 6 hidden neuron)
        // Baris = neuron hidden, Kolom = input (spo2, hr, tren_spo2, var_hr)
        // ─────────────────────────────────────────────────────────────────────
        private readonly double[,] _W1 = new double[6, 4]
        {
            // spo2    hr      tren    var_hr
            { -3.2,   0.5,   -2.8,    1.1 },  // Neuron H1: sensitif SpO2 rendah + turun
            { -2.8,   0.3,   -1.5,    0.8 },  // Neuron H2: sensitif SpO2 rendah
            {  0.4,   2.5,    0.3,    1.5 },  // Neuron H3: sensitif HR tinggi
            {  0.3,  -2.6,    0.2,    1.3 },  // Neuron H4: sensitif HR rendah (bradikardi)
            { -1.8,   1.2,   -2.2,    0.6 },  // Neuron H5: kombinasi SpO2 + tren
            { -0.9,   0.8,   -1.0,    2.0 },  // Neuron H6: sensitif variabilitas
        };

        // Bias hidden layer
        private readonly double[] _B1 = { 1.2, 0.8, -0.5, -0.3, 0.6, 0.2 };

        // ─────────────────────────────────────────────────────────────────────
        // WEIGHTS LAYER 2: Hidden → Output (6 hidden, 1 output)
        // ─────────────────────────────────────────────────────────────────────
        private readonly double[] _W2 = { 1.8, 1.5, 1.3, 1.2, 1.6, 1.0 };
        private readonly double   _B2 = -3.5;

        // ─────────────────────────────────────────────────────────────────────
        // METODE UTAMA: Prediksi
        // ─────────────────────────────────────────────────────────────────────

        /// <inheritdoc />
        public AnnPrediction Predict(IList<int> spo2History, IList<int> hrHistory)
        {
            // Tidak cukup data untuk prediksi bermakna
            if (spo2History == null || spo2History.Count < 3 ||
                hrHistory == null   || hrHistory.Count < 3)
            {
                return new AnnPrediction
                {
                    RiskScore       = 0.0,
                    PredictionLabel = "DATA KURANG",
                    Confidence      = 0,
                    LabelColor      = "#607D8B",
                    Description     = "ANN: Butuh minimal 3 data poin untuk prediksi."
                };
            }

            // ── FEATURE EXTRACTION ────────────────────────────────────────
            // x1: SpO2 rata-rata terakhir (ternormalisasi)
            double avgSpo2 = spo2History.TakeLast(5).Average();
            double x1 = Clamp(avgSpo2 / 100.0, 0.0, 1.0);

            // x2: HR rata-rata terakhir (ternormalisasi)
            double avgHr = hrHistory.TakeLast(5).Average();
            double x2 = Clamp(avgHr / 200.0, 0.0, 1.0);

            // x3: Tren SpO2 (slope linear sederhana — turun = negatif = bahaya)
            // Nilai 1.0 = naik kuat, -1.0 = turun kuat
            double trendSpo2 = ComputeTrend(spo2History);
            double x3 = Clamp(trendSpo2, -1.0, 1.0);

            // x4: Variabilitas HR (std dev ternormalisasi)
            double stdHr = ComputeStdDev(hrHistory.TakeLast(10).Select(v => (double)v).ToList());
            double x4 = Clamp(stdHr / 50.0, 0.0, 1.0);

            double[] inputs = { x1, x2, x3, x4 };

            // ── FORWARD PASS: Layer 1 (Input → Hidden) ───────────────────
            double[] hidden = new double[6];
            for (int h = 0; h < 6; h++)
            {
                double sum = _B1[h];
                for (int i = 0; i < 4; i++)
                    sum += _W1[h, i] * inputs[i];
                hidden[h] = Sigmoid(sum);
            }

            // ── FORWARD PASS: Layer 2 (Hidden → Output) ──────────────────
            double outputSum = _B2;
            for (int h = 0; h < 6; h++)
                outputSum += _W2[h] * hidden[h];
            double riskScore = Sigmoid(outputSum);

            // ── INTERPRETASI OUTPUT ───────────────────────────────────────
            string label, color, desc;
            double confidence = Math.Round(Math.Abs(riskScore - 0.5) * 200.0, 1); // 0–100%

            if (riskScore >= 0.65)
            {
                label = "KRITIS";
                color = "#FF1744";
                desc  = $"🔴 ANN Prediksi: Risiko tinggi dalam 5 mnt ke depan (skor={riskScore:F2}). Tindakan segera diperlukan!";
            }
            else if (riskScore >= 0.40)
            {
                label = "PERLU PERHATIAN";
                color = "#FFD600";
                desc  = $"🟡 ANN Prediksi: Kondisi perlu dipantau ketat (skor={riskScore:F2}). Tren tidak stabil.";
            }
            else
            {
                label = "AMAN";
                color = "#00E676";
                desc  = $"🟢 ANN Prediksi: Kondisi stabil (skor={riskScore:F2}). Tidak ada risiko signifikan.";
            }

            return new AnnPrediction
            {
                RiskScore       = Math.Round(riskScore, 3),
                PredictionLabel = label,
                Confidence      = confidence,
                LabelColor      = color,
                Description     = desc
            };
        }

        // ─────────────────────────────────────────────────────────────────────
        // HELPER: Sigmoid Activation Function
        // σ(x) = 1 / (1 + e^-x)
        // ─────────────────────────────────────────────────────────────────────
        private static double Sigmoid(double x)
            => 1.0 / (1.0 + Math.Exp(-x));

        // ─────────────────────────────────────────────────────────────────────
        // HELPER: Hitung tren/slope data (linear regression slope sederhana)
        // Nilai positif = naik, negatif = turun
        // ─────────────────────────────────────────────────────────────────────
        private static double ComputeTrend(IList<int> data)
        {
            int n = Math.Min(data.Count, 10);
            if (n < 2) return 0.0;
            var segment = data.TakeLast(n).ToList();
            double sumX = 0, sumY = 0, sumXY = 0, sumX2 = 0;
            for (int i = 0; i < n; i++)
            {
                sumX  += i;
                sumY  += segment[i];
                sumXY += i * segment[i];
                sumX2 += i * i;
            }
            double denom = n * sumX2 - sumX * sumX;
            if (Math.Abs(denom) < 1e-9) return 0.0;
            double slope = (n * sumXY - sumX * sumY) / denom;
            // Normalisasi: slope dalam unit/detik, range sekitar -5 to +5 untuk SpO2
            return Clamp(slope / 5.0, -1.0, 1.0);
        }

        // ─────────────────────────────────────────────────────────────────────
        // HELPER: Standard Deviation
        // ─────────────────────────────────────────────────────────────────────
        private static double ComputeStdDev(IList<double> data)
        {
            if (data.Count < 2) return 0.0;
            double mean = data.Average();
            double variance = data.Sum(v => (v - mean) * (v - mean)) / data.Count;
            return Math.Sqrt(variance);
        }

        private static double Clamp(double value, double min, double max)
            => Math.Max(min, Math.Min(max, value));
    }
}
