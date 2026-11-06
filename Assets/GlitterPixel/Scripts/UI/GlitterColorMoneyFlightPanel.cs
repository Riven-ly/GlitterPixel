using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterColorMoneyFlightData
    {
        public string ReceiptId;
        public int Amount;
        public Vector2 ScreenFrom, ScreenTo;
    }

    /// <summary>Eight independent three-note batches; overflow waits for the next available batch.</summary>
    public sealed class GlitterColorMoneyFlightPanel : GlitterUIPanel
    {
        public const int GroupCount = 8;
        public GlitterMoneyFlight[] views = Array.Empty<GlitterMoneyFlight>();
        public event Action<string, int> Arrived;
        public event Action<string> Finished, Cancelled;
        public event Action<string, float> SoundRequested;
        public int ActiveBatchCount { get; private set; }
        public int PendingBatchCount => pending.Count;
        public bool IsIdle => ActiveBatchCount == 0 && pending.Count == 0;
        sealed class Slot
        {
            public GlitterMoneyFlight View;
            public GlitterColorMoneyFlightData Data;
            public Action<int> Arrival;
            public Action Completion;
        }
        Slot[] slots;
        readonly Queue<GlitterColorMoneyFlightData> pending = new Queue<GlitterColorMoneyFlightData>();
        readonly HashSet<string> accepted = new HashSet<string>();
        bool pumping, cancelling;
        float nextSoundTime;

        void Awake() => Connect();
        void Connect()
        {
            if (slots != null) return;
            if (views == null || views.Length != GroupCount) throw new InvalidOperationException("Color money requires eight authored flight groups.");
            slots = new Slot[GroupCount];
            for (int i = 0; i < slots.Length; i++)
            {
                var view = views[i];
                if (!view || view.flyIcons == null || view.flyIcons.Length != 3 || Array.Exists(view.flyIcons, image => !image))
                    throw new InvalidOperationException("Each color money group requires three authored money images.");
                view.scatterBeforeFlight = true; view.iconCount = 3;
                var slot = new Slot { View = view }; slots[i] = slot;
                slot.Arrival = amount => OnArrived(slot, amount); slot.Completion = () => OnFinished(slot);
                view.Arrived += slot.Arrival; view.Finished += slot.Completion;
            }
        }
        public override void Refresh(object data = null)
        {
            Connect();
            if (data == null) { Pump(); return; }
            if (!(data is GlitterColorMoneyFlightData request)) throw new ArgumentException("Color money requires a batch request.", nameof(data));
            Append(request);
        }
        public bool Append(GlitterColorMoneyFlightData request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (string.IsNullOrEmpty(request.ReceiptId)) throw new ArgumentException("A color reward requires its receipt id.", nameof(request));
            if (cancelling || accepted.Contains(request.ReceiptId)) return false;
            if (!gameObject.activeSelf || !isOpen) { Open(request); return true; }
            Connect(); accepted.Add(request.ReceiptId);
            pending.Enqueue(new GlitterColorMoneyFlightData { ReceiptId = request.ReceiptId, Amount = request.Amount, ScreenFrom = request.ScreenFrom, ScreenTo = request.ScreenTo });
            Pump(); return true;
        }
        void Pump()
        {
            if (pumping || cancelling || !isActiveAndEnabled) return;
            pumping = true;
            try
            {
                while (pending.Count > 0 && isActiveAndEnabled && !cancelling)
                {
                    Slot free = null; foreach (var slot in slots) if (slot.Data == null) { free = slot; break; }
                    if (free == null) break;
                    free.Data = pending.Dequeue(); ActiveBatchCount++;
                    free.View.Play(free.Data.Amount, free.Data.ScreenFrom, free.Data.ScreenTo);
                }
            }
            finally { pumping = false; }
            HideWhenIdle();
        }
        void OnArrived(Slot slot, int amount)
        {
            var data = slot.Data; if (data == null) return;
            OnSound("assets/audio/sfx/GetMoney", .9f);
            Arrived?.Invoke(data.ReceiptId, amount);
        }
        void OnFinished(Slot slot)
        {
            var data = slot.Data; if (data == null) return;
            slot.Data = null; ActiveBatchCount--; accepted.Remove(data.ReceiptId);
            Finished?.Invoke(data.ReceiptId);
            // A completion listener may have synchronously appended another reward or hidden the panel.
            Pump(); HideWhenIdle();
        }
        void HideWhenIdle() { if (!pumping && !cancelling && isActiveAndEnabled && IsIdle) Hide(); }
        void OnSound(string path, float volume)
        {
            if (Time.unscaledTime < nextSoundTime) return;
            nextSoundTime = Time.unscaledTime + .045f; SoundRequested?.Invoke(path, volume);
        }
        public void UpdateDestination(Vector2 screen)
        {
            if (slots != null) foreach (var slot in slots)
            {
                if (slot.Data == null) continue;
                slot.Data.ScreenTo = screen; slot.View.UpdateDestination(screen);
            }
            foreach (var data in pending) data.ScreenTo = screen;
        }
        public void CancelAll() { CancelBatches(); if (isActiveAndEnabled && IsIdle) Hide(); }
        void CancelBatches()
        {
            if (cancelling) return;
            cancelling = true;
            var ids = new List<string>();
            if (slots != null) foreach (var slot in slots)
            {
                if (slot.Data != null) ids.Add(slot.Data.ReceiptId);
                slot.Data = null; if (slot.View) slot.View.Stop();
            }
            while (pending.Count > 0) ids.Add(pending.Dequeue().ReceiptId);
            ActiveBatchCount = 0; accepted.Clear();
            try { foreach (string id in ids) Cancelled?.Invoke(id); }
            finally { cancelling = false; }
        }
        protected override void OnDisable() { CancelBatches(); base.OnDisable(); }
        protected override void OnDestroy()
        {
            CancelBatches();
            if (slots != null) foreach (var slot in slots)
            {
                if (slot == null || !slot.View) continue;
                slot.View.Arrived -= slot.Arrival; slot.View.Finished -= slot.Completion;
            }
            slots = null; base.OnDestroy();
        }
    }
}
