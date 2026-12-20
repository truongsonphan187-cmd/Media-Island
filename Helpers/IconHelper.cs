using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Drawing.Color;
using Pen = System.Drawing.Pen;

namespace DynamicIslandMedia.Helpers
{
    public static class IconHelper
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        private static Icon? _cachedIcon;
        private static Icon? _cachedTrayDarkOn;
        private static Icon? _cachedTrayDarkOff;
        private static Icon? _cachedTrayLightOn;
        private static Icon? _cachedTrayLightOff;
        private static ImageSource? _cachedFallbackArt;

        private static bool IsWindowsTaskbarLight()
        {
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                if (key?.GetValue("SystemUsesLightTheme") is int val)
                {
                    return val != 0;
                }
            }
            catch
            {
                // Default to dark taskbar if registry unavailable
            }
            return false;
        }

        /// <summary>
        /// Returns the application icon. First checks Assets/app_icon.ico, and if missing or invalid,
        /// generates a crisp procedural music note Icon.
        /// </summary>
        public static Icon GetAppIcon()
        {
            if (_cachedIcon != null)
                return _cachedIcon;

            try
            {
                // Check relative paths
                string[] potentialPaths =
                {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "app_icon.ico"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.ico"),
                    Path.Combine(Directory.GetCurrentDirectory(), "Assets", "app_icon.ico"),
                    "Assets\\app_icon.ico"
                };

                foreach (var path in potentialPaths)
                {
                    if (File.Exists(path))
                    {
                        try
                        {
                            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                            _cachedIcon = new Icon(fs);
                            return _cachedIcon;
                        }
                        catch
                        {
                            // If file cannot be read, continue to next or fallback
                        }
                    }
                }
            }
            catch
            {
                // Fall through to procedural generation
            }

            // Procedural generation fallback
            _cachedIcon = GenerateProceduralMusicIcon(32);
            return _cachedIcon;
        }

        /// <summary>
        /// Returns the sculpted monochrome B3 Dual-Layer Wave-Beam Note tray icon,
        /// automatically adapting between luminous pearl (Dark Taskbar) and deep ink-obsidian (Light Taskbar).
        /// State 1 (ON): Sculpted 2-layer monochrome wave-beam note.
        /// State 2 (OFF): Dimmed note with crisp matching diagonal strike-through slash.
        /// </summary>
        public static Icon GetTrayIcon(bool isEnabled)
        {
            bool isLightTaskbar = IsWindowsTaskbarLight();

            if (isLightTaskbar)
            {
                if (isEnabled)
                {
                    return _cachedTrayLightOn ??= GenerateProceduralMusicIcon(32, isLightTaskbar: true);
                }
                return _cachedTrayLightOff ??= CreateStrikeThroughIcon(
                    _cachedTrayLightOn ??= GenerateProceduralMusicIcon(32, isLightTaskbar: true),
                    32,
                    isLightTaskbar: true);
            }

            if (isEnabled)
            {
                return _cachedTrayDarkOn ??= GenerateProceduralMusicIcon(32, isLightTaskbar: false);
            }
            return _cachedTrayDarkOff ??= CreateStrikeThroughIcon(
                _cachedTrayDarkOn ??= GenerateProceduralMusicIcon(32, isLightTaskbar: false),
                32,
                isLightTaskbar: false);
        }

        /// <summary>
        /// Overlays a crisp theme-aware diagonal strike-through slash over the dimmed base icon.
        /// </summary>
        public static Icon CreateStrikeThroughIcon(Icon baseIcon, int size = 32, bool isLightTaskbar = false)
        {
            using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                // Draw base icon dimmed (~38% opacity) so the diagonal slash reads cleanly at 16–32px
                using (var baseBmp = baseIcon.ToBitmap())
                using (var attrs = new System.Drawing.Imaging.ImageAttributes())
                {
                    var matrix = new System.Drawing.Imaging.ColorMatrix { Matrix33 = 0.38f };
                    attrs.SetColorMatrix(matrix);
                    g.DrawImage(
                        baseBmp,
                        new Rectangle(0, 0, size, size),
                        0, 0, baseBmp.Width, baseBmp.Height,
                        GraphicsUnit.Pixel,
                        attrs);
                }

                // Crisp Windows 11 proportional diagonal slash (matching 24x24 viewBox)
                float s = size / 24f;
                float x1 = 4f * s;
                float y1 = 4f * s;
                float x2 = 20f * s;
                float y2 = 20f * s;

                Color outlineColor = isLightTaskbar
                    ? Color.FromArgb(235, 238, 242, 247)
                    : Color.FromArgb(235, 24, 26, 34);
                Color slashColor = isLightTaskbar
                    ? Color.FromArgb(255, 24, 24, 27)
                    : Color.FromArgb(255, 244, 244, 245);

                using (var shadowPen = new Pen(outlineColor, 3.3f * s)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                })
                {
                    g.DrawLine(shadowPen, x1, y1, x2, y2);
                }

                using (var slashPen = new Pen(slashColor, 1.8f * s)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                })
                {
                    g.DrawLine(slashPen, x1, y1, x2, y2);
                }
            }

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var tempIcon = Icon.FromHandle(hIcon);
                return (Icon)tempIcon.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        private static GraphicsPath CreateRoundedRectPath(float x, float y, float w, float h, float r)
        {
            var path = new GraphicsPath();
            float d = r * 2f;
            path.AddArc(x, y, d, d, 180f, 90f);
            path.AddArc(x + w - d, y, d, d, 270f, 90f);
            path.AddArc(x + w - d, y + h - d, d, d, 0f, 90f);
            path.AddArc(x, y + h - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        /// <summary>
        /// Procedurally generates the 4x-supersampled Concept 1 Spirit Emblem Tile tray icon:
        /// Full-bleed twilight obsidian glass squircle (matching flagship tray icons like Armoury Crate)
        /// with Spirit Blossom Moonlit Wisteria beveled rim and bold sculpted M2 wave-beam note.
        /// </summary>
        public static Icon GenerateProceduralMusicIcon(int size = 32, bool isLightTaskbar = false)
        {
            try
            {
                int ss = Math.Min(256, size * 4);
                using var hi = new Bitmap(ss, ss, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(hi))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);

                    float s = ss / 100f;
                    Color c1 = Color.FromArgb(255, 103, 232, 249); // #67E8F9 Moonlit Cyan
                    Color c2 = Color.FromArgb(255, 196, 181, 253); // #C4B5FD Twilight Wisteria
                    Color c3 = Color.FromArgb(255, 251, 207, 232); // #FBCFE8 Blossom Rose

                    // 1) Full-bleed twilight obsidian glass squircle (4..96, r=22)
                    using (var sqPath = CreateRoundedRectPath(4f * s, 4f * s, 92f * s, 92f * s, 22f * s))
                    {
                        using (var bgBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                            new PointF(0f, 0f),
                            new PointF(ss, ss),
                            Color.FromArgb(255, 28, 34, 60),
                            Color.FromArgb(255, 12, 14, 28)))
                        {
                            g.FillPath(bgBrush, sqPath);
                        }

                        // 2) Subtle Moonlit Cyan radial bloom inside upper-left
                        using (var glowPath = new GraphicsPath())
                        {
                            glowPath.AddEllipse(-18f * s, -18f * s, 116f * s, 116f * s);
                            using var pgb = new PathGradientBrush(glowPath)
                            {
                                CenterPoint = new PointF(35f * s, 28f * s),
                                CenterColor = Color.FromArgb(72, 103, 232, 249),
                                SurroundColors = new[] { Color.FromArgb(0, 251, 207, 232) }
                            };
                            g.SetClip(sqPath);
                            g.FillPath(pgb, glowPath);
                            g.ResetClip();
                        }

                        // 3) Spirit Blossom beveled rim (slightly stronger on Light Taskbar for crisp edge)
                        int rimA1 = isLightTaskbar ? 175 : 145;
                        int rimA2 = isLightTaskbar ? 145 : 112;
                        using (var rimBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                            new PointF(0f, 0f),
                            new PointF(ss, ss),
                            Color.FromArgb(rimA1, 103, 232, 249),
                            Color.FromArgb(rimA2, 251, 207, 232)))
                        using (var rimPen = new Pen(rimBrush, 3.2f * s))
                        {
                            g.DrawPath(rimPen, sqPath);
                        }
                    }

                    // 4) Bold sculpted M2 Wave-Beam Note centered inside the tile
                    using var gradBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                        new PointF(20f * s, 20f * s),
                        new PointF(80f * s, 80f * s),
                        c1,
                        c3);
                    gradBrush.InterpolationColors = new ColorBlend(3)
                    {
                        Colors = new[] { c1, c2, c3 },
                        Positions = new[] { 0.0f, 0.52f, 1.0f }
                    };

                    using (var path = new GraphicsPath())
                    using (var pen = new Pen(gradBrush, 8.2f * s)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    })
                    {
                        path.AddLine(40f * s, 67f * s, 40f * s, 28f * s);
                        path.AddBezier(
                            40f * s, 28f * s,
                            51f * s, 19f * s,
                            64f * s, 34f * s,
                            75f * s, 24f * s);
                        path.AddLine(75f * s, 24f * s, 75f * s, 59f * s);
                        g.DrawPath(pen, path);
                    }

                    using var bLeft = new SolidBrush(c1);
                    using var bRight = new SolidBrush(c3);

                    var state = g.Save();
                    g.TranslateTransform(31.5f * s, 70f * s);
                    g.RotateTransform(-18f);
                    g.FillEllipse(bLeft, -12f * s, -9f * s, 24f * s, 18f * s);
                    g.Restore(state);

                    state = g.Save();
                    g.TranslateTransform(66.5f * s, 61.5f * s);
                    g.RotateTransform(-18f);
                    g.FillEllipse(bRight, -12f * s, -9f * s, 24f * s, 18f * s);
                    g.Restore(state);
                }

                using var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var go = Graphics.FromImage(bmp))
                {
                    go.SmoothingMode = SmoothingMode.HighQuality;
                    go.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    go.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    go.DrawImage(hi, 0, 0, size, size);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using var tempIcon = Icon.FromHandle(hIcon);
                    return (Icon)tempIcon.Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
            catch
            {
                return SystemIcons.Application;
            }
        }

        /// <summary>
        /// Disposes cached tray and application icons on shutdown.
        /// </summary>
        public static void Cleanup()
        {
            static void DisposeSafe(ref Icon? icon)
            {
                try
                {
                    if (icon != null && !ReferenceEquals(icon, SystemIcons.Application))
                    {
                        icon.Dispose();
                    }
                }
                catch
                {
                    // Ignore disposal errors on shutdown
                }
                finally
                {
                    icon = null;
                }
            }

            DisposeSafe(ref _cachedIcon);
            DisposeSafe(ref _cachedTrayDarkOn);
            DisposeSafe(ref _cachedTrayDarkOff);
            DisposeSafe(ref _cachedTrayLightOn);
            DisposeSafe(ref _cachedTrayLightOff);
        }

        /// <summary>
        /// Provides a crisp vector WPF ImageSource (Spirit Blossom Akana Dusk M2 Wave-Beam Note)
        /// used as fallback when media has no album artwork.
        /// </summary>
        public static ImageSource GetFallbackAlbumArt()
        {
            if (_cachedFallbackArt != null)
                return _cachedFallbackArt;

            var group = new DrawingGroup();

            // Moonlit Wisteria twilight rounded rect
            var bgBrush = new System.Windows.Media.LinearGradientBrush(
                System.Windows.Media.Color.FromRgb(23, 29, 54),
                System.Windows.Media.Color.FromRgb(13, 15, 32),
                45.0
            );
            var rimBrush = new System.Windows.Media.LinearGradientBrush(
                System.Windows.Media.Color.FromArgb(128, 103, 232, 249),
                System.Windows.Media.Color.FromArgb(92, 196, 181, 253),
                45.0
            );
            group.Children.Add(new GeometryDrawing(
                bgBrush,
                new System.Windows.Media.Pen(rimBrush, 1.4),
                new RectangleGeometry(new System.Windows.Rect(0, 0, 100, 100), 16, 16)
            ));

            var c1 = System.Windows.Media.Color.FromRgb(103, 232, 249); // #67E8F9
            var c2 = System.Windows.Media.Color.FromRgb(196, 181, 253); // #C4B5FD
            var c3 = System.Windows.Media.Color.FromRgb(251, 207, 232); // #FBCFE8

            var noteBrush = new System.Windows.Media.LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            noteBrush.GradientStops.Add(new GradientStop(c1, 0.0));
            noteBrush.GradientStops.Add(new GradientStop(c2, 0.52));
            noteBrush.GradientStops.Add(new GradientStop(c3, 1.0));

            // Bold sculpted M2 wave-beam + stems matching Concept 1 Spirit Emblem Tile
            var waveGeo = Geometry.Parse("M 40,67 L 40,28 C 51,19 64,34 75,24 L 75,59");
            var wavePen = new System.Windows.Media.Pen(noteBrush, 8.2)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            group.Children.Add(new GeometryDrawing(null, wavePen, waveGeo));

            var leftHead = new EllipseGeometry(new System.Windows.Point(31.5, 70.0), 12.0, 9.0)
            {
                Transform = new RotateTransform(-18, 31.5, 70.0)
            };
            var rightHead = new EllipseGeometry(new System.Windows.Point(66.5, 61.5), 12.0, 9.0)
            {
                Transform = new RotateTransform(-18, 66.5, 61.5)
            };
            group.Children.Add(new GeometryDrawing(new SolidColorBrush(c1), null, leftHead));
            group.Children.Add(new GeometryDrawing(new SolidColorBrush(c3), null, rightHead));

            var drawingImage = new DrawingImage(group);
            drawingImage.Freeze();
            _cachedFallbackArt = drawingImage;
            return _cachedFallbackArt;
        }
    }
}
