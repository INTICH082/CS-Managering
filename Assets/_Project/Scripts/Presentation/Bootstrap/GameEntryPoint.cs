using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Presentation.UI;
using CSManager.UnityAdapters;

namespace CSManager.Presentation.Bootstrap
{
    /// <summary>
    /// Ensures the application shell boots automatically when entering Play Mode in any scene,
    /// unless a dedicated CampaignServiceHost is already configured in the scene.
    /// </summary>
    public static class GameEntryPoint
    {
        private static readonly string[] StyleResourcePaths =
        {
            "UI/Styles/Tokens",
            "UI/Styles/Controls",
            "UI/Styles/Layout",
            "UI/Styles/Widgets"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureAppShellExists()
        {
            if (Object.FindAnyObjectByType<CampaignServiceHost>() != null)
            {
                return;
            }

            GameSettingsService.EnsureLoaded();

            var rootGo = new GameObject("CSManager_AppRoot");
            rootGo.SetActive(false);
            Object.DontDestroyOnLoad(rootGo);

            CampaignServiceHost host = rootGo.AddComponent<CampaignServiceHost>();
            host.InitializeIfNeeded();

            UiAudioService.EnsureInitialized(rootGo);

            UIDocument uiDoc = rootGo.AddComponent<UIDocument>();
            PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            panelSettings.scale = GameSettingsService.ComputeEffectivePanelScale();
            panelSettings.referenceDpi = 96f;
            panelSettings.fallbackDpi = 96f;
            panelSettings.clearColor = true;
            panelSettings.colorClearValue = new Color(0.03137f, 0.04314f, 0.06275f, 1f);

            ThemeStyleSheet tss = Resources.Load<ThemeStyleSheet>("UI/GameTheme");
            if (tss != null)
            {
                panelSettings.themeStyleSheet = tss;
            }
            uiDoc.panelSettings = panelSettings;

            VisualTreeAsset uxml = Resources.Load<VisualTreeAsset>("UI/MainShell");
            if (uxml != null)
            {
                uiDoc.visualTreeAsset = uxml;
            }

            MainShellController controller = rootGo.AddComponent<MainShellController>();
            rootGo.SetActive(true);

            GameSettingsService.BindPanelSettings(panelSettings);
            GameSettingsService.ApplyToRuntime(applyScreenMode: true);

            if (uiDoc.rootVisualElement != null)
            {
                UiFonts.ApplyRootDefaults(uiDoc.rootVisualElement);
                for (int i = 0; i < StyleResourcePaths.Length; i++)
                {
                    StyleSheet sheet = Resources.Load<StyleSheet>(StyleResourcePaths[i]);
                    if (sheet != null && !uiDoc.rootVisualElement.styleSheets.Contains(sheet))
                    {
                        uiDoc.rootVisualElement.styleSheets.Add(sheet);
                    }
                }
                UiAudioService.BindGlobalUiFeedback(uiDoc.rootVisualElement);
            }

            controller.Initialize(host);
        }
    }
}
