using System.Runtime.InteropServices;

namespace PenDragScroll.Native;

internal static class MouseWheelFactory
{
    public static IMouseWheel Create()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return new MacOSMouseWheel();

        throw new PlatformNotSupportedException(
            "PenDragScroll.macOS supports only macOS.");
    }
}
