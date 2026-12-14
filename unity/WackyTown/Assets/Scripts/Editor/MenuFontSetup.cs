using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace WackyTown.Tools
{
    // Makes the menus' TextMesh Pro font assets from the web game's fonts in Assets/Resources/Fonts: Luckiest Guy for headings and
    // Fredoka for everything else, and outlined materials (an ink outline and a soft drop shadow) for the headings and the HUD. They are saved in
    // Resources, so UiKit finds them at run time and a build keeps them with their shader. Anything already made is left as it is.
    // Run Wacky Town > Make the menu fonts; Wacky Town > Set up the game build runs it too.
    public static class MenuFontSetup
    {
        public const string Folder = "Assets/Resources/Fonts";
        public const string DisplayAssetPath = Folder + "/LuckiestGuy SDF.asset";
        public const string BodyAssetPath = Folder + "/Fredoka SDF.asset";
        public const string HeadlinePath = Folder + "/LuckiestGuy SDF Headline.mat";
        public const string BodyOutlinePath = Folder + "/Fredoka SDF Outline.mat";

        // the characters the menus use, put in the atlas now so the first frame of a menu draws without adding glyphs
        const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~’…–—×";

        [MenuItem("Wacky Town/Make the menu fonts")]
        public static void Make()
        {
            TMP_FontAsset display = EnsureFont(Folder + "/LuckiestGuy-Regular.ttf", DisplayAssetPath);
            TMP_FontAsset body = EnsureFont(Folder + "/Fredoka-SemiBold.ttf", BodyAssetPath);
            if (display != null) EnsureShadowed(display, HeadlinePath, 0.14f);
            if (body != null) EnsureShadowed(body, BodyOutlinePath, 0.1f);
        }

        // True if both font assets and both outlined materials are there.
        public static bool Made()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayAssetPath) != null &&
                   AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyAssetPath) != null &&
                   AssetDatabase.LoadAssetAtPath<Material>(HeadlinePath) != null &&
                   AssetDatabase.LoadAssetAtPath<Material>(BodyOutlinePath) != null;
        }

        static TMP_FontAsset EnsureFont(string fontPath, string assetPath)
        {
            TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset != null) return asset;
            Font font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (font == null)
            {
                Debug.LogError("Menu fonts: " + fontPath + " is missing, so the menus keep the default font.");
                return null;
            }
            // 72-point glyphs with 8 pixels of padding: room for the headline's outline and shadow, and every character above fits on
            // one 1024 by 1024 atlas
            asset = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(asset, assetPath);
            // the material and the atlas are sub-assets of the font asset, so they are saved with it
            asset.material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            asset.atlasTexture.name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            asset.TryAddCharacters(Characters);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log("Menu fonts: made " + assetPath + ".");
            return asset;
        }

        // A font's material with an ink outline of the given width and a soft shadow below and to the right: the headings' (the display
        // font's), and the HUD's text over the town (the body font's). Both use the same two keywords, so a build keeps one variant for them.
        static void EnsureShadowed(TMP_FontAsset font, string path, float outline)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var made = new Material(font.material) { name = Path.GetFileNameWithoutExtension(path) };
            made.EnableKeyword("OUTLINE_ON");
            made.SetFloat("_OutlineWidth", outline);
            made.SetColor("_OutlineColor", new Color(0.165f, 0.176f, 0.263f, 1f));
            made.EnableKeyword("UNDERLAY_ON");
            made.SetColor("_UnderlayColor", new Color(0.1f, 0.08f, 0.18f, 0.55f));
            made.SetFloat("_UnderlayOffsetX", 0.45f);
            made.SetFloat("_UnderlayOffsetY", -0.65f);
            made.SetFloat("_UnderlayDilate", 0.15f);
            made.SetFloat("_UnderlaySoftness", 0.25f);
            AssetDatabase.CreateAsset(made, path);
            AssetDatabase.SaveAssetIfDirty(made);
            Debug.Log("Menu fonts: made " + path + ".");
        }
    }
}
