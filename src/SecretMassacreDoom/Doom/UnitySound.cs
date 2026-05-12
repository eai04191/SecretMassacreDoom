using System;
using ManagedDoom;
using ManagedDoom.Audio;
using UnityEngine;

namespace SecretMassacreDoom;

// 最小 SFX 実装。SilkSound の挙動を簡素化:
// - 距離減衰 / パン / 優先度ベースのチャンネル割当はせず、全 SFX を 2D で再生
// - 8 AudioSource を round-robin。連続発音や Mobj 別の StopSound は概ね無視
// - IMusic は別途 (現状 NullMusic)
internal sealed class UnitySound : ISound, IDisposable
{
    private const int ChannelCount = 8;

    private readonly AudioClip[] _clips;
    private readonly AudioSource[] _sources;
    private int _nextSource;
    private bool _paused;

    public UnitySound(GameObject host, GameContent content)
    {
        _clips = new AudioClip[DoomInfo.SfxNames.Length];
        for (int i = 0; i < DoomInfo.SfxNames.Length; i++)
        {
            try
            {
                var name = "DS" + DoomInfo.SfxNames[i].ToString().ToUpper();
                if (content.Wad.GetLumpNumber(name) == -1)
                    continue;
                var clip = LoadDoomSfx(content.Wad, name);
                if (clip != null)
                    _clips[i] = clip;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"[DOOM] sfx load fail idx={i}: {e.Message}");
            }
        }

        _sources = new AudioSource[ChannelCount];
        for (int i = 0; i < ChannelCount; i++)
        {
            var src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.bypassEffects = true;
            src.bypassListenerEffects = true;
            src.bypassReverbZones = true;
            _sources[i] = src;
        }
        Plugin.Log.LogInfo($"[DOOM] sfx loaded: {CountLoaded()} / {_clips.Length}");
    }

    private int CountLoaded()
    {
        int n = 0;
        for (int i = 0; i < _clips.Length; i++)
            if (_clips[i] != null)
                n++;
        return n;
    }

    private static AudioClip LoadDoomSfx(Wad wad, string name)
    {
        var data = wad.ReadLump(name);
        if (data == null || data.Length < 8)
            return null;
        int sampleRate = BitConverter.ToUInt16(data, 2);
        int sampleCount = BitConverter.ToInt32(data, 4);
        int offset = 8;
        if (ContainsDmxPadding(data, sampleCount))
        {
            offset += 16;
            sampleCount -= 32;
        }
        if (sampleCount <= 0 || sampleRate <= 0)
            return null;
        if (offset + sampleCount > data.Length)
            return null;

        var floats = new float[sampleCount];
        for (int s = 0; s < sampleCount; s++)
        {
            floats[s] = (data[offset + s] - 128) / 128f;
        }
        var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(floats, 0);
        return clip;
    }

    private static bool ContainsDmxPadding(byte[] data, int sampleCount)
    {
        if (sampleCount < 32)
            return false;
        var first = data[8];
        for (int i = 1; i < 16; i++)
        {
            if (data[8 + i] != first)
                return false;
        }
        var last = data[8 + sampleCount - 1];
        for (int i = 1; i < 16; i++)
        {
            if (data[8 + sampleCount - i - 1] != last)
                return false;
        }
        return true;
    }

    private void Play(Sfx sfx, float volume)
    {
        if (_paused)
            return;
        var idx = (int)sfx;
        if (idx < 0 || idx >= _clips.Length)
            return;
        var clip = _clips[idx];
        if (clip == null)
            return;
        var src = _sources[_nextSource];
        _nextSource = (_nextSource + 1) % _sources.Length;
        src.volume = Mathf.Clamp01(volume);
        src.PlayOneShot(clip);
    }

    public void SetListener(Mobj listener) { }

    public void Update() { }

    public void StartSound(Sfx sfx) => Play(sfx, 1f);

    public void StartSound(Mobj mobj, Sfx sfx, SfxType type) => Play(sfx, 1f);

    public void StartSound(Mobj mobj, Sfx sfx, SfxType type, int volume) =>
        Play(sfx, volume / 127f);

    public void StopSound(Mobj mobj) { }

    public void Reset() { }

    public void Pause()
    {
        _paused = true;
        for (int i = 0; i < _sources.Length; i++)
        {
            if (_sources[i] != null && _sources[i].isPlaying)
                _sources[i].Pause();
        }
    }

    public void Resume()
    {
        _paused = false;
        for (int i = 0; i < _sources.Length; i++)
        {
            if (_sources[i] != null)
                _sources[i].UnPause();
        }
    }

    public int MaxVolume => 15;
    public int Volume
    {
        get => 15;
        set { }
    }

    public void Dispose()
    {
        for (int i = 0; i < _clips.Length; i++)
        {
            if (_clips[i] != null)
                UnityEngine.Object.Destroy(_clips[i]);
        }
    }
}
