using System;
using DungeonMaster.Core.Hex;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonMaster.Game.Unity.Map
{
    /// <summary>
    /// Прозрачный слой UI Toolkit на весь экран под HUD: принимает указатель над 3D-доской.
    /// Тап ЛКМ — клик по гексу, перетаскивание — панорамирование камеры, ПКМ и колесо — поворот карточки.
    /// Перевод точки панели в гекс делает <see cref="Pick"/> (задаёт сцена: луч камеры → доска).
    /// </summary>
    public sealed class MapInputElement : VisualElement
    {
        private readonly MapViewModel model;
        private readonly PointerGesture gesture = new PointerGesture();
        private int capturedPointer = -1;

        public MapInputElement(MapViewModel model)
        {
            this.model = model ?? throw new ArgumentNullException(nameof(model));
            name = "map-input";
            AddToClassList("map-input");
            pickingMode = PickingMode.Position;
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerCaptureOutEvent>(_ => EndDrag());
            RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (!gesture.IsDragging)
                {
                    model.Hover = null;
                }
            });
            RegisterCallback<WheelEvent>(OnWheel);
        }

        /// <summary>Точка панели → гекс под ней; null — указатель не над доской.</summary>
        public Func<Vector2, HexCoord?> Pick { get; set; }

        /// <summary>Перетаскивание: предыдущая и текущая точки панели.</summary>
        public event Action<Vector2, Vector2> Dragged;

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button == 1)
            {
                model.SimulateClick(Pick?.Invoke(evt.position) ?? default, 1);
                evt.StopPropagation();
                return;
            }

            if (evt.button != 0)
            {
                return;
            }

            gesture.Press(evt.position);
            capturedPointer = evt.pointerId;
            this.CapturePointer(evt.pointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (gesture.Move(evt.position, out var from))
            {
                model.Hover = null;
                Dragged?.Invoke(from, evt.position);
                return;
            }

            if (!gesture.IsPressed)
            {
                model.Hover = Pick?.Invoke(evt.position);
            }
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.button != 0 || !gesture.IsPressed)
            {
                return;
            }

            var tap = gesture.Release();
            ReleaseCapture();
            if (tap)
            {
                var coord = Pick?.Invoke(evt.position);
                if (coord.HasValue)
                {
                    model.SimulateClick(coord.Value);
                }
            }

            model.Hover = Pick?.Invoke(evt.position);
            evt.StopPropagation();
        }

        private void OnWheel(WheelEvent evt)
        {
            model.SimulateWheel(evt.delta.y);
            evt.StopPropagation();
        }

        private void EndDrag()
        {
            gesture.Cancel();
            capturedPointer = -1;
        }

        private void ReleaseCapture()
        {
            if (capturedPointer >= 0 && this.HasPointerCapture(capturedPointer))
            {
                this.ReleasePointer(capturedPointer);
            }

            capturedPointer = -1;
        }
    }
}
