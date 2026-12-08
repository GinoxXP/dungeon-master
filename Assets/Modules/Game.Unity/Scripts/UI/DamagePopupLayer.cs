using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.UI
{
    /// <summary>
    /// Слой всплывающих чисел урона (в духе Genshin Impact): число «выпрыгивает» над пешкой босса или героя,
    /// разлетается в сторону, поднимается и гаснет. Анимация — на планировщике UI Toolkit, без DOTween.
    /// </summary>
    public sealed class DamagePopupLayer : VisualElement
    {
        public const string PopupClass = "damage-popup";
        public const string HeroPopupClass = "damage-popup--hero";
        public const float Duration = 0.9f;

        private const float PeakScale = 1.6f;
        private const float PopShare = 0.15f;
        private const float SettleShare = 0.3f;
        private const float FadeStart = 0.55f;
        private const float RisePixels = 60f;
        private const float ScatterPixels = 36f;
        private const float ScatterLift = 14f;

        private readonly List<Popup> popups = new List<Popup>();
        private readonly System.Random random = new System.Random();
        private IVisualElementScheduledItem ticker;
        private float nextSide = 1f;

        public DamagePopupLayer()
        {
            AddToClassList("damage-popup-layer");
            pickingMode = PickingMode.Ignore;
        }

        /// <summary>
        /// Точка панели над головой пешки: аргумент — id героя или null для босса. Результат null — центр слоя.
        /// </summary>
        public Func<int?, Vector2?> Anchor { get; set; }

        /// <summary>Числа, которые сейчас на экране.</summary>
        public int ActiveCount => popups.Count;

        /// <summary>Выбросить число урона над пешкой: <paramref name="heroId"/> — герой, null — босс.</summary>
        public Label Spawn(int damage, int? heroId = null)
        {
            var label = new Label(damage.ToString()) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(PopupClass);
            label.EnableInClassList(HeroPopupClass, heroId.HasValue);
            // Числа разлетаются поочерёдно влево и вправо, чтобы удары подряд не слипались.
            nextSide = -nextSide;
            var side = nextSide;
            var popup = new Popup
            {
                Label = label,
                HeroId = heroId,
                Scatter = new Vector2(side * (0.4f + 0.6f * (float)random.NextDouble()) * ScatterPixels,
                    -(float)random.NextDouble() * ScatterLift),
                StartTime = Now,
            };
            popups.Add(popup);
            Add(label);
            Place(popup, 0f);

            ticker ??= schedule.Execute(Tick).Every(16);
            ticker.Resume();
            return label;
        }

        /// <summary>Убрать все числа (например, при «Пропустить» или рестарте).</summary>
        public void ClearPopups()
        {
            foreach (var popup in popups)
            {
                popup.Label.RemoveFromHierarchy();
            }

            popups.Clear();
            ticker?.Pause();
        }

        /// <summary>
        /// Кривая анимации по нормированному времени t ∈ [0, 1]: масштаб (резкий «выпрыг» до 1,6× и оседание),
        /// доля разлёта в сторону, подъём в пикселях и непрозрачность.
        /// </summary>
        public static (float scale, float scatter, float rise, float opacity) Evaluate(float t)
        {
            t = Mathf.Clamp01(t);
            float scale;
            if (t < PopShare)
            {
                scale = Mathf.Lerp(0.4f, PeakScale, EaseOut(t / PopShare));
            }
            else if (t < SettleShare)
            {
                scale = Mathf.Lerp(PeakScale, 1f, EaseOut((t - PopShare) / (SettleShare - PopShare)));
            }
            else
            {
                scale = 1f;
            }

            var scatter = EaseOut(Mathf.Min(1f, t / SettleShare));
            var rise = EaseOut(t) * RisePixels;
            var opacity = t < FadeStart ? 1f : 1f - (t - FadeStart) / (1f - FadeStart);
            return (scale, scatter, rise, Mathf.Clamp01(opacity));
        }

        private static float EaseOut(float x) => 1f - (1f - x) * (1f - x);

        private static float Now => Time.realtimeSinceStartup;

        private void Tick()
        {
            for (var i = popups.Count - 1; i >= 0; i--)
            {
                var popup = popups[i];
                var t = (Now - popup.StartTime) / Duration;
                if (t >= 1f)
                {
                    popup.Label.RemoveFromHierarchy();
                    popups.RemoveAt(i);
                    continue;
                }

                Place(popup, t);
            }

            if (popups.Count == 0)
            {
                ticker.Pause();
            }
        }

        private void Place(Popup popup, float t)
        {
            Vector2 anchor;
            if (Anchor == null)
            {
                anchor = new Vector2(layout.width / 2f, layout.height / 2f);
            }
            else
            {
                // Пешка ещё не появилась на доске (или ушла за камеру) — число ждёт невидимым.
                var point = Anchor(popup.HeroId);
                if (!point.HasValue)
                {
                    popup.Label.style.opacity = 0f;
                    return;
                }

                anchor = point.Value;
            }

            if (float.IsNaN(anchor.x) || float.IsNaN(anchor.y))
            {
                anchor = Vector2.zero;
            }

            var (scale, scatter, rise, opacity) = Evaluate(t);
            var label = popup.Label;
            label.style.left = anchor.x + popup.Scatter.x * scatter;
            label.style.top = anchor.y + popup.Scatter.y * scatter - rise;
            label.style.scale = new Scale(new Vector3(scale, scale, 1f));
            label.style.opacity = opacity;
        }

        private sealed class Popup
        {
            public Label Label;
            public int? HeroId;
            public Vector2 Scatter;
            public float StartTime;
        }
    }
}
