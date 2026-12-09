using System;
using System.Collections.Generic;
using System.Text;

namespace QueueingTheoryCalculator
{
    // ---------------------------------------------------------------
    // Distribution result
    // ---------------------------------------------------------------
    public class Dist
    {
        public string Name;
        public double Mean;
        public double Var;
        public double Sd;
        public double Rate;
    }

    // ---------------------------------------------------------------
    // Result of one analysis run
    // ---------------------------------------------------------------
    public class CalcResult
    {
        public string Model;
        public bool Multi;
        public int C;
        public Dist A, S;
        public double Rho, Ca2, Cs2, L, Lq, W, Wq, P0, Pw;
        public double[] Pn;
    }

    // ---------------------------------------------------------------
    // Builds a Dist (mean / variance / rate in SECONDS) from raw inputs.
    // f = seconds per selected time unit. A null value means "not a valid number".
    // ---------------------------------------------------------------
    public static class DistBuilder
    {
        private static Dist Make(string name, double mean, double vr)
        {
            return new Dist
            {
                Name = name,
                Mean = mean,
                Var = vr,
                Sd = Math.Sqrt(vr),
                Rate = 1 / mean
            };
        }

        public static bool TryExponential(double? v, bool byRate, double f, string who,
            out Dist d, out string err)
        {
            d = null; err = null;
            if (!v.HasValue || v.Value <= 0)
            {
                err = who + ": enter a positive " + (byRate ? "rate." : "mean time.");
                return false;
            }

            double mean = (byRate ? 1 / v.Value : v.Value) * f;
            d = Make("Exponential", mean, mean * mean);
            return true;
        }

        public static bool TryUniform(double? a, double? b, double f, string who,
            out Dist d, out string err)
        {
            d = null; err = null;
            if (!a.HasValue || !b.HasValue || a.Value < 0 || b.Value <= a.Value)
            {
                err = who + ": Uniform needs minimum ≥ 0 and maximum > minimum.";
                return false;
            }

            double p = a.Value, q = b.Value;
            d = Make("Uniform", (p + q) / 2 * f, (q - p) * (q - p) / 12 * f * f);
            return true;
        }

        public static bool TryGammaShapeScale(double? shape, double? scale, double f, string who,
            out Dist d, out string err)
        {
            d = null; err = null;
            if (!shape.HasValue || !scale.HasValue || shape.Value <= 0 || scale.Value <= 0)
            {
                err = who + ": Gamma shape and scale must be positive.";
                return false;
            }

            double p = shape.Value, q = scale.Value;
            d = Make("Gamma (Shape + Scale)", p * q * f, p * q * q * f * f);
            return true;
        }

        public static bool TryGammaRateShape(double? shape, double? rate, double f, string who,
            out Dist d, out string err)
        {
            d = null; err = null;
            if (!shape.HasValue || !rate.HasValue || shape.Value <= 0 || rate.Value <= 0)
            {
                err = who + ": Gamma rate and shape must be positive.";
                return false;
            }

            double p = shape.Value, q = rate.Value;
            d = Make("Gamma (Rate + Shape)", f / q, f * f / (p * q * q));
            return true;
        }

        public static bool TryNormal(double? m, double? spread, bool meanInput, bool sdInput,
            double f, string who, out Dist d, out string err)
        {
            d = null; err = null;
            if (!m.HasValue || !spread.HasValue || m.Value <= 0 || spread.Value < 0)
            {
                err = who + ": Normal needs " +
                    (meanInput ? "mean time" : "rate") +
                    " > 0 and " +
                    (sdInput ? "standard deviation" : "variance") +
                    " ≥ 0.";
                return false;
            }

            double p = m.Value, q = spread.Value;
            double mean = (meanInput ? p : 1 / p) * f;
            double vr = (sdInput ? q * q : q) * f * f;
            d = Make("Normal", mean, vr);
            return true;
        }
    }

    // ---------------------------------------------------------------
    // Calculation engine
    // ---------------------------------------------------------------
    public static class QueueCalculatorEngine
    {
        // ---- model helpers ----
        public static string ModelName(int modelIdx, bool multi)
        {
            string[] k = { "M/M", "M/G", "G/G" };
            return k[modelIdx] + (multi ? "/c" : "/1");
        }

        public static bool IsMM(string model) { return model.StartsWith("M/M"); }
        public static bool IsMG(string model) { return model.StartsWith("M/G"); }
        public static bool IsGG(string model) { return model.StartsWith("G/G"); }

        // rho = lambda / (c * mu)
        public static double Utilization(Dist A, Dist S, int c)
        {
            return A.Rate / (c * S.Rate);
        }

        public static bool IsStable(double rho) { return rho < 1; }

        // ---- Erlang C ----
        public static void ErlangC(double a, int c,
            out double p0, out double pw, out double lqMMc)
        {
            double rho = a / c;
            double sum = 0, term = 1;

            for (int n = 0; n < c; n++)
            {
                sum += term;
                term *= a / (n + 1);
            }

            double lastTerm = term / (1 - rho);

            p0 = 1 / (sum + lastTerm);
            pw = lastTerm * p0;
            lqMMc = pw * rho / (1 - rho);
        }

        // ---- average number in queue for each model ----
        public static double LqModel(string model, bool multi, int c,
            double lambda, double mu, double ca2, double cs2, double svcVar)
        {
            double rho = lambda / (c * mu);

            bool mm = IsMM(model);
            bool mg = IsMG(model);

            if (!multi)
            {
                if (mm)
                    return rho * rho / (1 - rho);

                if (mg)
                    return (lambda * lambda * svcVar + rho * rho) /
                        (2 * (1 - rho));

                return (rho * rho * (1 + cs2) * (ca2 + rho * rho * cs2)) /
                    (2 * (1 - rho) * (1 + rho * rho * cs2));
            }

            double p0, pw, lqMMc;

            ErlangC(lambda / mu, c, out p0, out pw, out lqMMc);

            if (mm) return lqMMc;
            if (mg) return lqMMc * (1 + cs2) / 2;

            return lqMMc * (ca2 + cs2) / 2;
        }

        // ---- full analysis (call only when rho < 1) ----
        public static CalcResult Calculate(string model, bool multi, int c, Dist A, Dist S)
        {
            bool mm = IsMM(model);

            double lambda = A.Rate;
            double mu = S.Rate;

            double rho = lambda / (c * mu);

            double ca2 = A.Var / (A.Mean * A.Mean);
            double cs2 = S.Var / (S.Mean * S.Mean);

            double Lq = LqModel(model, multi, c, lambda, mu, ca2, cs2, S.Var);

            double P0, Pw, unused;
            ErlangC(lambda / mu, c, out P0, out Pw, out unused);

            double Wq = Lq / lambda;
            double W = Wq + S.Mean;
            double L = lambda * W;

            double[] Pn = null;

            if (mm)
            {
                int cnt = Math.Min(c + 8, 24);
                Pn = new double[cnt + 1];

                double a = lambda / mu;
                double p = P0;

                for (int n = 0; n <= cnt; n++)
                {
                    Pn[n] = p * 100;
                    p = (n + 1 <= c) ? p * a / (n + 1) : p * a / c;
                }
            }

            return new CalcResult
            {
                Model = model,
                Multi = multi,
                C = c,
                A = A,
                S = S,
                Rho = rho,
                Ca2 = ca2,
                Cs2 = cs2,
                L = L,
                Lq = Lq,
                W = W,
                Wq = Wq,
                P0 = P0,
                Pw = Pw,
                Pn = Pn
            };
        }

        // ---- sensitivity: arrival rate varied, service rate fixed ----
        // xs = utilization in %, wqs = Wq in display unit (f = seconds per unit), lqs = Lq
        public static void Sensitivity(CalcResult r, double f,
            out double[] xs, out double[] wqs, out double[] lqs)
        {
            var x = new List<double>();
            var w = new List<double>();
            var l = new List<double>();

            double lambda = r.A.Rate;
            double mu = r.S.Rate;

            for (double k = 0.3; k <= 1.6001; k += 0.05)
            {
                double lam = lambda * k;
                double rho = lam / (r.C * mu);

                if (rho >= 0.99) break;

                double lq = LqModel(r.Model, r.Multi, r.C, lam, mu, r.Ca2, r.Cs2, r.S.Var);

                x.Add(rho * 100);
                l.Add(lq);
                w.Add(lq / lam / f);
            }

            xs = x.ToArray();
            wqs = w.ToArray();
            lqs = l.ToArray();
        }

        // ---- step-by-step formula text. N = number formatter ----
        public static string Derivation(CalcResult r, double f, string un, Func<double, string> N)
        {
            double lam = r.A.Rate;
            double mu = r.S.Rate;

            double lamU = lam * f;
            double muU = mu * f;

            double wqU = r.Wq / f;
            double sU = r.S.Mean / f;
            double wU = r.W / f;

            StringBuilder sb = new StringBuilder();

            sb.AppendLine("Step 1  Utilization");

            sb.AppendLine("   ρ = λ / (c·μ) = " + N(lamU) +
                " / (" + r.C + " × " + N(muU) + ") = " + N(r.Rho));

            sb.AppendLine();

            sb.AppendLine("Step 2  Average number in queue, Lq   [" +
                r.Model + "]");

            if (!r.Multi)
            {
                if (IsMM(r.Model))
                {
                    sb.AppendLine("   Lq = ρ² / (1 − ρ) = " +
                        N(r.Rho * r.Rho) + " / " +
                        N(1 - r.Rho) + " = " + N(r.Lq));
                }
                else if (IsMG(r.Model))
                {
                    sb.AppendLine("   Lq = (λ²σs² + ρ²) / (2(1 − ρ))   [Pollaczek–Khinchine]");

                    sb.AppendLine("      = (" +
                        N(lam * lam * r.S.Var) + " + " +
                        N(r.Rho * r.Rho) + ") / (2 × " +
                        N(1 - r.Rho) + ") = " + N(r.Lq));
                }
                else
                {
                    sb.AppendLine("   Lq ≈ ρ²(1+Cs²)(Ca²+ρ²Cs²) / (2(1−ρ)(1+ρ²Cs²))");

                    sb.AppendLine("   with Ca² = " +
                        N(r.Ca2) + ", Cs² = " + N(r.Cs2));

                    sb.AppendLine("      = " + N(r.Lq));
                }
            }
            else
            {
                double p0, pw, lqMMc;

                ErlangC(lam / mu, r.C,
                    out p0, out pw, out lqMMc);

                sb.AppendLine("   a = λ/μ = " + N(lam / mu) +
                    "      c = " + r.C);

                sb.AppendLine("   P₀ = 1 / ( Σ aⁿ/n!  (n = 0..c−1)  +  aᶜ / (c!(1−ρ)) ) = " +
                    N(p0));

                sb.AppendLine("   C(c,a) = aᶜ/(c!(1−ρ)) · P₀ = " +
                    N(pw) + "     (probability of waiting, Erlang C)");

                sb.AppendLine("   Lq(M/M/c) = C(c,a)·ρ / (1−ρ) = " +
                    N(lqMMc));

                if (IsMG(r.Model))
                    sb.AppendLine("   Lq ≈ Lq(M/M/c)·(1+Cs²)/2 = " +
                        N(lqMMc) + " × (1 + " +
                        N(r.Cs2) + ") / 2 = " + N(r.Lq));

                else if (IsGG(r.Model))
                    sb.AppendLine("   Lq ≈ Lq(M/M/c)·(Ca²+Cs²)/2 = " +
                        N(lqMMc) + " × (" + N(r.Ca2) + " + " +
                        N(r.Cs2) + ") / 2 = " + N(r.Lq));
            }

            sb.AppendLine();
            sb.AppendLine("Step 3  Waiting time in queue (Little's Law)");

            sb.AppendLine("   Wq = Lq / λ = " +
                N(r.Lq) + " / " + N(lamU) + " = " +
                N(wqU) + " " + un);

            sb.AppendLine();
            sb.AppendLine("Step 4  Time in system");

            sb.AppendLine("   W = Wq + E(S) = " +
                N(wqU) + " + " + N(sU) + " = " +
                N(wU) + " " + un);

            sb.AppendLine();
            sb.AppendLine("Step 5  Number in system");

            sb.AppendLine("   L = λ·W = " +
                N(lamU) + " × " + N(wU) + " = " + N(r.L));

            sb.AppendLine("   check: Lq + λ/μ = " +
                N(r.Lq) + " + " + N(lam / mu) +
                " = " + N(r.Lq + lam / mu));

            sb.AppendLine();

            sb.AppendLine("Notation: λ arrival rate, μ service rate per server, c servers, ρ utilization,");
            sb.AppendLine("Lq / L number in queue / system, Wq / W time in queue / system, P₀ system empty,");
            sb.Append("Ca² / Cs² squared coefficient of variation (variance / mean²). Steady state needs ρ < 1.");

            return sb.ToString();
        }
    }
}
