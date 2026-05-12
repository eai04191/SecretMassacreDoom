using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace SecretMassacreDoom;

internal static class CameraController
{
    private static GameObject _ownCarrier;
    private static Camera _ownCam;
    private static readonly List<Camera> _disabledCams = new();
    private static readonly List<AudioListener> _disabledListeners = new();
    private static bool _engaged;

    public static void EnterCinematic(GameObject screen)
    {
        if (_engaged)
            return;
        if (!(Plugin.CameraMoveEnabled?.Value ?? true))
        {
            Plugin.Log.LogInfo("[Cam] CameraMoveEnabled=false, skipping");
            return;
        }

        var main = Camera.main;
        if (main == null)
        {
            Plugin.Log.LogWarning("[Cam] Camera.main not found, skipping cinematic");
            return;
        }
        Plugin.Log.LogInfo(
            $"[Cam] saving main='{main.gameObject.name}' parent='{(main.transform.parent != null ? main.transform.parent.name : "(none)")}'"
        );

        // 既存 Camera を Disable (Manaka 側の look スクリプトが Camera.transform を上書きしても影響しない)
        // ただし targetTexture を持つ Camera (RenderTexture 出力用 = 顔表示などの UI 用) は生かす。
        // Disable すると Animator の Culling で SkinnedMesh のアイドルアニメまで止まるため。
        var cams = Object.FindObjectsOfType(Il2CppType.Of<Camera>());
        int skippedRt = 0;
        foreach (var obj in cams)
        {
            var c = obj.Cast<Camera>();
            if (c == null || !c.enabled)
                continue;
            if (c.targetTexture != null)
            {
                skippedRt++;
                continue;
            }
            _disabledCams.Add(c);
            c.enabled = false;
        }
        // 既存 AudioListener を全 Disable (自前 AudioListener と二重にならないように)
        var listeners = Object.FindObjectsOfType(Il2CppType.Of<AudioListener>());
        foreach (var obj in listeners)
        {
            var l = obj.Cast<AudioListener>();
            if (l != null && l.enabled)
            {
                _disabledListeners.Add(l);
                l.enabled = false;
            }
        }
        Plugin.Log.LogInfo(
            $"[Cam] disabled cams={_disabledCams.Count} (skipped RT cams={skippedRt}) listeners={_disabledListeners.Count}"
        );

        // 自前 Camera を生成 (Manaka スクリプトに参照されないので transform が上書きされない)
        _ownCarrier = new GameObject("SecretMassacreDoomCamera");
        Object.DontDestroyOnLoad(_ownCarrier);
        _ownCam = _ownCarrier.AddComponent<Camera>();
        _ownCam.clearFlags = CameraClearFlags.SolidColor;
        _ownCam.backgroundColor = Color.black;
        _ownCam.nearClipPlane = 0.01f;
        _ownCam.farClipPlane = 100f;
        _ownCam.fieldOfView = 60f;
        _ownCam.depth = 100; // 上に描画
        _ownCarrier.AddComponent<AudioListener>();

        CopyPostProcessing(main, _ownCarrier);

        // PC 画面前に配置。Manaka PC では screen.transform.up が画面の法線方向 (検証済)
        var screenT = screen.transform;
        var distance = Plugin.CameraDistance?.Value ?? 0.4f;
        var height = Plugin.CameraHeight?.Value ?? 0.1f;
        var pcPos = screenT.position;
        var pcFwd = screenT.up;
        _ownCarrier.transform.position = pcPos + pcFwd * distance + Vector3.up * height;
        _ownCarrier.transform.rotation = Quaternion.LookRotation(-pcFwd, Vector3.up);

        Plugin.Log.LogInfo(
            $"[Cam] own cam at pos={_ownCarrier.transform.position} screen.pos={pcPos} screen.up={pcFwd}"
        );
        _engaged = true;
    }

    private static void CopyPostProcessing(Camera srcCam, GameObject dstGo)
    {
        try
        {
            var src = srcCam.GetComponent<PostProcessLayer>();
            if (src == null)
            {
                Plugin.Log.LogInfo(
                    "[Cam] no PostProcessLayer on main camera; skipping post-process copy"
                );
                return;
            }
            var dst = dstGo.AddComponent<PostProcessLayer>();
            if (src.m_Resources != null)
            {
                dst.Init(src.m_Resources);
            }
            dst.volumeLayer = src.volumeLayer;
            dst.volumeTrigger = src.volumeTrigger != null ? src.volumeTrigger : dstGo.transform;
            dst.antialiasingMode = src.antialiasingMode;
            dst.stopNaNPropagation = src.stopNaNPropagation;
            dst.finalBlitToCameraTarget = src.finalBlitToCameraTarget;
            Plugin.Log.LogInfo(
                $"[Cam] PostProcessLayer copied (volumeLayer={(int)src.volumeLayer}, AA={src.antialiasingMode})"
            );
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogWarning($"[Cam] PostProcessLayer copy failed: {e.Message}");
        }
    }

    public static void ExitCinematic()
    {
        if (!_engaged)
            return;
        try
        {
            if (_ownCarrier != null)
            {
                Object.Destroy(_ownCarrier);
                _ownCarrier = null;
                _ownCam = null;
            }
            foreach (var c in _disabledCams)
            {
                if (c != null)
                    c.enabled = true;
            }
            foreach (var l in _disabledListeners)
            {
                if (l != null)
                    l.enabled = true;
            }
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogWarning($"[Cam] restore: {e.Message}");
        }
        _disabledCams.Clear();
        _disabledListeners.Clear();
        _engaged = false;
    }
}
