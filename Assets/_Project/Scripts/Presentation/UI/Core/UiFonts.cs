using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Loads and caches modern SDF font definitions (Inter, Exo 2, JetBrains Mono) from Resources/Fonts.
    /// </summary>
    public static class UiFonts
    {
        private static readonly Dictionary<string, FontAsset> FontAssetCache = new Dictionary<string, FontAsset>();
        private static bool _initialized;

        public static FontAsset BodyRegular { get; private set; }
        public static FontAsset BodyMedium { get; private set; }
        public static FontAsset BodySemiBold { get; private set; }
        public static FontAsset BodyBold { get; private set; }
        public static FontAsset DisplaySemiBold { get; private set; }
        public static FontAsset DisplayBold { get; private set; }
        public static FontAsset MonoRegular { get; private set; }
        public static FontAsset MonoBold { get; private set; }

        public static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;

            BodyRegular = LoadFontAsset("Fonts/Inter-Regular");
            BodyMedium = LoadFontAsset("Fonts/Inter-Medium") ?? BodyRegular;
            BodySemiBold = LoadFontAsset("Fonts/Inter-SemiBold") ?? BodyRegular;
            BodyBold = LoadFontAsset("Fonts/Inter-Bold") ?? BodySemiBold;

            DisplaySemiBold = LoadFontAsset("Fonts/Exo2-SemiBold") ?? BodySemiBold;
            DisplayBold = LoadFontAsset("Fonts/Exo2-Bold") ?? BodyBold;

            MonoRegular = LoadFontAsset("Fonts/JetBrainsMono-Regular") ?? BodyRegular;
            MonoBold = LoadFontAsset("Fonts/JetBrainsMono-Bold") ?? MonoRegular;
        }

        public static void ApplyRootDefaults(VisualElement root)
        {
            if (root == null) return;
            EnsureInitialized();
            if (BodyRegular != null)
            {
                root.style.unityFontDefinition = new StyleFontDefinition(BodyRegular);
            }
        }

        public static void ApplyDisplay(VisualElement element, bool bold = true)
        {
            if (element == null) return;
            EnsureInitialized();
            FontAsset fa = bold ? DisplayBold : DisplaySemiBold;
            if (fa != null)
            {
                element.style.unityFontDefinition = new StyleFontDefinition(fa);
            }
        }

        public static void ApplyMono(VisualElement element, bool bold = false)
        {
            if (element == null) return;
            EnsureInitialized();
            FontAsset fa = bold ? MonoBold : MonoRegular;
            if (fa != null)
            {
                element.style.unityFontDefinition = new StyleFontDefinition(fa);
            }
        }

        public static void ApplyBodyBold(VisualElement element)
        {
            if (element == null) return;
            EnsureInitialized();
            if (BodyBold != null)
            {
                element.style.unityFontDefinition = new StyleFontDefinition(BodyBold);
            }
        }

        public static void ApplyBodySemiBold(VisualElement element)
        {
            if (element == null) return;
            EnsureInitialized();
            if (BodySemiBold != null)
            {
                element.style.unityFontDefinition = new StyleFontDefinition(BodySemiBold);
            }
        }

        private static FontAsset LoadFontAsset(string resourcePath)
        {
            if (FontAssetCache.TryGetValue(resourcePath, out FontAsset cached))
            {
                return cached;
            }

            Font ttf = Resources.Load<Font>(resourcePath);
            if (ttf == null)
            {
                return null;
            }

            FontAsset fa = FontAsset.CreateFontAsset(
                ttf,
                64,
                6,
                GlyphRenderMode.SDFAA_HINTED,
                2048,
                2048,
                AtlasPopulationMode.Dynamic,
                true);
            if (fa == null)
            {
                fa = FontAsset.CreateFontAsset(ttf);
            }
            if (fa != null)
            {
                fa.name = ttf.name + "_SDF";
            }
            FontAssetCache[resourcePath] = fa;
            return fa;
        }
    }
}
