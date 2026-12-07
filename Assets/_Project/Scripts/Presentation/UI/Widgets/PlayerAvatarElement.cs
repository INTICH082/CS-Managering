using UnityEngine;
using UnityEngine.UIElements;
using CSManager.Domain.Common;

namespace CSManager.Presentation.UI.Widgets
{
    /// <summary>
    /// Player portrait slot. Loads custom texture from Resources/Art/Portraits/ if available,
    /// otherwise displays a clean framed tactical card placeholder with club trim and initials.
    /// </summary>
    public sealed class PlayerAvatarElement : VisualElement
    {
        private readonly Image _portraitImg;
        private readonly Label _initialsLabel;
        private readonly Label _natChip;

        private Color _clubAccent = new Color(0.96f, 0.62f, 0.04f);

        public PlayerAvatarElement(float size = 46f)
        {
            style.width = size;
            style.height = size;
            style.flexShrink = 0;
            style.backgroundColor = new Color(0.06f, 0.09f, 0.13f);
            style.borderTopLeftRadius = 6;
            style.borderTopRightRadius = 6;
            style.borderBottomLeftRadius = 6;
            style.borderBottomRightRadius = 6;
            style.borderLeftWidth = 1.5f;
            style.borderRightWidth = 1.5f;
            style.borderTopWidth = 1.5f;
            style.borderBottomWidth = 1.5f;
            style.borderLeftColor = new Color(0.18f, 0.24f, 0.34f);
            style.borderRightColor = new Color(0.18f, 0.24f, 0.34f);
            style.borderTopColor = _clubAccent;
            style.borderBottomColor = new Color(0.18f, 0.24f, 0.34f);
            style.overflow = Overflow.Hidden;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;

            _portraitImg = new Image { scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            _portraitImg.style.width = Length.Percent(100);
            _portraitImg.style.height = Length.Percent(100);
            _portraitImg.AddToClassList("csm-hidden");
            Add(_portraitImg);

            _initialsLabel = new Label("P") { pickingMode = PickingMode.Ignore };
            _initialsLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _initialsLabel.style.color = new Color(0.75f, 0.82f, 0.90f);
            _initialsLabel.style.fontSize = Mathf.Clamp(Mathf.RoundToInt(size * 0.34f), 11, 24);
            UiFonts.ApplyDisplay(_initialsLabel, bold: true);
            Add(_initialsLabel);

            _natChip = new Label("EU") { pickingMode = PickingMode.Ignore };
            _natChip.style.position = Position.Absolute;
            _natChip.style.right = 2;
            _natChip.style.bottom = 2;
            _natChip.style.backgroundColor = new Color(0.04f, 0.06f, 0.09f, 0.88f);
            _natChip.style.color = new Color(0.92f, 0.95f, 0.98f);
            _natChip.style.fontSize = Mathf.Clamp(Mathf.RoundToInt(size * 0.19f), 8, 11);
            _natChip.style.paddingLeft = 3;
            _natChip.style.paddingRight = 3;
            _natChip.style.borderTopLeftRadius = 2;
            _natChip.style.borderTopRightRadius = 2;
            _natChip.style.borderBottomLeftRadius = 2;
            _natChip.style.borderBottomRightRadius = 2;
            UiFonts.ApplyMono(_natChip, bold: true);
            Add(_natChip);
        }

        public void SetPlayer(string playerId, string portraitId, string nickname, string nationality, BrandColors clubColors)
        {
            if (clubColors != null && ColorUtility.TryParseHtmlString(clubColors.PrimaryHex, out Color c))
            {
                _clubAccent = c;
            }
            else
            {
                _clubAccent = new Color(0.38f, 0.45f, 0.56f);
            }
            style.borderTopColor = _clubAccent;

            string nat = string.IsNullOrWhiteSpace(nationality) ? "--" : nationality.Trim().ToUpperInvariant();
            if (nat.Length > 3) nat = nat.Substring(0, 3);
            _natChip.text = nat;

            Texture2D tex = UiArtRegistry.TryGetPortrait(playerId, portraitId);
            if (tex == null)
            {
                tex = PlayerPortraitRenderer.GetOrBuild(playerId, nationality, clubColors);
            }

            if (tex != null)
            {
                _portraitImg.image = tex;
                _portraitImg.RemoveFromClassList("csm-hidden");
                _initialsLabel.AddToClassList("csm-hidden");
            }
            else
            {
                _portraitImg.AddToClassList("csm-hidden");
                _initialsLabel.RemoveFromClassList("csm-hidden");
                string clean = string.IsNullOrWhiteSpace(nickname) ? "PL" : nickname.Trim();
                _initialsLabel.text = clean.Length >= 2 ? clean.Substring(0, 2).ToUpperInvariant() : clean.ToUpperInvariant();
            }
        }
    }
}
