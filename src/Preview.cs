#if !HARDWARE
// Compile the renderer and gesture checks independently of the USB transport.
namespace WindowsTouchBar.Events
{
    internal enum TouchEventType
    {
        TouchDown, TouchUp, TouchMove
    }
    internal record TouchEventArgs(int X, int Y, TouchEventType TouchEventType);
}
namespace WindowsTouchBar.Device
{
    using WindowsTouchBar.Events;
    internal sealed class UsbIpTouchBarTransport : IDisposable
    {
        public int Width => 2008;
        public int Height => 60;
        public event Action<TouchEventArgs> Event { add { } remove { } }
        public event Action<Exception> Failed { add { } remove { } }
        public static UsbIpTouchBarTransport Open() => throw new NotSupportedException();
        public static void BuildFrame(byte[] pixels, int w, int h, int index)
        {
            if (pixels.Length != w * h * 4)
                throw new ArgumentException("Invalid frame");
        }
        public void SubmitRgbaFrame(IntPtr ptr, int count) => throw new NotSupportedException();
        public void Dispose()
        {
        }
    }
}
namespace WindowsTouchBar.Interop
{
    internal static class KeyboardBacklightAPI
    {
        public static int GetCurrentBrightness() => throw new NotSupportedException();
        public static int Adjust(int delta) => throw new NotSupportedException();
    }
}
#endif
