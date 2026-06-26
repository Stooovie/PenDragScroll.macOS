using System.Runtime.InteropServices;

namespace PenDragScroll.Native;

internal static class MacOSNative
{
    private const string Quartz = "/System/Library/Frameworks/Quartz.framework/Versions/Current/Quartz";

    [DllImport(Quartz)]
    public static extern IntPtr CGEventCreateScrollWheelEvent2(
        IntPtr source,
        CGScrollEventUnit units,
        uint wheelCount,
        int wheel1,
        int wheel2,
        int wheel3
    );

    [DllImport(Quartz)]
    public static extern void CGEventPost(CGEventTapLocation tap, IntPtr eventRef);

    [DllImport(Quartz)]
    public static extern void CFRelease(IntPtr handle);

    [DllImport(Quartz)]
    public static extern void CGEventSetIntegerValueField(IntPtr eventRef, CGEventField field, long value);
}

internal enum CGScrollEventUnit
{
    kCGScrollEventUnitPixel = 0,
    kCGScrollEventUnitLine = 1,
}

internal enum CGEventTapLocation
{
    kCGHIDEventTap = 0,
    kCGSessionEventTap = 1,
    kCGAnnotatedSessionEventTap = 2,
}

internal enum CGEventField : uint
{
    kCGScrollWheelEventMomentumPhase = 110,
    kCGScrollWheelEventScrollPhase = 99,
}
