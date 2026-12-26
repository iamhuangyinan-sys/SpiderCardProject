using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpiderCard.Editor.Study
{
    // An isolated, repeatable hand. No run data, save files or gameplay singletons.
    // Absolute value = suit * 100 + rank. A negative value is a face-down card.
    internal sealed class StudyDeal
    {
        internal const float Width = 1440, Height = 810, W = 140, H = 190, Top = 146;
        internal const int Columns = 7;
        // Give the one exposed queen a visible, testable pocket restriction in the study.
        internal const int PoisonedQueen = 212;
        internal int ForbiddenPocket
        {
            get
            {
                if (!IsHeld || Held.Count != 1 || Held[0] != PoisonedQueen) return -1;
                for (int i=Columns; i<SlotCount; i++)
                    if (Contains(Cursor,First(i))) return i;
                return -1;
            }
        }
        internal const int SlotCount = Columns + 2;
        internal readonly List<int>[] Slots = new List<int>[SlotCount];
        internal readonly List<int> Held = new();
        internal Action<string> Sound;
        internal int Source = -1, Destination = -1, Flipping = -1;
        internal int Hot = -1, HotRow = -1;
        internal float Lift, Roll, Pitch, Flip, Landing, Recoil, Hover;
        internal Vector2 Anchor, Grab, Cursor;
        internal bool Returning { get; private set; }
        internal bool IsHeld => Source >= 0 && !Returning;
        internal bool Moving => Source >= 0 || Flipping >= 0 || Recoil > 0 || Landing > 0 ||
                                (Hot >= 0 ? Hover < .999f : Hover > .001f);
        internal int Highlight => IsHeld ? FindTarget(Cursor) : -1;
        internal int Impact { get; private set; } = -1;
        internal int Blocked { get; private set; } = -1;
        internal float Stride { get; private set; }

        private Vector2 _origin, _lastPointer, _releasedAt, _goal;
        private float _travel, _duration, _releaseLift;
        private bool _cancelled;

        internal StudyDeal()
        {
            Slots[0] = new() { -206, -305, -309, 101 };
            Slots[1] = new() { -410, -303, 211, 210 };
            Slots[2] = new() { -407, -312, -104, -409, -302, 113 };
            Slots[3] = new() { -310, -402, 107, 106, 105 };
            Slots[4] = new() { -301, -203, -109, 108 };
            Slots[5] = new() { -208, -304, -112, -204, 213, 212 };
            Slots[6] = new() { -408, -102, 411 };
            Slots[7] = new();
            Slots[8] = new();
        }

        internal static Vector2 First(int slot) => slot < Columns
            ? new Vector2(320 + 160 * slot, Top)
            : new Vector2(143, Top + (slot - Columns) * 212);
        internal float Spacing(int slot, int added = 0)
        {
            int down = 0;
            foreach (int value in Slots[slot]) if (value < 0) down++;
            int gaps = Mathf.Max(1, Slots[slot].Count + added - down - 1);
            return Mathf.Min(65, (Height - 55 - Top - H - down * 30) / gaps);
        }
        internal Vector2 Position(int slot, int row, int added = 0)
        {
            Vector2 p = First(slot);
            float step = Spacing(slot, added);
            for (int i = 0; i < row; i++) p.y += Slots[slot][i] < 0 ? 30 : step;
            return p;
        }
        private static bool Contains(Vector2 point, Vector2 at) =>
            Mathf.Abs(point.x - at.x) <= W * .5f && point.y >= at.y && point.y <= at.y + H;

        internal void Point(Vector2 point)
        {
            Cursor = point;
            if (Source >= 0 || Flipping >= 0) return;
            int oldSlot = Hot, oldRow = HotRow;
            Hot = HotRow = -1;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (Mathf.Abs(point.x - First(slot).x) > W * .5f) continue;
                for (int row = Slots[slot].Count - 1; row >= 0; --row)
                {
                    if (Slots[slot][row] < 0 || !Contains(point, Position(slot, row))) continue;
                    Hot = slot;
                    HotRow = row;
                    break;
                }
                if (Hot >= 0) break;
            }
            if (Hot != oldSlot || HotRow != oldRow) Hover = 0;
        }

        internal void Press(Vector2 point)
        {
            if (Source >= 0 || Flipping >= 0) return;
            Point(point);
            if (Hot < 0) return;
            var pile = Slots[Hot];
            for (int i = HotRow + 1; i < pile.Count; ++i)
            {
                if (pile[i-1] == pile[i] + 1 && pile[i-1] / 100 == pile[i] / 100) continue;
                Blocked = Hot;
                Recoil = 1;
                Sound?.Invoke("cardCantMove");
                return;
            }
            Stride = Spacing(Hot);
            Source = Hot;
            _origin = Anchor = Position(Hot, HotRow);
            Grab = point - Anchor;
            _lastPointer = point;
            Held.AddRange(pile.GetRange(HotRow, pile.Count - HotRow));
            pile.RemoveRange(HotRow, Held.Count);
            Lift = Hover * .10f;
            Hot = HotRow = -1;
            Hover = Roll = Pitch = Landing = Recoil = 0;
            Sound?.Invoke("cardPick");
        }

        private int FindTarget(Vector2 point)
        {
            if (point.y < Top - 35 || point.y > Height - 24) return -1;
            for (int i = 0; i < SlotCount; ++i)
            {
                var pile = Slots[i];
                if (i == Source || Mathf.Abs(point.x - First(i).x) > 80) continue;
                if (i >= Columns)
                {
                    if (Held.Count == 1 && Held[0] != PoisonedQueen && pile.Count == 0 && Contains(point, First(i))) return i;
                    continue;
                }
                if (pile.Count == 0 || pile[^1] % 100 == Held[0] % 100 + 1) return i;
            }
            return -1;
        }

        internal void Release(Vector2 point, bool cancel = false)
        {
            if (!IsHeld) return;
            _cancelled = cancel;
            if (!cancel) Anchor = point - Grab;
            Destination = cancel ? -1 : FindTarget(point);
            Returning = true;
            _travel = 0;
            _releasedAt = Anchor;
            _releaseLift = Lift;
            _goal = Destination < 0 ? _origin : Position(Destination, Slots[Destination].Count, Held.Count);
            float distance = (_goal - _releasedAt).magnitude;
            _duration = Mathf.Clamp(.095f + distance * .00014f, .105f, Destination < 0 ? .215f : .165f);
        }

        internal void Step(float dt)
        {
            Landing = Mathf.Max(0, Landing - dt / .32f);
            Recoil = Mathf.Max(0, Recoil - dt / .16f);
            if (Flipping >= 0)
            {
                float before = Flip;
                Flip += dt / .215f;
                if (before < .44f && Flip >= .44f) Sound?.Invoke("cardFlip");
                if (Flip >= 1) { Flipping = -1; Point(Cursor); }
            }
            if (Source < 0)
            {
                Hover = Mathf.MoveTowards(Hover, Hot >= 0 ? 1 : 0, dt / .085f);
                return;
            }
            float response = 1 - Mathf.Exp(-dt * 23);
            if (IsHeld)
            {
                // Never filter the actual point under the mouse. Only the attitude lags.
                Anchor = Cursor - Grab;
                Vector2 speed = (Cursor - _lastPointer) / Mathf.Max(.001f, dt);
                _lastPointer = Cursor;
                Lift = Mathf.Lerp(Lift, 1, 1 - Mathf.Exp(-dt*34));
                float x = .34f * Grab.x / (W*.5f) + speed.x * .0005f;
                float y = .30f * (Grab.y / H - .5f) + speed.y * .00043f;
                Roll = Mathf.Lerp(Roll, Mathf.Clamp(x,-1,1), response);
                Pitch = Mathf.Lerp(Pitch, Mathf.Clamp(y,-1,1), response);
                return;
            }
            _travel += dt;
            float t = Mathf.Clamp01(_travel / _duration);
            Anchor = Vector2.Lerp(_releasedAt, _goal, 1 - Mathf.Pow(1 - t, 3));
            Roll *= 1 - response;
            Pitch *= 1 - response;
            Lift = _releaseLift * (1 - Mathf.SmoothStep(0,1,t));
            if (t < 1) return;
            int end = Destination < 0 ? Source : Destination;
            Slots[end].AddRange(Held);
            Held.Clear();
            Impact = end;
            Landing = Destination < 0 ? 0 : 1;
            if (!_cancelled) Sound?.Invoke("cardPlace");
            if (end != Source && Slots[Source].Count > 0 && Slots[Source][^1] < 0)
            {
                Flipping = Source;
                Slots[Flipping][^1] *= -1;
                Flip = 0;
            }
            Source = Destination = -1;
            Returning = false;
            Point(Cursor);
        }
    }
}