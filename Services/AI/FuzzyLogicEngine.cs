// =============================================================================
// HypoxiaMonitor - FuzzyLogicEngine.cs
// Service: Implementasi Fuzzy Logic untuk Klasifikasi Kondisi Hipoksia
// =============================================================================
// ALGORITMA: Mamdani Fuzzy Inference System
//
// VARIABEL INPUT:
//   1. SpO2 (Saturasi Oksigen): 70–100%
//      - LOW (Hipoksia) : trapezoid [70, 70, 85, 90]
//      - MEDIUM (Warning): trapezoid [85, 90, 93, 95]
//      - HIGH (Normal)  : trapezoid [93, 95, 100, 100]
//
//   2. HeartRate: 30–200 BPM
//      - LOW (Bradikardi) : trapezoid [30, 30, 50, 60]
//      - NORMAL           : trapezoid [55, 65, 90, 100]
//      - HIGH (Takikardi) : trapezoid [95, 110, 200, 200]
//
// VARIABEL OUTPUT:
//   - NORMAL   : Risiko rendah (0.0–0.33)
//   - WARNING  : Risiko sedang (0.33–0.66)
//   - HIPOKSIA : Risiko tinggi (0.66–1.0)
//
// RULE BASE (Fuzzy Rules):
//   R1: IF SpO2=LOW THEN Hipoksia
//   R2: IF SpO2=MEDIUM AND HR=NORMAL THEN Warning
//   R3: IF SpO2=MEDIUM AND HR=HIGH   THEN Hipoksia
//   R4: IF SpO2=MEDIUM AND HR=LOW    THEN Hipoksia
//   R5: IF SpO2=HIGH  AND HR=NORMAL  THEN Normal
//   R6: IF SpO2=HIGH  AND HR=HIGH    THEN Warning
//   R7: IF SpO2=HIGH  AND HR=LOW     THEN Warning
// =============================================================================

using HypoxiaMonitor.Services.AI;

namespace HypoxiaMonitor.Services.AI
{
    /// <summary>
    /// Implementasi Fuzzy Logic Engine menggunakan Mamdani Inference System
    /// dengan membership function trapezoidal untuk klasifikasi kondisi hipoksia.
    /// </summary>
    public class FuzzyLogicEngine : IFuzzyLogicEngine
    {
        // ─────────────────────────────────────────────────────────────────────
        // MEMBERSHIP FUNCTIONS - SpO2
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Derajat keanggotaan SpO2 ke kategori LOW (Hipoksia)
        /// Trapezoid: [70, 70, 85, 90]
        /// </summary>
        private double SpO2_Low(double spo2)
            => TrapezoidMF(spo2, 70, 70, 85, 90);

        /// <summary>
        /// Derajat keanggotaan SpO2 ke kategori MEDIUM (Warning)
        /// Trapezoid: [85, 90, 93, 95]
        /// </summary>
        private double SpO2_Medium(double spo2)
            => TrapezoidMF(spo2, 85, 90, 93, 95);

        /// <summary>
        /// Derajat keanggotaan SpO2 ke kategori HIGH (Normal)
        /// Trapezoid: [93, 95, 100, 100]
        /// </summary>
        private double SpO2_High(double spo2)
            => TrapezoidMF(spo2, 93, 95, 100, 100);

        // ─────────────────────────────────────────────────────────────────────
        // MEMBERSHIP FUNCTIONS - Heart Rate
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Derajat keanggotaan HR ke kategori LOW (Bradikardi)
        /// Trapezoid: [30, 30, 50, 60]
        /// </summary>
        private double HR_Low(double hr)
            => TrapezoidMF(hr, 30, 30, 50, 60);

        /// <summary>
        /// Derajat keanggotaan HR ke kategori NORMAL
        /// Trapezoid: [55, 65, 90, 100]
        /// </summary>
        private double HR_Normal(double hr)
            => TrapezoidMF(hr, 55, 65, 90, 100);

        /// <summary>
        /// Derajat keanggotaan HR ke kategori HIGH (Takikardi)
        /// Trapezoid: [95, 110, 200, 200]
        /// </summary>
        private double HR_High(double hr)
            => TrapezoidMF(hr, 95, 110, 200, 200);

        // ─────────────────────────────────────────────────────────────────────
        // METODE UTAMA: Klasifikasi
        // ─────────────────────────────────────────────────────────────────────

        /// <inheritdoc />
        public FuzzyResult Classify(int spo2, int heartRate)
        {
            double s = spo2;
            double hr = heartRate;

            // Hitung derajat keanggotaan input
            double sLow    = SpO2_Low(s);
            double sMedium = SpO2_Medium(s);
            double sHigh   = SpO2_High(s);
            double hrLow   = HR_Low(hr);
            double hrNormal= HR_Normal(hr);
            double hrHigh  = HR_High(hr);

            // ── EVALUASI RULE BASE ──────────────────────────────────────────
            // R1: IF SpO2=LOW → Hipoksia (bobot penuh)
            double rule1_hypoxia = sLow;

            // R2: IF SpO2=MEDIUM AND HR=NORMAL → Warning
            double rule2_warning = Math.Min(sMedium, hrNormal);

            // R3: IF SpO2=MEDIUM AND HR=HIGH → Hipoksia
            double rule3_hypoxia = Math.Min(sMedium, hrHigh);

            // R4: IF SpO2=MEDIUM AND HR=LOW → Hipoksia
            double rule4_hypoxia = Math.Min(sMedium, hrLow);

            // R5: IF SpO2=HIGH AND HR=NORMAL → Normal
            double rule5_normal = Math.Min(sHigh, hrNormal);

            // R6: IF SpO2=HIGH AND HR=HIGH → Warning
            double rule6_warning = Math.Min(sHigh, hrHigh);

            // R7: IF SpO2=HIGH AND HR=LOW → Warning
            double rule7_warning = Math.Min(sHigh, hrLow);

            // ── AGREGASI OUTPUT (MAX) ────────────────────────────────────────
            double membershipNormal  = rule5_normal;
            double membershipWarning = Math.Max(rule2_warning, Math.Max(rule6_warning, rule7_warning));
            double membershipHypoxia = Math.Max(rule1_hypoxia, Math.Max(rule3_hypoxia, rule4_hypoxia));

            // ── DEFUZZIFIKASI (Center of Gravity sederhana) ─────────────────
            // Representasi centroid tiap kategori pada skala risiko 0–1:
            // Normal = 0.15, Warning = 0.50, Hipoksia = 0.85
            double totalWeight = membershipNormal + membershipWarning + membershipHypoxia;
            double riskScore = totalWeight > 0
                ? (membershipNormal * 0.15 + membershipWarning * 0.50 + membershipHypoxia * 0.85) / totalWeight
                : 0.0;

            // ── TENTUKAN LABEL DOMINAN ───────────────────────────────────────
            string label;
            string color;
            string desc;

            if (membershipHypoxia >= membershipWarning && membershipHypoxia >= membershipNormal)
            {
                label = "HIPOKSIA";
                color = "#FF1744";
                desc  = $"⚠ Fuzzy: SpO₂ kritis (µ={membershipHypoxia:F2}). Indikasi hipoksia terdeteksi.";
            }
            else if (membershipWarning >= membershipNormal)
            {
                label = "WARNING";
                color = "#FFD600";
                desc  = $"⚡ Fuzzy: Kondisi perlu perhatian (µ={membershipWarning:F2}). Monitor ketat.";
            }
            else
            {
                label = "NORMAL";
                color = "#00E676";
                desc  = $"✅ Fuzzy: Kondisi dalam batas normal (µ={membershipNormal:F2}).";
            }

            return new FuzzyResult
            {
                StatusLabel       = label,
                RiskScore         = Math.Round(riskScore, 3),
                MembershipNormal  = Math.Round(membershipNormal, 3),
                MembershipWarning = Math.Round(membershipWarning, 3),
                MembershipHypoxia = Math.Round(membershipHypoxia, 3),
                StatusColor       = color,
                Description       = desc
            };
        }

        // ─────────────────────────────────────────────────────────────────────
        // HELPER: Trapezoidal Membership Function
        // ─────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Trapezoidal Membership Function: trapezoid(a, b, c, d)
        /// - x &lt;= a : 0
        /// - a &lt;= x &lt;= b : (x-a)/(b-a)   ← naik
        /// - b &lt;= x &lt;= c : 1              ← plateau
        /// - c &lt;= x &lt;= d : (d-x)/(d-c)   ← turun
        /// - x &gt;= d : 0
        /// </summary>
        private static double TrapezoidMF(double x, double a, double b, double c, double d)
        {
            if (x <= a || x >= d) return 0.0;
            if (x >= b && x <= c) return 1.0;
            if (x < b) return (x - a) / (b - a);
            return (d - x) / (d - c);
        }
    }
}
