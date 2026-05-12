using Common.CommonUI;
using ExposureUnnoticed2.ObjectUI.PcMenuPanel;
using HadakaCoat.ObjectsUi.Common.Button;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace SecretMassacreDoom.Patches;

[HarmonyPatch(typeof(PcMenuPanelView))]
internal static class PcMenuPanelPatches
{
    private const string DoomButtonName = "DoomButton";

    [HarmonyPostfix]
    [HarmonyPatch(nameof(PcMenuPanelView.Initialize))]
    private static void Initialize_Postfix(PcMenuPanelView __instance)
    {
        try
        {
            InjectDoomButton(__instance);
        }
        catch (System.Exception ex)
        {
            Plugin.Log.LogError($"Failed to inject DOOM button: {ex}");
        }
    }

    private static void InjectDoomButton(PcMenuPanelView panel)
    {
        var template = panel.skillSwitchButton;
        if (template == null)
        {
            Plugin.Log.LogWarning("skillSwitchButton is null; cannot clone");
            return;
        }

        var parent = template.transform.parent;
        if (parent != null && parent.Find(DoomButtonName) != null)
        {
            return;
        }

        var clone = Object.Instantiate(template, parent);
        clone.name = DoomButtonName;

        StripLocalizers(clone);
        SetLabelText(clone, "DOOMで遊ぶ");
        RegisterDoomClick(clone);
        ExpandBackground(panel.transform);
        RepositionPanel(panel.transform);

        var oldArr = panel.buttonss;
        var oldLen = oldArr?.Length ?? 0;
        var newArr = new Il2CppReferenceArray<Button>(oldLen + 1);
        for (int i = 0; i < oldLen; i++)
        {
            newArr[i] = oldArr[i];
        }
        newArr[oldLen] = clone;
        panel.buttonss = newArr;

        Plugin.Log.LogInfo($"DOOM button injected ({newArr.Length} buttons total)");
    }

    private static void OnClickDoom()
    {
        Plugin.Log.LogInfo("[DOOM] play requested");
        DoomController.Toggle();
    }

    private static void RegisterDoomClick(Button clone)
    {
        // Inspector で設定された persistent listener (OnClickSwitchSkill) を含めて完全リセット
        clone.onClick = new Button.ButtonClickedEvent();

        var buttonView = clone.GetComponent<ButtonView>();
        if (buttonView == null)
        {
            Plugin.Log.LogWarning("ButtonView not on clone; falling back to Unity onClick");
            clone.onClick.AddListener((UnityEngine.Events.UnityAction)OnClickDoom);
            return;
        }

        // ButtonView の Awake で onClick.AddListener(OnClick) が走っているかは不明なので、明示的に経路を張る
        clone.onClick.AddListener((UnityEngine.Events.UnityAction)(() => buttonView.OnClick()));

        buttonView.onClick = null;
        buttonView.sendOnClickNotify = null;
        var il2cppAction = DelegateSupport.ConvertDelegate<Il2CppSystem.Action>(
            (System.Action)OnClickDoom
        );
        buttonView.RegisterAction(il2cppAction);
        Plugin.Log.LogInfo("DOOM click registered (Button.onClick replaced)");
    }

    private static void RepositionPanel(Transform panelRoot)
    {
        var p = panelRoot.position;
        panelRoot.position = new Vector3(2350f, p.y, p.z);
        Plugin.Log.LogInfo($"Panel position {p} -> {panelRoot.position}");
    }

    private static void ExpandBackground(Transform panelRoot)
    {
        Transform bg = null;
        var all = panelRoot.GetComponentsInChildren(Il2CppType.Of<Transform>(), true);
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i].Cast<Transform>();
            if (
                t.name == "Background"
                && t.parent != null
                && t.parent.name == "AnimationBaseTarget"
            )
            {
                bg = t;
                break;
            }
        }
        if (bg == null)
        {
            Plugin.Log.LogWarning("AnimationBaseTarget/Background not found in panel tree");
            return;
        }
        var rt = bg.GetComponent<RectTransform>();
        if (rt == null)
        {
            Plugin.Log.LogWarning("Background has no RectTransform");
            return;
        }
        var sd = rt.sizeDelta;
        rt.sizeDelta = new Vector2(sd.x, 510.25f);
        Plugin.Log.LogInfo($"Background sizeDelta {sd} -> {rt.sizeDelta}");
    }

    private static void StripLocalizers(Button clone)
    {
        var found = clone.GetComponentsInChildren(Il2CppType.Of<CommonTextView>(), true);
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] == null)
                continue;
            Object.DestroyImmediate(found[i]);
        }
    }

    private static void SetLabelText(Button clone, string text)
    {
        var tmpType = Il2CppType.Of<TMPro.TextMeshProUGUI>();
        var found = clone.GetComponentInChildren(tmpType, true);
        if (found != null)
        {
            var tmp = found.Cast<TMPro.TextMeshProUGUI>();
            tmp.text = text;
            Plugin.Log.LogInfo($"Set TMP text on '{tmp.gameObject.name}' -> {tmp.text}");
            return;
        }
        Plugin.Log.LogWarning("No TextMeshProUGUI found via Il2CppType lookup");
    }
}
