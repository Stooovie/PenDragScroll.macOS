namespace PenDragScroll.Native;

/// <summary>
/// macOS implementation of IMouseWheel using Core Graphics (Quartz) framework.
/// Uses pixel-based scrolling (same as OTD's built-in MacOSVirtualMouse).
/// CGEventCreateScrollWheelEvent2: wheel1=vertical, wheel2=horizontal.
/// Positive = scroll up/left, negative = scroll down/right.
/// Posts to kCGHIDEventTap without a custom event source (same as OTD).
/// </summary>
internal class MacOSMouseWheel : IMouseWheel
{
    private int _verticalAccum;
    private int _horizontalAccum;
    private bool _dirty;

    public void ScrollVertically(int amount)
    {
        _verticalAccum += amount;
        _dirty = true;
    }

    public void ScrollHorizontally(int amount)
    {
        _horizontalAccum += amount;
        _dirty = true;
    }

    public void Flush()
    {
        if (!_dirty)
            return;

        // wheelCount=2: wheel1=vertical, wheel2=horizontal.
        // Using kCGScrollEventUnitPixel same as OTD's MacOSVirtualMouse.
        var scrollEvent = MacOSNative.CGEventCreateScrollWheelEvent2(
            IntPtr.Zero,
            CGScrollEventUnit.kCGScrollEventUnitPixel,
            2,
            _verticalAccum,
            _horizontalAccum,
            0
        );

        if (scrollEvent != IntPtr.Zero)
        {
            MacOSNative.CGEventPost(CGEventTapLocation.kCGHIDEventTap, scrollEvent);
            MacOSNative.CFRelease(scrollEvent);
        }

        _verticalAccum = 0;
        _horizontalAccum = 0;
        _dirty = false;
    }

    public void Dispose()
    {
    }
}
