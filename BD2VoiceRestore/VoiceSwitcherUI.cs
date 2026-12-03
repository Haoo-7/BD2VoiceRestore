using System;
using UnityEngine;

namespace BD2VoiceRestore
{
    internal sealed class VoiceSwitcherUI : MonoBehaviour
    {
        private const int WindowId = 20261203;

        private bool _visible = true;
        private bool _expanded = false;
        private bool _wasReloading = false;
        private string _statusMessage = "点击模式按钮即可即时切换新老语音包";

        private Rect _pillRect = new Rect(0f, 14f, 152f, 30f);
        private Rect _panelRect = new Rect(0f, 14f, 316f, 272f);
        private bool _positionsInitialized;

        private bool _stylesInitialized;
        private Font _uiFont;
        private Texture2D _panelBgTex;
        private Texture2D _pillBgTex;
        private Texture2D _btnBgTex;
        private Texture2D _btnHoverTex;
        private Texture2D _btnActiveTex;

        private GUIStyle _pillButtonStyle;
        private GUIStyle _windowStyle;
        private GUIStyle _headerTitleStyle;
        private GUIStyle _headerSmallBtnStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _mutedLabelStyle;
        private GUIStyle _modeBtnStyle;
        private GUIStyle _modeBtnActiveStyle;
        private GUIStyle _toggleStyle;

        private void Awake()
        {
            _visible = Plugin.ShowFloatingButton == null || Plugin.ShowFloatingButton.Value;
        }

        private void Update()
        {
            if (_wasReloading && !VoiceRestorePatches.IsReloading)
            {
                _wasReloading = false;
                _statusMessage = "热重载完成，点击角色即可试听！";
            }
        }

        private void OnDestroy()
        {
            DestroyTex(ref _panelBgTex);
            DestroyTex(ref _pillBgTex);
            DestroyTex(ref _btnBgTex);
            DestroyTex(ref _btnHoverTex);
            DestroyTex(ref _btnActiveTex);
        }

        private void OnGUI()
        {
            Event ev = Event.current;
            KeyCode hotkey = Plugin.ToggleHotkey != null ? Plugin.ToggleHotkey.Value : KeyCode.F8;
            if (ev != null && ev.type == EventType.KeyDown && ev.keyCode == hotkey)
            {
                _visible = !_visible;
                ev.Use();
                return;
            }

            if (!_visible)
            {
                return;
            }

            EnsurePositions();
            EnsureStyles();

            if (!_expanded)
            {
                ClampRect(ref _pillRect);
                string pillText = VoiceRestorePatches.IsReloading
                    ? "语音: 加载中..."
                    : "语音: " + GetShortModeName(GetCurrentMode()) + " [" + hotkey + "]";

                if (GUI.Button(_pillRect, pillText, _pillButtonStyle))
                {
                    _expanded = true;
                    _panelRect.x = Mathf.Clamp(_pillRect.xMax - _panelRect.width, 8f, Screen.width - _panelRect.width - 8f);
                    _panelRect.y = Mathf.Clamp(_pillRect.y, 8f, Screen.height - _panelRect.height - 8f);
                }
                return;
            }

            ClampRect(ref _panelRect);
            _panelRect = GUI.Window(WindowId, _panelRect, DrawWindow, GUIContent.none, _windowStyle);
        }

        private void DrawWindow(int id)
        {
            KeyCode hotkey = Plugin.ToggleHotkey != null ? Plugin.ToggleHotkey.Value : KeyCode.F8;
            VoiceRestoreMode current = GetCurrentMode();
            bool reloading = VoiceRestorePatches.IsReloading;

            GUILayout.BeginVertical();

            // Header bar (draggable)
            GUILayout.BeginHorizontal();
            GUILayout.Label("BD2 语音包切换", _headerTitleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("收起", _headerSmallBtnStyle, GUILayout.Width(46f), GUILayout.Height(22f)))
            {
                _expanded = false;
                _pillRect.x = Mathf.Clamp(_panelRect.xMax - _pillRect.width, 8f, Screen.width - _pillRect.width - 8f);
                _pillRect.y = Mathf.Clamp(_panelRect.y, 8f, Screen.height - _pillRect.height - 8f);
            }
            if (GUILayout.Button(hotkey.ToString() + "隐藏", _headerSmallBtnStyle, GUILayout.Width(58f), GUILayout.Height(22f)))
            {
                _visible = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);

            string stateText = reloading
                ? "当前状态：正在热重载语音包，请稍候..."
                : "当前模式：" + GetDisplayModeName(current);
            GUILayout.Label(stateText, _labelStyle);
            GUILayout.Space(6f);

            bool prevEnabled = GUI.enabled;
            GUI.enabled = !reloading;

            DrawModeButton(
                VoiceRestoreMode.FullOriginal,
                current,
                "原版配音 (FullOriginal)",
                "老角色/有缘之客/剧情均使用旧声优");

            GUILayout.Space(4f);

            DrawModeButton(
                VoiceRestoreMode.HybridFallback,
                current,
                "智能混搭 (HybridFallback)",
                "空壳角色补原版，已重录角色用新版");

            GUILayout.Space(4f);

            DrawModeButton(
                VoiceRestoreMode.OfficialR18,
                current,
                "官方新版 (OfficialR18)",
                "3.5周年官方默认配音（便于对比）");

            GUI.enabled = prevEnabled;
            GUILayout.Space(8f);

            if (Plugin.RestoreVoiceActorNames != null)
            {
                bool nextActorNames = GUILayout.Toggle(
                    Plugin.RestoreVoiceActorNames.Value,
                    " 显示声优姓名（仅原版模式生效）",
                    _toggleStyle);

                if (nextActorNames != Plugin.RestoreVoiceActorNames.Value)
                {
                    Plugin.RestoreVoiceActorNames.Value = nextActorNames;
                    Plugin.Instance?.Config.Save();
                    _statusMessage = nextActorNames ? "已开启声优姓名显示（仅原版模式生效）" : "已按官方默认隐藏声优姓名";
                }
            }

            GUILayout.Space(6f);
            GUILayout.Label(_statusMessage, _labelStyle);
            GUILayout.Label("提示：首次切换会从CDN缓存；剧情/有缘之客需重进生效", _mutedLabelStyle);

            GUILayout.EndVertical();

            // Drag handle covers top header area
            GUI.DragWindow(new Rect(0f, 0f, _panelRect.width - 114f, 28f));
        }

        private void DrawModeButton(VoiceRestoreMode mode, VoiceRestoreMode current, string title, string desc)
        {
            bool isActive = mode == current;
            string prefix = isActive ? "● " : "○ ";
            GUIStyle style = isActive ? _modeBtnActiveStyle : _modeBtnStyle;

            if (GUILayout.Button(prefix + title + "\n    " + desc, style, GUILayout.Height(40f)))
            {
                SwitchMode(mode);
            }
        }

        private void SwitchMode(VoiceRestoreMode targetMode)
        {
            if (Plugin.Mode == null)
            {
                return;
            }

            if (Plugin.Mode.Value == targetMode)
            {
                _statusMessage = "当前已是 " + GetDisplayModeName(targetMode);
                return;
            }

            Plugin.Mode.Value = targetMode;
            Plugin.Instance?.Config.Save();

            if (VoiceRestorePatches.TryHotReloadLocalVoices(out _, out string msg))
            {
                _wasReloading = VoiceRestorePatches.IsReloading;
                _statusMessage = msg;
            }
            else
            {
                _statusMessage = msg;
            }
        }

        private void EnsurePositions()
        {
            if (_positionsInitialized)
            {
                return;
            }

            _positionsInitialized = true;
            _pillRect.x = Mathf.Max(8f, Screen.width - _pillRect.width - 16f);
            _panelRect.x = Mathf.Max(8f, Screen.width - _panelRect.width - 16f);
        }

        private void EnsureStyles()
        {
            if (_stylesInitialized)
            {
                return;
            }

            _stylesInitialized = true;
            _uiFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei" }, 13);
            if (_uiFont == null)
            {
                _uiFont = GUI.skin.font;
            }

            _panelBgTex = MakeSolidTex(new Color(0.09f, 0.10f, 0.14f, 0.94f));
            _pillBgTex = MakeSolidTex(new Color(0.11f, 0.13f, 0.18f, 0.88f));
            _btnBgTex = MakeSolidTex(new Color(0.17f, 0.19f, 0.25f, 0.95f));
            _btnHoverTex = MakeSolidTex(new Color(0.24f, 0.27f, 0.35f, 0.98f));
            _btnActiveTex = MakeSolidTex(new Color(0.18f, 0.42f, 0.68f, 0.98f));

            _pillButtonStyle = new GUIStyle(GUI.skin.button)
            {
                font = _uiFont,
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _pillButtonStyle.normal.background = _pillBgTex;
            _pillButtonStyle.normal.textColor = new Color(0.95f, 0.96f, 0.98f);
            _pillButtonStyle.hover.background = _btnHoverTex;
            _pillButtonStyle.hover.textColor = Color.white;
            _pillButtonStyle.active.background = _btnActiveTex;
            _pillButtonStyle.active.textColor = Color.white;

            _windowStyle = new GUIStyle(GUI.skin.window)
            {
                font = _uiFont,
                padding = new RectOffset(12, 12, 10, 10)
            };
            _windowStyle.normal.background = _panelBgTex;
            _windowStyle.onNormal.background = _panelBgTex;

            _headerTitleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _uiFont,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            _headerTitleStyle.normal.textColor = new Color(0.98f, 0.98f, 1f);

            _headerSmallBtnStyle = new GUIStyle(GUI.skin.button)
            {
                font = _uiFont,
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter
            };
            _headerSmallBtnStyle.normal.background = _btnBgTex;
            _headerSmallBtnStyle.normal.textColor = new Color(0.90f, 0.92f, 0.96f);
            _headerSmallBtnStyle.hover.background = _btnHoverTex;
            _headerSmallBtnStyle.hover.textColor = Color.white;

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                font = _uiFont,
                fontSize = 12,
                wordWrap = true
            };
            _labelStyle.normal.textColor = new Color(0.90f, 0.93f, 0.97f);

            _mutedLabelStyle = new GUIStyle(GUI.skin.label)
            {
                font = _uiFont,
                fontSize = 11,
                wordWrap = true
            };
            _mutedLabelStyle.normal.textColor = new Color(0.68f, 0.72f, 0.80f);

            _modeBtnStyle = new GUIStyle(GUI.skin.button)
            {
                font = _uiFont,
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 8, 4, 4)
            };
            _modeBtnStyle.normal.background = _btnBgTex;
            _modeBtnStyle.normal.textColor = new Color(0.88f, 0.91f, 0.96f);
            _modeBtnStyle.hover.background = _btnHoverTex;
            _modeBtnStyle.hover.textColor = Color.white;
            _modeBtnStyle.active.background = _btnActiveTex;

            _modeBtnActiveStyle = new GUIStyle(_modeBtnStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _modeBtnActiveStyle.normal.background = _btnActiveTex;
            _modeBtnActiveStyle.normal.textColor = Color.white;
            _modeBtnActiveStyle.hover.background = _btnActiveTex;

            _toggleStyle = new GUIStyle(GUI.skin.toggle)
            {
                font = _uiFont,
                fontSize = 12
            };
            _toggleStyle.normal.textColor = new Color(0.92f, 0.94f, 0.98f);
            _toggleStyle.hover.textColor = Color.white;
            _toggleStyle.onNormal.textColor = Color.white;
        }

        private static VoiceRestoreMode GetCurrentMode()
        {
            return Plugin.Mode != null ? Plugin.Mode.Value : VoiceRestoreMode.FullOriginal;
        }

        private static string GetShortModeName(VoiceRestoreMode mode)
        {
            switch (mode)
            {
                case VoiceRestoreMode.FullOriginal:
                    return "原版";
                case VoiceRestoreMode.HybridFallback:
                    return "混搭";
                case VoiceRestoreMode.OfficialR18:
                    return "官方";
                default:
                    return mode.ToString();
            }
        }

        private static string GetDisplayModeName(VoiceRestoreMode mode)
        {
            switch (mode)
            {
                case VoiceRestoreMode.FullOriginal:
                    return "原版配音 (FullOriginal)";
                case VoiceRestoreMode.HybridFallback:
                    return "智能混搭 (HybridFallback)";
                case VoiceRestoreMode.OfficialR18:
                    return "官方新版 (OfficialR18)";
                default:
                    return mode.ToString();
            }
        }

        private static void ClampRect(ref Rect rect)
        {
            float maxX = Mathf.Max(8f, Screen.width - rect.width - 8f);
            float maxY = Mathf.Max(8f, Screen.height - rect.height - 8f);
            rect.x = Mathf.Clamp(rect.x, 8f, maxX);
            rect.y = Mathf.Clamp(rect.y, 8f, maxY);
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                Destroy(tex);
                tex = null;
            }
        }
    }
}
