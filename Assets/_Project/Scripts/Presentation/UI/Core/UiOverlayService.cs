using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Core.Localization;

namespace CSManager.Presentation.UI
{
    public enum ToastKind
    {
        Info = 0,
        Success = 1,
        Danger = 2
    }

    /// <summary>
    /// Manages floating non-intrusive Toasts, Confirm/Rich Modal dialogs, and Rich Delayed Hover Tooltips.
    /// </summary>
    public sealed class UiOverlayService
    {
        private readonly VisualElement _root;
        private readonly VisualElement _toastHost;
        private readonly VisualElement _modalBackdrop;
        private readonly VisualElement _modalDialog;
        private readonly Label _modalTitle;
        private readonly Label _modalMessage;
        private readonly VisualElement _modalCustomBody;
        private readonly VisualElement _modalBtnRow;
        private readonly Button _modalConfirmBtn;
        private readonly Button _modalCancelBtn;

        private readonly VisualElement _tooltipPopup;
        private readonly Label _tooltipTitle;
        private readonly Label _tooltipBody;

        private Action _pendingConfirmAction;
        private Vector2 _lastPointerPos;
        private IVisualElementScheduledItem _activeTooltipTimer;
        private VisualElement _activeTooltipTarget;

        public bool IsModalOpen => _modalBackdrop != null && !_modalBackdrop.ClassListContains("csm-hidden");

        public UiOverlayService(VisualElement root)
        {
            _root = root;

            // Toast Overlay (bottom-right floating stack)
            _toastHost = new VisualElement { pickingMode = PickingMode.Ignore };
            _toastHost.AddToClassList("csm-toast-host");
            _root.Add(_toastHost);

            // Modal Backdrop & Dialog
            _modalBackdrop = new VisualElement();
            _modalBackdrop.AddToClassList("csm-modal-backdrop");
            _modalBackdrop.AddToClassList("csm-hidden");
            _modalBackdrop.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == _modalBackdrop)
                {
                    CloseModal();
                }
            });

            _modalDialog = new VisualElement();
            _modalDialog.AddToClassList("csm-modal-dialog");

            _modalTitle = new Label();
            _modalTitle.AddToClassList("csm-title-md");
            _modalTitle.style.fontSize = 16;
            _modalTitle.style.color = new StyleColor(new Color(0.95f, 0.96f, 0.98f));
            UiFonts.ApplyDisplay(_modalTitle, bold: true);

            _modalMessage = new Label();
            _modalMessage.AddToClassList("csm-label-primary");
            _modalMessage.AddToClassList("csm-text-wrap");
            _modalMessage.style.marginBottom = 14;

            _modalCustomBody = new VisualElement();
            _modalCustomBody.AddToClassList("csm-hidden");
            _modalCustomBody.style.marginBottom = 12;

            _modalBtnRow = new VisualElement();
            _modalBtnRow.AddToClassList("csm-row");
            _modalBtnRow.style.justifyContent = Justify.FlexEnd;

            _modalCancelBtn = new Button(CloseModal) { text = Loc.Get("common.cancel") };
            _modalCancelBtn.AddToClassList("csm-button");

            _modalConfirmBtn = new Button(() =>
            {
                Action cb = _pendingConfirmAction;
                CloseModal();
                cb?.Invoke();
            }) { text = Loc.Get("common.confirm") };
            _modalConfirmBtn.AddToClassList("csm-button");
            _modalConfirmBtn.AddToClassList("csm-button--primary");
            _modalConfirmBtn.style.marginRight = 0;

            _modalBtnRow.Add(_modalCancelBtn);
            _modalBtnRow.Add(_modalConfirmBtn);

            _modalDialog.Add(_modalTitle);
            _modalDialog.Add(_modalMessage);
            _modalDialog.Add(_modalCustomBody);
            _modalDialog.Add(_modalBtnRow);
            _modalBackdrop.Add(_modalDialog);
            _root.Add(_modalBackdrop);

            // Global Rich Tooltip Popup
            _tooltipPopup = new VisualElement { pickingMode = PickingMode.Ignore };
            _tooltipPopup.AddToClassList("csm-tooltip-popup");
            _tooltipPopup.AddToClassList("csm-hidden");

            _tooltipTitle = new Label { pickingMode = PickingMode.Ignore };
            _tooltipTitle.AddToClassList("csm-tooltip-title");
            _tooltipTitle.AddToClassList("csm-hidden");
            UiFonts.ApplyDisplay(_tooltipTitle, bold: true);

            _tooltipBody = new Label { pickingMode = PickingMode.Ignore };
            _tooltipBody.AddToClassList("csm-tooltip-body");

            _tooltipPopup.Add(_tooltipTitle);
            _tooltipPopup.Add(_tooltipBody);
            _tooltipPopup.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                if (!_tooltipPopup.ClassListContains("csm-hidden"))
                {
                    PositionTooltip(_lastPointerPos);
                }
            });
            _root.Add(_tooltipPopup);
        }

        public void ShowToast(string message, ToastKind kind = ToastKind.Info)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            if (kind == ToastKind.Info)
            {
                string lower = message.ToLowerInvariant();
                if (lower.Contains("недостаточно") || lower.Contains("ошибка") || lower.Contains("отклон") ||
                    lower.Contains("нельзя") || lower.Contains("failed") || lower.Contains("insufficient") ||
                    lower.Contains("дефицит") || lower.Contains("критич"))
                {
                    kind = ToastKind.Danger;
                }
                else if (lower.Contains("сохран") || lower.Contains("подпис") || lower.Contains("улучш") ||
                         lower.Contains("побед") || lower.Contains("нанят") || lower.Contains("saved") ||
                         lower.Contains("signed") || lower.Contains("started") || lower.Contains("зарегистрир"))
                {
                    kind = ToastKind.Success;
                }
            }

            if (kind == ToastKind.Danger) UiAudioService.PlayError();
            else if (kind == ToastKind.Success) UiAudioService.PlaySuccess();
            else UiAudioService.PlayNotification();

            while (_toastHost.childCount >= 4)
            {
                _toastHost.RemoveAt(0);
            }

            var toast = new Label(message) { pickingMode = PickingMode.Ignore };
            toast.AddToClassList("csm-toast-card");
            toast.AddToClassList("csm-text-wrap");
            if (kind == ToastKind.Success) toast.AddToClassList("csm-toast-card--success");
            else if (kind == ToastKind.Danger) toast.AddToClassList("csm-toast-card--danger");

            _toastHost.Add(toast);

            toast.schedule.Execute(() =>
            {
                toast.RemoveFromHierarchy();
            }).StartingIn(3800);
        }

        public void ShowConfirm(string title, string message, Action onConfirm, bool isDanger = false, string confirmLabel = null)
        {
            HideTooltip();
            if (!isDanger && !GameSettingsService.Current.ConfirmDialogsEnabled)
            {
                onConfirm?.Invoke();
                return;
            }

            _pendingConfirmAction = onConfirm;
            _modalDialog.style.width = 450;
            _modalTitle.text = title;
            _modalMessage.text = message;
            _modalMessage.RemoveFromClassList("csm-hidden");
            _modalCustomBody.Clear();
            _modalCustomBody.AddToClassList("csm-hidden");

            _modalCancelBtn.text = Loc.Get("common.cancel");
            _modalCancelBtn.RemoveFromClassList("csm-hidden");
            _modalConfirmBtn.text = string.IsNullOrEmpty(confirmLabel) ? Loc.Get("common.confirm") : confirmLabel;
            _modalConfirmBtn.RemoveFromClassList("csm-hidden");
            _modalBtnRow.RemoveFromClassList("csm-hidden");

            _modalDialog.RemoveFromClassList("csm-modal-dialog--danger");
            _modalConfirmBtn.RemoveFromClassList("csm-button--danger");
            _modalConfirmBtn.RemoveFromClassList("csm-button--primary");

            if (isDanger)
            {
                _modalDialog.AddToClassList("csm-modal-dialog--danger");
                _modalConfirmBtn.AddToClassList("csm-button--danger");
            }
            else
            {
                _modalConfirmBtn.AddToClassList("csm-button--primary");
            }

            _modalBackdrop.RemoveFromClassList("csm-hidden");
        }

        public void ShowCustomChoiceModal(string title, string message, IReadOnlyList<(string Label, string Sub, Action OnSelect)> choices)
        {
            HideTooltip();
            _pendingConfirmAction = null;
            _modalDialog.style.width = 480;
            _modalTitle.text = title;
            _modalMessage.text = message;
            _modalMessage.RemoveFromClassList("csm-hidden");

            _modalCustomBody.Clear();
            _modalCustomBody.RemoveFromClassList("csm-hidden");

            for (int i = 0; i < choices.Count; i++)
            {
                (string lbl, string sub, Action onSelect) = choices[i];
                var btn = new Button(() =>
                {
                    CloseModal();
                    onSelect?.Invoke();
                });
                btn.AddToClassList("csm-card");
                btn.AddToClassList("csm-card--interactive");
                btn.style.flexDirection = FlexDirection.Row;
                btn.style.justifyContent = Justify.SpaceBetween;
                btn.style.alignItems = Align.Center;

                var leftLbl = new Label(lbl);
                leftLbl.AddToClassList("csm-label-bold");
                var rightLbl = new Label(sub);
                rightLbl.AddToClassList("csm-label-muted");
                UiFonts.ApplyMono(rightLbl);

                btn.Add(leftLbl);
                btn.Add(rightLbl);
                _modalCustomBody.Add(btn);
            }

            _modalCancelBtn.text = Loc.Get("common.cancel");
            _modalCancelBtn.RemoveFromClassList("csm-hidden");
            _modalConfirmBtn.AddToClassList("csm-hidden");
            _modalBtnRow.RemoveFromClassList("csm-hidden");
            _modalDialog.RemoveFromClassList("csm-modal-dialog--danger");
            _modalBackdrop.RemoveFromClassList("csm-hidden");
        }

        public void ShowRichModal(
            string title,
            string subtitle,
            Action<VisualElement> buildBody,
            float width = 560f,
            bool showCancelButton = true,
            string cancelLabel = null)
        {
            HideTooltip();
            _pendingConfirmAction = null;
            _modalDialog.style.width = width;
            _modalTitle.text = title;

            if (string.IsNullOrEmpty(subtitle))
            {
                _modalMessage.AddToClassList("csm-hidden");
            }
            else
            {
                _modalMessage.text = subtitle;
                _modalMessage.RemoveFromClassList("csm-hidden");
            }

            _modalCustomBody.Clear();
            _modalCustomBody.RemoveFromClassList("csm-hidden");
            buildBody?.Invoke(_modalCustomBody);

            _modalConfirmBtn.AddToClassList("csm-hidden");
            if (showCancelButton)
            {
                _modalCancelBtn.text = string.IsNullOrEmpty(cancelLabel) ? Loc.Get("common.close") : cancelLabel;
                _modalCancelBtn.RemoveFromClassList("csm-hidden");
                _modalBtnRow.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _modalBtnRow.AddToClassList("csm-hidden");
            }

            _modalDialog.RemoveFromClassList("csm-modal-dialog--danger");
            _modalBackdrop.RemoveFromClassList("csm-hidden");
        }

        public void CloseModal()
        {
            _pendingConfirmAction = null;
            _modalBackdrop.AddToClassList("csm-hidden");
            HideTooltip();
        }

        public void BindTooltip(VisualElement target, string keyOrText, bool isLocKey = true, string titleKeyOrText = null)
        {
            if (target == null || string.IsNullOrEmpty(keyOrText)) return;

            target.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (!GameSettingsService.Current.TooltipsEnabled) return;

                CancelTooltipTimer();
                _activeTooltipTarget = target;
                _lastPointerPos = evt.position;

                int delayMs = GameSettingsService.Current.TooltipDelayMs;
                if (delayMs <= 20)
                {
                    DisplayTooltip(keyOrText, isLocKey, titleKeyOrText, _lastPointerPos);
                }
                else
                {
                    _activeTooltipTimer = target.schedule.Execute(() =>
                    {
                        if (_activeTooltipTarget == target && GameSettingsService.Current.TooltipsEnabled)
                        {
                            DisplayTooltip(keyOrText, isLocKey, titleKeyOrText, _lastPointerPos);
                        }
                    }).StartingIn(delayMs);
                }
            });

            target.RegisterCallback<PointerMoveEvent>(evt =>
            {
                _lastPointerPos = evt.position;
                if (_activeTooltipTarget == target && !_tooltipPopup.ClassListContains("csm-hidden"))
                {
                    PositionTooltip(_lastPointerPos);
                }
            });

            target.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                if (_activeTooltipTarget == target)
                {
                    HideTooltip();
                }
            });

            target.RegisterCallback<PointerDownEvent>(_ => HideTooltip());
            target.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (_activeTooltipTarget == target)
                {
                    HideTooltip();
                }
            });
        }

        public void HideTooltip()
        {
            CancelTooltipTimer();
            _activeTooltipTarget = null;
            _tooltipPopup?.AddToClassList("csm-hidden");
        }

        private void CancelTooltipTimer()
        {
            _activeTooltipTimer?.Pause();
            _activeTooltipTimer = null;
        }

        private void DisplayTooltip(string keyOrText, bool isLocKey, string titleKeyOrText, Vector2 pointerPos)
        {
            if (!string.IsNullOrEmpty(titleKeyOrText))
            {
                _tooltipTitle.text = isLocKey ? Loc.Get(titleKeyOrText) : titleKeyOrText;
                _tooltipTitle.RemoveFromClassList("csm-hidden");
            }
            else
            {
                _tooltipTitle.AddToClassList("csm-hidden");
            }

            _tooltipBody.text = isLocKey ? Loc.Get(keyOrText) : keyOrText;
            _tooltipPopup.RemoveFromClassList("csm-hidden");
            PositionTooltip(pointerPos);
        }

        private void PositionTooltip(Vector2 pointerPos)
        {
            float rootW = _root.resolvedStyle.width;
            float rootH = _root.resolvedStyle.height;
            float tipW = _tooltipPopup.resolvedStyle.width;
            float tipH = _tooltipPopup.resolvedStyle.height;

            if (float.IsNaN(tipW) || tipW < 40f) tipW = 280f;
            if (float.IsNaN(tipH) || tipH < 20f) tipH = 68f;

            float x = pointerPos.x + 16f;
            float y = pointerPos.y + 18f;

            if (rootW > 100f && x + tipW + 10f > rootW)
            {
                x = Mathf.Max(8f, pointerPos.x - tipW - 14f);
            }
            if (rootH > 100f && y + tipH + 10f > rootH)
            {
                y = Mathf.Max(8f, pointerPos.y - tipH - 12f);
            }

            _tooltipPopup.style.left = x;
            _tooltipPopup.style.top = y;
        }
    }
}
