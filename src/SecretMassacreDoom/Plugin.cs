using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;

namespace SecretMassacreDoom;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
public class Plugin : BasePlugin
{
    internal static new ManualLogSource Log;
    internal static ConfigEntry<float> UvScaleX;
    internal static ConfigEntry<float> UvScaleY;
    internal static ConfigEntry<float> UvOffsetX;
    internal static ConfigEntry<float> UvOffsetY;
    internal static ConfigEntry<float> EmissionIntensity;
    internal static ConfigEntry<bool> EnableSfx;
    internal static ConfigEntry<bool> DisableGameInputs;
    internal static ConfigEntry<bool> CameraMoveEnabled;
    internal static ConfigEntry<float> CameraDistance;
    internal static ConfigEntry<float> CameraHeight;
    internal static ConfigEntry<string> KeyForward;
    internal static ConfigEntry<string> KeyBackward;
    internal static ConfigEntry<string> KeyStrafeLeft;
    internal static ConfigEntry<string> KeyStrafeRight;
    internal static ConfigEntry<string> KeyTurnLeft;
    internal static ConfigEntry<string> KeyTurnRight;
    internal static ConfigEntry<string> KeyFire;
    internal static ConfigEntry<string> KeyUse;
    internal static ConfigEntry<string> KeyRun;
    internal static ConfigEntry<string> KeyStrafe;
    private Harmony _harmony;

    public override void Load()
    {
        Log = base.Log;
        UvScaleX = Config.Bind(
            "Display",
            "UvScaleX",
            1.034f,
            "水平スケール (Manaka PC 画面用に実測した値)"
        );
        UvScaleY = Config.Bind("Display", "UvScaleY", 1.322f, "垂直スケール");
        UvOffsetX = Config.Bind("Display", "UvOffsetX", -0.0175f, "水平オフセット");
        UvOffsetY = Config.Bind("Display", "UvOffsetY", -0.285f, "垂直オフセット");
        EmissionIntensity = Config.Bind(
            "Display",
            "EmissionIntensity",
            1.3f,
            "画面の自己発光強度 (Bloom 連動。1.0 = 等倍、上げるほど光って見える)"
        );
        EnableSfx = Config.Bind("Audio", "EnableSfx", true, "DOOM の効果音を有効化");
        DisableGameInputs = Config.Bind(
            "Input",
            "DisableGameInputs",
            true,
            "DOOM プレイ中に Manaka 側の入力を止める。false にすると WASD で Manaka も動くが、Manaka 側スクリプトの NRE を切り分けたいときに使う"
        );
        CameraMoveEnabled = Config.Bind(
            "Camera",
            "Enabled",
            true,
            "DOOM 起動時にカメラを PC 画面前へ移動"
        );
        CameraDistance = Config.Bind(
            "Camera",
            "Distance",
            0.4f,
            "PC 画面からカメラまでの距離 (メートル)"
        );
        CameraHeight = Config.Bind(
            "Camera",
            "Height",
            0.1f,
            "カメラの高さオフセット (メートル、+で上、-で下)"
        );

        // DOOM のキーバインド。カンマ区切りで複数キー可 (例: "up, w")。
        // 認識可能なキー名は ManagedDoom.DoomKeyEx.ToString と同じ (lowercase)。主なもの:
        //   a-z, num0-num9, escape, lcontrol/rcontrol, lshift/rshift, lalt/ralt,
        //   space, enter, backspace, tab, left/right/up/down, f1-f12,
        //   lbracket/rbracket, semicolon, comma, period, quote, slash, backslash,
        //   tilde, equal, hyphen, pageup/pagedown, home/end, insert/delete,
        //   numpad0-numpad9, add/subtract/multiply/divide, pause
        const string keyHelp = "カンマ区切りで複数指定可。キー名は a-z / num0-9 / arrow=left,right,up,down / lcontrol / rcontrol / lshift / rshift / lalt / ralt / space / enter / tab / escape / f1-f12 など";
        KeyForward = Config.Bind("Keys", "Forward", "up, w", $"前進。{keyHelp}");
        KeyBackward = Config.Bind("Keys", "Backward", "down, s", $"後退。{keyHelp}");
        KeyStrafeLeft = Config.Bind("Keys", "StrafeLeft", "a", $"左ストレイフ。{keyHelp}");
        KeyStrafeRight = Config.Bind("Keys", "StrafeRight", "d", $"右ストレイフ。{keyHelp}");
        KeyTurnLeft = Config.Bind("Keys", "TurnLeft", "left", $"左旋回。{keyHelp}");
        KeyTurnRight = Config.Bind("Keys", "TurnRight", "right", $"右旋回。{keyHelp}");
        KeyFire = Config.Bind("Keys", "Fire", "lcontrol, rcontrol", $"射撃。{keyHelp}");
        KeyUse = Config.Bind("Keys", "Use", "space", $"使用 (ドア開閉 / スイッチ)。{keyHelp}");
        KeyRun = Config.Bind("Keys", "Run", "lshift, rshift", $"ダッシュ。{keyHelp}");
        KeyStrafe = Config.Bind("Keys", "StrafeModifier", "lalt, ralt", $"押している間 TurnLeft/TurnRight をストレイフに変える。{keyHelp}");

        ClassInjector.RegisterTypeInIl2Cpp<DoomDriver>();
        _harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
        _harmony.PatchAll();
        Log.LogInfo($"Plugin {MyPluginInfo.PLUGIN_NAME} v{MyPluginInfo.PLUGIN_VERSION} loaded");
    }

    public override bool Unload()
    {
        _harmony?.UnpatchSelf();
        return base.Unload();
    }
}
