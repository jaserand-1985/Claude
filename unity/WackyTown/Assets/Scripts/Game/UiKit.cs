using System;
using UnityEngine;
using UnityEngine.UI;

namespace WackyTown.Game
{
    // The building blocks of the menus, made in code so that no scene needs changing: a canvas, cream panels, labels and stitched buttons,
    // in the game's colours (index.html's .panel, .btn and .card). Positions are from the centre of the parent, in pixels of the 1920 by
    // 1080 reference screen.
    public static partial class UiKit // partial, as Unity's statics-cleanup docs declare such a class, so its code generator can add to it
    {
        // a colour from a hex string such as "#e84a5f"
        public static Color Hex(string hex)
        {
            int r = Convert.ToInt32(hex.Substring(1, 2), 16), g = Convert.ToInt32(hex.Substring(3, 2), 16), b = Convert.ToInt32(hex.Substring(5, 2), 16);
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }

        // a canvas over the scene, scaled to the reference screen; raycast lets its buttons be clicked
        public static GameObject MakeCanvas(string name, int sortingOrder, bool raycast)
        {
            GameObject root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (raycast) root.AddComponent<GraphicRaycaster>();
            return root;
        }

        // an empty group that fills its parent, for a screen's pieces
        public static GameObject MakeGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return go;
        }

        // Places a rectangle: its anchor (both corners), its pivot, its position from the anchor, and its size.
        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        // A line of text in the middle of the parent (or at the anchor given). Rich text is on, so that <size> and <b> work.
        public static TMPro.TextMeshProUGUI MakeText(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
                                                     int fontSize, TMPro.TextAlignmentOptions alignment, Color colour)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, anchor, anchor, position, size);
            TMPro.TextMeshProUGUI text = go.AddComponent<TMPro.TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = colour;
            text.richText = true;
            text.raycastTarget = false;
            text.text = "";
            return text;
        }

        // A plain panel: a solid colour (an Image with no sprite), in the middle of the parent or at the anchor given.
        public static Image MakePanel(Transform parent, string name, Color colour, Vector2 anchor, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, anchor, anchor, position, size);
            Image image = go.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        // A list that scrolls, in the middle of the parent: a masked viewport (a clear plate, so that it takes the drag and the wheel), and in it a
        // content object that grows with the children laid out in a column. Its children are its buttons; the caller sizes them with LayoutElements.
        public static ScrollRect MakeScroll(Transform parent, string name, Vector2 position, Vector2 size, out RectTransform content)
        {
            GameObject view = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            view.transform.SetParent(parent, false);
            Vector2 middle = new Vector2(0.5f, 0.5f);
            Place((RectTransform)view.transform, middle, middle, position, size);
            Image plate = view.GetComponent<Image>();
            plate.color = new Color(0f, 0f, 0f, 0f);

            GameObject box = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            box.transform.SetParent(view.transform, false);
            content = (RectTransform)box.transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup column = box.GetComponent<VerticalLayoutGroup>();
            column.spacing = 12f;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            ContentSizeFitter fit = box.GetComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = view.GetComponent<ScrollRect>();
            scroll.viewport = (RectTransform)view.transform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return scroll;
        }

        // The click that every button makes (ui.js's sfx.click): the view sets it, once it has the sound.
        // Reset on entering and leaving Play when domain reload is off, so it never keeps a destroyed view's sound; the next view
        // sets it again.
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
        public static Action ButtonSound;

        // A stitched button in the middle of the parent: a coloured plate with a label, which runs onClick when it is clicked.
        public static Button MakeButton(Transform parent, string name, Vector2 position, Vector2 size, Color colour, Color labelColour,
                                        string label, int fontSize, Action onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Vector2 middle = new Vector2(0.5f, 0.5f);
            Place((RectTransform)go.transform, middle, middle, position, size);
            Image plate = go.GetComponent<Image>();
            plate.color = colour;
            Button button = go.GetComponent<Button>();
            button.targetGraphic = plate;
            // The plate's colour is set in code (the tabs, the swatches, the chosen car), and Unity's colour tint would replace it after a tap or
            // a hover, so the tint is off.
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { if (ButtonSound != null) ButtonSound(); if (onClick != null) onClick(); });
            MakeText(go.transform, name + " label", middle, Vector2.zero, size, fontSize, TMPro.TextAlignmentOptions.Center, labelColour).text = label;
            return button;
        }
    }
}
