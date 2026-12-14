using System;
using System.Collections.Generic;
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

        // A canvas over the scene, scaled to the reference screen; raycast lets its buttons be clicked. With expand, the whole 1920 by 1080
        // reference screen is always in view, and a screen of another shape (16:10, ultrawide, a phone) adds room round it instead of
        // cutting it.
        public static GameObject MakeCanvas(string name, int sortingOrder, bool raycast, bool expand = false)
        {
            GameObject root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            if (expand) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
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
            if (BodyFont != null) text.font = BodyFont;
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

        // A stitched button in the middle of the parent: a rounded felt plate with a shadow under it and a stitched edge, and a label,
        // which runs onClick when it is clicked. The plate is the button's Image, so its colour can be set as before. The label shrinks
        // to fit inside the stitches.
        // The corners' radius is given, or (below 0) is three tenths of the height, up to 34; half the height makes a pill.
        public static Button MakeButton(Transform parent, string name, Vector2 position, Vector2 size, Color colour, Color labelColour,
                                        string label, int fontSize, Action onClick, float radius = -1f)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Vector2 middle = new Vector2(0.5f, 0.5f);
            Place((RectTransform)go.transform, middle, middle, position, size);
            Image plate = go.GetComponent<Image>();
            if (radius < 0f) radius = Mathf.Min(size.y * 0.3f, 34f);
            radius = Mathf.Min(radius, Mathf.Min(size.x, size.y) * 0.5f);
            Round(plate, radius);
            plate.color = colour;
            AddFeltShadow(go, 7f, 0.35f);
            Image stitch = AddStitches(go.transform, new Color(labelColour.r, labelColour.g, labelColour.b, 0.5f), 8f, radius);
            Button button = go.GetComponent<Button>();
            button.targetGraphic = plate;
            // The plate's colour is set in code (the tabs, the swatches, the chosen car), and Unity's colour tint would replace it after a tap or
            // a hover, so the tint is off; PlushButtonFeel shows the hover, the press and the focus instead.
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => { if (ButtonSound != null) ButtonSound(); if (onClick != null) onClick(); });
            TMPro.TextMeshProUGUI text = MakeText(go.transform, name + " label", middle, Vector2.zero, new Vector2(size.x - 28f, size.y - 14f),
                                                  fontSize, TMPro.TextAlignmentOptions.Center, labelColour);
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Max(10f, fontSize * 0.6f);
            text.text = label;
            go.AddComponent<PlushButtonFeel>().Stitch = stitch;
            return button;
        }

        // ---- the felt look: rounded plates, stitched edges and soft shadows, and the web game's fonts

        // A card: a panel with a rounded plate, a soft shadow under it and a stitched edge inside it, for a menu's main panel.
        public static Image MakeCard(Transform parent, string name, Color colour, Vector2 anchor, Vector2 position, Vector2 size, Color stitches,
                                     float radius = 44f, float inset = 16f)
        {
            Image card = MakePanel(parent, name, colour, anchor, position, size);
            radius = Mathf.Min(radius, Mathf.Min(size.x, size.y) * 0.5f);
            Round(card, radius);
            AddFeltShadow(card.gameObject, 12f, 0.3f);
            AddStitches(card.transform, stitches, inset, radius);
            return card;
        }

        // Gives an Image the rounded plate, with corners of the given radius in reference pixels (a pill when it is half the height).
        // Corners over 34 pixels take the big plate, so a round badge or a large card stays crisp on a 1440p or 4K screen.
        public static void Round(Image image, float radius)
        {
            bool big = radius > 34f;
            image.sprite = big ? BigPlateSprite : PlateSprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = ((big ? BigPlateRadius : PlateRadius) + 1f) / Mathf.Max(radius, 1f);
        }

        // A heading in the web game's display font, with the headline material's outline and shadow; it shrinks to fit its box.
        // Without the font assets (Wacky Town > Make the menu fonts) it keeps the default font.
        public static TMPro.TextMeshProUGUI Headline(TMPro.TextMeshProUGUI text)
        {
            UseDisplayFont(text);
            text.enableAutoSizing = true;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = text.fontSize * 0.5f;
            return text;
        }

        // The display font with the headline's outline and shadow, without shrinking to fit: for numbers that change every frame (the HUD's).
        public static TMPro.TextMeshProUGUI UseDisplayFont(TMPro.TextMeshProUGUI text)
        {
            if (DisplayFont != null) text.font = DisplayFont;
            if (HeadlineMaterial != null) text.fontSharedMaterial = HeadlineMaterial;
            return text;
        }

        // The body font with a thin ink outline and a soft shadow, for text over the town (the HUD's), which has no plate behind it.
        public static TMPro.TextMeshProUGUI UseOutlinedBody(TMPro.TextMeshProUGUI text)
        {
            if (BodyFont != null) text.font = BodyFont;
            if (BodyOutlineMaterial != null) text.fontSharedMaterial = BodyOutlineMaterial;
            return text;
        }

        static void AddFeltShadow(GameObject go, float depth, float alpha)
        {
            Shadow shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.06f, 0.14f, alpha);
            shadow.effectDistance = new Vector2(0f, -depth);
        }

        // A stitched edge inside the parent, inset by the given reference pixels: dashes along the sides and solid round the corners, which
        // follow the corners of a plate of the given radius.
        static Image AddStitches(Transform parent, Color colour, float inset, float plateRadius)
        {
            GameObject go = new GameObject("Stitches", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            Image image = go.AddComponent<Image>();
            image.sprite = StitchSprite(Mathf.Max(plateRadius - inset, 4f));
            image.type = Image.Type.Tiled;   // the sides repeat, so each dash keeps its length on any size of button
            image.fillCenter = false;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        const int PlateSize = 64, PlateRadius = 30;
        const int BigPlateSize = 256, BigPlateRadius = 126;
        const int IconSize = 128;

        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Sprite plateSprite;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Sprite bigPlateSprite;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Sprite fadeSprite;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Dictionary<int, Sprite> stitchSprites;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Dictionary<string, Sprite> iconSprites;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static bool fontsLoaded;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static TMPro.TMP_FontAsset displayFont;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static TMPro.TMP_FontAsset bodyFont;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Material headlineMaterial;
        [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup] static Material bodyOutlineMaterial;

        // the web game's fonts, made by Wacky Town > Make the menu fonts; null until they are made
        public static TMPro.TMP_FontAsset DisplayFont { get { LoadFonts(); return displayFont; } }
        public static TMPro.TMP_FontAsset BodyFont { get { LoadFonts(); return bodyFont; } }
        public static Material HeadlineMaterial { get { LoadFonts(); return headlineMaterial; } }
        public static Material BodyOutlineMaterial { get { LoadFonts(); return bodyOutlineMaterial; } }

        static void LoadFonts()
        {
            if (fontsLoaded) return;
            fontsLoaded = true;
            displayFont = Resources.Load<TMPro.TMP_FontAsset>("Fonts/LuckiestGuy SDF");
            bodyFont = Resources.Load<TMPro.TMP_FontAsset>("Fonts/Fredoka SDF");
            headlineMaterial = Resources.Load<Material>("Fonts/LuckiestGuy SDF Headline");
            bodyOutlineMaterial = Resources.Load<Material>("Fonts/Fredoka SDF Outline");
        }

        // a white rounded square, nine-sliced, for plates and cards
        public static Sprite PlateSprite
        {
            get
            {
                if (plateSprite == null) plateSprite = MakeSprite("Felt plate", PlateSize, PlateSize, FeltShapes.Plate(PlateSize, PlateRadius), PlateRadius + 1f, false);
                return plateSprite;
            }
        }

        // the same plate at four times the size, with mipmaps, for the larger corners: it is only ever drawn smaller than it is
        public static Sprite BigPlateSprite
        {
            get
            {
                if (bigPlateSprite == null)
                    bigPlateSprite = MakeSprite("Felt plate (big)", BigPlateSize, BigPlateSize, FeltShapes.Plate(BigPlateSize, BigPlateRadius), BigPlateRadius + 1f, true);
                return bigPlateSprite;
            }
        }

        // A white stitched outline whose corners have the given radius (to the whole pixel), made once for each radius: its sides tile.
        public static Sprite StitchSprite(float radius)
        {
            int key = Mathf.RoundToInt(radius);
            if (stitchSprites == null) stitchSprites = new Dictionary<int, Sprite>();
            Sprite sprite;
            if (stitchSprites.TryGetValue(key, out sprite) && sprite != null) return sprite;
            int size = FeltShapes.StitchSize(key);
            sprite = MakeSprite("Stitches " + key, size, size, FeltShapes.Stitch(key), FeltShapes.StitchBorder(key), false);
            stitchSprites[key] = sprite;
            return sprite;
        }

        // a white fade, full at the bottom and gone at the top, stretched over a shade
        public static Sprite FadeSprite
        {
            get
            {
                if (fadeSprite == null) fadeSprite = MakeSprite("Fade", 1, 128, FeltShapes.Fade(128), 0f, false);
                return fadeSprite;
            }
        }

        // A white icon by its name (FeltShapes.IconNames), made once; null for a name it does not know.
        public static Sprite IconSprite(string name)
        {
            if (iconSprites == null) iconSprites = new Dictionary<string, Sprite>();
            Sprite sprite;
            if (iconSprites.TryGetValue(name, out sprite) && sprite != null) return sprite;
            byte[] alpha = FeltShapes.Icon(name, IconSize);
            if (alpha == null) return null;
            sprite = MakeSprite("Icon " + name, IconSize, IconSize, alpha, 0f, true);
            iconSprites[name] = sprite;
            return sprite;
        }

        // A white sprite from an alpha mask. Icons have mipmaps, as they are drawn smaller than they are made; plates, stitches and fades are
        // drawn at about their own size.
        static Sprite MakeSprite(string name, int width, int height, byte[] alpha, float border, bool mipmaps)
        {
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, alpha[i]);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipmaps)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(mipmaps, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                                          new Vector4(border, border, border, border));
            sprite.name = name;
            return sprite;
        }

        // ---- pieces for laying out the menus

        // An empty rectangle to hold pieces that move together (MenuMotion), placed by its anchor, pivot, position and size.
        public static RectTransform MakeHolder(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            Place(rect, anchor, pivot, position, size);
            return rect;
        }

        // A group that fills the screen's safe area (clear of a phone's notch and rounded corners), for a screen's buttons and cards.
        public static GameObject MakeSafeGroup(Transform parent, string name)
        {
            GameObject go = MakeGroup(parent, name);
            go.AddComponent<SafeAreaFit>();
            return go;
        }

        // A shade that fills the width of the parent and fades out away from its edge: along the bottom (below) or the top.
        public static Image MakeFade(Transform parent, string name, bool below, float height, Color colour)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, below ? 0f : 1f);
            rect.anchorMax = new Vector2(1f, below ? 0f : 1f);
            // pivoted on its middle, so that turning the top one over (full at the top) keeps it where it is
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, below ? height * 0.5f : -height * 0.5f);
            rect.sizeDelta = new Vector2(0f, height);
            if (!below) rect.localScale = new Vector3(1f, -1f, 1f);
            Image image = go.AddComponent<Image>();
            image.sprite = FadeSprite;
            image.type = Image.Type.Simple;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        // An icon (FeltShapes.IconNames) in the colour given, kept square.
        public static Image MakeIcon(Transform parent, string name, string icon, Vector2 position, Vector2 size, Color colour)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Vector2 middle = new Vector2(0.5f, 0.5f);
            Place((RectTransform)go.transform, middle, middle, position, size);
            Image image = go.AddComponent<Image>();
            image.sprite = IconSprite(icon);
            image.preserveAspect = true;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        // A button with an icon: the icon alone in the middle, or at the left with the label beside it.
        public static Button MakeIconButton(Transform parent, string name, string icon, Vector2 position, Vector2 size, Color colour,
                                            Color labelColour, string label, int fontSize, Action onClick, float radius = -1f)
        {
            Button button = MakeButton(parent, name, position, size, colour, labelColour, label, fontSize, onClick, radius);
            float iconSize = Mathf.Min(size.y * 0.5f, 56f);
            if (string.IsNullOrEmpty(label))
            {
                MakeIcon(button.transform, name + " icon", icon, Vector2.zero, new Vector2(iconSize, iconSize), labelColour);
                return button;
            }
            float left = -size.x * 0.5f + 26f;
            MakeIcon(button.transform, name + " icon", icon, new Vector2(left + iconSize * 0.5f, 0f), new Vector2(iconSize, iconSize), labelColour);
            TMPro.TextMeshProUGUI text = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            float textLeft = left + iconSize + 10f, textRight = size.x * 0.5f - 22f;
            text.rectTransform.anchoredPosition = new Vector2((textLeft + textRight) * 0.5f, 0f);
            text.rectTransform.sizeDelta = new Vector2(textRight - textLeft, size.y - 14f);
            return button;
        }

        // Makes a piece come in when its screen shows: from the offset given, after the delay, growing from the scale given, and fading in.
        public static MenuMotion Motion(GameObject go, Vector2 from, float delay, float duration = 0.5f, float fromScale = 1f)
        {
            MenuMotion motion = go.AddComponent<MenuMotion>();
            motion.From = from;
            motion.Delay = delay;
            motion.Duration = duration;
            motion.FromScale = fromScale;
            return motion;
        }
    }
}
