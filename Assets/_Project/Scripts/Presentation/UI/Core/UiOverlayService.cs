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
    /// Manages floating non-intrusive Toasts, Confirm Modal dialogs, Player Swap modals, and Hover Tooltips.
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
        private readonly Button _modalConfirmBtn;
        private readonly Button _modalCancelBtn;
        private readonly Label _tooltipPopup;

        private Action _pendingConfirmAction;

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
            UiFonts.ApplyDisplay(_modalTitle);

            _modalMessage = new Label();
            _modalMessage.AddToClassList("csm-label-primary");
            _modalMessage.AddToClassList("csm-text-wrap");
            _modalMessage.style.marginBottom = 14;

            _modalCustomBody = new VisualElement();
            _modalCustomBody.AddToClassList("csm-hidden");
            _modalCustomBody.style.marginBottom = 12;

            var btnRow = new VisualElement();
            btnRow.AddToClassList("csm-row");
            btnRow.style.justifyContent = Justify.FlexEnd;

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

            btnRow.Add(_modalCancelBtn);
            btnRow.Add(_modalConfirmBtn);

            _modalDialog.Add(_modalTitle);
            _modalDialog.Add(_modalMessage);
            _modalDialog.Add(_modalCustomBody);
            _modalDialog.Add(btnRow);
            _modalBackdrop.Add(_modalDialog);
            _root.Add(_modalBackdrop);

            // Global Tooltip Popup
            _tooltipPopup = new Label { pickingMode = PickingMode.Ignore };
            _tooltipPopup.AddToClassList("csm-tooltip-popup");
            _tooltipPopup.AddToClassList("csm-hidden");
            _root.Add(_tooltipPopup);
        }

        public void ShowToast(string message, ToastKind kind = ToastKind.Info)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            if (kind == ToastKind.Info)
            {
                string lower = message.ToLowerInvariant();
                if (lower.Contains("недостаточно") || lower.Contains("ошибка") || lower.Contains("отклон") ||
                    lower.Contains("нельзя") || lower.Contains("failed") || lower.Contains("insufficient"))
                {
                    kind = ToastKind.Danger;
                }
                else if (lower.Contains("сохран") || lower.Contains("подпис") || lower.Contains("улучш") ||
                         lower.Contains("побед") || lower.Contains("нанят") || lower.Contains("saved") ||
                         lower.Contains("signed") || lower.Contains("started"))
                {
                    kind = ToastKind.Success;
                }
            }

            while (_toastHost.childCount >= 3)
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
            }).StartingIn(3600);
        }

        public void ShowConfirm(string title, string message, Action onConfirm, bool isDanger = false, string confirmLabel = null)
        {
            _pendingConfirmAction = onConfirm;
            _modalTitle.text = title;
            _modalMessage.text = message;
            _modalCustomBody.Clear();
            _modalCustomBody.AddToClassList("csm-hidden");

            _modalCancelBtn.text = Loc.Get("common.cancel");
            _modalCancelBtn.RemoveFromClassList("csm-hidden");
            _modalConfirmBtn.text = string.IsNullOrEmpty(confirmLabel) ? Loc.Get("common.confirm") : confirmLabel;
            _modalConfirmBtn.RemoveFromClassList("csm-hidden");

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
            _pendingConfirmAction = null;
            _modalTitle.text = title;
            _modalMessage.text = message;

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
            _modalDialog.RemoveFromClassList("csm-modal-dialog--danger");
            _modalBackdrop.RemoveFromClassList("csm-hidden");
        }

        public void CloseModal()
        {
            _pendingConfirmAction = null;
            _modalBackdrop.AddToClassList("csm-hidden");
        }

        public void BindTooltip(VisualElement target, string keyOrText, bool isLocKey = true)
        {
            if (target == null || string.IsNullOrEmpty(keyOrText)) return;

            target.RegisterCallback<PointerEnterEvent>(evt =>
            {
                _tooltipPopup.text = isLocKey ? Loc.Get(keyOrText) : keyOrText;
                _tooltipPopup.RemoveFromClassList("csm-hidden");
                PositionTooltip(evt.position);
            });

            target.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!_tooltipPopup.ClassListContains("csm-hidden"))
                {
                    PositionTooltip(evt.position);
                }
            });

            target.RegisterCallback<PointerLeaveEvent>(_ =>
            {
                _tooltipPopup.AddToClassList("csm-hidden");
            });
        }

        private void PositionTooltip(Vector2 pointerPos)
        {
            float rootW = _root.resolvedStyle.width;
            float rootH = _root.resolvedStyle.height;
            float x = pointerPos.x + 14f;
            float y = pointerPos.y + 16f;

            if (rootW > 100f && x + 290f > rootW)
            {
                x = Mathf.Max(8f, pointerPos.x - 290f);
            }
            if (rootH > 100f && y + 90f > rootH)
            {
                y = Mathf.Max(8f, pointerPos.y - 80f);
            }

            _tooltipPopup.style.left = x;
            _tooltipPopup.style.top = y;
        }
    }
}
