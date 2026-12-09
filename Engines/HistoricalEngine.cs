#nullable disable
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System;
using ClosedXML.Excel;
using SpecialFunctions = MathNet.Numerics.SpecialFunctions;

namespace HistoricalModule
{
    class Patient
    {
        public string Id;
        public int Day = 1;
        public double Arrival, Start, End;   // minutes (Day offset shamil: (Day-1)*1440 + time of day)
        public string Counter;          // "C1" ya "C2"
        public double InterArrival;     // session ke pehle patient ke liye 0
        public int Session;             // kaunse observation session ka hissa hai
        public bool FirstOfSession;     // session ka pehla patient

        public double Service  { get { return End - Start; } }
        public double TAT      { get { return End - Arrival; } }
        public double Wait     { get { return TAT - Service; } }      // Waiting Time = TAT - Service Time
        public double Response { get { return Start - Arrival; } }    // Response Time = Service Start - Arrival
    }

    class EventRow
    {
        public double Time;
        public string Kind;             // ARR, JOIN, START, END, DEP
        public string Description;
        public Patient P;
        public int Prio;                // same time par order
        public int Queue;
        public string ServerStatus;
        public int InSystem;
    }

    class ChiRow { public string Label; public double Observed, Expected, Part, Prob; }

    class ChiResult
    {
        public List<ChiRow> Rows = new List<ChiRow>();
        public double ChiSquare, Critical;
        public int Df;
        public bool Valid;             
        public bool Pass;
        public string Note = "";
    }

    class ServerStat
    {
        public string Name, Counter;
        public int Served, Waited;
        public double AvgWait, MaxWait, Busy, Util;
    }

    class HistoricalResults
    {
        public double Rho, PctWaiting;          // traffic intensity (lambda / 2mu), % customers who waited
        public ServerStat Srv1, Srv2;
        public List<Patient> Patients;
        public int N;
        public double LambdaBlock;      // patients per 6-minute block (Excel wala: 0.8125)
        public double Lambda;           // patients per MINUTE = LambdaBlock / 6 (0.1354) -> queueing formulas
        public int BlockCount;          // 6-minute blocks ki tadaad (400)
        public double BlockWidth;       // 6
        public double MeanService, Variance, Mu;
        public double GammaAlpha, GammaBeta;
        public double AvgWait, AvgService, AvgTat;
        public double Lq, L, Throughput;
        public double UtilC1, UtilC2, UtilOverall;
        public int MaxQueue;
        public double TotalTime;
        public ChiResult ArrivalTest, ServiceTest;
        public List<EventRow> Events;
    }

    // ==================================================================
    //  EXCEL LOADER + VALIDATION - koi UI dependency nahi
    // ==================================================================
    static class ExcelLoader
    {
        public static bool ClockTimes;

        public static List<Patient> Load(string path)
        {
            ClockTimes = false;
            var patients = new List<Patient>();

            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var wb = new XLWorkbook(fs))
                {
                    var ws = wb.Worksheet(1);
                    int lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
                    int lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

                    var cols = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    int headerRow = 0;
                    //header row
                    for (int r = 1; r <= Math.Min(15, lastRow) && headerRow == 0; r++)
                    {
                        cols.Clear();

                        for (int c = 1; c <= lastCol; c++)
                        {
                            string h = ws.Cell(r, c).GetString().Trim();
                            if (h != "" && !cols.ContainsKey(h))
                                cols[h] = c;
                        }

                        if (cols.ContainsKey("Arrival Time"))
                            headerRow = r;
                    }

                    if (headerRow == 0)
                        throw new InvalidDataException("Header row not found: Arrival Time.");
                    //check if all headers
                    foreach (string name in new[] { "Arrival Time", "Service Start Time", "Service End Time", "Counter" })
                        if (!cols.ContainsKey(name))
                            throw new InvalidDataException("Required column missing: " + name);

                    int cId = cols.ContainsKey("Patient ID") ? cols["Patient ID"] :
                              cols.ContainsKey("ID") ? cols["ID"] : 0;

                    if (cId == 0)
                        throw new InvalidDataException("ID or Patient ID column missing.");

                    int cDay = cols.ContainsKey("Day") ? cols["Day"] : 0;
                    int cArr = cols["Arrival Time"];
                    int cSt = cols["Service Start Time"];
                    int cEn = cols["Service End Time"];
                    int cCnt = cols["Counter"];

                    for (int r = headerRow + 1; r <= lastRow; r++)
                    {
                        string id = ws.Cell(r, cId).GetString().Trim();
                        if (id == "") continue;

                        int day = 1;

                        if (cDay > 0 &&
                            (!int.TryParse(ws.Cell(r, cDay).GetString().Trim(), out day) || day < 1))
                            throw new InvalidDataException("Invalid Day: Patient " + id);

                        double offset = (day - 1) * 1440.0;

                        double arr = ReadTime(ws.Cell(r, cArr)) + offset;
                        double st = ReadTime(ws.Cell(r, cSt)) + offset;
                        double en = ReadTime(ws.Cell(r, cEn)) + offset;

                        string counter = ws.Cell(r, cCnt).GetString().Trim().ToUpper();

                        if (counter == "")
                            throw new InvalidDataException("Invalid Counter: Patient " + id);

                        if (arr > st || st > en)
                            throw new InvalidDataException("Invalid times: Patient " + id);

                        patients.Add(new Patient
                        {
                            Id = id,
                            Day = day,
                            Arrival = arr,
                            Start = st,
                            End = en,
                            Counter = counter
                        });
                    }
                }
            }
            catch (InvalidDataException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Could not read Excel file: " + ex.Message);
            }

            if (patients.Count < 2)
                throw new InvalidDataException("At least 2 patient records are required.");

            return patients.OrderBy(p => p.Arrival).ToList();
        }

        static double ReadTime(IXLCell cell)
        {
            return DateTime.Parse(cell.GetString()).TimeOfDay.TotalMinutes;
        }
    }

    // ==================================================================
    //  STATISTICS + ANALYSIS 
    // ==================================================================
    class Bin { public int From, To; public double O, P, E; }   // E = n * P ; To = -1 

    static class Analyzer
    {
        const double BreakGap = 120;
        public const double BlockWidth = 6;
        static double Critical(int df)
        {
            switch (df)
            {
                case 1: return 3.841;
                case 2: return 5.9915;
                case 3: return 7.815;
                case 4: return 9.488;
                case 5: return 11.070;
                case 6: return 12.592;
                case 7: return 14.067;
                case 8: return 15.507;
                case 9: return 16.919;
                case 10: return 18.307;
                default: return double.NaN;
            }
        }

        // ---------------- MAIN FUNCTION ----------------
        public static HistoricalResults Analyse(List<Patient> ps)
        {
            var r = new HistoricalResults();
            r.Patients = ps;
            int n = ps.Count;
            r.N = n;
            r.BlockWidth = BlockWidth;

            // --- Sessions: ---
            int sess = 0;
            double maxEnd = ps[0].End;
            ps[0].Session = 0;
            ps[0].FirstOfSession = true;
            for (int i = 1; i < n; i++)
            {
                bool newSession = ps[i].Day != ps[i - 1].Day || ps[i].Arrival - maxEnd > BreakGap;
                if (newSession) { sess++; maxEnd = ps[i].End; }
                else maxEnd = Math.Max(maxEnd, ps[i].End);
                ps[i].Session = sess;
                ps[i].FirstOfSession = newSession;
            }

            // --- Inter-arrival (sirf ek hi session ke andar) ---
            ps[0].InterArrival = 0;

            for (int i = 1; i < n; i++)
            {
                if (ps[i].FirstOfSession)
                {
                    ps[i].InterArrival = 0;
                    continue;
                }

                ps[i].InterArrival = ps[i].Arrival - ps[i - 1].Arrival;
            }

            // --- LAMBDA ---
            
            List<int> blockCounts = BuildBlockCounts(ps);
            r.BlockCount = blockCounts.Count;
            if (r.BlockCount < 1)
                throw new InvalidDataException("Invalid Data: No 6-minute observation blocks could be formed.");
            r.LambdaBlock = (double)n / r.BlockCount;
            r.Lambda = r.LambdaBlock / BlockWidth;

            // --- Service mean / variance / mu ---
            double sumS = 0, sumW = 0, sumT = 0;
            foreach (var p in ps) { sumS += p.Service; sumW += p.Wait; sumT += p.TAT; }
            r.MeanService = sumS / n;
            if (r.MeanService <= 0)
                throw new InvalidDataException("Invalid Data: All service times are zero.");
            double sq = 0;
            foreach (var p in ps) sq += (p.Service - r.MeanService) * (p.Service - r.MeanService);
            r.Variance = sq / (n - 1);
            r.Mu = 1.0 / r.MeanService;                  // ek common mu (C1 + C2)

            r.AvgWait = sumW / n;
            r.AvgService = r.MeanService;
            r.AvgTat = sumT / n;

            // --- Observation period ---
        
            r.TotalTime = 0;
            foreach (var grp in ps.GroupBy(p => p.Session))
                r.TotalTime += grp.Max(p => p.End) - grp.Min(p => p.Start);
            if (r.TotalTime <= 0)
                throw new InvalidDataException("Invalid Data: Observation period is zero.");

            // --- Utilization ---
            double busy1 = ps.Where(p => p.Counter == "C1").Sum(p => p.Service);
            double busy2 = ps.Where(p => p.Counter == "C2").Sum(p => p.Service);
            r.UtilC1 = busy1 / r.TotalTime * 100.0;
            r.UtilC2 = busy2 / r.TotalTime * 100.0;
            r.UtilOverall = (busy1 + busy2) / (2.0 * r.TotalTime) * 100.0;
            r.Throughput = n / r.TotalTime;

            // --- % waiting, traffic intensity, per-server stats ---
            r.PctWaiting = ps.Count(p => p.Wait > 1e-9) * 100.0 / n;
            r.Rho = r.Lambda / (2.0 * r.Mu);                 // c = 2 servers
            r.Srv1 = MakeServerStat("Server 1", "C1", ps, r.TotalTime);
            r.Srv2 = MakeServerStat("Server 2", "C2", ps, r.TotalTime);

            // --- Event list + Lq + L + MaxQueue ---
            BuildEvents(r);

            // --- Chi-Square tests ---
            r.ArrivalTest = PoissonTest(blockCounts, r.LambdaBlock);
            r.ServiceTest = ServiceGammaTest(ps, r);

            return r;
        }

        static ServerStat MakeServerStat(string name, string counter, List<Patient> ps, double total)
        {
            var s = new ServerStat { Name = name, Counter = counter };
            var mine = ps.Where(p => p.Counter == counter).ToList();
            s.Served = mine.Count;
            if (s.Served > 0) { s.AvgWait = mine.Average(p => p.Wait); s.MaxWait = mine.Max(p => p.Wait); }
            s.Waited = mine.Count(p => p.Wait > 1e-9);
            s.Busy = mine.Sum(p => p.Service);
            s.Util = s.Busy / total * 100.0;
            return s;
        }

        // ---------------- EVENTS ----------------
        static void BuildEvents(HistoricalResults r)
        {
            var evs = new List<EventRow>();
            foreach (var p in r.Patients)
            {
                evs.Add(new EventRow { Time = p.Arrival, Kind = "ARR", Description = "Patient Arrived", P = p, Prio = 2 });
                if (p.Start > p.Arrival)   
                    evs.Add(new EventRow { Time = p.Arrival, Kind = "JOIN", Description = "Patient Joined Queue", P = p, Prio = 3 });
                evs.Add(new EventRow { Time = p.Start, Kind = "START", Description = "Service Started", P = p, Prio = 4 });

                // same time par (zero service) ho to End events Start ke baad aayen
                int endPrio = p.Service == 0 ? 5 : 0;
                evs.Add(new EventRow { Time = p.End, Kind = "END", Description = "Service Completed", P = p, Prio = endPrio });
                evs.Add(new EventRow { Time = p.End, Kind = "DEP", Description = "Patient Departed", P = p, Prio = endPrio + 1 });
            }

            // Pehle time, phir priority: Completed -> Departed -> Arrived -> Joined -> Started
            evs = evs.OrderBy(e => e.Time).ThenBy(e => e.Prio).ToList();

            int queue = 0, inSys = 0, maxQ = 0;
            bool busy1 = false, busy2 = false;
            double qArea = 0, sArea = 0, prevT = evs[0].Time;

            foreach (var e in evs)
            {
                // pichle event se ab tak ka area add karo
                // (sessions ke darmiyan system khali hota hai, to wahan area 0 rehta hai)
                double dt = e.Time - prevT;
                qArea += queue * dt;
                sArea += inSys * dt;
                prevT = e.Time;

                switch (e.Kind)
                {
                    case "ARR": inSys++; break;
                    case "JOIN": queue++; if (queue > maxQ) maxQ = queue; break;
                    case "START":
                        if (e.P.Wait > 0) queue--;
                        if (e.P.Counter == "C1") busy1 = true; else busy2 = true;
                        break;
                    case "END":
                        if (e.P.Counter == "C1") busy1 = false; else busy2 = false;
                        break;
                    case "DEP": inSys--; break;
                }

                e.Queue = queue;
                e.InSystem = inSys;
                e.ServerStatus = "C1 " + (busy1 ? "Busy" : "Idle") + " | C2 " + (busy2 ? "Busy" : "Idle");
            }

            r.Events = evs;
            r.Lq = qArea / r.TotalTime;
            r.L = sArea / r.TotalTime;
            r.MaxQueue = maxQ;
        }

        // ---------------- 6-MINUTE BLOCK COUNTS ----------------
        // Har session ka window poore ghante tak round hota hai (8:03 -> 8:00, 9:58 -> 10:00,
        // 13:01 -> 13:00, 15:59 -> 16:00). Window ko 6-minute blocks mein todo, har block mein arrivals gino.
        // KHALI blocks (0 arrivals) bhi gine jate hain - bilkul Excel ki tarah (400 blocks).
        static List<int> BuildBlockCounts(List<Patient> ps)
        {
            var counts = new List<int>();
            foreach (var grp in ps.GroupBy(p => p.Session))
            {
                double dayOff = (grp.First().Day - 1) * 1440.0;
                double first = grp.Min(p => p.Arrival) - dayOff;
                double last = grp.Max(p => p.Arrival) - dayOff;

                double lo = Math.Floor(first / 60.0) * 60.0;
                double hi = Math.Ceiling(last / 60.0) * 60.0;
                if (hi <= last) hi += 60;

                int nb = (int)Math.Round((hi - lo) / BlockWidth);
                int[] c = new int[nb];
                foreach (var p in grp)
                {
                    int idx = (int)Math.Floor((p.Arrival - dayOff - lo) / BlockWidth);
                    if (idx >= 0 && idx < nb) c[idx]++;
                }
                counts.AddRange(c);
            }
            return counts;
        }

        // ---------------- POISSON CHI-SQUARE (6-minute blocks) ----------------
    
        static ChiResult PoissonTest(List<int> counts, double lambdaBlock)
        {
            var res = new ChiResult();
            int n = counts.Count;                        // n = total observations = total 6-minute blocks
            if (n < 5) { res.Note = "Not enough data for Poisson test."; return res; }

            double mean = lambdaBlock;
            int maxK = counts.Max();
            double[] obsK = new double[maxK + 1];
            foreach (int c in counts) obsK[c]++;

            var raw = new List<Bin>();
            double pk = Math.Exp(-mean), cum = 0;
            for (int k = 0; k < maxK; k++)
            {
                raw.Add(new Bin { From = k, To = k, O = obsK[k], P = pk, E = n * pk });         // Expected = n * p
                cum += pk;
                pk = pk * mean / (k + 1);
            }
            double pLast = Math.Max(0, 1 - cum);
            raw.Add(new Bin { From = maxK, To = -1, O = obsK[maxK], P = pLast, E = n * pLast });   // Expected = n * p

            var bins = MergeBins(raw);                   // chhote expected wale bins jodo (E >= 5)
             return FinishTest(res, bins, 2, b =>
            {
                  if (ReferenceEquals(b, bins[bins.Count - 1]))
                     return b.From + "+";
                if (b.From == b.To)
                    return b.From.ToString();

                if (b.From == 0)
                    return b.From + " - " + b.To;

                if (b.To != b.From && b.E < 5)
                    return "≥ " + b.From;

                return b.From + " - " + b.To;
            });
        }

        // ---------------- SERVICE CHI-SQUARE : GAMMA ----------------
        // Method of Moments: alpha = mean^2 / variance, beta = variance / mean.
        // Data whole minutes mein hai: class k = [k-0.5, k+0.5] (Excel jaisa).
        // E < 5 wali classes merge. df = bins - 1 - 2.
        static ChiResult ServiceGammaTest(List<Patient> ps, HistoricalResults r)
        {
            var res = new ChiResult();
            int n = ps.Count;
            double mean = r.MeanService, vr = r.Variance;
            if (n < 20 || vr <= 0) { res.Note = "Not enough data for Service test."; return res; }

            double alpha = mean * mean / vr;
            double beta = vr / mean;
            r.GammaAlpha = alpha;
            r.GammaBeta = beta;

            double min = ps.Min(p => p.Service), max = ps.Max(p => p.Service);

            double w = 1;
            double lo0 = Math.Round(min) - 0.5;
            int k = (int)(Math.Round(max) - Math.Round(min)) + 1;

            var raw = new List<Bin>();
            double prevF = 0;
            for (int i = 0; i < k; i++)
            {
                double upper = lo0 + (i + 1) * w;
                double Fup = (i == k - 1) ? 1.0
                    : (upper <= 0 ? 0.0 : SpecialFunctions.GammaLowerRegularized(alpha, upper / beta));   // Gamma CDF, aakhri class tak 1
                int val = (int)Math.Round(min) + i;
                double o = ps.Count(p => (int)Math.Round(p.Service) == val);
                double pBin = Fup - prevF;
                raw.Add(new Bin { From = i, To = i, O = o, P = pBin, E = n * pBin });   // Expected = n * p
                prevF = Fup;
            }

            var bins = MergeBins(raw);

            Func<Bin, string> label = b =>
            {
                if (b.From == b.To)
                    return (min + b.From).ToString();

                if (b.From == 0)
                    return (min + b.From) + " - " + (min + b.To);

                if (b.To == k - 1)
                    return "≥ " + (min + b.From);

                return (min + b.From) + " - " + (min + b.To);
            };

            return FinishTest(res, bins, 3, label);      // df = bins - 1 - 2 (alpha, beta estimate hue)
        }

        // ---------------- helpers ----------------
        static List<Bin> MergeBins(List<Bin> raw)
        {
            var list = new List<Bin>();
            Bin cur = null;
            foreach (var b in raw)
            {
                if (cur == null) cur = new Bin { From = b.From, To = b.To, O = b.O, P = b.P, E = b.E };
                else { cur.To = b.To; cur.O += b.O; cur.P += b.P; cur.E += b.E; }
                if (cur.E >= 5) { list.Add(cur); cur = null; }
            }
            if (cur != null)
            {
                if (list.Count > 0)
                {
                    var last = list[list.Count - 1];
                    last.To = cur.To; last.O += cur.O; last.P += cur.P; last.E += cur.E;
                }
                else list.Add(cur);
            }
            return list;
        }

        static ChiResult FinishTest(ChiResult res, List<Bin> bins, int paramPenalty, Func<Bin, string> label)
        {
            foreach (var b in bins)
            {
                double part = (b.O - b.E) * (b.O - b.E) / b.E;
                res.Rows.Add(new ChiRow { Label = label(b), Observed = b.O, Expected = b.E, Part = part, Prob = b.P });
                res.ChiSquare += part;
            }
            res.Df = bins.Count - paramPenalty;          // df = bins - 1 - (estimated parameters)
            if (res.Df < 1) { res.Note = "Too few classes after merging (df < 1)."; return res; }
            res.Critical = Critical(res.Df);
            res.Valid = true;
            res.Pass = res.ChiSquare <= res.Critical;
            return res;
        }

        public static string F(double v) { return v.ToString("0.00", CultureInfo.InvariantCulture); }
        public static string F4(double v) { return v.ToString("0.0000", CultureInfo.InvariantCulture); }

        // Clock time dikhane ke liye: 483 -> "D1 08:03" (agar Excel mein clock format tha), warna plain number
        public static string Clock(double t)
        {
            if (!ExcelLoader.ClockTimes) return F(t);
            int day = (int)Math.Floor(t / 1440.0) + 1;
            int mins = (int)Math.Round(t - (day - 1) * 1440.0);
            if (mins >= 1440) { day++; mins -= 1440; }
            return "D" + day + " " + (mins / 60).ToString("00") + ":" + (mins % 60).ToString("00");
        }
    }
}
