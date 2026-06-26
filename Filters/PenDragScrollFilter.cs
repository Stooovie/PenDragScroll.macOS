using System.Numerics;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.Output;
using OpenTabletDriver.Plugin.Tablet;
using PenDragScroll.Native;
using PenDragScroll.State;

namespace PenDragScroll.Filters;

[PluginName("Pen Drag Scroll")]
public sealed class PenDragScrollFilter : IPositionedPipelineElement<IDeviceReport>, IDisposable
{
    private readonly IMouseWheel _wheel = MouseWheelFactory.Create();

    private bool _scrolling;
    private Vector2 _anchorPosition;
    private Vector2 _lastPosition;
    private float _verticalAccumulator;
    private float _horizontalAccumulator;
    private AxisLock _axisLock = AxisLock.None;

    public event Action<IDeviceReport>? Emit;

    [TabletReference]
    public TabletReference? Tablet { get; set; }

    public PipelinePosition Position => PipelinePosition.PostTransform;

    [Property("Anchor Cursor"), DefaultPropertyValue(true),
     ToolTip("When enabled, the cursor is held in place while drag-scroll is active.")]
    public bool AnchorCursor { get; set; } = true;

    [Property("Vertical Units Per Pixel"), DefaultPropertyValue(30f), Unit("u/px"),
     ToolTip("Scroll units per pixel of pen movement. Set to 0 to disable vertical.")]
    public float VerticalUnitsPerPixel { get; set; } = 30f;

    [Property("Horizontal Units Per Pixel"), DefaultPropertyValue(30f), Unit("u/px"),
     ToolTip("Scroll units per pixel of pen movement. Set to 0 to disable horizontal.")]
    public float HorizontalUnitsPerPixel { get; set; } = 30f;

    [Property("Axis Lock"), DefaultPropertyValue(true),
     ToolTip("Lock scroll to the dominant axis once movement begins.")]
    public bool AxisLockEnabled { get; set; } = true;

    [Property("Axis Lock Ratio"), DefaultPropertyValue(2.0f),
     ToolTip("2.0 = one axis must be 2× the other to lock. 1.0 = any slight diagonal locks.")]
    public float AxisLockRatio { get; set; } = 2.0f;

    [Property("Invert Vertical"), DefaultPropertyValue(false)]
    public bool InvertVertical { get; set; }

    [Property("Invert Horizontal"), DefaultPropertyValue(false)]
    public bool InvertHorizontal { get; set; }

    public void Consume(IDeviceReport value)
    {
        bool suppress = false;

        if (value is ITabletReport report)
        {
            ProcessReport(report);
            // Suppress cursor movement when actively scrolling
            // (pen touching + axis locked or scrolling)
            if (DragScrollStateStore.IsActive(Tablet)
                && report.Pressure > 0.01f
                && (_scrolling || _axisLock != AxisLock.None))
                suppress = true;
        }

        if (!suppress)
            Emit?.Invoke(value);
    }

    private void ProcessReport(ITabletReport report)
    {
        bool active = DragScrollStateStore.IsActive(Tablet);
        if (!active)
        {
            Reset();
            return;
        }

        // Only scroll when pen is touching the tablet
        if (report.Pressure <= 0.01f)
        {
            _lastPosition = report.Position;
            _scrolling = false;
            _axisLock = AxisLock.None;
            _verticalAccumulator = 0;
            _horizontalAccumulator = 0;
            return;
        }

        var delta = report.Position - _lastPosition;
        _lastPosition = report.Position;

        if (!_scrolling)
        {
            _scrolling = true;
            _anchorPosition = report.Position;
            _verticalAccumulator = 0;
            _horizontalAccumulator = 0;
        }

        // Axis lock: continuously evaluate direction until a lock is established.
        // Uses total accumulated movement from scroll start,
        // so even small per-frame deltas eventually contribute.
        if (_axisLock == AxisLock.None && AxisLockEnabled && AxisLockRatio > 0f)
        {
            float totalDeltaX = report.Position.X - _anchorPosition.X;
            float totalDeltaY = report.Position.Y - _anchorPosition.Y;

            if (MathF.Abs(totalDeltaX) > 10f || MathF.Abs(totalDeltaY) > 10f)
            {
                if (MathF.Abs(totalDeltaY) > MathF.Abs(totalDeltaX) * AxisLockRatio)
                    _axisLock = AxisLock.Vertical;
                else if (MathF.Abs(totalDeltaX) > MathF.Abs(totalDeltaY) * AxisLockRatio)
                    _axisLock = AxisLock.Horizontal;
                // else neither axis dominates → stay None (scroll both)
            }
        }

        if (AnchorCursor)
            report.Position = _anchorPosition;

        // Calculate scroll deltas
        float vDelta = 0, hDelta = 0;

        if (_axisLock != AxisLock.Horizontal && VerticalUnitsPerPixel > 0)
        {
            vDelta = -delta.Y * VerticalUnitsPerPixel;
            if (InvertVertical) vDelta *= -1;
        }
        if (_axisLock != AxisLock.Vertical && HorizontalUnitsPerPixel > 0)
        {
            hDelta = -delta.X * HorizontalUnitsPerPixel;
            if (InvertHorizontal) hDelta *= -1;
        }

        _verticalAccumulator += vDelta;
        _horizontalAccumulator += hDelta;

        bool dirty = false;

        int vWhole = (int)MathF.Truncate(_verticalAccumulator);
        if (vWhole != 0)
        {
            _wheel.ScrollVertically(vWhole);
            _verticalAccumulator -= vWhole;
            dirty = true;
        }

        int hWhole = (int)MathF.Truncate(_horizontalAccumulator);
        if (hWhole != 0)
        {
            _wheel.ScrollHorizontally(hWhole);
            _horizontalAccumulator -= hWhole;
            dirty = true;
        }

        if (dirty)
            _wheel.Flush();
    }

    private void Reset()
    {
        _scrolling = false;
        _axisLock = AxisLock.None;
        _verticalAccumulator = 0;
        _horizontalAccumulator = 0;
    }

    public void Dispose() => _wheel.Dispose();

    public enum AxisLock { None, Vertical, Horizontal }
}
