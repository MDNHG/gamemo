using System;
using UnityEngine;
using UnityEngine.UI;

namespace MoAnToan
{
    /// <summary>
    /// Component View cho Prefab Game2_ModalPopup.prefab.
    /// Cho phép chỉnh sửa giao diện popup (kết quả, sổ quy định, camera) trực tiếp trên Prefab Editor.
    /// </summary>
    public class Game2ModalView : MonoBehaviour
    {
        [Header("Modal Elements")]
        public Image dimBackground;
        public Image sheetPanel;
        public Image iconCircle;
        public Image iconGlyph;
        public Image cameraPreviewImage;
        public Text titleText;
        public Text bodyText;
        public Button primaryButton;
        public Text primaryButtonText;

        public void Show(
            string title,
            Color titleColor,
            string body,
            string buttonLabel,
            Color buttonColor,
            Sprite previewSprite,
            Color? badgeColor,
            Action onPrimaryClick)
        {
            if (titleText != null)
            {
                titleText.text = title;
                titleText.color = titleColor;
            }

            if (bodyText != null)
            {
                bodyText.text = body;
            }

            if (primaryButtonText != null)
            {
                primaryButtonText.text = buttonLabel;
            }

            if (primaryButton != null)
            {
                var btnImg = primaryButton.GetComponent<Image>();
                if (btnImg != null) btnImg.color = buttonColor;

                primaryButton.onClick.RemoveAllListeners();
                primaryButton.onClick.AddListener(() =>
                {
                    Sfx.Play("tap");
                    Destroy(gameObject);
                    onPrimaryClick?.Invoke();
                });
            }

            if (cameraPreviewImage != null)
            {
                bool hasPreview = previewSprite != null;
                cameraPreviewImage.gameObject.SetActive(hasPreview);
                if (hasPreview) cameraPreviewImage.sprite = previewSprite;
            }

            if (iconCircle != null)
            {
                bool hasBadge = badgeColor.HasValue;
                iconCircle.gameObject.SetActive(hasBadge);
                if (hasBadge) iconCircle.color = badgeColor.Value;
            }
        }

        /// <summary>
        /// Hiển thị modal với 2 nút lựa chọn (ví dụ: Bình thường / Có vấn đề).
        /// Tự động nhân bản primaryButton nếu prefab chưa có nút thứ 2.
        /// </summary>
        public void ShowTwoChoices(
            string title,
            Color titleColor,
            string body,
            Sprite previewSprite,
            string leftLabel,
            Color leftColor,
            Action onLeftClick,
            string rightLabel,
            Color rightColor,
            Action onRightClick)
        {
            Show(title, titleColor, body, leftLabel, leftColor, previewSprite, null, onLeftClick);

            if (primaryButton == null) return;

            var secondBtn = Instantiate(primaryButton, primaryButton.transform.parent, false);
            secondBtn.name = "SecondaryButton";
            var secondImg = secondBtn.GetComponent<Image>();
            if (secondImg != null) secondImg.color = rightColor;

            var secondTxt = secondBtn.GetComponentInChildren<Text>();
            if (secondTxt != null) secondTxt.text = rightLabel;

            secondBtn.onClick.RemoveAllListeners();
            secondBtn.onClick.AddListener(() =>
            {
                Sfx.Play("tap");
                Destroy(gameObject);
                onRightClick?.Invoke();
            });
        }
    }
}
