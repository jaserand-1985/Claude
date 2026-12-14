using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace WackyTown.Tools
{
    // Makes the menus' TextMesh Pro font assets from the web game's fonts in Assets/Resources/Fonts: Luckiest Guy for headings and
    // Fredoka for everything else, and a headline material (an ink outline and a soft drop shadow) for the headings. They are saved in
    // Resources, so UiKit finds them at run time and a build keeps them with their shader. Anything already made is left as it is.
    // Run Wacky Town > Make the menu fonts; Wacky Town > Set up the game build runs it too.
    public static class MenuFontSetup
    {
        public const string Folder = "Assets/Resources/Fonts";
        public const string DisplayAssetPath = Folder + "/LuckiestGuy SDF.asset";
        public const string BodyAssetPath = Folder + "/Fredoka SDF.asset";
        public const string HeadlinePath = Folder + "/LuckiestGuy SDF Headline.mat";

        // the characters the menus use, put in the atlas now so the first frame of a menu draws without adding glyphs
        const string Characters = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~’…–—×";

        [MenuItem("Wacky Town/Make the menu fonts")]
        public static void Make()
        {
            TMP_FontAsset display = EnsureFont(Folder + "/LuckiestGuy-Regular.ttf", DisplayAssetPath);
            EnsureFont(Folder + "/Fredoka-SemiBold.ttf", BodyAssetPath);
            if (display != null) EnsureHeadline(display);
        }

        // True if both font assets and the headline material are there.
        public static bool Made()
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DisplayAssetPath) != null &&
                   AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(BodyAssetPath) != null &&
                   AssetDatabase.LoadAssetAtPath<Material>(HeadlinePath) != null;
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

        // The headings' material: the display font's, with an ink outline and a soft shadow below and to the right.
        static void EnsureHeadline(TMP_FontAsset display)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(HeadlinePath) != null) return;
            var headline = new Material(display.material) { name = Path.GetFileNameWithoutExtension(HeadlinePath) };
            headline.EnableKeyword("OUTLINE_ON");
            headline.SetFloat("_OutlineWidth", 0.14f);
            headline.SetColor("_OutlineColor", new Color(0.165f, 0.176f, 0.263f, 1f));
            headline.EnableKeyword("UNDERLAY_ON");
            headline.SetColor("_UnderlayColor", new Color(0.1f, 0.08f, 0.18f, 0.55f));
            headline.SetFloat("_UnderlayOffsetX", 0.45f);
            headline.SetFloat("_UnderlayOffsetY", -0.65f);
            headline.SetFloat("_UnderlayDilate", 0.15f);
            headline.SetFloat("_UnderlaySoftness", 0.25f);
            AssetDatabase.CreateAsset(headline, HeadlinePath);
            AssetDatabase.SaveAssetIfDirty(headline);
            Debug.Log("Menu fonts: made " + HeadlinePath + ".");
        }
    }
}
