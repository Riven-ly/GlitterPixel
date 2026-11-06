using System;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    /// <summary>RoyalSmash RecoveredCashHud's settlement fountain and cubic wallet pull, without wallet ownership.</summary>
    public sealed class GlitterMoneyFlight : MonoBehaviour
    {
        public RectTransform flightLayer;
        public Image[] flyIcons = Array.Empty<Image>();
        public Sprite moneySprite;
        [Range(1, 32)] public int iconCount = 12;
        [Min(1f)] public float iconSize = 70f;
        [Min(.01f)] public float emissionInterval = .035f;
        [Min(.1f)] public float fountainDuration = .46f;
        [Min(1f)] public float fountainSpeed = 560f;
        [Min(0f)] public float fountainGravity = 980f;
        [Min(.1f)] public float flightDuration = .64f;
        [Header("Color reward scatter")]
        public bool scatterBeforeFlight;
        [Min(.01f)] public float scatterDuration = .20f;
        [Min(0f)] public float scatterStayDuration = .12f;
        [Min(.1f)] public float scatterFlightDuration = .50f;
        public Vector2 scatterDistance = new Vector2(70f, 135f);
        public bool Running { get; private set; }
        public int ActiveFlights { get; private set; }
        public int TotalArrived { get; private set; }
        public event Action<int> Arrived;
        public event Action Finished;
        public event Action<string, float> SoundRequested;
        sealed class Flight
        {
            public Image Image;
            public Color Color;
            public Quaternion BaseRotation;
            public Vector2 Start;
            public Vector3 Velocity, PullStart, PullControl, EndControlOffset, ScatterControl;
            public int Amount;
            public float Elapsed, EmitDelay, FountainDuration, Gravity, Duration, Scale, Rotation, Spin;
            public bool Active, Scatter;
            public float ScatterDuration, PullSide;
        }
        Flight[] flights;
        Vector2 screenTo, sourceLocal;
        float unit = 1, nextSoundTime, scatterAngle;
        int generation;

        void Awake() => Initialize();
        void Initialize()
        {
            if (flights != null) return;
            flights = new Flight[flyIcons.Length];
            for (int i = 0; i < flights.Length; i++)
            {
                var image = flyIcons[i];
                flights[i] = new Flight { Image = image, Color = image ? image.color : Color.white, BaseRotation = image ? image.rectTransform.localRotation : Quaternion.identity };
                if (!image) continue;
                if (moneySprite) image.sprite = moneySprite;
                image.type = Image.Type.Simple; image.preserveAspect = true; image.raycastTarget = false;
                image.gameObject.SetActive(false);
            }
        }
        Vector2 Local(Vector2 screen)
        {
            GlitterUICoordinates.ScreenPointToLocalPointInRectangle(flightLayer, screen, out var local);
            return local;
        }
        Vector2 Target() => Local(screenTo);
        public void Play(int amount, Vector2 fromScreen, Vector2 toScreen)
        {
            Initialize(); Stop();
            if (amount <= 0) { Finished?.Invoke(); return; }
            if (!flightLayer) throw new InvalidOperationException("MoneyFlight requires a local flight layer.");
            int usable = 0; foreach (var flight in flights) if (flight.Image) usable++;
            int requested = scatterBeforeFlight ? 3 : Mathf.Clamp(iconCount, 4, 32);
            int count = Math.Min(Math.Min(requested, usable), amount);
            if (count == 0) throw new InvalidOperationException("MoneyFlight requires authored money images.");
            screenTo = toScreen; sourceLocal = Local(fromScreen);
            unit = Mathf.Max(.0001f, Mathf.Min(flightLayer.rect.width / 1080f, flightLayer.rect.height / 1920f));
            if (scatterBeforeFlight) scatterAngle = UnityEngine.Random.Range(0f, 360f);
            int part = amount / count, remainder = amount % count, index = 0;
            foreach (var flight in flights)
            {
                if (!flight.Image || index == count) continue;
                Begin(flight, index, part + (index < remainder ? 1 : 0)); index++;
            }
            ActiveFlights = count; Running = true;
        }
        void Begin(Flight flight, int index, int amount)
        {
            flight.Start = sourceLocal; flight.Amount = amount; flight.Elapsed = 0; flight.Active = true;
            flight.EmitDelay = index * Mathf.Max(.01f, emissionInterval);
            flight.FountainDuration = Mathf.Max(.1f, fountainDuration) + index % 3 * .04f;
            flight.Gravity = Mathf.Max(0, fountainGravity) * unit;
            flight.Duration = Mathf.Max(.1f, flightDuration) + index % 3 * .035f;
            flight.Scale = .9f + index % 4 * .09f;
            float side = index % 2 == 0 ? -1f : 1f;
            flight.Rotation = side * (8f + index % 4 * 5f); flight.Spin = side * (55f + index % 3 * 18f);
            float angle = (18f + (index / 2 * 29 + index % 2 * 11) % 33) * Mathf.Deg2Rad;
            float azimuth = (22f + index * 137.50776f) * Mathf.Deg2Rad;
            float speed = Mathf.Max(1, fountainSpeed) * unit * (.86f + index % 6 * .055f);
            flight.Velocity = new Vector3(Mathf.Cos(azimuth) * Mathf.Sin(angle), Mathf.Sin(azimuth) * Mathf.Sin(angle), -Mathf.Cos(angle)) * speed;
            float time = flight.FountainDuration;
            flight.PullStart = (Vector3)flight.Start + flight.Velocity * time + Vector3.forward * (flight.Gravity * time * time * .5f);
            Vector3 exitVelocity = flight.Velocity + Vector3.forward * flight.Gravity * time;
            flight.PullControl = flight.PullStart + exitVelocity * (flight.Duration / 3f);
            flight.Scatter = scatterBeforeFlight;
            if (flight.Scatter)
            {
                float stagger = Mathf.Max(.01f, emissionInterval);
                flight.EmitDelay = index * stagger; flight.Gravity = 0; flight.Spin = 0;
                flight.ScatterDuration = Mathf.Max(.01f, scatterDuration);
                flight.FountainDuration = flight.ScatterDuration + Mathf.Max(0, scatterStayDuration) + index * stagger;
                flight.Duration = Mathf.Max(.1f, scatterFlightDuration);
                flight.Scale = .96f + index * .045f;
                flight.PullSide = (index - 1) * UnityEngine.Random.Range(.8f, 1.15f);
                float scatter = (scatterAngle + index * 120f + UnityEngine.Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
                float distance = UnityEngine.Random.Range(Mathf.Max(0, Mathf.Min(scatterDistance.x, scatterDistance.y)), Mathf.Max(0, Mathf.Max(scatterDistance.x, scatterDistance.y))) * unit;
                flight.PullStart = (Vector3)flight.Start + new Vector3(Mathf.Cos(scatter), Mathf.Sin(scatter), 0) * distance;
                var bounds = flightLayer.rect;
                float inset = iconSize * unit * .6f;
                flight.PullStart.x = Mathf.Clamp(flight.PullStart.x, bounds.xMin + inset, bounds.xMax - inset);
                flight.PullStart.y = Mathf.Clamp(flight.PullStart.y, bounds.yMin + inset, bounds.yMax - inset);
                flight.ScatterControl = Vector3.Lerp(flight.Start, flight.PullStart, .5f) + Vector3.up * (32f * unit);
                flight.Rotation = UnityEngine.Random.Range(-14f, 14f);
            }
            SetEndControl(flight);
            var rect = flight.Image.rectTransform;
            rect.anchoredPosition3D = flight.Start; rect.sizeDelta = Vector2.one * (iconSize * unit);
            rect.localRotation = flight.BaseRotation; rect.localScale = Vector3.one;
            flight.Image.color = flight.Color; flight.Image.gameObject.SetActive(false);
        }
        void SetEndControl(Flight flight)
        {
            Vector3 toTarget = (Vector3)Target() - flight.PullStart;
            if (flight.Scatter)
            {
                Vector3 direction = toTarget.normalized;
                Vector3 normal = new Vector3(-direction.y, direction.x, 0);
                flight.PullControl = flight.PullStart + toTarget * .15f + Vector3.up * (40f * unit)
                    + normal * (flight.PullSide * 65f * unit);
                flight.EndControlOffset = -direction * Mathf.Min(140f * unit, toTarget.magnitude * .22f)
                    + normal * (flight.PullSide * 20f * unit);
                return;
            }
            float arrivalSpeed = Mathf.Min(1200f * unit, toTarget.magnitude * 1.4f);
            flight.EndControlOffset = -toTarget.normalized * (arrivalSpeed * flight.Duration / 3f);
        }
        public void UpdateDestination(Vector2 screen)
        {
            screenTo = screen;
            if (flights != null) foreach (var flight in flights) if (flight.Active) SetEndControl(flight);
        }
        public void UpdateAnchors(Vector2 from, Vector2 to)
        {
            if (!flightLayer) return;
            var newSource = Local(from); Vector3 delta = newSource - sourceLocal; sourceLocal = newSource; screenTo = to;
            if (flights == null) return;
            foreach (var flight in flights)
            {
                if (!flight.Active) continue;
                flight.Start += (Vector2)delta; flight.PullStart += delta; flight.PullControl += delta;
                if (flight.Scatter) flight.ScatterControl += delta;
                SetEndControl(flight);
            }
        }
        bool Animate(Flight flight, Vector2 end)
        {
            float age = flight.Elapsed - flight.EmitDelay;
            if (age < 0) return false;
            if (!flight.Image.gameObject.activeSelf) flight.Image.gameObject.SetActive(true);
            var rect = flight.Image.rectTransform; Color color = flight.Color;
            if (flight.Scatter) return AnimateScatter(flight, age, end);
            if (age < flight.FountainDuration)
            {
                Vector3 position = (Vector3)flight.Start + flight.Velocity * age + Vector3.forward * (flight.Gravity * age * age * .5f);
                rect.anchoredPosition3D = position;
                float t = Mathf.Clamp01(age / .12f) - 1f, pop = 1f + 2.70158f * t * t * t + 1.70158f * t * t;
                rect.localScale = Vector3.one * (Mathf.LerpUnclamped(.2f, flight.Scale, pop) * DepthScale(position.z));
                rect.localRotation = flight.BaseRotation * Quaternion.Euler(0, 0, flight.Rotation + flight.Spin * age);
                color.a *= Mathf.Clamp01(age / .06f); flight.Image.color = color; return false;
            }
            float progress = Mathf.Clamp01((age - flight.FountainDuration) / flight.Duration), inverse = 1 - progress;
            Vector3 target = end;
            Vector3 positionPull = inverse * inverse * inverse * flight.PullStart + 3f * inverse * inverse * progress * flight.PullControl +
                3f * inverse * progress * progress * (target + flight.EndControlOffset) + progress * progress * progress * target;
            rect.anchoredPosition3D = positionPull;
            rect.localScale = Vector3.one * (Mathf.Lerp(flight.Scale, .28f, progress * progress) * DepthScale(positionPull.z));
            float rotation = flight.Rotation + flight.Spin * flight.FountainDuration;
            rect.localRotation = flight.BaseRotation * Quaternion.Euler(0, 0, rotation * inverse);
            color.a *= 1 - Mathf.InverseLerp(.86f, 1, progress); flight.Image.color = color;
            return progress >= 1;
        }
        bool AnimateScatter(Flight flight, float age, Vector2 end)
        {
            var rect = flight.Image.rectTransform;
            Color color = flight.Color;
            if (age < flight.FountainDuration)
            {
                float scatter = Mathf.Clamp01(age / flight.ScatterDuration);
                float ease = 1 - Mathf.Pow(1 - scatter, 3), inverse = 1 - ease;
                rect.anchoredPosition3D = inverse * inverse * (Vector3)flight.Start
                    + 2 * inverse * ease * flight.ScatterControl + ease * ease * flight.PullStart;
                float popTime = Mathf.Clamp01(age / .15f) - 1;
                float pop = 1 + 2.70158f * popTime * popTime * popTime + 1.70158f * popTime * popTime;
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(.45f, flight.Scale, pop);
                float tilt = Mathf.Sin(scatter * Mathf.PI);
                rect.localRotation = flight.BaseRotation * Quaternion.Euler(tilt * 6f, tilt * 12f, flight.Rotation * ease);
                color.a *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .045f));
                flight.Image.color = color;
                return false;
            }
            float progress = Mathf.Clamp01((age - flight.FountainDuration) / flight.Duration);
            float travel = Mathf.Lerp(progress, progress * progress, .45f), remaining = 1 - travel;
            Vector3 target = end;
            rect.anchoredPosition3D = remaining * remaining * remaining * flight.PullStart
                + 3 * remaining * remaining * travel * flight.PullControl
                + 3 * remaining * travel * travel * (target + flight.EndControlOffset)
                + travel * travel * travel * target;
            rect.localScale = Vector3.one * Mathf.Lerp(flight.Scale, .20f, progress * progress);
            float bank = Mathf.Sin(travel * Mathf.PI) * flight.PullSide * 8f;
            rect.localRotation = flight.BaseRotation * Quaternion.Euler(0, bank, flight.Rotation * remaining + bank);
            color.a *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.94f, 1, progress));
            flight.Image.color = color;
            return progress >= 1;
        }
        float DepthScale(float z) => 1 + Mathf.Clamp(-z / unit * .0035f, 0, .65f);
        void Update() { if (Running) Tick(Mathf.Min(Time.unscaledDeltaTime, .1f)); }
        public void Tick(float delta)
        {
            if (!Running) return;
            int current = generation; bool landed = false; var target = Target();
            foreach (var flight in flights)
            {
                if (!flight.Active) continue;
                flight.Elapsed += Mathf.Max(0, delta);
                if (!Animate(flight, target)) continue;
                flight.Active = false; flight.Image.gameObject.SetActive(false); ActiveFlights--; TotalArrived += flight.Amount; landed = true;
                Arrived?.Invoke(flight.Amount);
                if (current != generation || !Running) return;
            }
            if (landed && Time.unscaledTime >= nextSoundTime)
            {
                nextSoundTime = Time.unscaledTime + .08f; SoundRequested?.Invoke("assets/audio/sfx/GetMoney", .7f);
                if (current != generation || !Running) return;
            }
            if (ActiveFlights == 0) { Running = false; Finished?.Invoke(); }
        }
        public void Stop()
        {
            generation++; Running = false; ActiveFlights = TotalArrived = 0;
            if (flights == null) return;
            foreach (var flight in flights)
            {
                flight.Active = false;
                if (!flight.Image) continue;
                flight.Image.gameObject.SetActive(false); flight.Image.color = flight.Color;
                flight.Image.rectTransform.localScale = Vector3.one; flight.Image.rectTransform.localRotation = flight.BaseRotation;
            }
        }
        void OnDisable() => Stop();
    }
}
