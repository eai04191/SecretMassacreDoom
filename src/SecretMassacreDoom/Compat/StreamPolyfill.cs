// net7+ で Stream に追加された ReadExactly を net6 用に extension で補う。
// ManagedDoom upstream の SaveSlots.cs が `using System.IO;` で呼び出すため、
// namespace を System.IO に合わせて submodule を改変せずに解決させる。
namespace System.IO;

internal static class StreamPolyfill
{
    public static void ReadExactly(this Stream stream, byte[] buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int read = stream.Read(buffer, offset, buffer.Length - offset);
            if (read == 0)
                throw new EndOfStreamException();
            offset += read;
        }
    }
}
