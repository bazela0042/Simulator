#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace QueueSim
{
    public enum QueueModel { MM1, MG1, GG1, MMC, MGC, GGC }
    // Arrival: Poisson (M) or Gamma / Normal / Uniform (G).  Service: Exponential (M) or Gamma / Normal / Uniform (G).
    public enum DistType { Poisson, Exponential, Gamma, Normal, Uniform }

    // Poisson arrival       -> AutoCp only (stop when CP reaches 0.9999 / 1.0; customers = rows of the Poisson table)
    // Any other arrival     -> SimulationEndTime only (stop when the next arrival exceeds T)
    public enum StopMode { AutoCp, SimulationEndTime }

    // [PRIORITY] scheduling discipline
    public enum SchedulingMode { FCFS, Priority }
    public enum PriorityAssignMode { EqualProbability, Custom }

    public class ConfigException : Exception
    {
        public ConfigException(string m) : base(m) { }
    }

    public class DistributionSpec
    {
        public DistType Type { get; set; }
        public double Rate { get; set; }
        public double Mean { get; set; }
        // Poisson arrival / Exponential service only: true  => the user typed the MEAN (time) value (stored in Mean)
        //                             false => the user typed the RATE value (stored in Rate)
        public bool InputIsMean { get; set; }
        // true when this spec is the SERVICE distribution (set by the form; no longer used by the engine)
        public bool IsService { get; set; }
        public double StdDev { get; set; }
        public double Shape { get; set; }
        public double Scale { get; set; }
        public double Min { get; set; }
        public double Max { get; set; }

        // Exponential SERVICE only: converts to the MEAN used in  -U * ln(ran#)
        //   user gave mean => used as is
        //   user gave rate => mean = 1 / rate
        public double ExpFormulaValue() =>
            InputIsMean ? Mean : (Rate > 0 ? 1.0 / Rate : 0);

        // Poisson ARRIVAL only: converts to lambda (used by the Poisson table)
        //   user gave mean => lambda = 1 / mean
        //   user gave rate => used as lambda
        // Gamma / Normal / Uniform: no conversion, so this returns 0 for them.
        public double RateValue()
        {
            if (Type == DistType.Poisson)
                return InputIsMean ? (Mean > 0 ? 1.0 / Mean : 0) : Rate;
            return 0;
        }
    }

    public class SimulationConfig
    {
        public QueueModel Model { get; set; }
        public DistributionSpec Arrival { get; set; }
        public DistributionSpec Service { get; set; }
        public int Servers { get; set; } = 1;
        // Not user-selectable: decided by the model.
        // M/M/1, M/G/1, M/M/c, M/G/c => AutoCp only (CP reaches 0.9999 / 1.0).  G/G/1, G/G/c => Simulation End Time.
        public static bool IsCpModel(QueueModel m) =>
            m == QueueModel.MM1 || m == QueueModel.MG1 || m == QueueModel.MMC || m == QueueModel.MGC;
        public StopMode Stop => IsCpModel(Model) ? StopMode.AutoCp : StopMode.SimulationEndTime;

        // AutoCp (Poisson only): customer limit = number of rows in the Poisson probability table. Filled in by Run().
        public int AutoCpCustomers { get; set; }

        // Simulation End Time T (non-Poisson arrivals only)
        public double EndTime { get; set; }

        // CP is backend only: it just stops the Poisson probability-table loop (CP >= 0.9999  =>  CP ~ 1).
        public double CpTarget => 1.0;
        public double CpFallback => 0.9999;

        public List<int> PoissonMinutes { get; set; }
        public string QueueDiscipline => Scheduling == SchedulingMode.Priority ? "Preemptive Priority" : "FIFO";

        // ---------------- [PRIORITY] ----------------
        public SchedulingMode Scheduling { get; set; } = SchedulingMode.FCFS;
        public int PriorityLevels { get; set; } = 2;                       // 1 = highest ... PriorityLevels = lowest
        public PriorityAssignMode PriorityAssign { get; set; } = PriorityAssignMode.EqualProbability;
        public double[] PriorityProbabilities { get; set; }                // percent per level (Custom only), must total 100
        public int[] ServerOrder { get; set; }                             // 0-based server indices, most preferred first; null = 1,2,3...
    }

    public class RandomGen
    {
        private readonly Random _r;
        private bool _firstSet;
        public double FirstU { get; private set; }     // first random number drawn since ResetFirst() (shown as RN in the table)
        public void ResetFirst() { _firstSet = false; }

        public RandomGen() { _r = new Random(); }

        public double U()
        {
            double u;
            do { u = _r.NextDouble(); } while (u <= 0.0);
            if (!_firstSet) { FirstU = u; _firstSet = true; }
            return u;
        }

        public double StdNormal()
        {
            double u1 = U(), u2 = U();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
        }

        public double Gamma(double k, double theta)
        {
            if (k < 1.0) return Gamma(k + 1.0, theta) * Math.Pow(U(), 1.0 / k);
            double d = k - 1.0 / 3.0, c = 1.0 / Math.Sqrt(9.0 * d);
            while (true)
            {
                double x = StdNormal(), v = 1.0 + c * x;
                if (v <= 0) continue;
                v = v * v * v;
                double u = U();
                if (Math.Log(u) < 0.5 * x * x + d - d * v + d * Math.Log(v)) return d * v * theta;
            }
        }

        public double Sample(DistributionSpec d)
        {
            switch (d.Type)
            {
                case DistType.Exponential:return Math.Round(-d.ExpFormulaValue() * Math.Log(U()), MidpointRounding.AwayFromZero);   // -U ln(ran#): U = service mean (rate typed => 1 / rate)
                case DistType.Gamma: return Gamma(d.Shape, d.Scale);
                case DistType.Normal: return Math.Max(0, d.Mean + d.StdDev * StdNormal());
                case DistType.Uniform: return d.Min + U() * (d.Max - d.Min);
                default: throw new ConfigException("Invalid Distribution");
            }
        }
    }

    public class PoissonRow
    {
        public double Probability, Cumulative, Lookup, LowerBound;   // Lookup = shown in table (prev CP + 0.0001, first row 0.0000); LowerBound = exact start used for matching
        public int Minutes;
    }

    public static class PoissonTable
    {
        // CP is used ONLY here: the loop stops once the cumulative probability reaches ~1 (CP >= cpFallback).
        public static List<PoissonRow> Build(double mean, List<int> minutes, double cpTarget, double cpFallback)
        {
            var rows = new List<PoissonRow>();
            double cum = 0, p, logFact = 0;                       // logFact = ln(k!)
            for (int i = 0; ; i++)
            {
                if (i > 0) logFact += Math.Log(i);
                // Poisson formula:  P(X = k) = e^(-lambda) * lambda^k / k!   (lambda = mean, k = i)
                // evaluated as e^(-lambda + k*ln(lambda) - ln(k!)) so large k never overflows.
                p = (i == 0) ? Math.Exp(-mean) : Math.Exp(-mean + i * Math.Log(mean) - logFact);
                double lowerBound = cum;
                double lookup = (i == 0) ? 0.0 : cum + 0.0001;      // first row stays 0.0000, every other row = previous CP + 0.0001
                cum += p;
                int m = (minutes != null && i < minutes.Count) ? minutes[i] : i;
                rows.Add(new PoissonRow { Probability = p, Cumulative = cum, Lookup = lookup, LowerBound = lowerBound, Minutes = m });
                if (cum >= cpTarget - 1e-15 || cum >= cpFallback) break;
                if (i > 10000) break;
            }
            rows[rows.Count - 1].Cumulative = 1.0;
            return rows;
        }

        public static PoissonRow MatchRow(List<PoissonRow> rows, double rnd)
        {
            foreach (var r in rows)
                if (rnd >= r.LowerBound && rnd < r.Cumulative) return r;   // exact range, so no random number falls in the 0.0001 gap
            return rows[rows.Count - 1];
        }

        public static int Match(List<PoissonRow> rows, double rnd)
        {
            return MatchRow(rows, rnd).Minutes;
        }
    }

    // [PRIORITY] one uninterrupted stretch of service on one server (also usable later for a Gantt chart)
    public class ExecSegment
    {
        public int Server;          // 1-based
        public double Start, End;
    }

    public class CustomerRecord
    {
        public int Id, Server;
        public double InterArrival, Arrival, ServiceTime, StartService, Departure;

        // Table columns: random number used for the inter-arrival time, and (Poisson only) the matched CP / Lookup row
        public double RandomNumber;
        public bool HasCp;
        public double CumProb, Lookup;
        public int LookupMinutes;       // Poisson only: "no. of minutes between arrivals" of Poisson table row i (customer i)
        // Response time = first time the customer gets the server - arrival
        // Response = first service start - arrival (never negative; float dust is snapped to 0)
        public double ResponseTime { get { double v = StartService - Arrival; return v < 1e-9 ? 0.0 : v; } }

        // [PRIORITY]
        public int Priority;                    // 0 under FCFS, otherwise 1 (highest) .. N
        public int Preemptions;                 // times this customer was interrupted
        public bool Preemptive;                 // true when produced by the priority scheduler
        public List<ExecSegment> Segments;      // service slices (priority mode only)

        // Turnaround = End (Departure) - Arrival
        // Waiting    = Turnaround - Service   (same formula for FCFS and Priority)
        // Float dust (e.g. -1e-16) is snapped to 0 so the table never shows "-0.00".
        public double WaitInQueue { get { double w = TurnaroundTime - ServiceTime; return w < 1e-9 ? 0.0 : w; } }
        public double TurnaroundTime => Departure - Arrival;
        public double TimeInSystem => TurnaroundTime;

        // "C2" under FCFS; "C1 → C3" if a preempted customer resumed on another server
        public string ServerLabel
        {
            get
            {
                if (Segments == null || Segments.Count == 0) return "C" + Server;
                var sb = new StringBuilder();
                int last = -1;
                foreach (var s in Segments)
                {
                    if (s.Server == last) continue;
                    if (sb.Length > 0) sb.Append(" → ");
                    sb.Append("C").Append(s.Server);
                    last = s.Server;
                }
                return sb.ToString();
            }
        }
    }

    public class SimulationResult
    {
        public List<CustomerRecord> Customers = new List<CustomerRecord>();
        public double AvgWait, AvgService, AvgTimeInSystem, ProbWait, EndClock;
        public double AvgInterArrival;                 // mean of the generated inter-arrival times
        public double UtilizationFactor;               // total busy time / (servers x simulation time)
        public double[] ServerUtilization = new double[0];
        // [PRIORITY] index 0 = priority 1 (highest); double.NaN = no customer had that priority
        public double[] PriAvgWait, PriAvgService, PriAvgTimeInSystem;
        public int TotalPreemptions;     // [PRIORITY]
    }

    public static class Module2
    {
        public const int MaxPriorityLevels = 20;   // [PRIORITY] upper bound for "Custom number of levels"

        static readonly Dictionary<QueueModel, (bool arrM, bool svcM, bool multi)> ModelRules =
            new Dictionary<QueueModel, (bool arrM, bool svcM, bool multi)>
        {
            { QueueModel.MM1, (true, true, false) }, { QueueModel.MG1, (true, false, false) },
            { QueueModel.GG1, (false, false, false) }, { QueueModel.MMC, (true, true, true) },
            { QueueModel.MGC, (true, false, true) }, { QueueModel.GGC, (false, false, true) },
        };

        public static void Validate(SimulationConfig c)
        {
            var rule = ModelRules[c.Model];

            if (!rule.multi && c.Servers != 1) throw new ConfigException("Invalid Server Count");
            if (rule.multi && c.Servers < 1) throw new ConfigException("Invalid Server Count");

            if (rule.arrM && c.Arrival.Type != DistType.Poisson)
                throw new ConfigException("Invalid Distribution (M arrival must be Poisson)");
            if (!rule.arrM && c.Arrival.Type != DistType.Gamma && c.Arrival.Type != DistType.Normal && c.Arrival.Type != DistType.Uniform)
                throw new ConfigException("Invalid Distribution (G arrival supports Gamma, Normal or Uniform)");
            if (rule.svcM && c.Service.Type != DistType.Exponential)
                throw new ConfigException("Invalid Distribution (service must be Exponential)");
            if (!rule.svcM && c.Service.Type != DistType.Gamma && c.Service.Type != DistType.Normal && c.Service.Type != DistType.Uniform)
                throw new ConfigException("Invalid Distribution (G service supports Gamma, Normal or Uniform)");

            ValidateDist(c.Arrival, "Invalid Arrival Parameters");
            if (c.Arrival.Type == DistType.Poisson && c.PoissonMinutes != null)
            {
                if (c.PoissonMinutes.Any(m => m < 0) || c.PoissonMinutes.Count != c.PoissonMinutes.Distinct().Count())
                    throw new ConfigException("Invalid Lookup Values");
            }

            ValidateDist(c.Service, "Invalid Service Parameters");

            // AutoCp (Poisson) needs no user value; Simulation End Time is required for every other arrival distribution
            if (c.Stop == StopMode.SimulationEndTime && c.EndTime <= 0) throw new ConfigException("Invalid Simulation End Time");

            if (c.Scheduling == SchedulingMode.Priority) ValidatePriority(c);   // [PRIORITY]
        }

        // [PRIORITY] levels, probabilities (must total exactly 100%) and server order (a permutation of all servers)
        static void ValidatePriority(SimulationConfig c)
        {
            if (c.PriorityLevels < 2 || c.PriorityLevels > MaxPriorityLevels)
                throw new ConfigException("Number of priority levels must be between 2 and " + MaxPriorityLevels + ".");

            if (c.PriorityAssign == PriorityAssignMode.Custom)
            {
                var p = c.PriorityProbabilities;
                if (p == null || p.Length != c.PriorityLevels)
                    throw new ConfigException("Enter a probability for every priority level.");
                double sum = 0;
                foreach (double v in p)
                {
                    if (double.IsNaN(v) || double.IsInfinity(v) || v < 0 || v > 100)
                        throw new ConfigException("Each priority probability must be between 0% and 100%.");
                    sum += v;
                }
                if (Math.Abs(sum - 100.0) > 1e-6)
                    throw new ConfigException("Priority probabilities must total exactly 100% (currently " +
                        sum.ToString("0.######", CultureInfo.InvariantCulture) + "%).");
            }

            if (c.ServerOrder != null)
            {
                bool bad = c.ServerOrder.Length != c.Servers;
                if (!bad)
                {
                    var seen = new bool[c.Servers];
                    foreach (int s in c.ServerOrder)
                    {
                        if (s < 0 || s >= c.Servers || seen[s]) { bad = true; break; }
                        seen[s] = true;
                    }
                }
                if (bad) throw new ConfigException("Server priority must list every server exactly once.");
            }
        }

        // Dispatcher used for BOTH arrival and service. Each check looks at the value exactly as the user gave it (no conversion).
        static void ValidateDist(DistributionSpec d, string err)
        {
            switch (d.Type)
            {
                case DistType.Poisson: ValidatePoissonArrival(d, err); break;
                case DistType.Exponential: ValidateExponentialService(d, err); break;
                case DistType.Gamma: ValidateGamma(d, err); break;
                case DistType.Normal: ValidateNormal(d, err); break;
                case DistType.Uniform: ValidateUniform(d, err); break;
                default: throw new ConfigException(err);
            }
        }

        // Poisson arrival: the value the user gave (mean or rate) must be > 0
        static void ValidatePoissonArrival(DistributionSpec d, string err)
        {
            double given = d.InputIsMean ? d.Mean : d.Rate;
            if (!(given > 0)) throw new ConfigException(err);
        }

        // Exponential service: the value the user gave (mean or rate) must be > 0
        static void ValidateExponentialService(DistributionSpec d, string err)
        {
            double given = d.InputIsMean ? d.Mean : d.Rate;
            if (!(given > 0)) throw new ConfigException(err);
        }

        static void ValidateGamma(DistributionSpec d, string err)
        {
            if (!(d.Shape > 0) || !(d.Scale > 0)) throw new ConfigException(err);
        }

        static void ValidateNormal(DistributionSpec d, string err)
        {
            if (!(d.Mean > 0) || !(d.StdDev > 0)) throw new ConfigException(err);
        }

        static void ValidateUniform(DistributionSpec d, string err)
        {
            if (d.Min < 0 || d.Min >= d.Max) throw new ConfigException(err);
        }

        static double NextInterArrival(SimulationConfig c, RandomGen g, List<PoissonRow> table,
            out double rn, out PoissonRow row)
        {
            row = null;
            g.ResetFirst();
            if (c.Arrival.Type == DistType.Poisson)
            {
                rn = g.U();                                   // same single draw as before
                row = PoissonTable.MatchRow(table, rn);
                return row.Minutes;
            }
            double v = g.Sample(c.Arrival);
            rn = g.FirstU;                                    // first random number used by the formula
            return v;
        }

        public static SimulationResult Run(SimulationConfig c)
        {
            Validate(c);
            var g = new RandomGen();
            // [PRIORITY] priorities use their own stream so arrival/service draws are identical in FCFS and Priority runs
            var pg = new RandomGen();
            var ga = g;
            var gs = g;

            // CP (backend only): only the Poisson probability table needs it
            List<PoissonRow> table = null;
            if (c.Arrival.Type == DistType.Poisson)
            {
                table = PoissonTable.Build(c.Arrival.RateValue(), c.PoissonMinutes, c.CpTarget, c.CpFallback);
                c.AutoCpCustomers = table.Count;          // AutoCp: customer limit = rows in the Poisson probability table
            }

            var res = new SimulationResult();
            var serverBusy = new double[c.Servers];

            // Step 1 (shared by both disciplines): arrivals, service times and (priority mode) priorities
            double[] priCdf = BuildPriorityCdf(c);
            res.Customers = GenerateCustomers(c, ga, gs, pg, table, priCdf);

            // Step 2: scheduling discipline
            if (c.Scheduling == SchedulingMode.Priority)
                res.TotalPreemptions = SchedulePreemptive(c, res.Customers, serverBusy);
            else
                ScheduleFcfs(c, res.Customers, serverBusy);

            if (res.Customers.Count > 0)
            {
                res.EndClock = res.Customers.Max(x => x.Departure);
                res.AvgWait = res.Customers.Average(x => x.WaitInQueue);
                res.AvgService = res.Customers.Average(x => x.ServiceTime);
                res.AvgTimeInSystem = res.Customers.Average(x => x.TimeInSystem);
                res.AvgInterArrival = res.Customers.Average(x => x.InterArrival);
                res.ProbWait = res.Customers.Count(x => x.WaitInQueue > 1e-12) / (double)res.Customers.Count;
                res.ServerUtilization = serverBusy.Select(b => res.EndClock > 0 ? b / res.EndClock : 0).ToArray();
                res.UtilizationFactor = (c.Servers > 0 && res.EndClock > 0) ? serverBusy.Sum() / (c.Servers * res.EndClock) : 0;

                if (c.Scheduling == SchedulingMode.Priority)
                {
                    int L = c.PriorityLevels;
                    res.PriAvgWait = new double[L]; res.PriAvgService = new double[L]; res.PriAvgTimeInSystem = new double[L];
                    for (int p = 1; p <= L; p++)
                    {
                        var grp = res.Customers.Where(x => x.Priority == p).ToList();
                        res.PriAvgWait[p - 1] = grp.Count == 0 ? double.NaN : grp.Average(x => x.WaitInQueue);
                        res.PriAvgService[p - 1] = grp.Count == 0 ? double.NaN : grp.Average(x => x.ServiceTime);
                        res.PriAvgTimeInSystem[p - 1] = grp.Count == 0 ? double.NaN : grp.Average(x => x.TimeInSystem);
                    }
                }
            }
            return res;
        }

        // ------------------------------------------------------------------
        //  Customer generation (same loop and draw order as the original engine)
        //  Poisson: stops after AutoCpCustomers (rows of the Poisson table).  Others: stops when the next arrival is past time T.
        // ------------------------------------------------------------------
        static List<CustomerRecord> GenerateCustomers(SimulationConfig c, RandomGen ga, RandomGen gs, RandomGen pg,
            List<PoissonRow> table, double[] priCdf)
        {
            var list = new List<CustomerRecord>();
            double clock = 0;
            int id = 0;

            while (true)
            {
                double rn; PoissonRow prow;
                double ia = NextInterArrival(c, ga, table, out rn, out prow);
                double arrival = clock + ia;

                if (c.Stop == StopMode.AutoCp && id >= c.AutoCpCustomers) break;
                if (c.Stop == StopMode.SimulationEndTime && arrival > c.EndTime) break;
                if (id > 5000000) break;

                id++;
                clock = arrival;

                // Rule: a service time of 0 (after rounding) is never used - it is regenerated with a fresh random number.
                double svc = gs.Sample(c.Service);
                int tries = 0;
                while (svc <= 0 && tries++ < 100000) svc = gs.Sample(c.Service);
                if (svc <= 0) throw new ConfigException("Service time keeps rounding to 0. Increase the mean service time.");
                var rec = new CustomerRecord
                {
                    Id = id, InterArrival = ia, Arrival = arrival, ServiceTime = svc,
                    RandomNumber = rn
                };
                if (prow != null && table != null && id <= table.Count)
                {
                    // Lookup columns are shown in the sequence they were generated: line i = Poisson table row i
                    // (NOT the row matched by this customer's RN; the RN match only decides the inter-arrival time).
                    var trow = table[id - 1];
                    rec.HasCp = true; rec.CumProb = trow.Cumulative; rec.Lookup = trow.Lookup; rec.LookupMinutes = trow.Minutes;
                }
                if (priCdf != null)
                {
                    rec.Priority = DrawPriority(priCdf, pg);
                    rec.Preemptive = true;
                    rec.Segments = new List<ExecSegment>(2);
                }
                list.Add(rec);
            }
            return list;
        }

        // ------------------------------------------------------------------
        //  FCFS  (logic unchanged from the original engine)
        // ------------------------------------------------------------------
        static void ScheduleFcfs(SimulationConfig c, List<CustomerRecord> customers, double[] serverBusy)
        {
            var serverFree = new double[c.Servers];
            foreach (var cust in customers)
            {
                double arrival = cust.Arrival;

                int s = -1;
                for (int k = 0; k < c.Servers; k++)
                    if (serverFree[k] <= arrival) { s = k; break; }
                if (s < 0) s = Array.IndexOf(serverFree, serverFree.Min());

                double start = Math.Max(arrival, serverFree[s]);
                double svc = cust.ServiceTime;
                double dep = start + svc;
                serverFree[s] = dep;
                serverBusy[s] += svc;

                cust.Server = s + 1;
                cust.StartService = start;
                cust.Departure = dep;
            }
        }

        // ------------------------------------------------------------------
        //  [PRIORITY] priority generation
        // ------------------------------------------------------------------
        static double[] BuildPriorityCdf(SimulationConfig c)
        {
            if (c.Scheduling != SchedulingMode.Priority) return null;

            int L = c.PriorityLevels;
            var cdf = new double[L];
            double cum = 0;
            int lastPositive = L - 1;
            for (int i = 0; i < L; i++)
            {
                double p = c.PriorityAssign == PriorityAssignMode.Custom ? c.PriorityProbabilities[i] / 100.0 : 1.0 / L;
                if (p > 0) lastPositive = i;
                cum += p;
                cdf[i] = cum;
            }
            // guard against rounding: the last level that can occur absorbs the remainder
            cdf[lastPositive] = double.MaxValue;
            for (int i = lastPositive + 1; i < L; i++) cdf[i] = double.MaxValue;
            return cdf;
        }

        static int DrawPriority(double[] cdf, RandomGen pg)
        {
            double u = pg.U();
            for (int i = 0; i < cdf.Length; i++)
                if (u <= cdf[i]) return i + 1;      // priority numbers start at 1
            return cdf.Length;
        }

        static int SchedulePreemptive(SimulationConfig c, List<CustomerRecord> recs, double[] serverBusy)
        {
            int n = recs.Count, S = c.Servers;
            int[] order = c.ServerOrder;
            if (order == null)
            {
                order = new int[S];
                for (int i = 0; i < S; i++) order[i] = i;
            }

            var remaining = new double[n];
            for (int i = 0; i < n; i++) remaining[i] = recs[i].ServiceTime;
            var started = new bool[n];

            var run = new int[S];                       // customer index on each server, -1 = idle
            var finish = new double[S];                 // scheduled completion time of the running customer
            var curSeg = new ExecSegment[S];
            for (int s = 0; s < S; s++) run[s] = -1;

            var ready = new SortedSet<int>(Comparer<int>.Create((x, y) =>
            {
                int r = recs[x].Priority.CompareTo(recs[y].Priority);
                if (r != 0) return r;
                r = recs[x].Arrival.CompareTo(recs[y].Arrival);
                if (r != 0) return r;
                return x.CompareTo(y);
            }));

            int busy = 0, next = 0, preemptions = 0;

            // is customer a "worse" (more preemptable) than customer b ?
            bool Worse(int a, int b)
            {
                if (recs[a].Priority != recs[b].Priority) return recs[a].Priority > recs[b].Priority;
                if (recs[a].Arrival != recs[b].Arrival) return recs[a].Arrival > recs[b].Arrival;
                return a > b;
            }

            void Assign(int cust, int s, double t)
            {
                var seg = new ExecSegment { Server = s + 1, Start = t };
                recs[cust].Segments.Add(seg);
                curSeg[s] = seg;
                if (!started[cust])
                {
                    started[cust] = true;
                    recs[cust].StartService = t;        // first time service begins
                    recs[cust].Server = s + 1;
                }
                run[s] = cust;
                finish[s] = t + remaining[cust];        // resumes with the REMAINING time, never from zero
                busy++;
            }

            void Preempt(int s, double t)
            {
                int v = run[s];
                double served = t - curSeg[s].Start;
                curSeg[s].End = t;
                serverBusy[s] += served;
                remaining[v] = Math.Max(0, remaining[v] - served);
                recs[v].Preemptions++;
                preemptions++;
                run[s] = -1;
                busy--;
                ready.Add(v);
            }

            void Dispatch(double t)
            {
                while (ready.Count > 0)
                {
                    int top = ready.Min;

                    int fs = -1;                                   // most-preferred idle server
                    foreach (int s in order)
                        if (run[s] < 0) { fs = s; break; }

                    if (fs < 0)
                    {
                        int vs = -1;                               // server holding the most preemptable customer
                        foreach (int s in order)
                            if (vs < 0 || Worse(run[s], run[vs])) vs = s;

                        if (vs < 0 || recs[top].Priority >= recs[run[vs]].Priority) break;   // equal priority never preempts

                        ready.Remove(top);
                        Preempt(vs, t);
                        Assign(top, vs, t);
                    }
                    else
                    {
                        ready.Remove(top);
                        Assign(top, fs, t);
                    }
                }
            }

            while (next < n || busy > 0 || ready.Count > 0)
            {
                double ta = next < n ? recs[next].Arrival : double.PositiveInfinity;
                double tc = double.PositiveInfinity;
                for (int s = 0; s < S; s++)
                    if (run[s] >= 0 && finish[s] < tc) tc = finish[s];

                double t = Math.Min(ta, tc);
                if (double.IsInfinity(t)) break;                   // safety net

                // 1. completions at t
                for (int s = 0; s < S; s++)
                {
                    if (run[s] >= 0 && finish[s] <= t)
                    {
                        int cust = run[s];
                        curSeg[s].End = finish[s];
                        serverBusy[s] += finish[s] - curSeg[s].Start;
                        recs[cust].Departure = finish[s];
                        remaining[cust] = 0;
                        run[s] = -1;
                        busy--;
                    }
                }

                // 2. arrivals at t
                while (next < n && recs[next].Arrival <= t)
                {
                    ready.Add(next);
                    next++;
                }

                // 3. assign servers / preempt
                Dispatch(t);
            }

            return preemptions;
        }
    }

}