using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BD2VoiceRestore
{
    internal static class NativeSettingUIIntegration
    {
        private const string ClonedRowName = "BD2VoiceRestore_SettingRow";
        private const string ClonedQuestionBtnName = "BD2VoiceRestore_QuestionBtn";
        private const string ClonedTooltipName = "BD2VoiceRestore_Tooltip";
        private const string ClonedTooltipCloseName = "BD2VoiceRestore_TooltipClose";

        private const string TooltipTitleText = "语音包说明";
        private const string TooltipBodyText =
            "• 原版：全部老角色、有缘之客与剧情恢复旧版配音（无原版包的纯新角色自动回退新版）\n" +
            "• 混搭：被置空的角色与有缘之客补回旧版配音，官方已重录的角色保留新版配音\n" +
            "• 官方：使用3.5周年官方默认配音\n\n" +
            "切换后角色语音即时生效，剧情/有缘之客重新进入生效。";

        private sealed class ButtonSlot
        {
            public VoiceRestoreMode Mode;
            public GameObject ButtonGo;
            public CanvasGroup ActiveCanvasGroup;
            public GameObject GoEnable;
            public GameObject GoDisable;
        }

        private sealed class InjectedRowState
        {
            public GameObject RowRoot;
            public ButtonSlot[] Slots;
            public GameObject QuestionButtonGo;
            public TooltipUI ClonedTooltip;
            public GameObject ClonedTooltipCloseGo;
        }

        private static readonly Dictionary<int, InjectedRowState> InjectedRows = new Dictionary<int, InjectedRowState>();
        private static readonly (VoiceRestoreMode Mode, string Label)[] ModeOptions =
        {
            (VoiceRestoreMode.FullOriginal, "原版"),
            (VoiceRestoreMode.HybridFallback, "混搭"),
            (VoiceRestoreMode.OfficialR18, "官方")
        };

        private static readonly (string QuestionField, string TooltipField, string CloseField)[] TooltipSourceCandidates =
        {
            ("_btnTooltipSoundQuality", "_tooltipUISoundQuality", "_buttonTooltipSoundQuality"),
            ("_buttonTooltipSoundLoad", "_tooltipSoundLoad", "_buttonTooltipSoundLoadClose"),
            ("_buttonTooltipResolution", "_tooltip", "_buttonTooltipClose"),
            ("_buttonTooltipFPS", "_tooltipFPS", "_buttonTooltipFPSClose"),
            ("_buttonTooltipEnterScreen", "_tooltipEnterScreen", "_buttonTooltipEnterScreenClose")
        };

        private static FieldInfo _btnGameVoiceKrField;
        private static FieldInfo _goReverbPanelField;
        private static FieldInfo _btnUseReverbField;

        private static FieldInfo _sbGoButtonField;
        private static FieldInfo _sbCanvasGroupActiveField;
        private static FieldInfo _sbGoEnableField;
        private static FieldInfo _sbGoDisableField;
        private static bool _buttonFieldsResolved;

        private static MethodInfo _tooltipSetMethod;
        private static MethodInfo _tooltipCloseMethod;
        private static MethodInfo _tooltipGetIsActiveMethod;
        private static MethodInfo _tooltipAdjustPositionMethod;

        private static int _lastClickFrame = -1;
        private static int _lastTooltipClickFrame = -1;
        private static bool _loggedInjection;

        internal static int Apply(Harmony harmony)
        {
            int applied = 0;

            _btnGameVoiceKrField = AccessTools.Field(typeof(SettingUI), "_btnGameVoiceKR");
            _goReverbPanelField = AccessTools.Field(typeof(SettingUI), "_goReverbPanel");
            _btnUseReverbField = AccessTools.Field(typeof(SettingUI), "_btnUseReverb");

            _tooltipSetMethod = AccessTools.Method(
                typeof(TooltipUI),
                "SetTooltip",
                new[] { typeof(Transform), typeof(string), typeof(string) });
            _tooltipCloseMethod = AccessTools.Method(typeof(TooltipUI), "Close", Type.EmptyTypes);
            _tooltipGetIsActiveMethod = AccessTools.Method(typeof(TooltipUI), "get_IsActive", Type.EmptyTypes);
            _tooltipAdjustPositionMethod = AccessTools.Method(typeof(TooltipUI), "AdjustPosition", Type.EmptyTypes);

            applied += TryPatch(
                harmony,
                "SettingUI.Init",
                AccessTools.Method(typeof(SettingUI), "Init"),
                postfix: nameof(SettingUIInitOrRefreshPostfix));

            applied += TryPatch(
                harmony,
                "SettingUI.RefreshUI",
                AccessTools.Method(typeof(SettingUI), "RefreshUI"),
                postfix: nameof(SettingUIInitOrRefreshPostfix));

            applied += TryPatch(
                harmony,
                "SettingUI.OnClickUI",
                AccessTools.Method(typeof(SettingUI), "OnClickUI"),
                prefix: nameof(SettingUIOnClickUIPrefix));

            applied += TryPatch(
                harmony,
                "SettingUI.OnClickBackButton",
                AccessTools.Method(typeof(SettingUI), "OnClickBackButton"),
                prefix: nameof(SettingUIOnClickBackButtonPrefix));

            return applied;
        }

        private static int TryPatch(Harmony harmony, string label, MethodBase target, string prefix = null, string postfix = null)
        {
            if (target == null)
            {
                Plugin.Log?.LogWarning($"[SettingUI] Target method not found, skipping: {label}");
                return 0;
            }

            try
            {
                HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(NativeSettingUIIntegration), prefix) : null;
                HarmonyMethod post = postfix != null ? new HarmonyMethod(typeof(NativeSettingUIIntegration), postfix) : null;
                harmony.Patch(target, pre, post);
                return 1;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogError($"[SettingUI] Failed to patch {label}: {ex}");
                return 0;
            }
        }

        private static void SettingUIInitOrRefreshPostfix(SettingUI __instance)
        {
            if (__instance == null)
            {
                return;
            }

            try
            {
                EnsureInjected(__instance);
                RefreshRowVisuals(__instance);
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning($"[SettingUI] Failed to inject or refresh native row: {ex}");
            }
        }

        private static void SettingUIOnClickBackButtonPrefix(SettingUI __instance)
        {
            if (__instance != null)
            {
                CloseTooltip(__instance);
            }
        }

        private static bool SettingUIOnClickUIPrefix(SettingUI __instance, GameObject __0)
        {
            if (__instance == null || __0 == null)
            {
                return true;
            }

            if (!InjectedRows.TryGetValue(__instance.GetInstanceID(), out InjectedRowState state) || state == null)
            {
                return true;
            }

            if (state.QuestionButtonGo != null &&
                (__0 == state.QuestionButtonGo || __0.transform.IsChildOf(state.QuestionButtonGo.transform)))
            {
                OpenTooltip(__instance);
                return false;
            }

            if (state.ClonedTooltipCloseGo != null &&
                (__0 == state.ClonedTooltipCloseGo || __0.transform.IsChildOf(state.ClonedTooltipCloseGo.transform)))
            {
                CloseTooltip(__instance);
                return false;
            }

            if (state.Slots != null)
            {
                for (int i = 0; i < state.Slots.Length; i++)
                {
                    ButtonSlot slot = state.Slots[i];
                    if (slot?.ButtonGo == null)
                    {
                        continue;
                    }

                    if (__0 == slot.ButtonGo || __0.transform.IsChildOf(slot.ButtonGo.transform))
                    {
                        HandleModeClick(__instance, slot.Mode);
                        return false;
                    }
                }
            }

            return true;
        }

        private static void EnsureInjected(SettingUI ui)
        {
            PruneDeadEntries();

            int id = ui.GetInstanceID();
            if (InjectedRows.TryGetValue(id, out InjectedRowState existing) && existing?.RowRoot != null)
            {
                return;
            }

            object templateBtnObj = _btnGameVoiceKrField?.GetValue(ui);
            GameObject templateBtnGo = ExtractButtonGo(templateBtnObj, out CanvasGroup tplCg, out GameObject tplEn, out GameObject tplDis);
            GameObject templateRow = null;
            Transform templateBtnContainer = null;

            if (templateBtnGo != null && templateBtnGo.transform.parent != null)
            {
                templateBtnContainer = templateBtnGo.transform.parent;
                templateRow = FindRowRootFromContainer(templateBtnContainer);
            }

            if (templateRow == null || templateBtnContainer == null)
            {
                templateRow = _goReverbPanelField?.GetValue(ui) as GameObject;
                object reverbBtnObj = _btnUseReverbField?.GetValue(ui);
                GameObject reverbBtnGo = ExtractButtonGo(reverbBtnObj, out tplCg, out tplEn, out tplDis);
                if (reverbBtnGo != null && reverbBtnGo.transform.parent != null)
                {
                    templateBtnContainer = reverbBtnGo.transform.parent;
                    templateBtnGo = reverbBtnGo;
                    if (templateRow == null)
                    {
                        templateRow = FindRowRootFromContainer(templateBtnContainer);
                    }
                }
            }

            if (templateRow == null || templateRow.transform.parent == null || templateBtnContainer == null || templateBtnGo == null)
            {
                Plugin.Log?.LogWarning("[SettingUI] Could not locate template voice row in SettingUI.");
                return;
            }

            string btnContainerRelPath = GetRelativePath(templateRow.transform, templateBtnContainer);
            string cgRelPath = tplCg != null ? GetRelativePath(templateBtnGo.transform, tplCg.transform) : null;
            string enRelPath = tplEn != null ? GetRelativePath(templateBtnGo.transform, tplEn.transform) : null;
            string disRelPath = tplDis != null ? GetRelativePath(templateBtnGo.transform, tplDis.transform) : null;

            Transform existingTransform = templateRow.transform.parent.Find(ClonedRowName);
            GameObject row = existingTransform != null
                ? existingTransform.gameObject
                : UnityEngine.Object.Instantiate(templateRow, templateRow.transform.parent);

            row.name = ClonedRowName;
            row.transform.SetSiblingIndex(templateRow.transform.GetSiblingIndex() + 1);
            row.SetActive(true);

            // Remove BD2 localization components so labels won't be overwritten
            StripLocalTextConverters(row);

            // Hide any cloned tooltip icons/buttons from the template row itself
            Transform[] allTransforms = row.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t != null && t != row.transform && t.name.IndexOf("Tooltip", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    t.gameObject.SetActive(false);
                }
            }

            Transform clonedBtnContainer = string.IsNullOrEmpty(btnContainerRelPath)
                ? row.transform
                : row.transform.Find(btnContainerRelPath);

            if (clonedBtnContainer == null)
            {
                Plugin.Log?.LogWarning("[SettingUI] Cloned button container missing.");
                UnityEngine.Object.Destroy(row);
                return;
            }

            // Set row title (only text components outside the button container)
            Component primaryTitleText = SetRowTitleTexts(row.transform, clonedBtnContainer, "语音包");

            // Collect direct children of button container; ensure at least 3 buttons
            var btnChildren = new List<GameObject>();
            for (int i = 0; i < clonedBtnContainer.childCount; i++)
            {
                btnChildren.Add(clonedBtnContainer.GetChild(i).gameObject);
            }

            if (btnChildren.Count == 0)
            {
                Plugin.Log?.LogWarning("[SettingUI] No button children inside cloned button container.");
                UnityEngine.Object.Destroy(row);
                return;
            }

            while (btnChildren.Count < ModeOptions.Length)
            {
                GameObject extra = UnityEngine.Object.Instantiate(btnChildren[0], clonedBtnContainer);
                extra.name = btnChildren[0].name + "_Extra" + btnChildren.Count;
                btnChildren.Add(extra);
            }

            var slots = new ButtonSlot[ModeOptions.Length];
            for (int i = 0; i < btnChildren.Count; i++)
            {
                GameObject btnGo = btnChildren[i];
                if (i >= ModeOptions.Length)
                {
                    btnGo.SetActive(false);
                    continue;
                }

                (VoiceRestoreMode mode, string label) = ModeOptions[i];
                btnGo.name = "BD2VoiceRestore_Btn_" + mode;
                btnGo.SetActive(true);

                SetAllTexts(btnGo, label);
                VoiceRestoreMode capturedMode = mode;
                WireButtonClick(btnGo, () => HandleModeClick(ui, capturedMode));

                slots[i] = new ButtonSlot
                {
                    Mode = mode,
                    ButtonGo = btnGo,
                    ActiveCanvasGroup = ResolveCanvasGroup(btnGo.transform, cgRelPath),
                    GoEnable = ResolveChildObject(btnGo.transform, enRelPath, "Image - Enable", "Image - On"),
                    GoDisable = ResolveChildObject(btnGo.transform, disRelPath, "Image - Disable", "Image - Off")
                };
            }

            var state = new InjectedRowState
            {
                RowRoot = row,
                Slots = slots
            };

            SetupQuestionTooltip(ui, row, primaryTitleText, state);
            InjectedRows[id] = state;

            if (row.transform.parent is RectTransform parentRt)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
                if (parentRt.parent is RectTransform grandParentRt)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(grandParentRt);
                }
            }

            if (!_loggedInjection)
            {
                _loggedInjection = true;
                Plugin.Log?.LogInfo($"[SettingUI] Injected native voice pack selector row beneath {templateRow.name} (TooltipAttached={state.QuestionButtonGo != null && state.ClonedTooltip != null})");
            }
        }

        private static void SetupQuestionTooltip(SettingUI ui, GameObject row, Component primaryTitleText, InjectedRowState state)
        {
            if (primaryTitleText == null || _tooltipSetMethod == null)
            {
                return;
            }

            if (!FindOfficialTooltipSource(ui, out GameObject srcQuestionBtn, out TooltipUI srcTooltip, out GameObject srcCloseBackdrop))
            {
                Plugin.Log?.LogWarning("[SettingUI] No official TooltipUI source found on SettingUI; skipping '?' button.");
                return;
            }

            Transform titleTransform = primaryTitleText.transform;
            Transform titleParent = titleTransform.parent != null ? titleTransform.parent : row.transform;

            if (primaryTitleText is Graphic titleGraphic)
            {
                titleGraphic.raycastTarget = false;
            }

            Transform existingQ = titleParent.Find(ClonedQuestionBtnName);
            GameObject qBtnGo = existingQ != null
                ? existingQ.gameObject
                : UnityEngine.Object.Instantiate(srcQuestionBtn, titleParent);

            qBtnGo.name = ClonedQuestionBtnName;
            qBtnGo.SetActive(true);
            StripLocalTextConverters(qBtnGo);

            if (titleParent.GetComponent<HorizontalLayoutGroup>() != null)
            {
                qBtnGo.transform.SetSiblingIndex(titleTransform.GetSiblingIndex() + 1);
            }
            else if (titleTransform is RectTransform titleRect && qBtnGo.transform is RectTransform qRect)
            {
                qRect.anchorMin = titleRect.anchorMin;
                qRect.anchorMax = titleRect.anchorMax;
                qRect.pivot = new Vector2(0f, 0.5f);
                qRect.localScale = Vector3.one;

                float textWidth = MeasureTitleWidth(primaryTitleText, titleRect, "语音包");
                float titleLeftX = titleRect.anchoredPosition.x - (titleRect.rect.width * titleRect.pivot.x);
                float titleCenterY = titleRect.anchoredPosition.y + ((0.5f - titleRect.pivot.y) * titleRect.rect.height);
                qRect.anchoredPosition = new Vector2(titleLeftX + textWidth + 10f, titleCenterY);
                qBtnGo.transform.SetAsLastSibling();
            }

            EnsureClickableButton(qBtnGo, () => OpenTooltip(ui));

            Transform overlayRoot = ui.transform;

            GameObject clonedCloseGo = null;
            if (srcCloseBackdrop != null)
            {
                Transform existingClose = overlayRoot.Find(ClonedTooltipCloseName);
                clonedCloseGo = existingClose != null
                    ? existingClose.gameObject
                    : UnityEngine.Object.Instantiate(srcCloseBackdrop, overlayRoot);

                clonedCloseGo.name = ClonedTooltipCloseName;
                if (clonedCloseGo.transform is RectTransform closeRect)
                {
                    closeRect.anchorMin = Vector2.zero;
                    closeRect.anchorMax = Vector2.one;
                    closeRect.offsetMin = Vector2.zero;
                    closeRect.offsetMax = Vector2.zero;
                    closeRect.localScale = Vector3.one;
                }
                clonedCloseGo.SetActive(false);
                EnsureClickableButton(clonedCloseGo, () => CloseTooltip(ui));
            }

            Transform existingTooltip = overlayRoot.Find(ClonedTooltipName);
            TooltipUI clonedTooltip = existingTooltip != null
                ? existingTooltip.GetComponent<TooltipUI>()
                : UnityEngine.Object.Instantiate(srcTooltip, overlayRoot);

            if (clonedTooltip != null)
            {
                clonedTooltip.gameObject.name = ClonedTooltipName;
                clonedTooltip.transform.localScale = Vector3.one;
                StripLocalTextConverters(clonedTooltip.gameObject);
                InvokeTooltipClose(clonedTooltip);
            }

            state.QuestionButtonGo = qBtnGo;
            state.ClonedTooltip = clonedTooltip;
            state.ClonedTooltipCloseGo = clonedCloseGo;
        }

        private static void EnsureClickableButton(GameObject targetGo, Action onClick)
        {
            Graphic[] graphics = targetGo.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] != null)
                {
                    graphics[i].raycastTarget = true;
                }
            }

            Button[] buttons = targetGo.GetComponentsInChildren<Button>(true);
            if (buttons.Length == 0)
            {
                Button added = targetGo.AddComponent<Button>();
                added.transition = Selectable.Transition.None;
                added.onClick.AddListener(() => onClick());
            }
            else
            {
                WireButtonClick(targetGo, onClick);
            }
        }

        private static bool FindOfficialTooltipSource(
            SettingUI ui,
            out GameObject questionBtnGo,
            out TooltipUI tooltipUi,
            out GameObject closeBackdropGo)
        {
            questionBtnGo = null;
            tooltipUi = null;
            closeBackdropGo = null;

            for (int i = 0; i < TooltipSourceCandidates.Length; i++)
            {
                (string qName, string tName, string cName) = TooltipSourceCandidates[i];
                GameObject q = AccessTools.Field(typeof(SettingUI), qName)?.GetValue(ui) as GameObject;
                TooltipUI t = AccessTools.Field(typeof(SettingUI), tName)?.GetValue(ui) as TooltipUI;
                GameObject c = AccessTools.Field(typeof(SettingUI), cName)?.GetValue(ui) as GameObject;

                if (q != null && t != null)
                {
                    questionBtnGo = q;
                    tooltipUi = t;
                    closeBackdropGo = c;
                    return true;
                }
            }

            return false;
        }

        private static float MeasureTitleWidth(Component titleTextComp, RectTransform titleRect, string text)
        {
            if (titleTextComp is TMP_Text tmp)
            {
                tmp.ForceMeshUpdate();
                Vector2 pref = tmp.GetPreferredValues(text);
                if (pref.x > 1f)
                {
                    return pref.x;
                }
            }
            else if (titleTextComp is Text legacy)
            {
                if (legacy.preferredWidth > 1f)
                {
                    return legacy.preferredWidth;
                }
            }

            return titleRect != null && titleRect.rect.width > 1f ? titleRect.rect.width : 64f;
        }

        private static void OpenTooltip(SettingUI ui)
        {
            if (Time.frameCount == _lastTooltipClickFrame)
            {
                return;
            }
            _lastTooltipClickFrame = Time.frameCount;

            if (ui == null || !InjectedRows.TryGetValue(ui.GetInstanceID(), out InjectedRowState state) || state?.ClonedTooltip == null)
            {
                return;
            }

            if (IsTooltipActive(state.ClonedTooltip))
            {
                CloseTooltipInternal(state);
                return;
            }

            try
            {
                if (Plugin.EnableDebugLogs != null && Plugin.EnableDebugLogs.Value)
                {
                    Plugin.Log?.LogInfo("[SettingUI] Opening voice pack tooltip.");
                }

                if (state.ClonedTooltipCloseGo != null)
                {
                    state.ClonedTooltipCloseGo.SetActive(true);
                    state.ClonedTooltipCloseGo.transform.SetAsLastSibling();
                }

                state.ClonedTooltip.gameObject.SetActive(true);
                Transform anchor = state.QuestionButtonGo != null ? state.QuestionButtonGo.transform : state.RowRoot.transform;
                _tooltipSetMethod?.Invoke(state.ClonedTooltip, new object[] { anchor, TooltipTitleText, TooltipBodyText });
                _tooltipAdjustPositionMethod?.Invoke(state.ClonedTooltip, null);
                state.ClonedTooltip.transform.SetAsLastSibling();
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning($"[SettingUI] Failed to open tooltip: {ex}");
                CloseTooltipInternal(state);
            }
        }

        private static void CloseTooltip(SettingUI ui)
        {
            if (Time.frameCount == _lastTooltipClickFrame)
            {
                return;
            }
            _lastTooltipClickFrame = Time.frameCount;

            if (ui != null && InjectedRows.TryGetValue(ui.GetInstanceID(), out InjectedRowState state) && state != null)
            {
                CloseTooltipInternal(state);
            }
        }

        private static void CloseTooltipInternal(InjectedRowState state)
        {
            if (state.ClonedTooltipCloseGo != null)
            {
                state.ClonedTooltipCloseGo.SetActive(false);
            }
            if (state.ClonedTooltip != null)
            {
                InvokeTooltipClose(state.ClonedTooltip);
            }
        }

        private static bool IsTooltipActive(TooltipUI tooltip)
        {
            if (tooltip == null)
            {
                return false;
            }

            if (_tooltipGetIsActiveMethod != null)
            {
                try
                {
                    object val = _tooltipGetIsActiveMethod.Invoke(tooltip, null);
                    if (val is bool b)
                    {
                        return b;
                    }
                }
                catch
                {
                    // ignore and fall back to activeSelf
                }
            }

            return tooltip.gameObject.activeSelf;
        }

        private static void InvokeTooltipClose(TooltipUI tooltip)
        {
            if (tooltip == null)
            {
                return;
            }

            try
            {
                if (_tooltipCloseMethod != null)
                {
                    _tooltipCloseMethod.Invoke(tooltip, null);
                }
                else
                {
                    tooltip.gameObject.SetActive(false);
                }
            }
            catch
            {
                tooltip.gameObject.SetActive(false);
            }
        }

        private static void HandleModeClick(SettingUI ui, VoiceRestoreMode targetMode)
        {
            if (Time.frameCount == _lastClickFrame)
            {
                return;
            }
            _lastClickFrame = Time.frameCount;

            if (Plugin.Mode == null)
            {
                return;
            }

            if (VoiceRestorePatches.IsReloading)
            {
                Plugin.Log?.LogInfo("[SettingUI] Ignored mode switch while voice banks are still loading.");
                return;
            }

            if (Plugin.Mode.Value == targetMode)
            {
                RefreshRowVisuals(ui);
                return;
            }

            Plugin.Mode.Value = targetMode;
            Plugin.Instance?.Config.Save();
            RefreshRowVisuals(ui);

            VoiceRestorePatches.TryHotReloadLocalVoices(out _, out string statusMsg);
            Plugin.Log?.LogInfo($"[SettingUI] Switched Mode={targetMode}. {statusMsg}");
        }

        private static void RefreshRowVisuals(SettingUI ui)
        {
            if (ui == null || !InjectedRows.TryGetValue(ui.GetInstanceID(), out InjectedRowState state) || state?.Slots == null)
            {
                return;
            }

            VoiceRestoreMode current = Plugin.Mode != null ? Plugin.Mode.Value : VoiceRestoreMode.FullOriginal;
            for (int i = 0; i < state.Slots.Length; i++)
            {
                ButtonSlot slot = state.Slots[i];
                if (slot == null)
                {
                    continue;
                }

                bool isActive = slot.Mode == current;
                if (slot.ActiveCanvasGroup != null)
                {
                    slot.ActiveCanvasGroup.alpha = isActive ? 1f : 0.15f;
                }
                else
                {
                    if (slot.GoEnable != null)
                    {
                        slot.GoEnable.SetActive(isActive);
                    }
                    if (slot.GoDisable != null)
                    {
                        slot.GoDisable.SetActive(!isActive);
                    }
                }
            }
        }

        private static GameObject ExtractButtonGo(
            object settingButtonObj,
            out CanvasGroup activeCanvasGroup,
            out GameObject goEnable,
            out GameObject goDisable)
        {
            activeCanvasGroup = null;
            goEnable = null;
            goDisable = null;

            if (settingButtonObj == null)
            {
                return null;
            }

            if (!_buttonFieldsResolved)
            {
                _buttonFieldsResolved = true;
                Type t = settingButtonObj.GetType();
                _sbGoButtonField = AccessTools.Field(t, "_goButton");
                _sbCanvasGroupActiveField = AccessTools.Field(t, "_canvasGroupActive");
                _sbGoEnableField = AccessTools.Field(t, "_goEnable");
                _sbGoDisableField = AccessTools.Field(t, "_goDisable");
            }

            GameObject go = _sbGoButtonField?.GetValue(settingButtonObj) as GameObject;
            activeCanvasGroup = _sbCanvasGroupActiveField?.GetValue(settingButtonObj) as CanvasGroup;
            goEnable = _sbGoEnableField?.GetValue(settingButtonObj) as GameObject;
            goDisable = _sbGoDisableField?.GetValue(settingButtonObj) as GameObject;
            return go;
        }

        private static GameObject FindRowRootFromContainer(Transform btnContainer)
        {
            Transform cur = btnContainer;
            for (int i = 0; i < 4 && cur != null && cur.parent != null; i++)
            {
                if (cur.parent.GetComponent<VerticalLayoutGroup>() != null)
                {
                    return cur.gameObject;
                }
                cur = cur.parent;
            }
            return btnContainer.parent != null ? btnContainer.parent.gameObject : null;
        }

        private static void StripLocalTextConverters(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            LocalTextConverter[] converters = root.GetComponentsInChildren<LocalTextConverter>(true);
            for (int i = 0; i < converters.Length; i++)
            {
                UnityEngine.Object.DestroyImmediate(converters[i]);
            }
        }

        private static void WireButtonClick(GameObject targetGo, Action onClick)
        {
            if (targetGo == null || onClick == null)
            {
                return;
            }

            Button[] buttons = targetGo.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null)
                {
                    continue;
                }

                btn.onClick = new Button.ButtonClickedEvent();
                btn.onClick.AddListener(() => onClick());
            }
        }

        private static Component SetRowTitleTexts(Transform rowRoot, Transform btnContainer, string title)
        {
            Component primary = null;
            TMP_Text[] tmpTexts = rowRoot.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmpTexts.Length; i++)
            {
                TMP_Text t = tmpTexts[i];
                if (t == null || t.transform.IsChildOf(btnContainer))
                {
                    continue;
                }
                if (primary == null)
                {
                    t.text = title;
                    primary = t;
                }
                else
                {
                    t.text = string.Empty;
                }
            }

            if (primary == null)
            {
                Text[] legacyTexts = rowRoot.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < legacyTexts.Length; i++)
                {
                    Text t = legacyTexts[i];
                    if (t == null || t.transform.IsChildOf(btnContainer))
                    {
                        continue;
                    }
                    if (primary == null)
                    {
                        t.text = title;
                        primary = t;
                    }
                    else
                    {
                        t.text = string.Empty;
                    }
                }
            }

            return primary;
        }

        private static void SetAllTexts(GameObject root, string label)
        {
            TMP_Text[] tmpTexts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmpTexts.Length; i++)
            {
                if (tmpTexts[i] != null)
                {
                    tmpTexts[i].text = label;
                }
            }

            Text[] legacyTexts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < legacyTexts.Length; i++)
            {
                if (legacyTexts[i] != null)
                {
                    legacyTexts[i].text = label;
                }
            }
        }

        private static CanvasGroup ResolveCanvasGroup(Transform root, string relPath)
        {
            if (relPath != null)
            {
                Transform t = relPath.Length == 0 ? root : root.Find(relPath);
                if (t != null)
                {
                    CanvasGroup cg = t.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        return cg;
                    }
                }
            }
            return root.GetComponent<CanvasGroup>();
        }

        private static GameObject ResolveChildObject(Transform root, string relPath, string fallback1, string fallback2)
        {
            if (relPath != null)
            {
                Transform t = relPath.Length == 0 ? root : root.Find(relPath);
                if (t != null)
                {
                    return t.gameObject;
                }
            }

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                string n = children[i].name;
                if (string.Equals(n, fallback1, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(n, fallback2, StringComparison.OrdinalIgnoreCase))
                {
                    return children[i].gameObject;
                }
            }

            return null;
        }

        private static string GetRelativePath(Transform ancestor, Transform descendant)
        {
            if (ancestor == null || descendant == null)
            {
                return null;
            }
            if (ancestor == descendant)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            Transform cur = descendant;
            while (cur != null && cur != ancestor)
            {
                parts.Add(cur.name);
                cur = cur.parent;
            }

            if (cur != ancestor)
            {
                return null;
            }

            parts.Reverse();
            return string.Join("/", parts);
        }

        private static void PruneDeadEntries()
        {
            List<int> deadKeys = null;
            foreach (KeyValuePair<int, InjectedRowState> kv in InjectedRows)
            {
                if (kv.Value?.RowRoot == null)
                {
                    if (deadKeys == null)
                    {
                        deadKeys = new List<int>();
                    }
                    deadKeys.Add(kv.Key);
                }
            }

            if (deadKeys != null)
            {
                for (int i = 0; i < deadKeys.Count; i++)
                {
                    InjectedRows.Remove(deadKeys[i]);
                }
            }
        }
    }
}
