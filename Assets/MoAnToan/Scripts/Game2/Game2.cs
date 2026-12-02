using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MoAnToan
{
    /// <summary>
    /// Vòng lặp gameplay Game 2: "Trực ban an toàn".
    /// Giám sát camera hầm lò, theo dõi cảm biến SCADA, tiếp nhận báo cáo và ra quyết định phê duyệt / dừng lò.
    /// Sử dụng giao diện Prefab Canvas.prefab và Game2View.
    /// </summary>
    public class Game2
    {
        class ActiveEvent2
        {
            public int camIdx;
            public Incident2 incident;
            public float timeRemaining;
            public bool? pendingChoiceNormal;
        }

        int curIncidentIdx = 0;
        int hearts = 3;
        int stars = 0;
        readonly List<ActiveEvent2> activeEvents = new List<ActiveEvent2>();
        Game2View view;

        public void Start(int incidentIdx = 0)
        {
            curIncidentIdx = Mathf.Clamp(incidentIdx, 0, Data2.Incidents.Count - 1);
            hearts = 3;
            activeEvents.Clear();

            // Xóa màn hình cũ
            App.I.NewScreen();

            // Chỉ load và khởi tạo trực tiếp từ Prefab Game2_DispatcherView
            var prefab = Resources.Load<GameObject>("Game2/Game2_DispatcherView");
            if (prefab == null)
            {
                Debug.LogError("[Game2] Không tìm thấy Prefab tại Resources/Game2/Game2_DispatcherView!");
                return;
            }

            var oldCanvas = GameObject.Find("Game2Canvas");
            if (oldCanvas != null) UnityEngine.Object.Destroy(oldCanvas);

            var go = UnityEngine.Object.Instantiate(prefab);
            go.name = "Game2Canvas";
            view = go.GetComponent<Game2View>();
            if (view == null)
            {
                Debug.LogError("[Game2] Prefab Game2_DispatcherView thiếu component Game2View!");
                return;
            }

            SetupView();
            LoadIncident(curIncidentIdx);
            view.ClearReportBoard();
            view.StartShiftTimer(180f);
        }

        void SetupView()
        {
            view.SetHearts(hearts);

            if (view.btnSettings != null)
            {
                view.btnSettings.onClick.RemoveAllListeners();
                view.btnSettings.onClick.AddListener(() =>
                {
                    Sfx.Play("tap");
                    var c = GameObject.Find("Game2Canvas");
                    if (c != null) UnityEngine.Object.Destroy(c);
                    App.I.ShowMenu();
                });
            }

            if (view.btnRuleBook != null)
            {
                view.btnRuleBook.onClick.RemoveAllListeners();
                view.btnRuleBook.onClick.AddListener(() => view.ShowRuleModal());
            }

            if (view.btnAllowWork != null)
            {
                view.btnAllowWork.onClick.RemoveAllListeners();
                view.btnAllowWork.onClick.AddListener(() => OnDecision(true));
            }

            if (view.btnStopProduction != null)
            {
                view.btnStopProduction.onClick.RemoveAllListeners();
                view.btnStopProduction.onClick.AddListener(() => OnDecision(false));
            }

            if (view.cameraButtons != null)
            {
                for (int i = 0; i < view.cameraButtons.Length; i++)
                {
                    int camIdx = i + 1;
                    var btn = view.cameraButtons[i];
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => OnClickCamera(camIdx));
                    }
                }
            }

            view.OnLevelTimeUp = () =>
            {
                view.ShowVictoryModal(() =>
                {
                    var c = GameObject.Find("Game2Canvas");
                    if (c != null) UnityEngine.Object.Destroy(c);
                    App.I.ShowMenu();
                });
            };

            view.OnTriggerRandomEvent = TriggerRandomEventWave;
            view.OnShiftTick = TickActiveEvents;
        }

        void TriggerRandomEventWave()
        {
            if (Data2.Incidents.Count == 0)
            {
                view.SetHasActiveEvents(false);
                return;
            }

            int count = UnityEngine.Random.Range(2, 4); // 2 - 3 sự kiện cùng lúc
            var availableCams = new List<int> { 1, 2, 3, 4 };

            for (int i = 0; i < count && availableCams.Count > 0; i++)
            {
                int pickIdx = UnityEngine.Random.Range(0, availableCams.Count);
                int camIdx = availableCams[pickIdx];
                availableCams.RemoveAt(pickIdx);

                var inc = Data2.Incidents[UnityEngine.Random.Range(0, Data2.Incidents.Count)];
                var ev = new ActiveEvent2
                {
                    camIdx = camIdx,
                    incident = inc,
                    timeRemaining = UnityEngine.Random.Range(5f, 10f),
                    pendingChoiceNormal = null
                };
                activeEvents.Add(ev);
                view.SetCameraAlert(camIdx, true);
            }

            view.SetHasActiveEvents(activeEvents.Count > 0);
        }

        void TickActiveEvents(float dt)
        {
            for (int i = activeEvents.Count - 1; i >= 0; i--)
            {
                var ev = activeEvents[i];
                ev.timeRemaining -= dt;
                if (ev.timeRemaining <= 0f)
                {
                    activeEvents.RemoveAt(i);
                    HandleEventTimeout(ev);
                    if (hearts <= 0) return;
                }
            }

            if (activeEvents.Count == 0)
            {
                view.SetHasActiveEvents(false);
            }
        }

        void HandleEventTimeout(ActiveEvent2 ev)
        {
            view.SetCameraAlert(ev.camIdx, false);
            var inc = ev.incident;
            if (inc == null) return;

            bool isCorrect = ev.pendingChoiceNormal.HasValue
                ? ((ev.pendingChoiceNormal.Value && !inc.requireStop) || (!ev.pendingChoiceNormal.Value && inc.requireStop))
                : !inc.requireStop;

            if (isCorrect)
            {
                stars += 25;
                Sfx.Play("ok");
            }
            else
            {
                Sfx.Play("bad");
                bool stoppedNormalWork = !inc.requireStop && ev.pendingChoiceNormal.HasValue && !ev.pendingChoiceNormal.Value;
                if (stoppedNormalWork)
                {
                    view.AddShiftTime(15f);
                    view.LogWrongReport(ev.camIdx, inc, "Dừng nhầm công việc bình thường (+15s)");
                }
                else
                {
                    view.LogWrongReport(ev.camIdx, inc, "Không dừng kịp sự cố nguy hiểm (-1 Tim)");
                    hearts--;
                    view.SetHearts(hearts);
                    if (hearts <= 0)
                    {
                        activeEvents.Clear();
                        view.SetHasActiveEvents(false);
                        view.StopShiftTimer();
                        view.ShowGameOverModal("Bạn đã hết tim do xử lý sai tình huống an toàn!", () => Start(0));
                    }
                }
            }
        }

        void OnEventDecision(ActiveEvent2 ev, bool chooseNormal)
        {
            if (ev != null) ev.pendingChoiceNormal = chooseNormal;
            view.SetTimersPaused(false);
        }

        void LoadIncident(int idx)
        {
            if (idx >= Data2.Incidents.Count)
            {
                view.ShowVictoryModal(() =>
                {
                    var c = GameObject.Find("Game2Canvas");
                    if (c != null) UnityEngine.Object.Destroy(c);
                    App.I.ShowMenu();
                });
                return;
            }

            curIncidentIdx = idx;
            var inc = Data2.Incidents[curIncidentIdx];
            view.BindIncident(inc, curIncidentIdx + 1);
            view.SetHearts(hearts);
        }

        void OnDecision(bool chooseWork)
        {
            var inc = Data2.Incidents[curIncidentIdx];
            bool requireStop = inc.requireStop;
            bool isCorrect = (chooseWork && !requireStop) || (!chooseWork && requireStop);

            if (isCorrect)
            {
                stars += 25;
                view.ShowResultFeedback(true, "XỬ LÝ CHÍNH XÁC! (+25 XP)", inc.explanation, () =>
                {
                    LoadIncident(curIncidentIdx + 1);
                });
            }
            else
            {
                hearts--;
                view.SetHearts(hearts);
                string failMsg = "Hành động này tiềm ẩn nguy cơ mất an toàn nghiêm trọng trong hầm lò.\n\n<b>Gợi ý quy chuẩn:</b>\n" + inc.tip;
                view.ShowResultFeedback(false, "QUYẾT ĐỊNH CHƯA AN TOÀN! (-1 Tim)", failMsg, () =>
                {
                    if (hearts <= 0)
                    {
                        Start(0);
                    }
                });
            }
        }

        void OnClickCamera(int camIdx)
        {
            Sfx.Play("tap");
            var activeEv = activeEvents.Find(e => e.camIdx == camIdx);
            if (activeEv != null && activeEv.incident != null)
            {
                view.SetTimersPaused(true);
                view.ShowEventPlaceholderModal(
                    camIdx,
                    activeEv.incident,
                    () => OnEventDecision(activeEv, true),
                    () => OnEventDecision(activeEv, false)
                );
                return;
            }

            var inc = Data2.Incidents[curIncidentIdx];
            string detail = "Bình thường";
            switch (camIdx)
            {
                case 1: detail = inc.cam01Status; break;
                case 2: detail = inc.cam02Status; break;
                case 3: detail = inc.cam03Status; break;
                case 4: detail = inc.cam04Status; break;
            }

            view.ShowCameraModal(camIdx, detail);
        }
    }
}
