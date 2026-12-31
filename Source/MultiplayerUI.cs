using System;
using UnityEngine;

namespace OpenCodeCheats
{
    internal static class MultiplayerUI
    {
        private static GUIStyle codeStyle;

        private const float RowH = 38f;
        private const float ColGap = 10f;

        public static void DrawTab()
        {
            CheatUI.Section("МУЛЬТИПЛЕЕР");

            bool en = NetworkManager.Enabled;
            if (CheatUI.Toggle("Включить", ref en))
            {
                NetworkManager.Enabled = en;
                if (!en) NetworkManager.Disconnect(true);
            }

            if (!NetworkManager.Enabled) return;

            EnsureCodeStyle();

            float totalW = CheatUI.cw - CheatUI.Inset * 2f;
            float leftW = Mathf.Floor(totalW * 0.44f);
            float rightW = totalW - leftW - ColGap;
            float halfBtnR = (rightW - 6f) * 0.5f;

            GUILayout.BeginHorizontal();
            GUILayout.Space(CheatUI.Inset);

            // ---------------- LEFT: свой код / хост ----------------
            GUILayout.BeginVertical(GUILayout.Width(leftW));
            CheatUI.LabelFixed("КОД КОМНАТЫ", leftW);

            string code = NetworkManager.RoomCode;
            Rect codeRect = GUILayoutUtility.GetRect(leftW, RowH, GUILayout.Width(leftW), GUILayout.Height(RowH));
            Rect codeBox = new Rect(codeRect.x, codeRect.y + 3f, leftW, 32f);
            CheatUI.RoundRect(codeBox, 8f, CheatUI.Sunken);
            CheatUI.RoundRectOutline(codeBox, 8f, CheatUI.LineSoft, 1f);
            GUI.Label(new Rect(codeBox.x + 6f, codeBox.y, codeBox.width - 12f, codeBox.height),
                string.IsNullOrEmpty(code) ? "— — — — —" : code, codeStyle);

            GUILayout.Space(4f);

            if (NetworkManager.IsHost)
            {
                if (CheatUI.Btn("Копировать код", leftW, RowH, false, true))
                {
                    NetworkManager.CopyCode();
                }
            }
            else
            {
                if (CheatUI.Btn("Создать комнату", leftW, RowH, false, true))
                {
                    NetworkManager.CreateRoom();
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(ColGap);

            // ---------------- RIGHT: ввод кода друга / клиент ----------------
            GUILayout.BeginVertical(GUILayout.Width(rightW));
            CheatUI.LabelFixed("ВВЕДИ КОД ДРУГА", rightW);

            NetworkManager.JoinCode = CheatUI.FieldFixed(NetworkManager.JoinCode, 9103, rightW);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (CheatUI.Btn("Вставить", halfBtnR, RowH, false, false))
            {
                NetworkManager.PasteCode();
            }
            GUILayout.Space(6f);
            bool canJoin = !string.IsNullOrEmpty(NetworkManager.NormalizeCode(NetworkManager.JoinCode));
            if (CheatUI.Btn("Подключиться", halfBtnR, RowH, false, canJoin))
            {
                NetworkManager.JoinRoom();
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.Space(8f);

            // ---------------- статус и действия ----------------
            CheatUI.Small(NetworkManager.StatusText());

            if (NetworkManager.IsHost)
            {
                bool canStart = NetworkManager.IsConnected && NetworkManager.PeerPresent;
                if (CheatUI.WideBtn("Запустить", false, canStart))
                {
                    NetworkManager.HostStartGame();
                }
            }
            else if (NetworkManager.IsClient && NetworkManager.PeerPresent)
            {
                CheatUI.Small("Отлично, ждём ответа от первого игрока");
            }

            if (CheatUI.WideBtn("Отключиться", false, false))
            {
                NetworkManager.Disconnect(true);
            }

            if (!string.IsNullOrEmpty(NetworkManager.LastError))
            {
                CheatUI.Small("Ошибка: " + NetworkManager.LastError);
            }
        }

        private static void EnsureCodeStyle()
        {
            if (codeStyle != null) return;
            codeStyle = new GUIStyle(GUI.skin.label);
            codeStyle.alignment = TextAnchor.MiddleCenter;
            codeStyle.fontStyle = FontStyle.Bold;
            codeStyle.fontSize = 17;
            if (CheatUI.TextFont != null) codeStyle.font = CheatUI.TextFont;
            codeStyle.normal.textColor = CheatState.Accent;
            codeStyle.hover.textColor = CheatState.Accent;
        }
    }
}