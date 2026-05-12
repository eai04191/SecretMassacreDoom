using System;
using UnityEngine;

namespace SecretMassacreDoom;

public class DoomDriver : MonoBehaviour
{
    public DoomDriver(IntPtr ptr)
        : base(ptr) { }

    private DoomRuntime _runtime;
    private DoomInputBridge _input;
    private Texture2D _texture;
    private Material _material;
    private Texture _originalTexture;
    private Vector2 _originalScale;
    private Vector2 _originalOffset;
    private bool _originalEmissionEnabled;
    private Texture _originalEmissionMap;
    private Color _originalEmissionColor;
    private MaterialGlobalIlluminationFlags _originalGiFlags;
    private bool _emissionApplied;
    private Vector2 _uvScale;
    private Vector2 _uvOffset;
    private Vector2 _initialUvScale;
    private Vector2 _initialUvOffset;
    private bool _uvTuneMode;
    private byte[] _rgbaBuffer;
    private bool _initialized;

    public bool Boot(string wadPath, Material screenMaterial)
    {
        try
        {
            _runtime = new DoomRuntime(wadPath, gameObject);
            _input = new DoomInputBridge(_runtime);
            _material = screenMaterial;
            _originalTexture = screenMaterial.mainTexture;
            _originalScale = screenMaterial.mainTextureScale;
            _originalOffset = screenMaterial.mainTextureOffset;
            int w = _runtime.Width;
            int h = _runtime.Height;
            _texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            _rgbaBuffer = new byte[4 * w * h];

            var uvScale = new Vector2(Plugin.UvScaleX.Value, Plugin.UvScaleY.Value);
            var uvOffset = new Vector2(Plugin.UvOffsetX.Value, Plugin.UvOffsetY.Value);

            _uvScale = uvScale;
            _uvOffset = uvOffset;
            _initialUvScale = uvScale;
            _initialUvOffset = uvOffset;
            _material.mainTexture = _texture;
            _material.mainTextureScale = uvScale;
            _material.mainTextureOffset = uvOffset;
            ApplyScreenEmission();
            _initialized = true;
            Plugin.Log.LogInfo($"[DOOM] runtime booted ({w}x{h})");
            return true;
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[DOOM] boot failed: {e}");
            Shutdown();
            return false;
        }
    }

    public void Shutdown()
    {
        try
        {
            if (_material != null)
            {
                if (_originalTexture != null)
                    _material.mainTexture = _originalTexture;
                _material.mainTextureScale = _originalScale;
                _material.mainTextureOffset = _originalOffset;
                RestoreScreenEmission();
            }
            if (_texture != null)
            {
                UnityEngine.Object.Destroy(_texture);
                _texture = null;
            }
            _runtime?.Dispose();
            _runtime = null;
            _initialized = false;
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[DOOM] shutdown error: {e}");
        }
    }

    private void Update()
    {
        if (!_initialized)
            return;
        try
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb[UnityEngine.InputSystem.Key.F12].wasPressedThisFrame)
                {
                    Plugin.Log.LogInfo("[DOOM] F12 -> exit");
                    DoomController.RequestStop();
                    return;
                }
                if (kb[UnityEngine.InputSystem.Key.F11].wasPressedThisFrame)
                {
                    _uvTuneMode = !_uvTuneMode;
                    Plugin.Log.LogInfo(
                        $"[UV] tune mode = {_uvTuneMode} (arrows: offset, Shift+arrows: scale, Ctrl: fast, S: save, R: reset)"
                    );
                }
            }

            if (_uvTuneMode)
            {
                if (kb != null)
                    TuneUv(kb);
            }
            else
            {
                _input.Poll();
            }
            _runtime.Step(Time.deltaTime);
            DoomFrameBlitter.Blit(_runtime.FrameData, _runtime.Width, _runtime.Height, _rgbaBuffer);
            _texture.LoadRawTextureData(_rgbaBuffer);
            _texture.Apply(false, false);
            UpdateFaceOverride();
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"[DOOM] update failed: {e}");
            _initialized = false;
        }
    }

    private void OnDestroy()
    {
        Shutdown();
    }

    private void ApplyScreenEmission()
    {
        _originalEmissionEnabled = _material.IsKeywordEnabled("_EMISSION");
        _originalEmissionMap = _material.GetTexture("_EmissionMap");
        _originalEmissionColor = _material.GetColor("_EmissionColor");
        _originalGiFlags = _material.globalIlluminationFlags;

        _material.EnableKeyword("_EMISSION");
        _material.SetTexture("_EmissionMap", _texture);
        var intensity = Plugin.EmissionIntensity?.Value ?? 1.6f;
        _material.SetColor("_EmissionColor", new Color(intensity, intensity, intensity, 1f));
        _material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        _emissionApplied = true;
        Plugin.Log.LogInfo($"[Screen] emission applied (intensity={intensity})");
    }

    private void RestoreScreenEmission()
    {
        if (!_emissionApplied)
            return;
        _material.SetTexture("_EmissionMap", _originalEmissionMap);
        _material.SetColor("_EmissionColor", _originalEmissionColor);
        _material.globalIlluminationFlags = _originalGiFlags;
        if (!_originalEmissionEnabled)
            _material.DisableKeyword("_EMISSION");
        _emissionApplied = false;
    }

    private int _faceDebugCounter;
    private int _faceLastLoggedId = -999;

    private void UpdateFaceOverride()
    {
        if (!FaceOverrideController.IsActive)
            return;
        var state = _runtime.GetFaceState();
        if (!state.HasValue)
        {
            if (_faceDebugCounter++ % 120 == 0)
                Plugin.Log.LogInfo("[Face] state=null (not in game)");
            return;
        }
        var s = state.Value;
        var id = MapFaceId(s);
        FaceOverrideController.CurrentFaceId = id;
        if (id != _faceLastLoggedId)
        {
            _faceLastLoggedId = id;
            Plugin.Log.LogInfo(
                $"[Face] doomFaceIdx={s.FaceIndex} tier={s.HealthTier} expr={s.Expression} hp={s.Health} dead={s.Dead} god={s.God} → manakaId={id}"
            );
        }
    }

    // Doomguy face → Manaka face id mapping
    //   0 緊張1 / 1 緊張2 / 2 興奮1 / 3 興奮2 / 4 絶頂1 / 5 絶頂後1
    //   6 笑顔  / 7 興奮3 / 8 興奮4 / 9 興奮5 / 10 興奮6 / 11 絶頂2
    private static int MapFaceId(DoomFaceState s)
    {
        if (s.Dead)
            return 5;
        if (s.God)
            return 11;
        if (s.Expression == 6)
            return 6; // evil grin → 笑顔

        int[] tierIds = s.HealthTier switch
        {
            0 => new[] { 0, 1, 7 }, // HP100
            1 => new[] { 2, 3 }, // HP80
            2 => new[] { 2, 3 }, // HP60 (未指定なので HP80 流用)
            3 => new[] { 8, 9 }, // HP40
            4 => new[] { 4, 10 }, // HP20
            _ => new[] { 0 },
        };

        // expr 0..2 = 正面 variants、3..7 = 強い表情
        int idx = s.Expression <= 2 ? s.Expression % tierIds.Length : tierIds.Length - 1;
        return tierIds[idx];
    }

    private void TuneUv(UnityEngine.InputSystem.Keyboard kb)
    {
        var shift =
            kb[UnityEngine.InputSystem.Key.LeftShift].isPressed
            || kb[UnityEngine.InputSystem.Key.RightShift].isPressed;
        var ctrl =
            kb[UnityEngine.InputSystem.Key.LeftCtrl].isPressed
            || kb[UnityEngine.InputSystem.Key.RightCtrl].isPressed;
        var speed = (ctrl ? 0.5f : 0.05f) * Time.deltaTime;

        bool changed = false;
        bool up = kb[UnityEngine.InputSystem.Key.UpArrow].isPressed;
        bool down = kb[UnityEngine.InputSystem.Key.DownArrow].isPressed;
        bool left = kb[UnityEngine.InputSystem.Key.LeftArrow].isPressed;
        bool right = kb[UnityEngine.InputSystem.Key.RightArrow].isPressed;

        if (shift)
        {
            if (up)
            {
                _uvScale.y += speed;
                changed = true;
            }
            if (down)
            {
                _uvScale.y -= speed;
                changed = true;
            }
            if (left)
            {
                _uvScale.x -= speed;
                changed = true;
            }
            if (right)
            {
                _uvScale.x += speed;
                changed = true;
            }
        }
        else
        {
            if (up)
            {
                _uvOffset.y += speed;
                changed = true;
            }
            if (down)
            {
                _uvOffset.y -= speed;
                changed = true;
            }
            if (left)
            {
                _uvOffset.x -= speed;
                changed = true;
            }
            if (right)
            {
                _uvOffset.x += speed;
                changed = true;
            }
        }

        if (changed)
        {
            _material.mainTextureScale = _uvScale;
            _material.mainTextureOffset = _uvOffset;
        }

        if (kb[UnityEngine.InputSystem.Key.S].wasPressedThisFrame)
        {
            Plugin.UvScaleX.Value = _uvScale.x;
            Plugin.UvScaleY.Value = _uvScale.y;
            Plugin.UvOffsetX.Value = _uvOffset.x;
            Plugin.UvOffsetY.Value = _uvOffset.y;
            Plugin.Log.LogInfo($"[UV] SAVED scale={_uvScale} offset={_uvOffset}");
        }
        if (kb[UnityEngine.InputSystem.Key.R].wasPressedThisFrame)
        {
            _uvScale = _initialUvScale;
            _uvOffset = _initialUvOffset;
            _material.mainTextureScale = _uvScale;
            _material.mainTextureOffset = _uvOffset;
            Plugin.Log.LogInfo($"[UV] RESET scale={_uvScale} offset={_uvOffset}");
        }
    }
}
