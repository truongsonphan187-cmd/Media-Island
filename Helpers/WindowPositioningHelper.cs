using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DynamicIslandMedia.Models;
using Point = System.Windows.Point;

namespace DynamicIslandMedia.Helpers
{
    public static class WindowPositioningHelper
    {
        public const double WindowWidth = 500.0;
        public const double WindowHeight = 300.0;
        public const double CompactHeight = 32.0;
        public const double CompactNotchHeight = 29.0;
        public const double CompactDormantNotchHeight = 29.0;
        public const double CompactMediaWidth = 202.0;
        public const double CompactIdleWidth = 168.0;
        public const double CompactDormantWidth = 168.0;
        public const double ExpandedWidth = 396.0;
        public const double ExpandedHeight = 160.0;
        public const double CardEdgeMargin = 40.0;
        public const double HoverOffsetHeight = 16.0;
        public const double RootEdgeMargin = 16.0;
        public const double IslandEdgeOffset = 56.0;

        private const double ScreenClampMargin = 8.0;
        private const double ExpandDirectionBuffer = 10.0;

        public static (double DpiX, double DpiY) GetWindowDpiScale(Window window)
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(window);
            double dpiX = dpi.DpiScaleX > 0.0 ? dpi.DpiScaleX : 1.0;
            double dpiY = dpi.DpiScaleY > 0.0 ? dpi.DpiScaleY : 1.0;
            return (dpiX, dpiY);
        }

        public static Rect GetMonitorWorkAreaInDips(Window window)
            => GetMonitorBoundsInDips(window, useFullMonitorBounds: false);

        public static Rect GetMonitorBoundsInDips(Window window, bool useFullMonitorBounds)
        {
            try
            {
                IntPtr handle = new WindowInteropHelper(window).Handle;
                IntPtr hMonitor = handle != IntPtr.Zero
                    ? MonitorFromWindow(handle, MONITOR_DEFAULTTONEAREST)
                    : MonitorFromWindow(IntPtr.Zero, MONITOR_DEFAULTTOPRIMARY);

                if (hMonitor != IntPtr.Zero)
                {
                    var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                    if (GetMonitorInfo(hMonitor, ref monitorInfo))
                    {
                        var (dpiX, dpiY) = GetWindowDpiScale(window);
                        RECT bounds = useFullMonitorBounds ? monitorInfo.rcMonitor : monitorInfo.rcWork;
                        double left = bounds.Left / dpiX;
                        double top = bounds.Top / dpiY;
                        double width = Math.Max(1.0, (bounds.Right - bounds.Left) / dpiX);
                        double height = Math.Max(1.0, (bounds.Bottom - bounds.Top) / dpiY);
                        return new Rect(left, top, width, height);
                    }
                }
            }
            catch
            {
                // Fall back to primary screen / work area
            }

            return useFullMonitorBounds
                ? new Rect(0.0, 0.0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight)
                : SystemParameters.WorkArea;
        }

        public static Point GetCursorPositionInDips(Window window)
        {
            if (GetCursorPos(out POINT pt))
            {
                var (dpiX, dpiY) = GetWindowDpiScale(window);
                return new Point(pt.X / dpiX, pt.Y / dpiY);
            }

            return new Point(0.0, 0.0);
        }

        public static bool RepositionToDefault(
            Window window,
            string islandPosition,
            double edgeDistance,
            bool allowTaskbarOverlay = false)
        {
            bool isTop = string.Equals(islandPosition, AppSettings.PositionTop, StringComparison.OrdinalIgnoreCase);
            Rect bounds = GetMonitorBoundsInDips(window, allowTaskbarOverlay);

            double winWidth = ResolveWindowWidth(window);
            double winHeight = ResolveWindowHeight(window);

            window.Left = bounds.Left + (bounds.Width - winWidth) / 2.0;
            window.Top = isTop
                ? bounds.Top + edgeDistance - IslandEdgeOffset
                : bounds.Bottom - edgeDistance - (winHeight - IslandEdgeOffset);

            return isTop;
        }

        public static bool RestorePinnedPosition(
            Window window,
            AppSettings settings,
            string fallbackPosition,
            double fallbackEdgeDistance)
        {
            bool expandDownwards = !string.IsNullOrEmpty(settings.PinnedExpandDirection)
                ? string.Equals(settings.PinnedExpandDirection, AppSettings.PositionTop, StringComparison.OrdinalIgnoreCase)
                : string.Equals(fallbackPosition, AppSettings.PositionTop, StringComparison.OrdinalIgnoreCase);

            if (settings.PinnedLeft.HasValue && settings.PinnedTop.HasValue)
            {
                double left = settings.PinnedLeft.Value;
                double top = settings.PinnedTop.Value;

                double vLeft = SystemParameters.VirtualScreenLeft;
                double vTop = SystemParameters.VirtualScreenTop;
                double vWidth = SystemParameters.VirtualScreenWidth;
                double vHeight = SystemParameters.VirtualScreenHeight;

                if (left >= vLeft - 100.0 && left <= vLeft + vWidth - 100.0 &&
                    top >= vTop - 50.0 && top <= vTop + vHeight - 50.0)
                {
                    window.Left = left;
                    window.Top = top;
                    return AutoDetectAndClamp(window, expandDownwards, CompactMediaWidth, CompactHeight, settings.AllowTaskbarOverlay);
                }
            }

            return RepositionToDefault(window, fallbackPosition, fallbackEdgeDistance, settings.AllowTaskbarOverlay);
        }

        public static bool AutoDetectAndClamp(
            Window window,
            bool currentExpandDownwards,
            double cardWidth,
            double cardHeight,
            bool allowTaskbarOverlay = false)
        {
            Rect bounds = GetMonitorBoundsInDips(window, allowTaskbarOverlay);
            double winWidth = ResolveWindowWidth(window);
            double winHeight = ResolveWindowHeight(window);

            double cardScreenTop;
            double cardScreenBottom;

            if (currentExpandDownwards)
            {
                cardScreenTop = window.Top + IslandEdgeOffset;
                cardScreenBottom = cardScreenTop + cardHeight;
            }
            else
            {
                cardScreenBottom = window.Top + (winHeight - IslandEdgeOffset);
                cardScreenTop = cardScreenBottom - cardHeight;
            }

            double spaceBelow = bounds.Bottom - cardScreenTop;
            double spaceAbove = cardScreenBottom - bounds.Top;
            double requiredSpace = ExpandedHeight + ExpandDirectionBuffer;

            bool hasSpaceBelow = spaceBelow >= requiredSpace;
            bool hasSpaceAbove = spaceAbove >= requiredSpace;

            bool shouldExpandDownwards;
            if (hasSpaceBelow && !hasSpaceAbove)
            {
                shouldExpandDownwards = true;
            }
            else if (!hasSpaceBelow && hasSpaceAbove)
            {
                shouldExpandDownwards = false;
            }
            else if (hasSpaceBelow && hasSpaceAbove)
            {
                double screenCenterY = bounds.Top + (bounds.Height / 2.0);
                double cardCenterY = (cardScreenTop + cardScreenBottom) / 2.0;
                shouldExpandDownwards = cardCenterY < screenCenterY;
            }
            else
            {
                shouldExpandDownwards = spaceBelow >= spaceAbove;
            }

            if (shouldExpandDownwards != currentExpandDownwards)
            {
                window.Top = shouldExpandDownwards
                    ? cardScreenTop - IslandEdgeOffset
                    : cardScreenBottom - (winHeight - IslandEdgeOffset);
            }

            ClampWindowToWorkArea(window, bounds, shouldExpandDownwards, winWidth, winHeight, cardWidth, allowTaskbarOverlay);
            return shouldExpandDownwards;
        }

        private static void ClampWindowToWorkArea(
            Window window,
            Rect wa,
            bool expandDownwards,
            double winWidth,
            double winHeight,
            double cardWidth,
            bool allowTaskbarOverlay)
        {
            double cardLeftOffset = (winWidth - cardWidth) / 2.0;
            double cardScreenLeft = window.Left + cardLeftOffset;
            double cardScreenRight = cardScreenLeft + cardWidth;

            if (cardScreenLeft < wa.Left + ScreenClampMargin)
            {
                window.Left = wa.Left + ScreenClampMargin - cardLeftOffset;
            }
            else if (cardScreenRight > wa.Right - ScreenClampMargin)
            {
                window.Left = wa.Right - ScreenClampMargin - cardLeftOffset - cardWidth;
            }

            double verticalMargin = allowTaskbarOverlay ? 0.0 : ScreenClampMargin;

            if (expandDownwards)
            {
                double cardTop = window.Top + IslandEdgeOffset;
                double expandedBottom = cardTop + ExpandedHeight;

                if (cardTop < wa.Top + verticalMargin)
                {
                    window.Top = wa.Top + verticalMargin - IslandEdgeOffset;
                }
                else if (expandedBottom > wa.Bottom - verticalMargin)
                {
                    window.Top = wa.Bottom - verticalMargin - ExpandedHeight - IslandEdgeOffset;
                }
            }
            else
            {
                double bottomAnchorOffset = winHeight - IslandEdgeOffset;
                double cardBottom = window.Top + bottomAnchorOffset;
                double expandedTop = cardBottom - ExpandedHeight;

                if (expandedTop < wa.Top + verticalMargin)
                {
                    window.Top = wa.Top + verticalMargin + ExpandedHeight - bottomAnchorOffset;
                }
                else if (cardBottom > wa.Bottom - verticalMargin)
                {
                    window.Top = wa.Bottom - verticalMargin - bottomAnchorOffset;
                }
            }
        }

        private static double ResolveWindowWidth(Window window)
        {
            if (!double.IsNaN(window.Width) && window.Width > 0.0) return window.Width;
            if (window.ActualWidth > 0.0) return window.ActualWidth;
            return WindowWidth;
        }

        private static double ResolveWindowHeight(Window window)
        {
            if (!double.IsNaN(window.Height) && window.Height > 0.0) return window.Height;
            if (window.ActualHeight > 0.0) return window.ActualHeight;
            return WindowHeight;
        }

        #region Win32 P/Invoke

        private const uint MONITOR_DEFAULTTOPRIMARY = 1;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);

        #endregion
    }
}
