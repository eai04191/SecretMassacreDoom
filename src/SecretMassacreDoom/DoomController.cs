using System.Collections.Generic;
using System.IO;
using ExposureUnnoticed2.Object3D.Player.Scripts;
using Il2CppInterop.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SecretMassacreDoom;

internal static class DoomController
{
    private const string ScreenPath = "Level/pc_v1/screen";
    private const int MaterialIndex = 1;

    private static DoomDriver _driver;
    private static GameObject _carrier;
    private static readonly List<InputActionAsset> _disabledActions = new();

    public static bool IsRunning => _driver != null;

    public static void Toggle()
    {
        if (_driver == null)
            Launch();
        else
            Stop();
    }

    public static void RequestStop() => Stop();

    private static void Launch()
    {
        var screen = GameObject.Find(ScreenPath);
        if (screen == null)
        {
            Plugin.Log.LogError($"[DOOM] '{ScreenPath}' not found");
            return;
        }

        var mr = screen.GetComponent<MeshRenderer>();
        if (mr == null)
        {
            Plugin.Log.LogError($"[DOOM] MeshRenderer missing on {ScreenPath}");
            return;
        }

        var materials = mr.materials;
        if (materials.Length <= MaterialIndex)
        {
            Plugin.Log.LogError(
                $"[DOOM] materials[{MaterialIndex}] out of range (length={materials.Length})"
            );
            return;
        }
        var mat = materials[MaterialIndex];

        var wadPath = ResolveWadPath();
        if (wadPath == null)
        {
            Plugin.Log.LogError("[DOOM] WAD file not found in plugin directory");
            return;
        }
        Plugin.Log.LogInfo($"[DOOM] using WAD: {wadPath}");

        DisableSceneInputs();
        CameraController.EnterCinematic(screen);
        TryEnableFaceOverride();

        _carrier = new GameObject("SecretMassacreDoomDriver");
        Object.DontDestroyOnLoad(_carrier);
        _driver = _carrier.AddComponent<DoomDriver>();

        if (!_driver.Boot(wadPath, mat))
        {
            Stop();
            return;
        }
        mr.materials = materials;
    }

    private static void Stop()
    {
        if (_driver != null)
            _driver.Shutdown();
        if (_carrier != null)
        {
            Object.Destroy(_carrier);
            _carrier = null;
        }
        _driver = null;
        FaceOverrideController.Disable();
        CameraController.ExitCinematic();
        RestoreSceneInputs();
        Plugin.Log.LogInfo("[DOOM] stopped");
    }

    private static void TryEnableFaceOverride()
    {
        try
        {
            var pc = PlayerController.Instance;
            var pfc = pc?.Pca?.PlayerFaceController;
            if (pfc == null)
            {
                Plugin.Log.LogWarning("[FaceOverride] PFC null");
                return;
            }
            FaceOverrideController.Enable(pfc);
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogWarning($"[FaceOverride] enable failed: {e.Message}");
        }
    }

    private static void DisableSceneInputs()
    {
        _disabledActions.Clear();
        if (!(Plugin.DisableGameInputs?.Value ?? true))
        {
            Plugin.Log.LogInfo("[DOOM] DisableGameInputs=false, skipping input disable");
            return;
        }
        try
        {
            // PlayerInput component の enabled は触らずに、参照している ActionAsset だけ Disable する。
            // component 自体を disabled にすると Manaka 側のスクリプトが PlayerInput を Update で参照したときに
            // 状態がおかしくなる可能性があるため。
            var found = Object.FindObjectsOfType(Il2CppType.Of<PlayerInput>());
            var seen = new HashSet<int>();
            foreach (var obj in found)
            {
                var pi = obj.Cast<PlayerInput>();
                if (pi == null)
                    continue;
                var asset = pi.actions;
                if (asset == null)
                    continue;
                if (!seen.Add(asset.GetInstanceID()))
                    continue;
                if (!asset.enabled)
                    continue;
                asset.Disable();
                _disabledActions.Add(asset);
            }
            Plugin.Log.LogInfo($"[DOOM] disabled {_disabledActions.Count} InputActionAsset(s)");
        }
        catch (System.Exception e)
        {
            Plugin.Log.LogWarning($"[DOOM] DisableSceneInputs: {e.Message}");
        }
    }

    private static void RestoreSceneInputs()
    {
        foreach (var asset in _disabledActions)
        {
            try
            {
                if (asset != null)
                    asset.Enable();
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning($"[DOOM] restore input: {e.Message}");
            }
        }
        _disabledActions.Clear();
    }

    private static string ResolveWadPath()
    {
        var dir = Path.GetDirectoryName(typeof(DoomController).Assembly.Location);
        if (string.IsNullOrEmpty(dir))
            return null;
        var candidates = new[]
        {
            "DOOM1.WAD",
            "doom1.wad",
            "FREEDOOM1.WAD",
            "freedoom1.wad",
            "DOOM.WAD",
            "doom.wad",
            "DOOM2.WAD",
            "doom2.wad",
            "FREEDOOM2.WAD",
            "freedoom2.wad",
        };
        foreach (var name in candidates)
        {
            var p = Path.Combine(dir, name);
            if (File.Exists(p))
                return p;
        }
        return null;
    }
}
