using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace PinkMode.Helpers
{
    public static class NeutralWallpaperGenerator
    {
        /// <summary>
        /// Generates a clean, understated 1920x1080 professional dark-slate wallpaper PNG for Work Mode.
        /// Does not overwrite existing files unless explicitly requested.
        /// </summary>
        public static string EnsureNeutralWallpaper(string wallpapersDir, bool overwrite = false)
        {
            if (!Directory.Exists(wallpapersDir))
            {
                Directory.CreateDirectory(wallpapersDir);
            }

            string targetPath = Path.Combine(wallpapersDir, "WorkMode_Neutral_1920x1080.png");
            if (File.Exists(targetPath) && !overwrite)
            {
                return targetPath;
            }

            const int width = 1920;
            const int height = 1080;

            using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                // Calm deep slate/navy gradient suitable for presentations and screen sharing
                using (var baseBrush = new LinearGradientBrush(
                    new Point(0, 0),
                    new Point(width, height),
                    Color.FromArgb(255, 18, 24, 34),
                    Color.FromArgb(255, 34, 45, 60)))
                {
                    g.FillRectangle(baseBrush, 0, 0, width, height);
                }

                // Subtle soft radial light upper-right
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(850, -320, 1450, 1180);
                    using (var radial = new PathGradientBrush(path))
                    {
                        radial.CenterColor = Color.FromArgb(42, 112, 145, 186);
                        radial.SurroundColors = new[] { Color.FromArgb(0, 18, 24, 34) };
                        g.FillPath(radial, path);
                    }
                }

                // Subtle lower-left cool depth
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(-360, 420, 1300, 960);
                    using (var radial = new PathGradientBrush(path))
                    {
                        radial.CenterColor = Color.FromArgb(28, 72, 98, 128);
                        radial.SurroundColors = new[] { Color.FromArgb(0, 18, 24, 34) };
                        g.FillPath(radial, path);
                    }
                }

                // Minimalist architectural diagonal planes (very faint)
                using (var pen = new Pen(Color.FromArgb(14, 210, 224, 240), 1.5f))
                {
                    g.DrawBezier(pen,
                        new PointF(-60, 780),
                        new PointF(520, 560),
                        new PointF(1220, 960),
                        new PointF(1980, 620));
                    g.DrawBezier(pen,
                        new PointF(-60, 840),
                        new PointF(640, 610),
                        new PointF(1320, 1020),
                        new PointF(1980, 690));
                }

                using (var softWave = new GraphicsPath())
                {
                    softWave.StartFigure();
                    softWave.AddBezier(
                        new PointF(0, 820),
                        new PointF(560, 660),
                        new PointF(1260, 980),
                        new PointF(1920, 740));
                    softWave.AddLine(1920, 1080, 0, 1080);
                    softWave.CloseFigure();
                    using (var waveBrush = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
                    {
                        g.FillPath(waveBrush, softWave);
                    }
                }

                bitmap.Save(targetPath, ImageFormat.Png);
            }

            return targetPath;
        }
    }
}
