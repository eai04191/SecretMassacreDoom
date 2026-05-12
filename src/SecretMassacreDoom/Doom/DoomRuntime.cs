using System;
using ManagedDoom;
using ManagedDoom.Audio;
using UnityEngine;
using MDoom = ManagedDoom.Doom;

namespace SecretMassacreDoom;

internal sealed class DoomRuntime : IDisposable
{
    private readonly CommandLineArgs _args;
    private readonly Config _config;
    private readonly GameContent _content;
    private readonly UnityVideo _video;
    private readonly IDisposable _sound;
    private readonly MDoom _doom;
    private double _tickAccumulator;

    public int Width => _video.Width;
    public int Height => _video.Height;
    public byte[] FrameData => _video.FrameData;
    public MDoom Doom => _doom;

    public DoomRuntime(string wadPath, GameObject audioHost)
    {
        var sfxEnabled = Plugin.EnableSfx?.Value ?? false;
        _args = new CommandLineArgs([
            "-iwad",
            wadPath,
            "-nomouse",
            "-nomusic",
            sfxEnabled ? "" : "-nosfx",
        ]);
        _config = new Config { video_highresolution = false, video_fpsscale = 1 };
        ApplyKeyBindings(_config);
        _content = new GameContent(_args);
        _video = new UnityVideo(_config, _content);
        ISound sound;
        if (sfxEnabled)
        {
            var us = new UnitySound(audioHost, _content);
            _sound = us;
            sound = us;
        }
        else
        {
            _sound = null;
            sound = NullSound.GetInstance();
        }
        var userInput = new UnityUserInput(_config);
        _doom = new MDoom(
            _args,
            _config,
            _content,
            _video,
            sound,
            NullMusic.GetInstance(),
            userInput
        );
    }

    public void Step(double deltaSeconds)
    {
        _tickAccumulator += deltaSeconds * 35.0;
        var ticks = (int)_tickAccumulator;
        if (ticks > 8)
            ticks = 8;
        _tickAccumulator -= ticks;
        for (int i = 0; i < ticks; i++)
        {
            _doom.Update();
        }
        var rawFrac = (int)(_tickAccumulator * Fixed.FracUnit);
        if (rawFrac < 0)
            rawFrac = 0;
        if (rawFrac >= Fixed.FracUnit)
            rawFrac = Fixed.FracUnit - 1;
        _video.Render(_doom, new Fixed(rawFrac));
    }

    public void PostEvent(DoomEvent e) => _doom.PostEvent(e);

    // BepInEx 設定 (lowercase / カンマ区切り) を Config の KeyBinding に反映する。
    // KeyBinding.Parse は不明トークンを黙って捨てるので、結果が空になったらフォールバックを警告ログつきで残す。
    private static void ApplyKeyBindings(Config config)
    {
        config.key_forward = ResolveBinding("Forward", Plugin.KeyForward?.Value, config.key_forward);
        config.key_backward = ResolveBinding("Backward", Plugin.KeyBackward?.Value, config.key_backward);
        config.key_strafeleft = ResolveBinding("StrafeLeft", Plugin.KeyStrafeLeft?.Value, config.key_strafeleft);
        config.key_straferight = ResolveBinding("StrafeRight", Plugin.KeyStrafeRight?.Value, config.key_straferight);
        config.key_turnleft = ResolveBinding("TurnLeft", Plugin.KeyTurnLeft?.Value, config.key_turnleft);
        config.key_turnright = ResolveBinding("TurnRight", Plugin.KeyTurnRight?.Value, config.key_turnright);
        config.key_fire = ResolveBinding("Fire", Plugin.KeyFire?.Value, config.key_fire);
        config.key_use = ResolveBinding("Use", Plugin.KeyUse?.Value, config.key_use);
        config.key_run = ResolveBinding("Run", Plugin.KeyRun?.Value, config.key_run);
        config.key_strafe = ResolveBinding("StrafeModifier", Plugin.KeyStrafe?.Value, config.key_strafe);

        Plugin.Log.LogInfo(
            "[DOOM] keys: "
                + $"forward={config.key_forward} / backward={config.key_backward} / "
                + $"strafeL={config.key_strafeleft} / strafeR={config.key_straferight} / "
                + $"turnL={config.key_turnleft} / turnR={config.key_turnright} / "
                + $"fire={config.key_fire} / use={config.key_use} / "
                + $"run={config.key_run} / strafeMod={config.key_strafe}"
        );
    }

    private static KeyBinding ResolveBinding(string label, string raw, KeyBinding fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;
        var parsed = KeyBinding.Parse(raw.Trim().ToLowerInvariant());
        if (parsed.Keys.Count == 0 && parsed.MouseButtons.Count == 0)
        {
            Plugin.Log.LogWarning(
                $"[DOOM] key '{label}' = \"{raw}\" は認識できるキー名を含みません。デフォルト ({fallback}) を使用します。"
            );
            return fallback;
        }
        return parsed;
    }

    public DoomFaceState? GetFaceState()
    {
        DoomGame game = _doom.State switch
        {
            DoomState.Game => _doom.Game,
            DoomState.Opening => _doom.Opening?.DemoGame,
            DoomState.DemoPlayback => _doom.DemoPlayback?.Game,
            _ => null,
        };
        if (game == null || game.State != GameState.Level)
            return null;
        var world = game.World;
        if (world == null)
            return null;
        var player = world.ConsolePlayer;
        if (player == null)
            return null;

        var faceIndex = world.StatusBar.FaceIndex;
        var dead = faceIndex == StatusBar.Face.DeadIndex;
        var god = faceIndex == StatusBar.Face.GodIndex;
        int tier,
            expr;
        if (dead || god)
        {
            tier = 4;
            expr = -1;
        }
        else
        {
            tier = faceIndex / StatusBar.Face.Stride;
            expr = faceIndex % StatusBar.Face.Stride;
        }

        return new DoomFaceState(
            faceIndex,
            tier,
            expr,
            player.Health,
            player.DamageCount,
            player.BonusCount,
            player.Powers[(int)PowerType.Invulnerability],
            god,
            dead
        );
    }

    public void Dispose()
    {
        try
        {
            _sound?.Dispose();
        }
        catch { }
        try
        {
            _content?.Dispose();
        }
        catch { }
    }
}

internal readonly struct DoomFaceState
{
    public readonly int FaceIndex;
    public readonly int HealthTier;
    public readonly int Expression;
    public readonly int Health;
    public readonly int DamageCount;
    public readonly int BonusCount;
    public readonly int InvulnTicsLeft;
    public readonly bool God;
    public readonly bool Dead;

    public DoomFaceState(
        int faceIndex,
        int healthTier,
        int expression,
        int health,
        int damageCount,
        int bonusCount,
        int invulnTicsLeft,
        bool god,
        bool dead
    )
    {
        FaceIndex = faceIndex;
        HealthTier = healthTier;
        Expression = expression;
        Health = health;
        DamageCount = damageCount;
        BonusCount = bonusCount;
        InvulnTicsLeft = invulnTicsLeft;
        God = god;
        Dead = dead;
    }
}
