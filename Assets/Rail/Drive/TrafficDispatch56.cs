using System;
using System.IO;

namespace RailSim
{
    // Section IDs identify physical resources, so routes through opposite directions
    // or conflicting point positions must use the same ID at the corresponding throat.
    internal sealed class TrafficDispatch56
    {
        internal readonly struct Leg
        {
            internal readonly int Block;
            internal readonly float Start, End;
            internal readonly bool Refuge;
            internal readonly int DwellTicks, ThrowTicks;
            internal int Length => checked((int)Math.Round(Math.Abs(End - Start) * 1000));
            internal Leg(int block, float start, float end, bool refuge = false, int dwellTicks = 0, int throwTicks = 0)
            { Block = block; Start = start; End = end; Refuge = refuge; DwellTicks = dwellTicks; ThrowTicks = throwTicks; }
        }

        internal sealed class Service
        {
            internal readonly Leg[] Legs;
            internal readonly int Departure, Length, Speed, End;
            internal readonly bool Freight;
            internal readonly int[] Ends;
            internal Service(int departure, int lengthMetres, int speedMillimetresPerTick, bool freight, params Leg[] route)
            {
                if (departure < 0 || lengthMetres <= 0 || speedMillimetresPerTick <= 0 || route.Length == 0)
                    throw new ArgumentException("Traffic timetable");
                Departure = departure; Length = checked(lengthMetres * 1000);
                Speed = speedMillimetresPerTick; Freight = freight;
                Legs = (Leg[])route.Clone();
                Ends = new int[route.Length];
                for (int i = 0; i < Legs.Length; i++)
                {
                    var leg = Legs[i];
                    if (leg.Block < 0 || leg.Length <= 0 || leg.DwellTicks < 0 || leg.ThrowTicks < 0 ||
                        leg.Refuge && leg.Length < Length ||
                        i > 0 && Legs[i - 1].End != leg.Start)
                        throw new ArgumentException("Traffic route");
                    for (int j = 0; j < i; j++)
                        if (Legs[j].Block == leg.Block) throw new ArgumentException("Repeated block in route");
                    Ends[i] = checked(End + leg.Length);
                    End = Ends[i];
                }
                if (!Legs[Legs.Length - 1].Refuge) throw new ArgumentException("Traffic route needs exit berth");
            }
        }

        internal enum Phase : byte { Waiting, Running, Holding, Exited, Aligning }

        internal struct State
        {
            internal Phase Phase;
            internal int Nose, Speed, Through, Dwell;
        }

        readonly Service[] schedule;
        readonly State[] trains, next;
        readonly int[] blocks, external, projectedBerths, berthOwners;
        internal const int Unoccupied = -1;
        internal const int Player = -2;
        internal int Tick { get; private set; }
        internal int Count => trains.Length;
        internal TrafficDispatch56(int blockCount, params Service[] timetable)
        {
            if (blockCount <= 0) throw new ArgumentOutOfRangeException(nameof(blockCount));
            schedule = (Service[])timetable.Clone();
            foreach (var service in schedule)
                foreach (var leg in service.Legs)
                    if (leg.Block >= blockCount) throw new ArgumentException("Unknown traffic block");
            trains = new State[timetable.Length]; next = new State[trains.Length];
            blocks = new int[blockCount]; external = new int[blockCount];
            projectedBerths = new int[trains.Length]; berthOwners = new int[blockCount];
            Array.Fill(blocks, Unoccupied); Array.Fill(external, Unoccupied);
        }

        internal State Train(int index) => trains[index];
        internal int Owner(int block) => blocks[block];
        internal int Length(int index) => schedule[index].Length;
        internal void SetPlayer(int block, bool occupied) => external[block] = occupied ? Player : Unoccupied;

        internal float Chain(int index, int behindNose = 0) =>
            ChainAt(index, trains[index].Nose - behindNose);
        internal float ChainAt(int index, float distance)
        {
            var service = schedule[index];
            int i = 0;
            while (i < service.Legs.Length - 1 && distance > service.Ends[i]) i++;
            var leg = service.Legs[i];
            int start = i == 0 ? 0 : service.Ends[i - 1];
            return leg.Start + (leg.End - leg.Start) * ((distance - start) / (float)leg.Length);
        }

        internal Aspect Signal(int first, int following)
        {
            if (blocks[first] != Unoccupied || external[first] != Unoccupied) return Aspect.Stop;
            return following >= 0 && (blocks[following] != Unoccupied || external[following] != Unoccupied)
                ? Aspect.Caution : Aspect.Clear;
        }

        // A berth is long enough for the whole train to release everything behind it.
        // Reserve across every intervening switch as one transaction, or stay at the berth.
        bool Grant(int index, int first, ref State state)
        {
            var legs = schedule[index].Legs;
            int end = first;
            while (!legs[end].Refuge) end++;
            for (int i = first; i <= end; i++)
            {
                int block = legs[i].Block;
                if (external[block] != Unoccupied || blocks[block] != Unoccupied) return false;
            }
            if (!CanClear(index, end)) return false;
            int alignment = 0;
            for (int i = first; i <= end; i++)
            {
                blocks[legs[i].Block] = index;
                alignment = Math.Max(alignment,legs[i].ThrowTicks);
            }
            state.Through = end;
            state.Dwell = alignment;
            state.Phase = alignment > 0 ? Phase.Aligning : Phase.Running;
            return true;
        }

        // Simulate the admitted trains reaching their reserved berths, then look
        // for a sequence of further moves that clears the line. Delayed starts
        // stay outside this test. A player holding a block can delay the sequence
        // but cannot cause it to accept a cyclic wait between autonomous trains.
        bool CanClear(int candidate, int destination)
        {
            Array.Fill(berthOwners, Unoccupied);
            int remaining = 0;
            for (int i = 0; i < trains.Length; i++)
            {
                var phase = trains[i].Phase;
                int berth = i == candidate ? destination :
                    phase == Phase.Exited || phase == Phase.Waiting ? -1 : trains[i].Through;
                projectedBerths[i] = berth;
                if (berth < 0) continue;
                int block = schedule[i].Legs[berth].Block;
                if (berthOwners[block] != Unoccupied) return false;
                berthOwners[block] = i;
                remaining++;
            }

            while (remaining > 0)
            {
                bool progress = false;
                for (int i = 0; i < trains.Length; i++)
                {
                    int current = projectedBerths[i];
                    if (current < 0) continue;
                    var legs = schedule[i].Legs;
                    int target = current + 1;
                    if (target < legs.Length)
                    {
                        while (!legs[target].Refuge) target++;
                        bool free = true;
                        for (int j = current + 1; j <= target && free; j++)
                            free = berthOwners[legs[j].Block] == Unoccupied;
                        if (!free) continue;
                        berthOwners[legs[target].Block] = i;
                    }
                    else
                    {
                        target = -1;
                        remaining--;
                    }
                    berthOwners[legs[current].Block] = Unoccupied;
                    projectedBerths[i] = target;
                    progress = true;
                }
                if (!progress) return false;
            }
            return true;
        }

        internal void Step()
        {
            if (Tick == int.MaxValue) return;
            Tick++;
            for (int index = 0; index < trains.Length; index++)
            {
                ref State state = ref trains[index];
                var service = schedule[index];
                if (state.Phase == Phase.Exited || Tick < service.Departure) continue;
                if (state.Phase == Phase.Waiting && !Grant(index, 0, ref state)) continue;
                if (state.Phase == Phase.Holding)
                {
                    if (state.Dwell > 0) { state.Dwell--; continue; }
                    if (state.Through == service.Legs.Length - 1)
                    {
                        // Final refuge is a staging track off the playable line.
                        blocks[service.Legs[state.Through].Block] = Unoccupied;
                        state.Phase = Phase.Exited;
                        continue;
                    }
                    if (!Grant(index, state.Through + 1, ref state)) continue;
                }

                if (state.Phase == Phase.Aligning)
                {
                    if (--state.Dwell > 0) continue;
                    state.Phase = Phase.Running;
                }
                if (state.Dwell > 0) { state.Dwell--; continue; }
                int stop = state.Through;
                for (int i = 0; i < state.Through; i++)
                    if (service.Legs[i].DwellTicks > 0 && service.Ends[i] > state.Nose)
                    { stop = i; break; }
                int remaining = service.Ends[stop] - state.Nose;
                // Integer distance and velocity keep saving/replaying fixed ticks exact.
                int target = Math.Min(service.Speed, (int)Math.Sqrt(2d * 3 * remaining));
                state.Speed = Math.Max(1, Math.Max(state.Speed - 3, Math.Min(target, state.Speed + 2)));
                state.Nose += Math.Min(remaining, state.Speed);
                for (int i = 0; i < state.Through && service.Ends[i] <= state.Nose - service.Length; i++)
                    if (blocks[service.Legs[i].Block] == index) blocks[service.Legs[i].Block] = Unoccupied;
                if (state.Nose == service.Ends[stop])
                {
                    state.Speed = 0;
                    if (stop == state.Through) state.Phase = Phase.Holding;
                    state.Dwell = service.Legs[stop].DwellTicks;
                }
            }
        }

        internal void Write(BinaryWriter writer)
        {
            writer.Write(Tick);
            foreach (var state in trains)
            {
                writer.Write((byte)state.Phase); writer.Write(state.Nose); writer.Write(state.Speed);
                writer.Write(state.Through); writer.Write(state.Dwell);
            }
        }

        // The scenario owns the timetable and player occupancy. Only train state is saved.
        // Validate all candidate reservations before replacing the live simulation.
        internal bool Read(BinaryReader reader)
        {
            try
            {
                int tick = reader.ReadInt32();
                if (tick < 0) return false;
                for (int i = 0; i < next.Length; i++)
                {
                    var state = new State {
                        Phase = (Phase)reader.ReadByte(), Nose = reader.ReadInt32(), Speed = reader.ReadInt32(),
                        Through = reader.ReadInt32(), Dwell = reader.ReadInt32()
                    };
                    var service = schedule[i];
                    if (state.Phase == Phase.Waiting)
                    {
                        if (state.Nose != 0 || state.Speed != 0 || state.Through != 0 || state.Dwell != 0) return false;
                    }
                    else
                    {
                        if (state.Phase > Phase.Aligning || tick < service.Departure ||
                            state.Through < 0 || state.Through >= service.Legs.Length ||
                            !service.Legs[state.Through].Refuge || state.Nose < 0 ||
                            state.Nose > service.Ends[state.Through] || state.Speed < 0 ||
                            state.Speed > service.Speed || state.Dwell < 0) return false;
                        bool atStop = state.Nose == service.Ends[state.Through];
                        if (state.Phase == Phase.Aligning)
                        {
                            if (atStop || state.Speed != 0 || state.Dwell == 0) return false;
                            int from = state.Nose == 0 ? -1 : Array.IndexOf(service.Ends,state.Nose);
                            if (state.Nose != 0 && (from < 0 || !service.Legs[from].Refuge)) return false;
                            int maxThrow = 0;
                            for (int j=from+1; j<=state.Through; j++)
                                maxThrow=Math.Max(maxThrow,service.Legs[j].ThrowTicks);
                            if (state.Dwell > maxThrow) return false;
                        }
                        else if (state.Phase == Phase.Running)
                        {
                            if (atStop || (state.Speed != 0 && state.Dwell != 0)) return false;
                            if (state.Speed == 0)
                            {
                                int leg = Array.IndexOf(service.Ends, state.Nose);
                                if (leg < 0 || service.Legs[leg].DwellTicks == 0 ||
                                    state.Dwell > service.Legs[leg].DwellTicks) return false;
                            }
                        }
                        else if (!atStop || state.Speed != 0 ||
                              state.Dwell > service.Legs[state.Through].DwellTicks ||
                              state.Phase == Phase.Exited && (state.Through != service.Legs.Length - 1 || state.Dwell != 0))
                            return false;
                    }
                    next[i] = state;
                }
                for (int i = 0; i < next.Length; i++)
                    for (int j = 0; j < i; j++)
                        if (Conflicts(i, j)) return false;

                Tick = tick;
                Array.Copy(next, trains, trains.Length);
                Array.Fill(blocks, Unoccupied);
                for (int i = 0; i < trains.Length; i++)
                    for (int k = 0; k <= trains[i].Through; k++)
                        if (Reserves(i, k)) blocks[schedule[i].Legs[k].Block] = i;
                return true;
            }
            catch (EndOfStreamException) { return false; }
        }

        bool Reserves(int train, int leg)
        {
            var state = next[train];
            return (state.Phase == Phase.Holding || state.Phase == Phase.Running || state.Phase == Phase.Aligning) &&
                schedule[train].Ends[leg] > state.Nose - schedule[train].Length;
        }

        bool Conflicts(int first, int second)
        {
            for (int i = 0; i <= next[first].Through; i++)
                if (Reserves(first, i))
                    for (int j = 0; j <= next[second].Through; j++)
                        if (Reserves(second, j) && schedule[first].Legs[i].Block == schedule[second].Legs[j].Block)
                            return true;
            return false;
        }
    }
}
