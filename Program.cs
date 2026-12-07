using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace TrafficSimulationProject
{
    public class Car
    {
        public int Id { get; }
        public int Direction { get; }
        public long ArrivalStep { get; }
        public bool IsAmbulance { get; }

        public Car(int id, int direction, long arrivalStep, bool isAmbulance)
        {
            Id = id;
            Direction = direction;
            ArrivalStep = arrivalStep;
            IsAmbulance = isAmbulance;
        }
    }

    public class CircularQueue
    {
        private readonly Car[] items;
        private int front;
        private int rear;
        public int Count { get; private set; }
        public bool IsEmpty => Count == 0;
        public bool IsFull => Count == items.Length;

        public CircularQueue(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            items = new Car[capacity];
        }

        public bool Enqueue(Car car)
        {
            if (car == null || IsFull) return false;
            items[rear] = car;
            rear = (rear + 1) % items.Length;
            Count++;
            return true;
        }

        public Car Dequeue()
        {
            if (IsEmpty) return null;
            Car car = items[front];
            items[front] = null;
            front = (front + 1) % items.Length;
            Count--;
            return car;
        }

        public Car Peek()
        {
            return IsEmpty ? null : items[front];
        }

        public bool Contains(int id)
        {
            for (int i = 0; i < Count; i++)
                if (items[(front + i) % items.Length].Id == id) return true;
            return false;
        }
    }

    public class BinaryMinHeap
    {
        private readonly Car[] items;
        public int Count { get; private set; }
        public bool IsEmpty => Count == 0;
        public bool IsFull => Count == items.Length;

        public BinaryMinHeap(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            items = new Car[capacity];
        }

        private bool Before(Car a, Car b)
        {
            if (a.ArrivalStep != b.ArrivalStep)
                return a.ArrivalStep < b.ArrivalStep;
            return a.Id < b.Id;
        }

        private void Swap(int a, int b)
        {
            Car temp = items[a];
            items[a] = items[b];
            items[b] = temp;
        }

        public bool Insert(Car car)
        {
            if (car == null || IsFull) return false;
            int index = Count;
            items[index] = car;
            Count++;

            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (!Before(items[index], items[parent])) break;
                Swap(index, parent);
                index = parent;
            }
            return true;
        }

        public Car Peek()
        {
            return IsEmpty ? null : items[0];
        }

        public Car ExtractMin()
        {
            if (IsEmpty) return null;
            Car result = items[0];
            Count--;
            items[0] = items[Count];
            items[Count] = null;
            int index = 0;

            while (true)
            {
                int left = 2 * index + 1;
                int right = left + 1;
                int smallest = index;

                if (left < Count && Before(items[left], items[smallest]))
                    smallest = left;
                if (right < Count && Before(items[right], items[smallest]))
                    smallest = right;
                if (smallest == index) break;

                Swap(index, smallest);
                index = smallest;
            }
            return result;
        }

        public bool Contains(int id)
        {
            for (int i = 0; i < Count; i++)
                if (items[i].Id == id) return true;
            return false;
        }
    }

    public class RunResult
    {
        public int GreenSeconds { get; }
        public long Steps { get; }
        public long Arrived { get; }
        public long Passed { get; }
        public int Waiting { get; }
        public long Rejected { get; }
        public long PassedWait { get; }
        public long WaitingAge { get; }
        public long AmbulancesPassed { get; }
        public double AveragePassedWait => Passed == 0 ? double.NaN : (double)PassedWait / Passed;
        public double AverageElapsedWait => Arrived == 0 ? double.NaN : (double)(PassedWait + WaitingAge) / Arrived;

        public RunResult(int greenSeconds, long steps, long arrived, long passed,
            int waiting, long rejected, long passedWait, long waitingAge, long ambulancesPassed)
        {
            GreenSeconds = greenSeconds;
            Steps = steps;
            Arrived = arrived;
            Passed = passed;
            Waiting = waiting;
            Rejected = rejected;
            PassedWait = passedWait;
            WaitingAge = waitingAge;
            AmbulancesPassed = ambulancesPassed;
        }
    }

    public class ResultHashTable
    {
        private readonly int[] keys;
        private readonly RunResult[] values;
        private readonly byte[] states;
        public int Count { get; private set; }
        public int Capacity => keys.Length;

        public ResultHashTable(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            keys = new int[capacity];
            values = new RunResult[capacity];
            states = new byte[capacity];
        }

        private int Hash(int key)
        {
            return (int)(unchecked((uint)key) % (uint)Capacity);
        }

        private void Store(int index, int key, RunResult result)
        {
            keys[index] = key;
            values[index] = result;
            states[index] = 1;
            Count++;
        }

        public bool Insert(int key, RunResult result)
        {
            if (result == null) return false;
            int start = Hash(key);
            int deleted = -1;

            for (int i = 0; i < Capacity; i++)
            {
                int index = (start + i) % Capacity;
                if (states[index] == 1 && keys[index] == key)
                {
                    values[index] = result;
                    return true;
                }
                if (states[index] == 2 && deleted == -1) deleted = index;
                if (states[index] == 0)
                {
                    Store(deleted == -1 ? index : deleted, key, result);
                    return true;
                }
            }
            if (deleted != -1)
            {
                Store(deleted, key, result);
                return true;
            }
            return false;
        }

        public bool TryGet(int key, out RunResult result)
        {
            int start = Hash(key);
            for (int i = 0; i < Capacity; i++)
            {
                int index = (start + i) % Capacity;
                if (states[index] == 0) break;
                if (states[index] == 1 && keys[index] == key)
                {
                    result = values[index];
                    return true;
                }
            }
            result = null;
            return false;
        }

        public bool Delete(int key)
        {
            int start = Hash(key);
            for (int i = 0; i < Capacity; i++)
            {
                int index = (start + i) % Capacity;
                if (states[index] == 0) break;
                if (states[index] == 1 && keys[index] == key)
                {
                    states[index] = 2;
                    values[index] = null;
                    Count--;
                    return true;
                }
            }
            return false;
        }
    }

    public class Settings
    {
        public int Seed { get; }
        public int GreenSeconds { get; }
        public int YellowSeconds { get; }
        public int RedSeconds { get; }
        public double AmbulanceProbability { get; }
        private readonly double[] probabilities;

        public Settings(int seed, int green, int yellow, int red, double[] p, double ambulanceProbability)
        {
            if (green < 1 || yellow < 1 || red < 1)
                throw new ArgumentException("Гэрлийн хугацаа 1-ээс багагүй байна.");
            if (p == null || p.Length != 4)
                throw new ArgumentException("4 чиглэлийн магадлал шаардлагатай.");
            if (!(ambulanceProbability >= 0 && ambulanceProbability <= 1))
                throw new ArgumentOutOfRangeException(nameof(ambulanceProbability));

            probabilities = new double[4];
            for (int d = 0; d < 4; d++)
            {
                if (!(p[d] >= 0 && p[d] <= 1)) throw new ArgumentOutOfRangeException(nameof(p));
                probabilities[d] = p[d];
            }
            Seed = seed;
            GreenSeconds = green;
            YellowSeconds = yellow;
            RedSeconds = red;
            AmbulanceProbability = ambulanceProbability;
        }

        public double Probability(int direction) => probabilities[direction];

        public Settings WithGreen(int green)
        {
            return new Settings(Seed, green, YellowSeconds, RedSeconds, probabilities, AmbulanceProbability);
        }

        public static Settings Default()
        {
            return new Settings(42, 10, 3, 1, new double[] { 0.3, 0.3, 0.3, 0.3 }, 0.05);
        }
    }

    public enum LightPhase
    {
        Green,
        Yellow,
        AllRed
    }

    public class TrafficLight
    {
        private readonly Settings settings;
        public int ActiveDirection { get; private set; }
        public int Remaining { get; private set; }
        public LightPhase Phase { get; private set; }
        public int GreenDirection => Phase == LightPhase.Green ? ActiveDirection : -1;

        public TrafficLight(Settings settings)
        {
            this.settings = settings;
            ActiveDirection = 3;
            Phase = LightPhase.AllRed;
            Remaining = 1;
        }

        public void Tick()
        {
            Remaining--;
            if (Remaining > 0) return;

            if (Phase == LightPhase.Green)
            {
                Phase = LightPhase.Yellow;
                Remaining = settings.YellowSeconds;
            }
            else if (Phase == LightPhase.Yellow)
            {
                Phase = LightPhase.AllRed;
                Remaining = settings.RedSeconds;
            }
            else
            {
                ActiveDirection = (ActiveDirection + 1) % 4;
                Phase = LightPhase.Green;
                Remaining = settings.GreenSeconds;
            }
        }

        public string Color(int direction)
        {
            if (direction == ActiveDirection && Phase == LightPhase.Green) return "НОГООН";
            if (direction == ActiveDirection && Phase == LightPhase.Yellow) return "ШАР";
            return "УЛААН";
        }
    }

    public class DirectionStats
    {
        public long Arrived;
        public long Passed;
        public long AmbulancesPassed;
        public long Rejected;
        public long PassedWait;
        public long WaitingArrivalSum;
    }

    public class TrafficSimulation
    {
        public static readonly string[] Directions = { "Хойд", "Зүүн", "Өмнөд", "Баруун" };
        public Settings Config { get; }
        private readonly int capacity;
        private CircularQueue[] queues;
        private BinaryMinHeap[] emergency;
        private DirectionStats[] stats;
        private Random random;
        private int nextId;
        public TrafficLight Light { get; private set; }
        public long Time { get; private set; }
        public bool IsRunning { get; private set; }
        public Car LastPassed { get; private set; }
        public ulong ArrivalFingerprint { get; private set; }

        public TrafficSimulation(Settings settings, int capacity = 10000)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            Config = settings;
            this.capacity = capacity;
            Reset();
        }

        public void Reset()
        {
            random = new Random(Config.Seed);
            queues = new CircularQueue[4];
            emergency = new BinaryMinHeap[4];
            stats = new DirectionStats[4];
            for (int d = 0; d < 4; d++)
            {
                queues[d] = new CircularQueue(capacity);
                emergency[d] = new BinaryMinHeap(capacity);
                stats[d] = new DirectionStats();
            }
            Light = new TrafficLight(Config);
            Time = 0;
            nextId = 1;
            IsRunning = false;
            LastPassed = null;
            ArrivalFingerprint = 14695981039346656037UL;
        }

        public void Start() => IsRunning = true;
        public void Pause() => IsRunning = false;
        public int Waiting(int d) => queues[d].Count + emergency[d].Count;
        public int EmergencyWaiting(int d) => emergency[d].Count;
        public long Arrived(int d) => stats[d].Arrived;
        public long Passed(int d) => stats[d].Passed;
        public long PassedEmergency(int d) => stats[d].AmbulancesPassed;
        public long Rejected(int d) => stats[d].Rejected;
        public long PassedWait(int d) => stats[d].PassedWait;
        public long WaitingAge(int d) => Time * Waiting(d) - stats[d].WaitingArrivalSum;

        public Car AddCar(int direction, bool isAmbulance)
        {
            if (direction < 0 || direction >= 4) throw new ArgumentOutOfRangeException(nameof(direction));
            Car car = new Car(nextId++, direction, Time, isAmbulance);
            unchecked
            {
                ArrivalFingerprint = (ArrivalFingerprint ^ (ulong)Time) * 1099511628211UL;
                ArrivalFingerprint = (ArrivalFingerprint ^ (ulong)direction) * 1099511628211UL;
                ArrivalFingerprint = (ArrivalFingerprint ^ (isAmbulance ? 1UL : 0UL)) * 1099511628211UL;
            }
            bool added = isAmbulance ? emergency[direction].Insert(car) : queues[direction].Enqueue(car);
            if (!added)
            {
                stats[direction].Rejected++;
                return null;
            }
            stats[direction].Arrived++;
            stats[direction].WaitingArrivalSum += Time;
            return car;
        }

        private void PassCar()
        {
            int d = Light.GreenDirection;
            LastPassed = null;
            if (d == -1) return;

            Car car = emergency[d].IsEmpty ? queues[d].Dequeue() : emergency[d].ExtractMin();
            if (car == null) return;
            stats[d].Passed++;
            stats[d].WaitingArrivalSum -= car.ArrivalStep;
            stats[d].PassedWait += Time - car.ArrivalStep;
            if (car.IsAmbulance) stats[d].AmbulancesPassed++;
            LastPassed = car;
        }

        public void StepOnce()
        {
            Time++;
            for (int d = 0; d < 4; d++)
            {
                if (random.NextDouble() < Config.Probability(d))
                {
                    bool ambulance = random.NextDouble() < Config.AmbulanceProbability;
                    AddCar(d, ambulance);
                }
            }
            Light.Tick();
            PassCar();
        }

        public bool Tick()
        {
            if (!IsRunning) return false;
            StepOnce();
            return true;
        }

        public void RunSteps(int steps)
        {
            if (steps < 0) throw new ArgumentOutOfRangeException(nameof(steps));
            Start();
            for (int i = 0; i < steps; i++) Tick();
            Pause();
        }

        public RunResult Result()
        {
            long arrived = 0, passed = 0, rejected = 0, passedWait = 0, waitingAge = 0, ambulance = 0;
            int waiting = 0;
            for (int d = 0; d < 4; d++)
            {
                arrived += Arrived(d);
                passed += Passed(d);
                rejected += Rejected(d);
                passedWait += PassedWait(d);
                waitingAge += WaitingAge(d);
                waiting += Waiting(d);
                ambulance += PassedEmergency(d);
            }
            return new RunResult(Config.GreenSeconds, Time, arrived, passed, waiting, rejected,
                passedWait, waitingAge, ambulance);
        }

        public bool IsConsistent()
        {
            for (int d = 0; d < 4; d++)
            {
                if (Arrived(d) != Passed(d) + Waiting(d) || WaitingAge(d) < 0) return false;
            }
            return true;
        }
    }

    public class TimingOptimizer
    {
        public ResultHashTable Results { get; private set; }
        public int[] Durations { get; } = new int[] { 5, 10, 15, 20 };

        public void Run(Settings settings, int steps)
        {
            if (steps < 1 || steps > 10000) throw new ArgumentOutOfRangeException(nameof(steps));
            Results = new ResultHashTable(17);
            for (int i = 0; i < Durations.Length; i++)
            {
                int green = Durations[i];
                TrafficSimulation simulation = new TrafficSimulation(settings.WithGreen(green), steps + 1);
                simulation.RunSteps(steps);
                if (!Results.Insert(green, simulation.Result()))
                    throw new InvalidOperationException("Хүснэгтэд үр дүн хадгалж чадсангүй.");
            }
        }

        public RunResult Best()
        {
            if (Results == null) return null;
            RunResult best = null;
            for (int i = 0; i < Durations.Length; i++)
            {
                if (!Results.TryGet(Durations[i], out RunResult result) || double.IsNaN(result.AverageElapsedWait))
                    continue;
                if (best == null || result.AverageElapsedWait < best.AverageElapsedWait ||
                    (result.AverageElapsedWait == best.AverageElapsedWait && result.Passed > best.Passed))
                    best = result;
            }
            return best;
        }
    }

    public static class Tests
    {
        private static int passed;
        private static int failed;

        private static Car C(int id, long time = 0) => new Car(id, 0, time, false);
        private static RunResult R(int green) => new RunResult(green, 0, 0, 0, 0, 0, 0, 0, 0);
        private static Settings EmptySettings() => new Settings(42, 2, 1, 1, new double[4], 0);

        private static void Check(string name, Func<bool> test)
        {
            try
            {
                if (test())
                {
                    Console.WriteLine("PASS | " + name);
                    passed++;
                }
                else
                {
                    Console.WriteLine("FAIL | " + name);
                    failed++;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("FAIL | " + name + " | " + e.Message);
                failed++;
            }
        }

        private static bool SameResult(TrafficSimulation a, TrafficSimulation b)
        {
            if (a.Time != b.Time || a.ArrivalFingerprint != b.ArrivalFingerprint ||
                a.Light.Phase != b.Light.Phase || a.Light.ActiveDirection != b.Light.ActiveDirection ||
                a.Light.Remaining != b.Light.Remaining) return false;
            for (int d = 0; d < 4; d++)
                if (a.Arrived(d) != b.Arrived(d) || a.Passed(d) != b.Passed(d) ||
                    a.Waiting(d) != b.Waiting(d) || a.EmergencyWaiting(d) != b.EmergencyWaiting(d) ||
                    a.PassedEmergency(d) != b.PassedEmergency(d) || a.PassedWait(d) != b.PassedWait(d) ||
                    a.WaitingAge(d) != b.WaitingAge(d) || a.Rejected(d) != b.Rejected(d)) return false;
            return true;
        }

        public static int Run()
        {
            passed = 0;
            failed = 0;
            Console.WriteLine("\n=== Circular Queue ===");
            Check("Q01 Empty dequeue and peek", () => {
                var q = new CircularQueue(3);
                return q.IsEmpty && q.Dequeue() == null && q.Peek() == null;
            });
            Check("Q02 Enqueue and peek", () => {
                var q = new CircularQueue(3);
                return q.Enqueue(C(1)) && q.Peek().Id == 1 && q.Count == 1;
            });
            Check("Q03 FIFO order", () => {
                var q = new CircularQueue(3);
                q.Enqueue(C(1)); q.Enqueue(C(2)); q.Enqueue(C(3));
                return q.Dequeue().Id == 1 && q.Dequeue().Id == 2 && q.Dequeue().Id == 3 && q.IsEmpty;
            });
            Check("Q04 Full queue rejects new car", () => {
                var q = new CircularQueue(2);
                q.Enqueue(C(1)); q.Enqueue(C(2));
                return q.IsFull && !q.Enqueue(C(3)) && q.Count == 2 && q.Peek().Id == 1;
            });
            Check("Q05 Circular wrap-around", () => {
                var q = new CircularQueue(3);
                q.Enqueue(C(1)); q.Enqueue(C(2)); q.Enqueue(C(3)); q.Dequeue(); q.Enqueue(C(4));
                return q.Dequeue().Id == 2 && q.Dequeue().Id == 3 && q.Dequeue().Id == 4;
            });
            Check("Q06 Search present and missing ID", () => {
                var q = new CircularQueue(3); q.Enqueue(C(2));
                return q.Contains(2) && !q.Contains(99);
            });
            Check("Q07 Capacity one and reuse", () => {
                var q = new CircularQueue(1); q.Enqueue(C(1)); q.Dequeue();
                return q.Enqueue(C(2)) && q.Dequeue().Id == 2 && q.IsEmpty;
            });

            Console.WriteLine("\n=== Binary Min-Heap ===");
            Check("H01 Empty extract and peek", () => {
                var h = new BinaryMinHeap(3);
                return h.ExtractMin() == null && h.Peek() == null && h.IsEmpty;
            });
            Check("H02 Insert and peek", () => {
                var h = new BinaryMinHeap(3);
                return h.Insert(C(1, 5)) && h.Peek().Id == 1 && h.Count == 1;
            });
            Check("H03 Priority by arrival time", () => {
                var h = new BinaryMinHeap(4);
                h.Insert(C(1, 7)); h.Insert(C(2, 2)); h.Insert(C(3, 4));
                return h.ExtractMin().Id == 2 && h.ExtractMin().Id == 3 && h.ExtractMin().Id == 1;
            });
            Check("H04 Equal arrival uses lower ID", () => {
                var h = new BinaryMinHeap(4);
                h.Insert(C(5, 2)); h.Insert(C(3, 2)); h.Insert(C(4, 2));
                return h.ExtractMin().Id == 3 && h.ExtractMin().Id == 4 && h.ExtractMin().Id == 5;
            });
            Check("H05 Full heap rejects new car", () => {
                var h = new BinaryMinHeap(1); h.Insert(C(1, 5));
                return h.IsFull && !h.Insert(C(2, 1)) && h.Peek().Id == 1;
            });
            Check("H06 Search present and missing ID", () => {
                var h = new BinaryMinHeap(3); h.Insert(C(8, 4));
                return h.Contains(8) && !h.Contains(99);
            });
            Check("H07 Sift down chooses correct child", () => {
                var h = new BinaryMinHeap(8);
                int[] x = { 1, 5, 2, 7, 8, 3, 9 };
                for (int i = 0; i < x.Length; i++) h.Insert(C(x[i], x[i]));
                int[] expected = { 1, 2, 3, 5, 7, 8, 9 };
                for (int i = 0; i < expected.Length; i++)
                    if (h.ExtractMin().Id != expected[i]) return false;
                return h.IsEmpty;
            });
            Check("H08 Extract last and reuse", () => {
                var h = new BinaryMinHeap(1); h.Insert(C(1)); h.ExtractMin();
                return h.Insert(C(2)) && h.ExtractMin().Id == 2 && h.IsEmpty;
            });

            Console.WriteLine("\n=== Hash Table ===");
            Check("T01 Empty search and delete", () => {
                var t = new ResultHashTable(5);
                return !t.TryGet(1, out _) && !t.Delete(1) && t.Count == 0;
            });
            Check("T02 Insert and read", () => {
                var t = new ResultHashTable(5);
                return t.Insert(10, R(10)) && t.TryGet(10, out RunResult r) && r.GreenSeconds == 10;
            });
            Check("T03 Collision linear probing", () => {
                var t = new ResultHashTable(5); t.Insert(1, R(1)); t.Insert(6, R(6));
                return t.TryGet(1, out _) && t.TryGet(6, out RunResult r) && r.GreenSeconds == 6;
            });
            Check("T04 Duplicate key updates value", () => {
                var t = new ResultHashTable(5); t.Insert(1, R(1)); t.Insert(1, R(2));
                return t.Count == 1 && t.TryGet(1, out RunResult r) && r.GreenSeconds == 2;
            });
            Check("T05 Tombstone preserves collision chain", () => {
                var t = new ResultHashTable(5); t.Insert(1, R(1)); t.Insert(6, R(6));
                return t.Delete(1) && !t.TryGet(1, out _) && t.TryGet(6, out _) && t.Count == 1;
            });
            Check("T06 Reuse deleted slot when full", () => {
                var t = new ResultHashTable(2); t.Insert(0, R(0)); t.Insert(2, R(2)); t.Delete(0);
                return t.Insert(4, R(4)) && t.TryGet(4, out _) && t.TryGet(2, out _) && t.Count == 2;
            });
            Check("T07 Full table and missing key", () => {
                var t = new ResultHashTable(1); t.Insert(0, R(0));
                return !t.Insert(1, R(1)) && !t.TryGet(1, out _) && t.Count == 1;
            });
            Check("T08 Update after collision and deletion", () => {
                var t = new ResultHashTable(5); t.Insert(1, R(1)); t.Insert(6, R(6)); t.Delete(1);
                return t.Insert(6, R(8)) && t.Count == 1 && t.TryGet(6, out RunResult r) && r.GreenSeconds == 8;
            });
            Check("T09 Negative key and deletion", () => {
                var t = new ResultHashTable(5);
                return t.Insert(-1, R(1)) && t.TryGet(-1, out _) && t.Delete(-1) && !t.TryGet(-1, out _);
            });

            Console.WriteLine("\n=== Simulation ===");
            Check("S01 Zero arrival probability", () => {
                var s = new TrafficSimulation(EmptySettings(), 10); s.RunSteps(100);
                return s.Result().Arrived == 0 && s.Result().Passed == 0 && s.Result().Waiting == 0 && double.IsNaN(s.Result().AverageElapsedWait);
            });
            Check("S02 Same seed and 100 steps", () => {
                var a = new TrafficSimulation(Settings.Default()); var b = new TrafficSimulation(Settings.Default());
                a.RunSteps(100); b.RunSteps(100);
                return SameResult(a, b) && a.IsConsistent() && b.IsConsistent();
            });
            Check("S03 All directions p=1 and conservation", () => {
                var s = new TrafficSimulation(new Settings(42, 2, 1, 1, new double[] { 1, 1, 1, 1 }, 0), 10);
                s.RunSteps(5); RunResult r = s.Result();
                return r.Arrived == 20 && r.Passed == 3 && r.Waiting == 17 && s.IsConsistent();
            });
            Check("S04 Ambulance goes first on green", () => {
                var s = new TrafficSimulation(EmptySettings(), 10);
                Car a = s.AddCar(0, false); Car b = s.AddCar(0, true);
                s.StepOnce(); bool first = s.LastPassed.Id == b.Id;
                s.StepOnce(); return first && s.LastPassed.Id == a.Id && s.PassedEmergency(0) == 1;
            });
            Check("S05 Red and yellow block traffic", () => {
                var s = new TrafficSimulation(EmptySettings(), 10);
                s.AddCar(1, true); s.StepOnce(); s.StepOnce(); s.StepOnce();
                bool yellow = s.Light.Phase == LightPhase.Yellow && s.Result().Passed == 0;
                s.StepOnce(); bool red = s.Light.Phase == LightPhase.AllRed && s.Result().Passed == 0;
                s.StepOnce(); return yellow && red && s.Light.GreenDirection == 1 && s.PassedEmergency(1) == 1;
            });
            Check("S06 Pause and resume preserve state", () => {
                var s = new TrafficSimulation(EmptySettings(), 10);
                s.Start(); s.Tick(); s.Pause(); bool paused = !s.Tick() && s.Time == 1;
                s.Start(); s.Tick(); return paused && s.Time == 2;
            });
            Check("S07 Reset repeats seeded run", () => {
                var a = new TrafficSimulation(Settings.Default()); var b = new TrafficSimulation(Settings.Default());
                a.RunSteps(100); a.Reset(); a.RunSteps(100); b.RunSteps(100);
                return SameResult(a, b);
            });
            Check("S08 Full queue rejection is counted", () => {
                var s = new TrafficSimulation(EmptySettings(), 1);
                return s.AddCar(0, false) != null && s.AddCar(0, false) == null && s.Rejected(0) == 1 && s.Waiting(0) == 1 && s.IsConsistent();
            });
            Check("S09 Exact green/yellow/red sequence", () => {
                var s = new TrafficSimulation(EmptySettings(), 10);
                int[] directions = { 0, 0, -1, -1, 1, 1, -1, -1, 2, 2, -1, -1, 3, 3, -1, -1, 0 };
                for (int i = 0; i < directions.Length; i++)
                {
                    s.StepOnce();
                    if (s.Light.GreenDirection != directions[i]) return false;
                    if (i % 4 == 2 && s.Light.Phase != LightPhase.Yellow) return false;
                    if (i % 4 == 3 && s.Light.Phase != LightPhase.AllRed) return false;
                }
                return true;
            });
            Check("S10 Completed and ongoing wait", () => {
                var s = new TrafficSimulation(EmptySettings(), 10);
                s.AddCar(0, false); s.AddCar(1, false); s.StepOnce(); RunResult r = s.Result();
                return r.PassedWait == 1 && r.WaitingAge == 1 && r.AverageElapsedWait == 1;
            });
            Check("S11 Arrival sequence independent of green time", () => {
                var a = new TrafficSimulation(Settings.Default().WithGreen(5));
                var b = new TrafficSimulation(Settings.Default().WithGreen(20));
                a.RunSteps(100); b.RunSteps(100);
                return a.ArrivalFingerprint == b.ArrivalFingerprint && a.Result().Arrived == b.Result().Arrived;
            });
            Check("S12 Optimization stores four results and selects best", () => {
                var o = new TimingOptimizer(); o.Run(Settings.Default(), 100);
                RunResult best = o.Best();
                if (best == null || o.Results.Count != 4) return false;
                for (int i = 0; i < o.Durations.Length; i++)
                {
                    if (!o.Results.TryGet(o.Durations[i], out RunResult r) || r.Rejected != 0 || r.Arrived != r.Passed + r.Waiting || r.AverageElapsedWait < best.AverageElapsedWait) return false;
                }
                return true;
            });
            Check("S13 Reset clears time, queues and counters", () => {
                var s = new TrafficSimulation(EmptySettings(), 10); s.AddCar(1, true); s.RunSteps(2); s.Reset();
                return s.Time == 0 && s.Result().Arrived == 0 && s.Result().Waiting == 0 && !s.IsRunning;
            });
            Check("S14 Invalid probability rejected", () => {
                try { new Settings(42, 2, 1, 1, new double[] { -0.1, 0, 0, 0 }, 0); }
                catch (ArgumentOutOfRangeException) { return true; }
                return false;
            });
            Console.WriteLine($"\nTOTAL: {passed + failed} | PASS: {passed} | FAIL: {failed}");
            return failed == 0 ? 0 : 1;
        }
    }

    internal static class Program
    {
        private static string Number(double value)
        {
            return double.IsNaN(value) ? "-" : value.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string ReadText()
        {
            string text = Console.ReadLine();
            if (text == null) throw new EndOfStreamException();
            return text.Trim();
        }

        private static int ReadInt(string label, int min, int max, int fallback)
        {
            while (true)
            {
                Console.Write($"{label} [{fallback}]: ");
                string text = ReadText();
                if (text.Length == 0) return fallback;
                if (int.TryParse(text, out int value) && value >= min && value <= max) return value;
                Console.WriteLine($"{min} - {max} хооронд бүхэл тоо оруулна уу.");
            }
        }

        private static double ReadProbability(string label, double fallback)
        {
            while (true)
            {
                Console.Write($"{label} [{Number(fallback)}]: ");
                string text = ReadText();
                if (text.Length == 0) return fallback;
                if (double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && value >= 0 && value <= 1)
                    return value;
                Console.WriteLine("0 - 1 хооронд тоо оруулна уу.");
            }
        }

        private static Settings ReadSettings(Settings previous)
        {
            int seed = ReadInt("Seed", int.MinValue, int.MaxValue, previous.Seed);
            int green = ReadInt("Ногоон гэрэл (сек)", 1, 600, previous.GreenSeconds);
            int yellow = ReadInt("Шар гэрэл (сек)", 1, 60, previous.YellowSeconds);
            int red = ReadInt("Бүх чиглэл улаан байх завсар (сек)", 1, 60, previous.RedSeconds);
            double[] p = new double[4];
            for (int d = 0; d < 4; d++)
                p[d] = ReadProbability(TrafficSimulation.Directions[d] + " чиглэлийн ирэх магадлал", previous.Probability(d));
            double ambulance = ReadProbability("Ирсэн машин түргэн тусламж байх магадлал", previous.AmbulanceProbability);
            return new Settings(seed, green, yellow, red, p, ambulance);
        }

        private static void PrintState(TrafficSimulation s)
        {
            Console.Write($"t={s.Time,5} | ");
            for (int d = 0; d < 4; d++)
                Console.Write($"{TrafficSimulation.Directions[d]}:{s.Light.Color(d)}/{s.Waiting(d)} ");
            Console.Write($"| үлдсэн {s.Light.Remaining}с");
            if (s.LastPassed != null)
                Console.Write($" | гарсан #{s.LastPassed.Id}" + (s.LastPassed.IsAmbulance ? " (ТҮРГЭН)" : ""));
            Console.WriteLine();
        }

        private static void PrintStats(TrafficSimulation s)
        {
            RunResult r = s.Result();
            Console.WriteLine($"\n=== СТАТИСТИК | seed={s.Config.Seed} | t={s.Time} сек ===");
            Console.WriteLine("Чиглэл       Ирсэн    Гарсан    Хүлээж   Түргэн*   Татгалз.");
            for (int d = 0; d < 4; d++)
            {
                Console.WriteLine($"{TrafficSimulation.Directions[d],-10} {s.Arrived(d),6} {s.Passed(d),9} {s.Waiting(d),9} {s.PassedEmergency(d),9} {s.Rejected(d),9}");
                double mean = s.Passed(d) == 0 ? double.NaN : (double)s.PassedWait(d) / s.Passed(d);
                Console.WriteLine($"  Нэвтэрсэн машины дундаж хүлээлт: {Number(mean)} с; хүлээж буй түргэн: {s.EmergencyWaiting(d)}");
            }
            Console.WriteLine($"Нийт          {r.Arrived,6} {r.Passed,9} {r.Waiting,9} {r.AmbulancesPassed,9} {r.Rejected,9}");
            Console.WriteLine("* Түргэн = нэвтэрсэн түргэн тусламжийн машин.");
            Console.WriteLine($"Нэвтэрсэн машины дундаж хүлээлт: {Number(r.AveragePassedWait)} сек");
            Console.WriteLine($"Бүх ирсэн машины одоогийн дундаж хүлээлт: {Number(r.AverageElapsedWait)} сек");
            Console.WriteLine($"Тооцооны тэнцэл (ирсэн = гарсан + хүлээж буй): {(s.IsConsistent() ? "OK" : "ERROR")}");
        }

        private static void RunInteractive(TrafficSimulation s, int steps, int delay)
        {
            s.Start();
            bool canReadKey = !Console.IsInputRedirected;
            if (canReadKey) Console.WriteLine("Түр зогсоох: P эсвэл Esc дарна уу.");
            for (int i = 0; i < steps && s.IsRunning; i++)
            {
                if (canReadKey)
                {
                    try
                    {
                        while (Console.KeyAvailable)
                        {
                            ConsoleKey key = Console.ReadKey(true).Key;
                            if (key == ConsoleKey.P || key == ConsoleKey.Escape)
                            {
                                s.Pause();
                                break;
                            }
                        }
                    }
                    catch (InvalidOperationException) { canReadKey = false; }
                    catch (IOException) { canReadKey = false; }
                }
                if (!s.Tick()) break;
                if (delay > 0)
                {
                    PrintState(s);
                    Thread.Sleep(delay);
                }
                else if (steps <= 20) PrintState(s);
            }
            s.Pause();
            PrintState(s);
            PrintStats(s);
        }

        private static void PrintOptimization(TimingOptimizer optimizer, Settings settings, int steps)
        {
            optimizer.Run(settings, steps);
            Console.WriteLine($"\n=== ХУГАЦААНЫ ОНОВЧЛОЛ | seed={settings.Seed}, алхам={steps} ===");
            Console.WriteLine("Ногоон(с)  Ирсэн  Гарсан  Хүлээж   Гарсан дундаж(с)   Бүгд дундаж(с)");
            for (int i = 0; i < optimizer.Durations.Length; i++)
            {
                int key = optimizer.Durations[i];
                if (optimizer.Results.TryGet(key, out RunResult r))
                    Console.WriteLine($"{key,9} {r.Arrived,7} {r.Passed,7} {r.Waiting,7} {Number(r.AveragePassedWait),18} {Number(r.AverageElapsedWait),16}");
            }
            RunResult best = optimizer.Best();
            if (best == null) Console.WriteLine("Машин ирээгүй тул хамгийн сайн хугацаа тодорхойлох боломжгүй.");
            else Console.WriteLine($"Туршсан тохиргоонуудаас санал болгох хугацаа: {best.GreenSeconds} сек ({Number(best.AverageElapsedWait)} сек дундаж хүлээлт).");
            Console.WriteLine("Бүх ирсэн машины хүлээлтээр харьцуулсан; одоогийн симуляцын төлөв өөрчлөгдөөгүй.");
        }

        private static void Menu()
        {
            Console.WriteLine("\n========== ЗАМЫН ХӨДӨЛГӨӨНИЙ СИМУЛЯЦ ==========");
            Console.WriteLine("1. Тохиргоо (seed, магадлал, гэрлийн хугацаа)");
            Console.WriteLine("2. Гараар машин нэмэх (энгийн / түргэн)");
            Console.WriteLine("3. Эхлүүлэх / үргэлжлүүлэх");
            Console.WriteLine("4. Нэг алхам ажиллуулах");
            Console.WriteLine("5. Түр зогсоох");
            Console.WriteLine("6. Дахин эхлүүлэх (Reset)");
            Console.WriteLine("7. Статистик");
            Console.WriteLine("8. Гэрлийн хугацааны оновчлол");
            Console.WriteLine("9. Бүх тестийг ажиллуулах");
            Console.WriteLine("0. Гарах");
        }

        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            Settings settings = Settings.Default();
            if (args.Length > 0 && args[0] == "--test") return Tests.Run();
            if (args.Length > 0 && args[0] == "--demo")
            {
                var demo = new TrafficSimulation(settings);
                demo.RunSteps(100); PrintStats(demo);
                return demo.IsConsistent() ? 0 : 1;
            }
            if (args.Length > 0 && args[0] == "--optimize")
            {
                PrintOptimization(new TimingOptimizer(), settings, 1000);
                return 0;
            }
            TrafficSimulation simulation = new TrafficSimulation(settings);
            TimingOptimizer optimizer = new TimingOptimizer();
            try
            {
                while (true)
                {
                    Menu();
                    int choice = ReadInt("Сонголт", 0, 9, 0);
                    switch (choice)
                    {
                        case 0: return 0;
                        case 1:
                            settings = ReadSettings(settings);
                            simulation = new TrafficSimulation(settings);
                            optimizer = new TimingOptimizer();
                            Console.WriteLine("Шинэ тохиргоогоор цаг, дараалал, статистикийг тэглэлээ.");
                            break;
                        case 2:
                            Console.WriteLine("1. Хойд | 2. Зүүн | 3. Өмнөд | 4. Баруун");
                            int d = ReadInt("Чиглэл", 1, 4, 1) - 1;
                            int type = ReadInt("1 = Энгийн, 2 = Түргэн тусламж", 1, 2, 1);
                            Car car = simulation.AddCar(d, type == 2);
                            Console.WriteLine(car == null ? "Дараалал дүүрсэн." : $"#{car.Id} машин нэмэгдлээ.");
                            PrintState(simulation);
                            break;
                        case 3:
                            int steps = ReadInt("Ажиллуулах алхмын тоо", 1, 10000, 100);
                            int delay = ReadInt("Дэлгэцийн саатал (мс; 0 = хурдан)", 0, 2000, 0);
                            RunInteractive(simulation, steps, delay);
                            break;
                        case 4:
                            simulation.StepOnce(); PrintState(simulation);
                            break;
                        case 5:
                            simulation.Pause(); Console.WriteLine("Симуляц түр зогслоо. Цаг хэвээр байна.");
                            break;
                        case 6:
                            simulation.Reset(); Console.WriteLine("Симуляц, seed, дараалал, статистик дахин эхлэхэд бэлэн.");
                            break;
                        case 7: PrintStats(simulation); break;
                        case 8:
                            int count = ReadInt("Тохиргоо тус бүрийн алхмын тоо", 1, 10000, 1000);
                            PrintOptimization(optimizer, settings, count);
                            break;
                        case 9: Tests.Run(); break;
                    }
                }
            }
            catch (EndOfStreamException) { return 0; }
        }
    }
}
