using System;
using System.Runtime.InteropServices;
using OpenTabletDriver.Plugin;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.Platform.Pointer;
using OpenTabletDriver.Plugin.Tablet;

namespace DoubleClickBinding
{
    /// <summary>
    /// Sends a true OS-level double-click when the bound pen button / tablet key is pressed.
    ///
    /// On macOS the four events (down, up, down, up) are posted back-to-back through
    /// CoreGraphics at the cursor's current position, with the click-state field set to 1 for
    /// the first click and 2 for the second. That is what makes apps (e.g. Finder) see a real
    /// double-click, and because there is no wait between the clicks, pen movement cannot
    /// sneak in between them and turn the click into a drag.
    ///
    /// On other platforms it falls back to sending the four button events back-to-back
    /// through OpenTabletDriver's virtual mouse (those systems detect double-clicks by timing).
    /// </summary>
    [PluginName("Double Click")]
    public class DoubleClickBinding : IStateBinding
    {
        [Resolved]
        public IVirtualMouse Mouse { get; set; }

        public static string[] ValidButtons { get; } = { "Left", "Right", "Middle" };

        [Property("Button"), PropertyValidated(nameof(ValidButtons)), DefaultPropertyValue("Left")]
        public string Button { get; set; } = "Left";

        public void Press(TabletReference tablet, IDeviceReport report)
        {
            try
            {
                if (OperatingSystem.IsMacOS())
                {
                    MacNative.PostDoubleClick(Button);
                    return;
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                Log.Write("DoubleClickBinding", $"CoreGraphics unavailable, using fallback: {ex.Message}", LogLevel.Warning);
            }
            catch (Exception ex)
            {
                Log.Write("DoubleClickBinding", $"Failed to send double click: {ex.Message}", LogLevel.Error);
                return;
            }

            FallbackDoubleClick();
        }

        public void Release(TabletReference tablet, IDeviceReport report)
        {
            // Nothing to do: the whole double-click is sent on Press.
        }

        private void FallbackDoubleClick()
        {
            if (Mouse == null || !Enum.TryParse(Button, out MouseButton button))
                return;

            Mouse.MouseDown(button);
            Mouse.MouseUp(button);
            Mouse.MouseDown(button);
            Mouse.MouseUp(button);
        }
    }

    internal static class MacNative
    {
        private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        // CGEventField
        private const uint kCGMouseEventClickState = 1;

        // CGEventTapLocation: 0 = HID (same level as a physical mouse), 1 = session.
        // If events don't arrive, try changing this to 1.
        private const uint EventTap = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct CGPoint
        {
            public double X;
            public double Y;
        }

        [DllImport(CoreGraphics)] private static extern IntPtr CGEventCreate(IntPtr source);
        [DllImport(CoreGraphics)] private static extern CGPoint CGEventGetLocation(IntPtr evt);
        [DllImport(CoreGraphics)] private static extern IntPtr CGEventCreateMouseEvent(IntPtr source, uint mouseType, CGPoint position, uint mouseButton);
        [DllImport(CoreGraphics)] private static extern void CGEventSetIntegerValueField(IntPtr evt, uint field, long value);
        [DllImport(CoreGraphics)] private static extern void CGEventPost(uint tap, IntPtr evt);
        [DllImport(CoreFoundation)] private static extern void CFRelease(IntPtr obj);

        public static void PostDoubleClick(string button)
        {
            // CGEventType down/up values and CGMouseButton numbers
            uint down, up, buttonNumber;
            switch (button)
            {
                case "Right":  down = 3;  up = 4;  buttonNumber = 1; break;
                case "Middle": down = 25; up = 26; buttonNumber = 2; break;
                default:       down = 1;  up = 2;  buttonNumber = 0; break; // Left
            }

            CGPoint position = GetCursorPosition();

            // Posted back-to-back with no delay, at the same position.
            Post(down, position, buttonNumber, 1);
            Post(up,   position, buttonNumber, 1);
            Post(down, position, buttonNumber, 2);
            Post(up,   position, buttonNumber, 2);
        }

        private static CGPoint GetCursorPosition()
        {
            IntPtr evt = CGEventCreate(IntPtr.Zero);
            if (evt == IntPtr.Zero)
                return default;

            CGPoint position = CGEventGetLocation(evt);
            CFRelease(evt);
            return position;
        }

        private static void Post(uint type, CGPoint position, uint buttonNumber, long clickState)
        {
            IntPtr evt = CGEventCreateMouseEvent(IntPtr.Zero, type, position, buttonNumber);
            if (evt == IntPtr.Zero)
                return;

            CGEventSetIntegerValueField(evt, kCGMouseEventClickState, clickState);
            CGEventPost(EventTap, evt);
            CFRelease(evt);
        }
    }
}
