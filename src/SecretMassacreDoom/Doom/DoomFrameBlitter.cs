using System;
using System.Runtime.InteropServices;

namespace SecretMassacreDoom;

internal static class DoomFrameBlitter
{
    // ManagedDoom Renderer 出力: column-major (src[x*Height + y])、top-left origin、RGBA32 (4 bytes/pixel)。
    // Unity Texture2D (LoadRawTextureData) は row-major、bottom-left origin。
    public static void Blit(byte[] src, int width, int height, byte[] dst)
    {
        var srcU = MemoryMarshal.Cast<byte, uint>(src.AsSpan());
        var dstU = MemoryMarshal.Cast<byte, uint>(dst.AsSpan());
        for (int x = 0; x < width; x++)
        {
            var srcCol = x * height;
            for (int y = 0; y < height; y++)
            {
                dstU[(height - 1 - y) * width + x] = srcU[srcCol + y];
            }
        }
    }
}
