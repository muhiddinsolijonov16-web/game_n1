using System.Collections.Generic;
using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Boshqaruv: o'z qal'angiz yaqinidan bosib, qo'shni hududga sudrab qo'yib yuborsangiz, askarlar yuboriladi.
    /// Sudrab o'z qal'angizning o'ziga qo'yib yuborsangiz (yoki shunchaki bossangiz), askar qal'a joniga aylanadi.
    /// Kirish IMGUI hodisalaridan (OnGUI) olinadi: sichqoncha va sensorli ekranda bir xil ishlaydi hamda
    /// Input System sozlamasiga bog'liq emas. GameSession.OnGUI ichidan Handle(Event.current) chaqiriladi.
    /// </summary>
    public sealed class DragController
    {
        private readonly Camera camera;
        private readonly IReadOnlyList<Vector2> anchors;
        private readonly float pickRadius;
        private readonly float dropRadius;
        private readonly float pathCurvature;
        private readonly System.Func<int, bool> canStartFrom;
        private readonly System.Func<int, int, bool> isValidTarget;
        private readonly System.Action<int, int> send;
        private readonly System.Action<int> tap;
        private readonly DragArrow arrow;
        private readonly Color freeColor;
        private readonly Color validColor;
        private readonly Color invalidColor;

        private int dragFrom = -1;

        public DragController(
            Camera worldCamera,
            IReadOnlyList<Vector2> castleAnchors,
            float startRadius,
            float endRadius,
            float curvature,
            System.Func<int, bool> canStart,
            System.Func<int, int, bool> validTarget,
            System.Action<int, int> sendAction,
            System.Action<int> tapAction,
            DragArrow dragArrow,
            Color freeArrowColor,
            Color validArrowColor,
            Color invalidArrowColor)
        {
            camera = worldCamera;
            anchors = castleAnchors;
            pickRadius = Mathf.Max(0.1f, startRadius);
            dropRadius = Mathf.Max(0.1f, endRadius);
            pathCurvature = curvature;
            canStartFrom = canStart;
            isValidTarget = validTarget;
            send = sendAction;
            tap = tapAction;
            arrow = dragArrow;
            freeColor = freeArrowColor;
            validColor = validArrowColor;
            invalidColor = invalidArrowColor;
        }

        public bool IsDragging
        {
            get { return dragFrom >= 0; }
        }

        /// <summary>IMGUI hodisasini qayta ishlaydi (bosish, sudrash, qo'yib yuborish).</summary>
        public void Handle(Event e)
        {
            if (e == null || camera == null || anchors == null || anchors.Count == 0)
            {
                return;
            }

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button != 0)
                    {
                        return;
                    }

                    OnPress(ToWorld(e.mousePosition));
                    if (IsDragging)
                    {
                        e.Use();
                    }

                    break;

                case EventType.MouseDrag:
                    if (IsDragging)
                    {
                        OnDrag(ToWorld(e.mousePosition));
                        e.Use();
                    }

                    break;

                case EventType.MouseUp:
                    if (IsDragging)
                    {
                        OnRelease(ToWorld(e.mousePosition));
                        e.Use();
                    }

                    break;
            }
        }

        /// <summary>Sudrashni bekor qiladi (o'yin tugaganda yoki obyekt o'chganda).</summary>
        public void Cancel()
        {
            dragFrom = -1;
            if (arrow != null)
            {
                arrow.Hide();
            }
        }

        // ------------------------------------------------------------ helpers

        private void OnPress(Vector2 world)
        {
            int start = Nearest(world, pickRadius);
            if (start < 0)
            {
                return;
            }

            if (canStartFrom != null && !canStartFrom(start))
            {
                return;
            }

            dragFrom = start;
            UpdateArrow(world);
        }

        private void OnDrag(Vector2 world)
        {
            UpdateArrow(world);
        }

        private void OnRelease(Vector2 world)
        {
            int from = dragFrom;
            int target = Nearest(world, dropRadius);

            dragFrom = -1;
            if (arrow != null)
            {
                arrow.Hide();
            }

            if (from < 0)
            {
                return;
            }

            // o'z qal'angizning ustiga qo'yib yuborildi (yoki shunchaki bosildi): qal'ani kuchaytirish
            if (target == from)
            {
                if (tap != null)
                {
                    tap(from);
                }

                return;
            }

            if (target < 0)
            {
                return;
            }

            if (isValidTarget != null && !isValidTarget(from, target))
            {
                return;
            }

            if (send != null)
            {
                send(from, target);
            }
        }

        private void UpdateArrow(Vector2 world)
        {
            if (arrow == null || dragFrom < 0 || dragFrom >= anchors.Count)
            {
                return;
            }

            Vector2 start = anchors[dragFrom];
            int hover = Nearest(world, dropRadius);

            if (hover >= 0 && hover != dragFrom)
            {
                bool valid = isValidTarget == null || isValidTarget(dragFrom, hover);
                arrow.Show(start, anchors[hover], valid ? validColor : invalidColor, pathCurvature);
            }
            else if (hover == dragFrom)
            {
                // o'z qal'asi ustida: strelka ko'rsatilmaydi (qo'yib yuborilsa, qal'a kuchayadi)
                arrow.Hide();
            }
            else
            {
                arrow.Show(start, world, freeColor, 0f);
            }
        }

        /// <summary>radius ichidagi eng yaqin qal'a raqami, yo'q bo'lsa -1.</summary>
        private int Nearest(Vector2 world, float radius)
        {
            int best = -1;
            float bestSqr = radius * radius;
            for (int i = 0; i < anchors.Count; i++)
            {
                float sqr = (anchors[i] - world).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>IMGUI nuqtasini (yuqoridan pastga) dunyo koordinatasiga o'giradi.</summary>
        private Vector2 ToWorld(Vector2 guiPosition)
        {
            // kamera qiya: ekrandagi nuqtadan nur chiqarib, yer tekisligi (z = 0) bilan kesishtiramiz
            Ray ray = camera.ScreenPointToRay(new Vector3(guiPosition.x, Screen.height - guiPosition.y, 0f));
            Vector3 world = ray.GetPoint(-ray.origin.z / ray.direction.z);
            return new Vector2(world.x, world.y);
        }
    }
}