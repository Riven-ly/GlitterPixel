using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterMoneyFlightData
    {
        public string ReceiptId;
        public int Amount;
        public Vector2 ScreenFrom, ScreenTo;
    }

    public sealed class GlitterMoneyFlightPanel : GlitterUIPanel
    {
        public GlitterMoneyFlight view;
        public event Action<string, int> Arrived;
        public event Action<string> Finished, Cancelled;
        public event Action<string, float> SoundRequested;
        string receiptId;
        bool connected;

        void Awake() => Connect();
        void Connect()
        {
            if (connected) return;
            if (!view) throw new InvalidOperationException("MoneyFlight requires its local flight view.");
            view.Arrived += OnArrived; view.Finished += OnFinished; view.SoundRequested += OnSound;
            connected = true;
        }
        public override void Refresh(object data = null)
        {
            Connect();
            GlitterMoneyFlightData request;
            if (data is GlitterMoneyFlightData money) request = money;
            else if (data is GlitterGoldFlightData legacy)
                request = new GlitterMoneyFlightData { ReceiptId = legacy.ReceiptId, Amount = legacy.Amount, ScreenFrom = legacy.ScreenFrom, ScreenTo = legacy.ScreenTo };
            else throw new ArgumentException("MoneyFlight requires a value-only flight request.", nameof(data));
            receiptId = request.ReceiptId;
            view.Play(request.Amount, request.ScreenFrom, request.ScreenTo);
        }
        public void UpdateDestination(Vector2 screen) => view.UpdateDestination(screen);
        public void UpdateAnchors(string id, Vector2 from, Vector2 to) { if (id == receiptId) view.UpdateAnchors(from, to); }
        public void SetAnchors(string id, Vector2 from, Vector2 to) => UpdateAnchors(id, from, to);
        public void Cancel(string id) { if (id != null && id == receiptId) Hide(); }
        void OnArrived(int amount) => Arrived?.Invoke(receiptId, amount);
        void OnFinished() { var id = receiptId; receiptId = null; Finished?.Invoke(id); }
        void OnSound(string path, float volume) => SoundRequested?.Invoke(path, volume);
        protected override void OnDisable()
        {
            if (view) view.Stop();
            var id = receiptId; receiptId = null;
            base.OnDisable();
            if (id != null) Cancelled?.Invoke(id);
        }
        protected override void OnDestroy()
        {
            if (connected && view) { view.Arrived -= OnArrived; view.Finished -= OnFinished; view.SoundRequested -= OnSound; }
            connected = false;
            base.OnDestroy();
        }
    }
}
