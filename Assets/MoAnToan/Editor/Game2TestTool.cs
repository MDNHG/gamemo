using UnityEditor;
using UnityEngine;

namespace MoAnToan.Editor
{
    /// <summary>
    /// Editor Window hỗ trợ test nhanh các trường hợp đáp án của Game 2 trong Play Mode.
    /// </summary>
    public class Game2TestTool : EditorWindow
    {
        [MenuItem("Mỏ An Toàn/Test Game 2 (Đáp án)")]
        public static void ShowWindow()
        {
            GetWindow<Game2TestTool>("Test Game 2");
        }

        void OnGUI()
        {
            GUILayout.Label("Game 2 — Công cụ Test Đáp Án", EditorStyles.boldLabel);
            EditorGUILayout.Space();

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Hãy vào Play Mode và mở Game 2 để sử dụng các nút test.", MessageType.Info);
                return;
            }

            var view = Object.FindFirstObjectByType<Game2View>();
            if (view == null)
            {
                EditorGUILayout.HelpBox("Không tìm thấy Game2View trong scene hiện tại.", MessageType.Warning);
                return;
            }

            if (GUILayout.Button("1. Kích hoạt ngay đợt sự kiện (2-3 cam)"))
            {
                view.OnTriggerRandomEvent?.Invoke();
            }

            EditorGUILayout.Space();
            GUILayout.Label("Test Log ReportBoard & Luật trả lời:", EditorStyles.boldLabel);

            if (GUILayout.Button("2. Test Dừng nhầm việc bình thường (+15s + Log)"))
            {
                var normalInc = Data2.Incidents.Find(i => !i.requireStop) ?? Data2.Incidents[0];
                view.AddShiftTime(15f);
                view.LogWrongReport(Random.Range(1, 5), normalInc, "Dừng nhầm công việc bình thường (+15s)");
            }

            if (GUILayout.Button("3. Test Không dừng kịp sự cố nguy hiểm (-1 Tim + Log)"))
            {
                var stopInc = Data2.Incidents.Find(i => i.requireStop) ?? Data2.Incidents[0];
                view.LogWrongReport(Random.Range(1, 5), stopInc, "Không dừng kịp sự cố nguy hiểm (-1 Tim)");
            }

            EditorGUILayout.Space();
            GUILayout.Label("Điều khiển thời gian:", EditorStyles.boldLabel);

            if (GUILayout.Button("4. Tua hết sự kiện đang chạy (10s)"))
            {
                view.OnShiftTick?.Invoke(10f);
            }

            if (GUILayout.Button("5. Kết thúc màn chơi (Victory)"))
            {
                view.StopShiftTimer();
                view.OnLevelTimeUp?.Invoke();
            }

            if (GUILayout.Button("6. Xóa sạch ReportBoard"))
            {
                view.ClearReportBoard();
            }
        }
    }
}
