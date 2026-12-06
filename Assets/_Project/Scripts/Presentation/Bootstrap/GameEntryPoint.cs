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
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureAppShellExists()
        {
            if (Object.FindAnyObjectByType<CampaignServiceHost>() != null)
            {
                return;
            }

            var rootGo = new GameObject("CSManager_AppRoot");
            rootGo.SetActive(false);
            Object.DontDestroyOnLoad(rootGo);

            CampaignServiceHost host = rootGo.AddComponent<CampaignServiceHost>();
            host.InitializeIfNeeded();

            UIDocument uiDoc = rootGo.AddComponent<UIDocument>();
            PanelSettings panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1920, 1080);
            panelSettings.match = 0.5f;
            uiDoc.panelSettings = panelSettings;

            VisualTreeAsset uxml = Resources.Load<VisualTreeAsset>("UI/MainShell");
            if (uxml != null)
            {
                uiDoc.visualTreeAsset = uxml;
            }

            MainShellController controller = rootGo.AddComponent<MainShellController>();
            rootGo.SetActive(true);

            StyleSheet theme = Resources.Load<StyleSheet>("UI/DarkTheme");
            if (theme != null && uiDoc.rootVisualElement != null && !uiDoc.rootVisualElement.styleSheets.Contains(theme))
            {
                uiDoc.rootVisualElement.styleSheets.Add(theme);
            }

            controller.Initialize(host);
        }
    }
}
