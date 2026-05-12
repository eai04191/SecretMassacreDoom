using ManagedDoom;
using ManagedDoom.Video;
using MDoom = ManagedDoom.Doom;

namespace SecretMassacreDoom;

internal sealed class UnityVideo : IVideo
{
    private readonly Renderer _renderer;
    public byte[] FrameData;

    public int Width => _renderer.Width;
    public int Height => _renderer.Height;

    public UnityVideo(Config config, GameContent content)
    {
        _renderer = new Renderer(config, content);
        FrameData = new byte[4 * _renderer.Width * _renderer.Height];
    }

    public void Render(MDoom doom, Fixed frameFrac)
    {
        _renderer.Render(doom, FrameData, frameFrac);
    }

    public void InitializeWipe() => _renderer.InitializeWipe();

    public bool HasFocus() => true;

    public int MaxWindowSize => _renderer.MaxWindowSize;
    public int WindowSize
    {
        get => _renderer.WindowSize;
        set => _renderer.WindowSize = value;
    }
    public bool DisplayMessage
    {
        get => _renderer.DisplayMessage;
        set => _renderer.DisplayMessage = value;
    }
    public int MaxGammaCorrectionLevel => _renderer.MaxGammaCorrectionLevel;
    public int GammaCorrectionLevel
    {
        get => _renderer.GammaCorrectionLevel;
        set => _renderer.GammaCorrectionLevel = value;
    }
    public int WipeBandCount => _renderer.WipeBandCount;
    public int WipeHeight => _renderer.WipeHeight;
}
