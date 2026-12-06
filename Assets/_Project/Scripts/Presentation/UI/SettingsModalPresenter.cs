using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Renders and manages the full Settings dialog (Display, Graphics, UI Scale, Audio, Tooltips, Simulation).
    /// </summary>
    public sealed class SettingsModalPresenter
    {
        private readonly UiOverlayService _overlay;
        private readonly Action _onToggleLanguage;

        private int _activeTab;

        public SettingsModalPresenter(UiOverlayService overlay, Action onToggleLanguage)
        {
            _overlay = overlay;
            _onToggleLanguage = onToggleLanguage;
        }

        public void Open()
        {
            GameSettingsData working = GameSettingsService.Current.Clone();
            _overlay.ShowRichModal(
                Loc.Get("set.title"),
                Loc.Get("set.subtitle"),
                body => BuildModalBody(body, working),
                width: 620f,
                showCancelButton: false);
        }

        private void BuildModalBody(VisualElement body, GameSettingsData working)
        {
            body.Clear();

            // Tab bar
            var tabBar = new VisualElement();
            tabBar.AddToClassList("csm-seg-group");
            tabBar.AddToClassList("csm-gap-md");

            var btnTabDisplay = new Button { text = Loc.Get("set.tab_display") };
            var btnTabUi = new Button { text = Loc.Get("set.tab_ui") };
            var btnTabSim = new Button { text = Loc.Get("set.tab_sim") };

            btnTabDisplay.AddToClassList("csm-seg-btn");
            btnTabDisplay.AddToClassList("csm-grow");
            btnTabUi.AddToClassList("csm-seg-btn");
            btnTabUi.AddToClassList("csm-grow");
            btnTabSim.AddToClassList("csm-seg-btn");
            btnTabSim.AddToClassList("csm-grow");
            btnTabSim.style.marginRight = 0;

            tabBar.Add(btnTabDisplay);
            tabBar.Add(btnTabUi);
            tabBar.Add(btnTabSim);
            body.Add(tabBar);

            var contentHost = new VisualElement();
            contentHost.AddToClassList("csm-well");
            contentHost.AddToClassList("csm-gap-md");
            contentHost.style.minHeight = 260;
            body.Add(contentHost);

            void RenderTab()
            {
                contentHost.Clear();
                SetSeg(btnTabDisplay, _activeTab == 0);
                SetSeg(btnTabUi, _activeTab == 1);
                SetSeg(btnTabSim, _activeTab == 2);

                if (_activeTab == 0) BuildDisplayTab(contentHost, working);
                else if (_activeTab == 1) BuildUiAudioTab(contentHost, working, body);
                else BuildSimulationTab(contentHost, working);
            }

            btnTabDisplay.clicked += () => { _activeTab = 0; RenderTab(); };
            btnTabUi.clicked += () => { _activeTab = 1; RenderTab(); };
            btnTabSim.clicked += () => { _activeTab = 2; RenderTab(); };

            RenderTab();

            // Footer buttons
            var footer = new VisualElement();
            footer.AddToClassList("csm-row");
            footer.AddToClassList("csm-space-between");

            var btnReset = new Button(() =>
            {
                GameSettingsService.ResetToDefaults();
                working = GameSettingsService.Current.Clone();
                RenderTab();
                _overlay.ShowToast(Loc.Get("set.reset_done"), ToastKind.Info);
            }) { text = Loc.Get("set.reset") };
            btnReset.AddToClassList("csm-button");
            btnReset.AddToClassList("csm-button--ghost");

            var rightBtns = new VisualElement();
            rightBtns.AddToClassList("csm-row");

            var btnCancel = new Button(() => _overlay.CloseModal()) { text = Loc.Get("common.cancel") };
            btnCancel.AddToClassList("csm-button");

            var btnApply = new Button(() =>
            {
                GameSettingsService.SaveAndApply(working, applyScreenMode: true);
                _overlay.CloseModal();
                _overlay.ShowToast(Loc.Get("set.saved"), ToastKind.Success);
            }) { text = Loc.Get("common.apply") };
            btnApply.AddToClassList("csm-button");
            btnApply.AddToClassList("csm-button--primary");
            btnApply.style.marginRight = 0;

            rightBtns.Add(btnCancel);
            rightBtns.Add(btnApply);

            footer.Add(btnReset);
            footer.Add(rightBtns);
            body.Add(footer);
        }

        private static void BuildDisplayTab(VisualElement host, GameSettingsData working)
        {
            var modeChoices = new List<string>
            {
                Loc.Get("set.screen_borderless"),
                Loc.Get("set.screen_fullscreen"),
                Loc.Get("set.screen_windowed")
            };
            var dropScreen = new DropdownField(Loc.Get("set.screen_mode"), modeChoices, Mathf.Clamp(working.FullScreenModeIndex, 0, 2));
            dropScreen.AddToClassList("csm-input");
            dropScreen.RegisterValueChangedCallback(evt => working.FullScreenModeIndex = modeChoices.IndexOf(evt.newValue));
            host.Add(dropScreen);

            IReadOnlyList<(int Width, int Height, string Label)> resolutions = GameSettingsService.GetAvailableResolutions();
            var resLabels = new List<string>();
            int currentResIdx = 0;
            for (int i = 0; i < resolutions.Count; i++)
            {
                resLabels.Add(resolutions[i].Label);
                if (resolutions[i].Width == working.ResolutionWidth && resolutions[i].Height == working.ResolutionHeight)
                {
                    currentResIdx = i;
                }
            }
            var dropRes = new DropdownField(Loc.Get("set.resolution"), resLabels, currentResIdx);
            dropRes.AddToClassList("csm-input");
            dropRes.RegisterValueChangedCallback(_ =>
            {
                int idx = Mathf.Clamp(dropRes.index, 0, resolutions.Count - 1);
                working.ResolutionWidth = resolutions[idx].Width;
                working.ResolutionHeight = resolutions[idx].Height;
            });
            host.Add(dropRes);

            int[] scaleValues = { 0, 85, 95, 100, 115, 130 };
            var scaleLabels = new List<string> { Loc.Get("set.scale_auto"), "85%", "95%", "100%", "115%", "130%" };
            int scaleIdx = 0;
            for (int i = 0; i < scaleValues.Length; i++)
            {
                if (scaleValues[i] == working.UiScalePercent) { scaleIdx = i; break; }
            }
            var dropScale = new DropdownField(Loc.Get("set.ui_scale"), scaleLabels, scaleIdx);
            dropScale.AddToClassList("csm-input");
            dropScale.RegisterValueChangedCallback(_ =>
            {
                working.UiScalePercent = scaleValues[Mathf.Clamp(dropScale.index, 0, scaleValues.Length - 1)];
                GameSettingsService.SaveAndApply(working, applyScreenMode: false);
            });
            host.Add(dropScale);

            int[] fpsValues = { 30, 60, 120, 144, 0 };
            var fpsLabels = new List<string> { "30 FPS", "60 FPS", "120 FPS", "144 FPS", Loc.Get("set.fps_unlimited") };
            int fpsIdx = 1;
            for (int i = 0; i < fpsValues.Length; i++)
            {
                if (fpsValues[i] == working.TargetFps) { fpsIdx = i; break; }
            }
            var dropFps = new DropdownField(Loc.Get("set.target_fps"), fpsLabels, fpsIdx);
            dropFps.AddToClassList("csm-input");
            dropFps.RegisterValueChangedCallback(_ => working.TargetFps = fpsValues[Mathf.Clamp(dropFps.index, 0, fpsValues.Length - 1)]);
            host.Add(dropFps);

            int[] msaaValues = { 0, 2, 4 };
            var msaaLabels = new List<string> { Loc.Get("set.off"), "2x MSAA", "4x MSAA" };
            int msaaIdx = working.MsaaLevel == 4 ? 2 : (working.MsaaLevel == 2 ? 1 : 0);
            var dropMsaa = new DropdownField(Loc.Get("set.msaa"), msaaLabels, msaaIdx);
            dropMsaa.AddToClassList("csm-input");
            dropMsaa.RegisterValueChangedCallback(_ => working.MsaaLevel = msaaValues[Mathf.Clamp(dropMsaa.index, 0, msaaValues.Length - 1)]);
            host.Add(dropMsaa);

            var toggleVsync = new Toggle(Loc.Get("set.vsync")) { value = working.VSyncCount > 0 };
            toggleVsync.AddToClassList("csm-input");
            toggleVsync.RegisterValueChangedCallback(evt => working.VSyncCount = evt.newValue ? 1 : 0);
            host.Add(toggleVsync);
        }

        private void BuildUiAudioTab(VisualElement host, GameSettingsData working, VisualElement fullBody)
        {
            var langRow = new VisualElement();
            langRow.AddToClassList("csm-row");
            langRow.AddToClassList("csm-space-between");
            langRow.AddToClassList("csm-gap-sm");

            var langLbl = new Label(Loc.Get("set.language"));
            langLbl.AddToClassList("csm-label-primary");

            var btnLang = new Button(() =>
            {
                _onToggleLanguage?.Invoke();
                BuildModalBody(fullBody, working);
            })
            {
                text = Loc.CurrentLanguage == GameLanguage.Ru ? "Русский (RU)" : "English (EN)"
            };
            btnLang.AddToClassList("csm-button");
            btnLang.AddToClassList("csm-button--ct");
            btnLang.style.marginRight = 0;

            langRow.Add(langLbl);
            langRow.Add(btnLang);
            host.Add(langRow);

            var toggleTooltips = new Toggle(Loc.Get("set.tooltips")) { value = working.TooltipsEnabled };
            toggleTooltips.AddToClassList("csm-input");
            toggleTooltips.RegisterValueChangedCallback(evt => working.TooltipsEnabled = evt.newValue);
            host.Add(toggleTooltips);

            int[] delayValues = { 0, 180, 400 };
            var delayLabels = new List<string> { Loc.Get("set.delay_instant"), Loc.Get("set.delay_short"), Loc.Get("set.delay_normal") };
            int delayIdx = working.TooltipDelayMs <= 40 ? 0 : (working.TooltipDelayMs <= 260 ? 1 : 2);
            var dropDelay = new DropdownField(Loc.Get("set.tooltip_delay"), delayLabels, delayIdx);
            dropDelay.AddToClassList("csm-input");
            dropDelay.RegisterValueChangedCallback(_ => working.TooltipDelayMs = delayValues[Mathf.Clamp(dropDelay.index, 0, delayValues.Length - 1)]);
            host.Add(dropDelay);

            var toggleSfx = new Toggle(Loc.Get("set.sfx_enabled")) { value = working.SfxEnabled };
            toggleSfx.AddToClassList("csm-input");
            toggleSfx.RegisterValueChangedCallback(evt =>
            {
                working.SfxEnabled = evt.newValue;
                GameSettingsService.SaveAndApply(working, applyScreenMode: false);
            });
            host.Add(toggleSfx);

            var sliderVol = new SliderInt(Loc.Get("set.sfx_volume"), 0, 100)
            {
                value = Mathf.RoundToInt(working.SfxVolume * 100f)
            };
            sliderVol.AddToClassList("csm-input");
            sliderVol.RegisterValueChangedCallback(evt =>
            {
                working.SfxVolume = evt.newValue / 100f;
                GameSettingsService.SaveAndApply(working, applyScreenMode: false);
            });
            host.Add(sliderVol);

            var toggleConfirm = new Toggle(Loc.Get("set.confirm_dialogs")) { value = working.ConfirmDialogsEnabled };
            toggleConfirm.AddToClassList("csm-input");
            toggleConfirm.RegisterValueChangedCallback(evt => working.ConfirmDialogsEnabled = evt.newValue);
            host.Add(toggleConfirm);
        }

        private static void BuildSimulationTab(VisualElement host, GameSettingsData working)
        {
            var autoChoices = new List<string>
            {
                Loc.Get("set.autosave_smart"),
                Loc.Get("set.autosave_daily"),
                Loc.Get("set.autosave_off")
            };
            var dropAuto = new DropdownField(Loc.Get("set.autosave"), autoChoices, Mathf.Clamp(working.AutoSaveMode, 0, 2));
            dropAuto.AddToClassList("csm-input");
            dropAuto.RegisterValueChangedCallback(_ => working.AutoSaveMode = Mathf.Clamp(dropAuto.index, 0, 2));
            host.Add(dropAuto);

            int[] speedValues = { 1, 2, 4 };
            var speedLabels = new List<string> { "1x (Real-time)", "2x", "4x" };
            int spdIdx = working.DefaultViewerSpeed == 4 ? 2 : (working.DefaultViewerSpeed == 2 ? 1 : 0);
            var dropSpeed = new DropdownField(Loc.Get("set.viewer_speed"), speedLabels, spdIdx);
            dropSpeed.AddToClassList("csm-input");
            dropSpeed.RegisterValueChangedCallback(_ => working.DefaultViewerSpeed = speedValues[Mathf.Clamp(dropSpeed.index, 0, speedValues.Length - 1)]);
            host.Add(dropSpeed);

            var hint = new Label(Loc.Get("set.hotkeys_hint"));
            hint.AddToClassList("csm-label-muted");
            hint.AddToClassList("csm-text-wrap");
            hint.style.marginTop = 12;
            host.Add(hint);
        }

        private static void SetSeg(Button btn, bool active)
        {
            if (active) btn.AddToClassList("csm-seg-btn--active");
            else btn.RemoveFromClassList("csm-seg-btn--active");
        }
    }
}
