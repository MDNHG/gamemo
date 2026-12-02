using System;
using UnityEngine;
using UnityEngine.UI;

namespace MoAnToan
{
    /// <summary>
    /// Component View quản lý toàn bộ giao diện của Game 2 (Trực ban an toàn)
    /// Gắn trực tiếp trên Canvas.prefab để liên kết SerializedFields trực quan.
    /// </summary>
    public class Game2View : MonoBehaviour
    {
        [Header("Top Bar")]
        public Text levelText;
        public Text titleBadgeText;
        public Text heartsText;
        public Button btnSettings;

        [Header("Telemetry (Thông số hiện tại)")]
        public Text ch4Text;
        public Text tempText;
        public Text humidityText;
        public Text locationText;

        [Header("CCTV Cameras (Lưới 2x2)")]
        public Image[] cctvFeeds;
        public Button[] cameraButtons;

        [Header("Status & Rules (Tình trạng chung)")]
        public Image statusIcon;
        public Text statusText;
        public Button btnRuleBook;

        [Header("Field Report & Hints (Báo cáo hiện trường)")]
        public Text reportText;
        public Text hintText;

        [Header("Decision Buttons (Quyết định xử lý)")]
        public Button btnAllowWork;
        public Button btnStopProduction;

        [Header("Prefabs & Overlay")]
        public Game2ModalView modalPopupPrefab;
        public Transform overlayRoot;

        [Header("Event & Timer")]
        public Sprite alertCameraSprite;
        public Image timerProgressBar;
        public Transform reportBoard;
        public GameObject reportLogPrefab;

        bool isShiftRunning;
        bool isTimersPaused;
        float totalShiftSeconds = 180f;
        float levelTimeRemaining;
        float nextEventTimer;
        bool hasActiveEvents;
        Sprite[] originalCamSprites;
        RectTransform runtimeFillRect;

        public Action OnLevelTimeUp;
        public Action OnTriggerRandomEvent;
        public Action<float> OnShiftTick;

        public void StartShiftTimer(float totalSeconds = 180f)
        {
            totalShiftSeconds = Mathf.Max(1f, totalSeconds);
            levelTimeRemaining = totalShiftSeconds;
            hasActiveEvents = false;
            nextEventTimer = UnityEngine.Random.Range(15f, 30f);
            isShiftRunning = true;
            EnsureProgressBar();
            UpdateTimerDisplay();
        }

        void EnsureProgressBar()
        {
            if (timerProgressBar != null)
            {
                runtimeFillRect = timerProgressBar.rectTransform;
                return;
            }
            if (runtimeFillRect != null || levelText == null) return;

            var bgGo = new GameObject("TimerProgressBg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(levelText.transform.parent, false);
            var bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.05f, 0f);
            bgRect.anchorMax = new Vector2(0.95f, 0f);
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.sizeDelta = new Vector2(0f, 6f);
            bgRect.anchoredPosition = new Vector2(0f, 2f);
            bgGo.GetComponent<Image>().color = UIK.Hex("#1e293b");

            var fillGo = new GameObject("TimerProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bgGo.transform, false);
            runtimeFillRect = fillGo.GetComponent<RectTransform>();
            runtimeFillRect.anchorMin = Vector2.zero;
            runtimeFillRect.anchorMax = Vector2.one;
            runtimeFillRect.offsetMin = Vector2.zero;
            runtimeFillRect.offsetMax = Vector2.zero;
            fillGo.GetComponent<Image>().color = UIK.Hex("#38bdf8");
        }

        public void StopShiftTimer()
        {
            isShiftRunning = false;
        }

        public void AddShiftTime(float extraSeconds)
        {
            levelTimeRemaining += extraSeconds;
            if (levelTimeRemaining > totalShiftSeconds)
            {
                totalShiftSeconds = levelTimeRemaining;
            }
            UpdateTimerDisplay();
        }

        public void ClearReportBoard()
        {
            var board = GetReportBoard();
            if (board == null) return;
            for (int i = board.childCount - 1; i >= 0; i--)
            {
                Destroy(board.GetChild(i).gameObject);
            }
        }

        public void LogWrongReport(int camIdx, Incident2 incident, string reason)
        {
            var board = GetReportBoard();
            if (board == null) return;

            var prefab = reportLogPrefab != null ? reportLogPrefab : Resources.Load<GameObject>("Game2/Game2_ReportLogItem");
            GameObject go;
            Text txt;
            if (prefab != null)
            {
                go = Instantiate(prefab, board, false);
                txt = go.GetComponentInChildren<Text>();
            }
            else
            {
                go = new GameObject("ReportLogItem", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(board, false);
                txt = go.GetComponent<Text>();
                txt.font = Resources.Load<Font>("MAT_Font") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.fontSize = 12;
                txt.color = UIK.Hex("#fca5a5");
                txt.supportRichText = true;
            }

            if (txt != null)
            {
                string title = incident != null ? incident.title : "Sự cố";
                txt.text = $"• <b>[Cam 0{camIdx}] {title}:</b> {reason}";
            }
        }

        Transform reportContent;

        Transform GetReportBoard()
        {
            if (reportContent != null) return reportContent;

            if (reportBoard == null)
            {
                reportBoard = transform.Find("ReportBoard");
                if (reportBoard == null)
                {
                    var found = GameObject.Find("ReportBoard");
                    if (found != null) reportBoard = found.transform;
                }
            }

            if (reportBoard == null) return null;

            // Xóa VerticalLayoutGroup cũ trên ReportBoard nếu có để chuyển sang ScrollRect + Content
            var oldVlg = reportBoard.GetComponent<VerticalLayoutGroup>();
            if (oldVlg != null) Destroy(oldVlg);

            if (reportBoard.GetComponent<RectMask2D>() == null)
            {
                reportBoard.gameObject.AddComponent<RectMask2D>();
            }

            var sr = reportBoard.GetComponent<ScrollRect>() ?? reportBoard.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            var existingContent = reportBoard.Find("Content");
            if (existingContent != null)
            {
                reportContent = existingContent;
            }
            else
            {
                var contentGo = new GameObject("Content", typeof(RectTransform));
                contentGo.transform.SetParent(reportBoard, false);
                reportContent = contentGo.transform;
            }

            var cRect = reportContent.GetComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0f, 0f);
            cRect.anchorMax = new Vector2(1f, 0f);
            cRect.pivot = new Vector2(0.5f, 0f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;

            var vlg = reportContent.GetComponent<VerticalLayoutGroup>() ?? reportContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 0f;
            vlg.childAlignment = TextAnchor.LowerCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = reportContent.GetComponent<ContentSizeFitter>() ?? reportContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = reportBoard.GetComponent<RectTransform>();
            sr.content = cRect;

            return reportContent;
        }

        public void SetTimersPaused(bool paused)
        {
            isTimersPaused = paused;
        }

        public void SetHasActiveEvents(bool active)
        {
            if (hasActiveEvents && !active)
            {
                nextEventTimer = UnityEngine.Random.Range(15f, 30f);
            }
            hasActiveEvents = active;
        }

        void Update()
        {
            if (!isShiftRunning || isTimersPaused) return;

            float dt = Time.deltaTime;
            levelTimeRemaining -= dt;
            if (levelTimeRemaining <= 0f)
            {
                levelTimeRemaining = 0f;
                isShiftRunning = false;
                UpdateTimerDisplay();
                OnLevelTimeUp?.Invoke();
                return;
            }

            if (hasActiveEvents)
            {
                OnShiftTick?.Invoke(dt);
            }
            else
            {
                nextEventTimer -= dt;
                if (nextEventTimer <= 0f)
                {
                    hasActiveEvents = true;
                    OnTriggerRandomEvent?.Invoke();
                }
            }

            UpdateTimerDisplay();
        }

        void UpdateTimerDisplay()
        {
            float ratio = Mathf.Clamp01(levelTimeRemaining / totalShiftSeconds);
            if (runtimeFillRect != null)
            {
                runtimeFillRect.anchorMax = new Vector2(ratio, 1f);
            }

            if (levelText == null) return;
            int totalSec = Mathf.CeilToInt(levelTimeRemaining);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            levelText.text = $"{mins:00}:{secs:00}";
        }

        public void SetCameraAlert(int camIdx, bool active)
        {
            if (cctvFeeds == null || camIdx < 1 || camIdx > cctvFeeds.Length) return;
            int idx = camIdx - 1;
            var img = cctvFeeds[idx];
            if (img == null) return;

            if (originalCamSprites == null || originalCamSprites.Length != cctvFeeds.Length)
            {
                originalCamSprites = new Sprite[cctvFeeds.Length];
                for (int i = 0; i < cctvFeeds.Length; i++)
                {
                    if (cctvFeeds[i] != null) originalCamSprites[i] = cctvFeeds[i].sprite;
                }
            }

            if (active)
            {
                if (alertCameraSprite != null) img.color = Color.red;
            }
            else
            {
                img.sprite = originalCamSprites[idx];
                img.color = Color.white;
            }
        }

        /// <summary>
        /// Nạp và hiển thị thông tin ca trực / sự cố mới.
        /// </summary>
        public void BindIncident(Incident2 incident, int incidentNum)
        {
            if (incident == null) return;

            if (titleBadgeText != null)
            {
                titleBadgeText.text = $"Trực ban an toàn\n<size=10><color=#93c5fd>Ca trực {incidentNum}: {incident.title}</color></size>";
            }

            if (reportText != null) reportText.text = incident.reportText;
            if (hintText != null) hintText.text = incident.tip;

            if (ch4Text != null)
            {
                ch4Text.text = $"{incident.ch4:0.0} %";
                ch4Text.color = incident.ch4 >= 1.0f ? UIK.Hex("#ef4444") : (incident.ch4 >= 0.7f ? UIK.Hex("#f59e0b") : UIK.Hex("#38bdf8"));
            }

            if (tempText != null) tempText.text = $"{incident.temp:0} °C";
            if (humidityText != null) humidityText.text = $"{incident.humidity:0} %";
            if (locationText != null) locationText.text = incident.location;

            bool isWarning = incident.requireStop;
            if (statusText != null)
            {
                statusText.text = isWarning ? "CẢNH BÁO" : "BÌNH THƯỜNG";
                statusText.color = isWarning ? UIK.Hex("#ef4444") : UIK.Hex("#22c55e");
            }
        }

        public void SetHearts(int count)
        {
            if (heartsText != null) heartsText.text = count.ToString();
        }

        Game2ModalView SpawnModal()
        {
            var prefab = modalPopupPrefab != null ? modalPopupPrefab : Resources.Load<Game2ModalView>("Game2/Game2_ModalPopup");
            if (prefab == null) return null;
            var parent = overlayRoot != null ? overlayRoot : (transform.Find("Overlay") ?? transform);
            return Instantiate(prefab, parent, false);
        }

        public void ShowResultFeedback(bool isCorrect, string title, string explanation, Action onContinue)
        {
            Sfx.Play(isCorrect ? "ok" : "bad");
            var modal = SpawnModal();
            if (modal == null) return;
            modal.Show(
                title,
                isCorrect ? UIK.Hex("#22c55e") : UIK.Hex("#ef4444"),
                explanation,
                isCorrect ? "Tiếp tục nhiệm vụ >" : "Đã hiểu, tiếp tục",
                isCorrect ? UIK.Hex("#22c55e") : UIK.Hex("#2563eb"),
                null,
                isCorrect ? UIK.Hex("#22c55e") : UIK.Hex("#ef4444"),
                onContinue
            );
        }

        public void ShowRuleModal()
        {
            Sfx.Play("tap");
            var modal = SpawnModal();
            if (modal == null) return;
            modal.Show(
                "📖 SỔ QUY ĐỊNH AN TOÀN MỎ\n<size=12><color=#93c5fd>Trích lược QCVN 01:2011/BCT</color></size>",
                UIK.Ink,
                "<b>1. Nồng độ khí Mê-tan (CH₄):</b>\n" +
                "• Gương khai thác: không quá 1.0%\n" +
                "• Luồng gió thải/gió hồi: không quá 1.0%\n" +
                "• Vượt quá 1.0%: Phải cắt điện, ngừng việc, rút người.\n\n" +
                "<b>2. Thông gió & Ống gió:</b>\n" +
                "• Ống gió mềm phải treo thẳng, không gập, không rách.\n" +
                "• Miệng ống gió cách gương lò ≤ 5m (lò có khí nổ).\n\n" +
                "<b>3. Dấu hiệu than tự cháy:</b>\n" +
                "• Nhiệt độ tăng bất thường (>35°C), hơi nước đọng, khói mỏng, mùi nhựa thông.\n" +
                "• Xuất hiện khí CO: Báo động nguy cơ cháy ngầm.",
                "Đóng sổ quy định",
                UIK.Hex("#2563eb"),
                null,
                null,
                null
            );
        }

        public void ShowCameraModal(int camIdx, string detail)
        {
            Sfx.Play("tap");
            var modal = SpawnModal();
            if (modal == null) return;
            modal.Show(
                $"📸 Camera 0{camIdx} — Giám sát hiện trường",
                UIK.Ink,
                $"<b>Trạng thái:</b> {detail}",
                "Đóng",
                UIK.Hex("#2563eb"),
                MATArt.CCTV($"CCTV_Cam0{camIdx}"),
                null,
                null
            );
        }

        public void ShowEventPlaceholderModal(int camIdx, Incident2 incident, Action onNormal, Action onIssue)
        {
            Sfx.Play("tap");
            var modal = SpawnModal();
            if (modal == null) return;
            string body = incident != null
                ? $"<b>[Placeholder Tình Huống - Camera 0{camIdx}]</b>\n{incident.reportText}\n\nHãy đánh giá tình huống này:"
                : $"<b>[Placeholder Tình Huống - Camera 0{camIdx}]</b>\nHãy đánh giá tình huống này:";
            modal.ShowTwoChoices(
                $"⚠️ SỰ CỐ CAMERA 0{camIdx}",
                UIK.Hex("#f59e0b"),
                body,
                MATArt.CCTV($"CCTV_Cam0{camIdx}"),
                "Bình thường",
                UIK.Hex("#22c55e"),
                onNormal,
                "Có vấn đề",
                UIK.Hex("#ef4444"),
                onIssue
            );
        }

        public void ShowGameOverModal(string reason, Action onRetry)
        {
            Sfx.Play("bad");
            var modal = SpawnModal();
            if (modal == null) return;
            modal.Show(
                "CA TRỰC THẤT BẠI!",
                UIK.Hex("#ef4444"),
                reason,
                "Thử lại",
                UIK.Hex("#ef4444"),
                null,
                UIK.Hex("#ef4444"),
                onRetry
            );
        }

        public void ShowVictoryModal(Action onFinish)
        {
            Sfx.Play("win");
            var modal = SpawnModal();
            if (modal == null) return;
            modal.Show(
                "XUẤT SẮC HOÀN THÀNH CA TRỰC!",
                UIK.Hex("#facc15"),
                "Bạn đã phát hiện và xử lý chính xác 100% tình huống sự cố tại mỏ Than Mông Dương theo đúng Quy chuẩn Quốc gia QCVN 01:2011/BCT.\n\nTổng điểm nhận được: <b>+100 XP</b>",
                "Về Menu Chính",
                UIK.Hex("#22c55e"),
                null,
                UIK.Hex("#facc15"),
                onFinish
            );
        }
    }
}
