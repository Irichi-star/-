using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace VanishApp
{
    // Палитра приложения: тёмная тема с фиолетовым акцентом (стиль Vanish).
    internal static class Theme
    {
        public static readonly Color BgTop = Color.FromArgb(27, 22, 38);
        public static readonly Color BgBottom = Color.FromArgb(12, 9, 18);
        public static readonly Color TextMain = Color.FromArgb(244, 242, 250);
        public static readonly Color TextNav = Color.FromArgb(226, 221, 240);
        public static readonly Color TextMuted = Color.FromArgb(183, 176, 199);
        public static readonly Color TextFaint = Color.FromArgb(126, 119, 144);
        public static readonly Color PillFill = Color.FromArgb(27, 23, 38);
        public static readonly Color PillFillHover = Color.FromArgb(38, 32, 53);
        public static readonly Color PillBorder = Color.FromArgb(74, 63, 99);
        public static readonly Color ChipFill = Color.FromArgb(30, 25, 43);
        public static readonly Color Accent = Color.FromArgb(169, 143, 255);
        public static readonly Color AccentLight = Color.FromArgb(200, 183, 255);
        public static readonly Color AccentDark = Color.FromArgb(143, 111, 250);
        public static readonly Color AccentHoverLight = Color.FromArgb(214, 201, 255);
        public static readonly Color AccentHoverDark = Color.FromArgb(160, 132, 255);
        public static readonly Color AccentPressedLight = Color.FromArgb(174, 152, 246);
        public static readonly Color AccentPressedDark = Color.FromArgb(122, 92, 235);
        public static readonly Color DarkText = Color.FromArgb(23, 16, 34);
        public static readonly Color Success = Color.FromArgb(166, 226, 152);
        public static readonly Color Warning = Color.FromArgb(235, 195, 120);

        // Системная шапка окна: почти чёрная, чтобы не выделяться на тёмном интерфейсе.
        public static readonly Color CaptionBar = Color.FromArgb(16, 13, 22);
        public static readonly Color CaptionText = Color.FromArgb(232, 228, 242);
        public static readonly Color CaptionBorder = Color.FromArgb(40, 34, 54);
    }

    // Оформление системного заголовка окна средствами DWM (Windows 10/11).
    internal static class WindowChrome
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeOld = 19;
        private const int DwmwaBorderColor = 34;
        private const int DwmwaCaptionColor = 35;
        private const int DwmwaTextColor = 36;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void ApplyDarkTitleBar(IntPtr handle)
        {
            if (handle == IntPtr.Zero)
            {
                return;
            }

            TrySet(handle, DwmwaUseImmersiveDarkMode, 1);
            TrySet(handle, DwmwaUseImmersiveDarkModeOld, 1);
            TrySet(handle, DwmwaCaptionColor, ToColorRef(Theme.CaptionBar));
            TrySet(handle, DwmwaTextColor, ToColorRef(Theme.CaptionText));
            TrySet(handle, DwmwaBorderColor, ToColorRef(Theme.CaptionBorder));
        }

        private static void TrySet(IntPtr handle, int attribute, int value)
        {
            // На старых Windows нужный атрибут может отсутствовать — молча пропускаем.
            try
            {
                DwmSetWindowAttribute(handle, attribute, ref value, sizeof(int));
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        private static int ToColorRef(Color color)
        {
            return color.R | (color.G << 8) | (color.B << 16);
        }
    }

    // Вспомогательная геометрия: скруглённый прямоугольник.
    internal static class GraphicsHelper
    {
        public static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            radius = Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2);

            if (radius <= 1)
            {
                path.AddRectangle(bounds);
                return path;
            }

            int d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        // Форма контрола задаётся через Region: так не нужен «прозрачный» фон,
        // из-за которого WinForms дорисовывал соседние контролы в чужих областях.
        public static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius))
            {
                Region previous = control.Region;
                control.Region = new Region(path);

                if (previous != null)
                {
                    previous.Dispose();
                }
            }
        }

        public static void ApplyEllipseRegion(Control control)
        {
            if (control.Width <= 0 || control.Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(new Rectangle(0, 0, control.Width, control.Height));
                Region previous = control.Region;
                control.Region = new Region(path);

                if (previous != null)
                {
                    previous.Dispose();
                }
            }
        }
    }

    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            // Чёткая картинка на мониторах с масштабированием (125 %, 150 % и т. д.).
            SetProcessDPIAware();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
    // Кнопка со скруглёнными углами: заливка сплошная или градиентом, с бордюром.
    internal class RoundButton : Button
    {
        public Color TopColor = Color.Empty;
        public Color BottomColor = Color.Empty;
        public Color HoverTopColor = Color.Empty;
        public Color HoverBottomColor = Color.Empty;
        public Color PressedTopColor = Color.Empty;
        public Color PressedBottomColor = Color.Empty;
        public Color BorderColor = Color.Empty;
        public int BorderWidth;
        public int CornerRadius = 14;

        private bool hovered;
        private bool pressed;

        public RoundButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgTop;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateShape();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateShape();
        }

        private void UpdateShape()
        {
            GraphicsHelper.ApplyRoundedRegion(this, CornerRadius);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                pressed = true;
                Invalidate();
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);

            if (!Enabled)
            {
                using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, CornerRadius))
                {
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(34, 29, 46)))
                    {
                        g.FillPath(brush, path);
                    }
                }

                TextRenderer.DrawText(g, Text, Font, bounds, Color.FromArgb(112, 106, 128),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                return;
            }

            Color top = Pick(TopColor, HoverTopColor, PressedTopColor);
            Color bottom = Pick(BottomColor, HoverBottomColor, PressedBottomColor);

            using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, CornerRadius))
            {
                if (!top.IsEmpty)
                {
                    if (bottom.IsEmpty || top == bottom)
                    {
                        using (SolidBrush brush = new SolidBrush(top))
                        {
                            g.FillPath(brush, path);
                        }
                    }
                    else
                    {
                        using (LinearGradientBrush brush = new LinearGradientBrush(bounds, top, bottom, 90f))
                        {
                            g.FillPath(brush, path);
                        }
                    }
                }

                if (BorderWidth > 0 && !BorderColor.IsEmpty)
                {
                    using (Pen pen = new Pen(BorderColor, BorderWidth))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            TextRenderer.DrawText(g, Text, Font, bounds, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private Color Pick(Color normal, Color hoverColor, Color pressedColor)
        {
            if (pressed && !pressedColor.IsEmpty)
            {
                return pressedColor;
            }

            if (hovered && !hoverColor.IsEmpty)
            {
                return hoverColor;
            }

            return normal;
        }
    }
    // «Пилюля»: скруглённая плашка с текстом по центру (логотип, бейджи).
    internal class PillLabel : Control
    {
        public Color FillColor = Theme.PillFill;
        public Color BorderColor = Color.Empty;
        public int BorderWidth;
        public int CornerRadius = 999;

        public PillLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgTop;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateShape();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateShape();
        }

        private void UpdateShape()
        {
            GraphicsHelper.ApplyRoundedRegion(this, CornerRadius > 500 ? Math.Min(Width, Height) / 2 : CornerRadius);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = CornerRadius > 500 ? Math.Min(bounds.Width, bounds.Height) / 2 : CornerRadius;

            using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, radius))
            {
                using (SolidBrush brush = new SolidBrush(FillColor))
                {
                    g.FillPath(brush, path);
                }

                if (BorderWidth > 0 && !BorderColor.IsEmpty)
                {
                    using (Pen pen = new Pen(BorderColor, BorderWidth))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            TextRenderer.DrawText(g, Text, Font, bounds, ForeColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // Иконка «человечек» (голова и плечи). Нужна и плашке входа, и гостевой аватарке.
    internal static class PersonGlyph
    {
        public static void Draw(Graphics g, Rectangle bounds, Color color, float strokeWidth)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Пропорции как у системной иконки профиля: голова сверху, широкий «торс» снизу.
            float headDiameter = Math.Max(4f, bounds.Width * 0.36f);
            float headX = bounds.X + (bounds.Width - headDiameter) / 2f;
            float headY = bounds.Y + bounds.Height * 0.30f - headDiameter / 2f;

            float left = bounds.X + bounds.Width * 0.12f;
            float right = bounds.X + bounds.Width * 0.88f;
            float top = bounds.Y + bounds.Height * 0.60f;
            float bottom = bounds.Y + bounds.Height * 0.90f;
            float corner = Math.Min(bounds.Width * 0.18f, (right - left) / 2f);

            using (Pen pen = new Pen(color, strokeWidth))
            using (GraphicsPath head = new GraphicsPath())
            using (GraphicsPath body = new GraphicsPath())
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                head.AddEllipse(new RectangleF(headX, headY, headDiameter, headDiameter));
                g.DrawPath(pen, head);

                // «Торс»: прямой верх со скруглёнными углами и борта, уходящие вниз.
                body.AddLine(left, bottom, left, top + corner);
                body.AddArc(left, top, corner * 2f, corner * 2f, 180f, 90f);
                body.AddLine(left + corner, top, right - corner, top);
                body.AddArc(right - corner * 2f, top, corner * 2f, corner * 2f, 270f, 90f);
                body.AddLine(right, top + corner, right, bottom);
                g.DrawPath(pen, body);
            }
        }
    }

    // Плашка входа: иконка человечка слева и надпись («Вход в сервис» / «Выйти»).
    internal class AuthPillButton : PillLabel
    {
        public Color HoverFillColor = Theme.PillFillHover;
        public Color HoverTextColor = Color.Empty;
        public int GlyphSize = 20;
        public int SidePadding = 15;
        public int GlyphGap = 9;

        private bool hovered;
        private bool pressed;

        public AuthPillButton()
        {
            Cursor = Cursors.Hand;
        }

        // Ширина по тексту: два отступа + иконка + зазор + надпись.
        public int MeasureWidth()
        {
            Size textSize = TextRenderer.MeasureText(Text, Font, new Size(4000, 100),
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);

            return SidePadding * 2 + GlyphSize + GlyphGap + textSize.Width + 2;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                pressed = true;
                Invalidate();
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = CornerRadius > 500 ? Math.Min(bounds.Width, bounds.Height) / 2 : CornerRadius;

            Color textColor = hovered && !HoverTextColor.IsEmpty ? HoverTextColor : ForeColor;
            Color fillColor = hovered && !HoverFillColor.IsEmpty ? HoverFillColor : FillColor;

            using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, radius))
            {
                using (SolidBrush brush = new SolidBrush(fillColor))
                {
                    g.FillPath(brush, path);
                }

                if (BorderWidth > 0 && !BorderColor.IsEmpty)
                {
                    using (Pen pen = new Pen(BorderColor, BorderWidth))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            Rectangle glyph = new Rectangle(SidePadding, (Height - GlyphSize) / 2, GlyphSize, GlyphSize);
            PersonGlyph.Draw(g, glyph, textColor, pressed ? 1.5f : 1.7f);

            Rectangle textBounds = new Rectangle(glyph.Right + GlyphGap, 0,
                Math.Max(0, Width - glyph.Right - GlyphGap - SidePadding), Height);

            TextRenderer.DrawText(g, Text, Font, textBounds, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        }
    }

    // Панель-«поле» со скруглёнными углами и бордюром (внутрь кладётся TextBox).
    internal class RoundPanel : Panel
    {
        public Color FillColor = Theme.PillFill;
        public Color BorderColor = Theme.PillBorder;
        public int BorderWidth = 1;
        public int CornerRadius = 14;

        public RoundPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.PillFill;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateShape();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateShape();
        }

        private void UpdateShape()
        {
            GraphicsHelper.ApplyRoundedRegion(this, CornerRadius);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, CornerRadius))
            {
                using (SolidBrush brush = new SolidBrush(FillColor))
                {
                    g.FillPath(brush, path);
                }

                if (BorderWidth > 0 && !BorderColor.IsEmpty)
                {
                    using (Pen pen = new Pen(BorderColor, BorderWidth))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }
        }
    }
    // Вертикальная карточка-превью клипа: градиент, силуэт человека и субтитр.
    internal class ClipCard : Control
    {
        public Color TopColor = Color.FromArgb(84, 78, 104);
        public Color BottomColor = Color.FromArgb(28, 24, 38);
        public int CornerRadius = 18;

        private bool hovered;
        private bool selected;

        public ClipCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgTop;
            Cursor = Cursors.Hand;
        }

        // Выбранная карточка подсвечивается рамкой (клик по «Play» выбирает клип).
        public bool Selected
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateShape();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateShape();
        }

        private void UpdateShape()
        {
            GraphicsHelper.ApplyRoundedRegion(this, CornerRadius);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, 18))
            {
                using (LinearGradientBrush card = new LinearGradientBrush(bounds, TopColor, BottomColor, 90f))
                {
                    g.FillPath(card, path);
                }

                // Мягкий блик сверху: окно выглядит объёмным, но остаётся пустым.
                GraphicsState state = g.Save();
                g.SetClip(path);

                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(new Rectangle(-Width / 2, -Height, Width * 2, Height * 2));

                    using (PathGradientBrush glow = new PathGradientBrush(glowPath))
                    {
                        glow.CenterColor = Color.FromArgb(20, 255, 255, 255);
                        glow.SurroundColors = new[] { Color.FromArgb(0, 255, 255, 255) };
                        g.FillPath(glow, glowPath);
                    }
                }

                g.Restore(state);

                // Полупрозрачная кнопка Play: подсказывает, что это окно клипа.
                int radius = Math.Max(10, Math.Min(19, Width / 5));
                Rectangle playCircle = new Rectangle((Width - radius * 2) / 2,
                    (Height - radius * 2) / 2, radius * 2, radius * 2);

                using (SolidBrush circleFill = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
                using (Pen circleEdge = new Pen(Color.FromArgb(74, 255, 255, 255), 1.2f))
                {
                    g.FillEllipse(circleFill, playCircle);
                    g.DrawEllipse(circleEdge, playCircle);
                }

                Point[] playTriangle = new Point[]
                {
                    new Point(playCircle.X + (int)(playCircle.Width * 0.39f), playCircle.Y + (int)(playCircle.Height * 0.29f)),
                    new Point(playCircle.X + (int)(playCircle.Width * 0.39f), playCircle.Y + (int)(playCircle.Height * 0.71f)),
                    new Point(playCircle.X + (int)(playCircle.Width * 0.74f), playCircle.Y + (int)(playCircle.Height * 0.50f))
                };

                using (SolidBrush triangleFill = new SolidBrush(Color.FromArgb(150, 238, 234, 252)))
                {
                    g.FillPolygon(triangleFill, playTriangle);
                }

                Color borderColor;
                float borderWidth;
                if (selected)
                {
                    borderColor = Theme.AccentLight;
                    borderWidth = 2f;
                }
                else if (hovered)
                {
                    borderColor = Color.FromArgb(150, 200, 183, 255);
                    borderWidth = 1.5f;
                }
                else
                {
                    borderColor = Color.FromArgb(74, 158, 143, 205);
                    borderWidth = 1f;
                }

                using (Pen border = new Pen(borderColor, borderWidth))
                {
                    g.DrawPath(border, path);
                }
            }
        }
    }
    // Тонкая полоса прогресса с градиентной заливкой (вместо системного ProgressBar).
    internal class LineProgress : Control
    {
        private int progressValue;

        public LineProgress()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgTop;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateShape();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateShape();
        }

        private void UpdateShape()
        {
            if (Width <= 0 || Height <= 0)
            {
                return;
            }

            using (GraphicsPath path = GraphicsHelper.RoundedRect(new Rectangle(0, Height / 2 - 2, Width, 4), 2))
            {
                Region previous = Region;
                Region = new Region(path);

                if (previous != null)
                {
                    previous.Dispose();
                }
            }
        }

        public int Value
        {
            get { return progressValue; }
            set
            {
                progressValue = Math.Max(0, Math.Min(100, value));
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle track = new Rectangle(0, Height / 2 - 2, Width - 1, 4);

            using (GraphicsPath path = GraphicsHelper.RoundedRect(track, 2))
            using (SolidBrush back = new SolidBrush(Color.FromArgb(60, 74, 63, 99)))
            {
                g.FillPath(back, path);
            }

            if (progressValue > 0)
            {
                int filledWidth = Math.Max(6, Width * progressValue / 100);
                Rectangle filled = new Rectangle(0, track.Y, Math.Min(filledWidth, Width - 1), track.Height);

                using (GraphicsPath path = GraphicsHelper.RoundedRect(filled, 2))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(Width, 12), Height), Theme.AccentLight, Theme.AccentDark, 0f))
                {
                    g.FillPath(brush, path);
                }
            }
        }
    }
    // Главное окно: лендинг Vanish (макет интерфейса).
    internal sealed class MainForm : Form
    {
        private const string DefaultBadgeText = "5 клипов за 5 минут";

        // Правый край шапки: плашка входа прижата к нему (аватарки справа больше нет).
        private const int HeaderRightEdge = 1024;
        private const string DefaultStatusText = "Готово к работе: вставьте ссылку на видео и нажмите «Нарезать бесплатно».";

        // Логотип-пилюля в шапке: клик по нему возвращает форму к исходному виду.
        private static readonly Rectangle LogoBounds = new Rectangle(24, 14, 132, 40);

        private readonly AuthPillButton authPill = new AuthPillButton();
        private readonly Font logoFont = new Font("Segoe UI", 15f, FontStyle.Bold);
        private Label[] navLinks;
        private bool signedIn;

        private readonly Label heroTitle = new Label();
        private readonly Label heroSubtitle = new Label();
        private readonly RoundPanel linkPanel = new RoundPanel();
        private readonly TextBox linkBox = new TextBox();
        private readonly Label linkPlaceholder = new Label();
        private readonly RoundButton uploadButton = new RoundButton();
        private readonly RoundButton cutButton = new RoundButton();
        private readonly Label hintLabel = new Label();
        private readonly Label statusLabel = new Label();
        private readonly LineProgress progress = new LineProgress();
        private readonly Label settingsLabel = new Label();
        private readonly Label statsLabel = new Label();
        private readonly RoundButton fullscreenButton = new RoundButton();
        private readonly RoundButton storageButton = new RoundButton();

        private readonly PillLabel clipBadge = new PillLabel();
        private readonly ClipCard leftCard = new ClipCard();
        private readonly ClipCard centerCard = new ClipCard();
        private readonly ClipCard rightCard = new ClipCard();
        private readonly ClipCard fourthCard = new ClipCard();
        private readonly ClipCard fifthCard = new ClipCard();
        private ClipCard[] clipCards;

        private bool busy;
        private volatile bool cancelCut;
        private string[] clipFiles;
        private string userName;

        // Параметры нарезки (меняются в окне «Настройки клипов»).
        private int clipCount = 5;
        private bool subtitlesEnabled = true;
        private string aspectRatio = "9:16";
        private string outputQuality = "720p";
        private bool smartHighlights = true;
        private FormWindowState previousWindowState = FormWindowState.Normal;
        private FormBorderStyle previousBorderStyle = FormBorderStyle.FixedSingle;
        private bool fullscreen;

        public MainForm()
        {
            SuspendLayout();
            DoubleBuffered = true;

            Text = "Vanish — нарезка длинных видео на клипы";
            ClientSize = new Size(1040, 670);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            MinimumSize = new Size(900, 600);
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.75f);
            AllowDrop = true;
            KeyPreview = true;
            DragEnter += MainFormOnDragEnter;
            DragDrop += MainFormOnDragDrop;
            Resize += MainFormOnResize;

            BuildHeader();
            BuildHero();
            BuildSidebar();
            BuildFooter();

            AcceptButton = cutButton;

            LoadAppIcon();
            UpdateLinkPlaceholder();
            LoadExistingClips();
            ResumeLayout(false);
            LayoutResponsive();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            LayoutResponsive();
        }

        private void MainFormOnResize(object sender, EventArgs e)
        {
            LayoutResponsive();
        }

        private void LayoutResponsive()
        {
            if (ClientSize.Width < 1 || ClientSize.Height < 1 || navLinks == null)
            {
                return;
            }

            int width = ClientSize.Width;
            int height = ClientSize.Height;
            int margin = Math.Max(30, Math.Min(64, width / 28));
            int headerRight = width - margin;

            authPill.Left = Math.Max(24, headerRight - authPill.Width);
            storageButton.Left = Math.Max(24, authPill.Left - storageButton.Width - 12);
            fullscreenButton.Left = Math.Max(24, storageButton.Left - fullscreenButton.Width - 10);

            int navRight = fullscreenButton.Left - 16;
            int navTotal = navLinks.Sum(link => link.Width) + 8 * (navLinks.Length - 1);
            int navX = Math.Max(170, navRight - navTotal);
            foreach (Label link in navLinks)
            {
                link.Left = navX;
                navX += link.Width + 8;
            }

            int contentTop = 80;
            int footerHeight = 28;
            int bottom = height - footerHeight;
            int columnGap = Math.Max(28, width / 32);
            int leftWidth = Math.Max(440, Math.Min(760, (int)(width * 0.53f)));
            int rightLeft = margin + leftWidth + columnGap;
            int rightWidth = Math.Max(240, width - rightLeft - margin);

            heroTitle.Left = margin - 4;
            heroTitle.Top = contentTop;
            heroTitle.Width = leftWidth;
            heroSubtitle.Left = margin;
            heroSubtitle.Top = contentTop + 178;
            heroSubtitle.Width = leftWidth;

            linkPanel.Left = margin;
            linkPanel.Top = contentTop + 246;
            linkPanel.Width = leftWidth;
            linkBox.Width = Math.Max(100, linkPanel.Width - 34);
            linkPlaceholder.Width = Math.Max(100, linkPanel.Width - 60);

            int actionTop = linkPanel.Bottom + 16;
            int actionGap = 20;
            int actionWidth = Math.Max(180, (leftWidth - actionGap) / 2);
            uploadButton.Left = margin;
            uploadButton.Top = actionTop;
            uploadButton.Width = actionWidth;
            cutButton.Left = uploadButton.Right + actionGap;
            cutButton.Top = actionTop;
            cutButton.Width = Math.Max(180, leftWidth - actionWidth - actionGap);

            hintLabel.Left = margin;
            hintLabel.Top = actionTop + 68;
            hintLabel.Width = leftWidth;
            statusLabel.Left = margin;
            statusLabel.Top = hintLabel.Bottom + 4;
            statusLabel.Width = leftWidth;
            progress.Left = margin;
            progress.Top = statusLabel.Bottom + 6;
            progress.Width = leftWidth;
            settingsLabel.Left = margin;
            settingsLabel.Top = Math.Max(progress.Bottom + 18, bottom - 30);
            settingsLabel.Width = leftWidth;

            clipBadge.Left = rightLeft;
            clipBadge.Top = contentTop + 6;
            clipBadge.Width = rightWidth;

            int cardGap = Math.Max(8, rightWidth / 42);
            int cardWidth = Math.Max(42, (rightWidth - cardGap * 4) / 5);
            int cardTop = clipBadge.Bottom + 56;
            int cardHeight = Math.Max(180, Math.Min(430, bottom - cardTop - 18));
            if (clipCards == null) clipCards = new[] { leftCard, centerCard, rightCard, fourthCard, fifthCard };
            for (int i = 0; i < clipCards.Length; i++)
            {
                clipCards[i].Left = rightLeft + i * (cardWidth + cardGap);
                clipCards[i].Top = cardTop;
                clipCards[i].Size = new Size(cardWidth, cardHeight);
            }

            statsLabel.Left = 0;
            statsLabel.Top = height - 22;
            statsLabel.Width = width;
            Invalidate();
        }

        private string ClipsDirectory
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Нарезка"); }
        }

        private void LoadExistingClips()
        {
            try
            {
                if (!Directory.Exists(ClipsDirectory))
                {
                    return;
                }

                clipFiles = Directory.GetFiles(ClipsDirectory)
                    .Where(file => IsVideoFile(file))
                    .OrderByDescending(file => File.GetLastWriteTimeUtc(file))
                    .ToArray();

                if (clipFiles.Length > 0)
                {
                    clipBadge.Text = "В хранилище: " + clipFiles.Length + " клипов";
                    SetStatus("Найдено сохранённых клипов: " + clipFiles.Length + ". Нажмите «Клипы», чтобы открыть хранилище.", Theme.TextMuted);
                }
            }
            catch
            {
                clipFiles = null;
            }
        }

        private static bool IsVideoFile(string file)
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            return extension == ".mp4" || extension == ".mov" || extension == ".mkv" || extension == ".webm" || extension == ".avi";
        }

        private void FullscreenButtonOnClick(object sender, EventArgs e)
        {
            ToggleFullscreen();
        }

        private void ToggleFullscreen()
        {
            if (!fullscreen)
            {
                previousWindowState = WindowState;
                previousBorderStyle = FormBorderStyle;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
                fullscreen = true;
                fullscreenButton.Text = "Оконный режим  F11";
            }
            else
            {
                FormBorderStyle = previousBorderStyle;
                WindowState = previousWindowState == FormWindowState.Minimized ? FormWindowState.Normal : previousWindowState;
                fullscreen = false;
                fullscreenButton.Text = "Во весь экран  F11";
            }
        }

        private void StorageButtonOnClick(object sender, EventArgs e)
        {
            LoadExistingClips();
            using (ClipStorageDialog dialog = new ClipStorageDialog(ClipsDirectory, clipFiles ?? new string[0]))
            {
                dialog.ShowDialog(this);
            }
        }

        // Системная шапка окна: почти чёрная полоса заголовка, чтобы не выделяться.
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowChrome.ApplyDarkTitleBar(Handle);
        }
        // Шапка: меню и плашка «Вход в сервис» (логотип рисуется на форме).
        private void BuildHeader()
        {
            // Плашка входа: скруглённый контур, иконка человечка и надпись.
            // Круглой аватарки справа нет — остаётся только вход в профиль.
            authPill.Text = signedIn ? "Выйти" : "Вход в сервис";
            authPill.Font = new Font("Segoe UI", 10f);
            authPill.ForeColor = signedIn ? Theme.TextMain : Theme.TextMuted;
            authPill.HoverTextColor = Theme.TextMain;
            authPill.FillColor = Theme.PillFill;
            authPill.HoverFillColor = Theme.PillFillHover;
            authPill.BorderColor = Theme.PillBorder;
            authPill.BorderWidth = 1;
            authPill.CornerRadius = 12;
            authPill.Size = new Size(authPill.MeasureWidth(), 40);
            authPill.Location = new Point(HeaderRightEdge - authPill.Width, 14);
            authPill.Click += AuthPillOnClick;

            // Меню выравнивается по правому краю от плашки, чтобы ничего не наезжало.
            string[] navTexts = new string[] { "Примеры", "Цены", "Вопросы", "Инструменты" };
            int[] navWidths = new int[] { 74, 52, 76, 110 };
            const int navGap = 8;

            int navTotal = navGap * (navTexts.Length - 1);
            for (int i = 0; i < navWidths.Length; i++)
            {
                navTotal += navWidths[i];
            }

            int navX = authPill.Left - 18 - navTotal;
            navLinks = new Label[navTexts.Length];

            for (int i = 0; i < navTexts.Length; i++)
            {
                navLinks[i] = CreateNavLink(navTexts[i], navX, navWidths[i]);
                navLinks[i].Click += NavLinkOnClick;
                navX += navWidths[i] + navGap;
            }

            storageButton.Text = "Клипы";
            storageButton.Font = new Font("Segoe UI", 9f);
            storageButton.ForeColor = Theme.TextMuted;
            storageButton.TopColor = Theme.PillFill;
            storageButton.BottomColor = Theme.PillFill;
            storageButton.HoverTopColor = Theme.PillFillHover;
            storageButton.HoverBottomColor = Theme.PillFillHover;
            storageButton.BorderColor = Theme.PillBorder;
            storageButton.BorderWidth = 1;
            storageButton.CornerRadius = 10;
            storageButton.Size = new Size(78, 32);
            storageButton.Location = new Point(930, 60);
            storageButton.Click += StorageButtonOnClick;

            fullscreenButton.Text = "Во весь экран  F11";
            fullscreenButton.Font = new Font("Segoe UI", 8.5f);
            fullscreenButton.ForeColor = Theme.TextMuted;
            fullscreenButton.TopColor = Theme.PillFill;
            fullscreenButton.BottomColor = Theme.PillFill;
            fullscreenButton.HoverTopColor = Theme.PillFillHover;
            fullscreenButton.HoverBottomColor = Theme.PillFillHover;
            fullscreenButton.BorderColor = Theme.PillBorder;
            fullscreenButton.BorderWidth = 1;
            fullscreenButton.CornerRadius = 10;
            fullscreenButton.Size = new Size(142, 32);
            fullscreenButton.Location = new Point(778, 60);
            fullscreenButton.Click += FullscreenButtonOnClick;

            Controls.Add(authPill);
            Controls.Add(storageButton);
            Controls.Add(fullscreenButton);

            foreach (Label link in navLinks)
            {
                Controls.Add(link);
            }
        }

        private static Label CreateNavLink(string text, int x, int width)
        {
            Label link = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 10f),
                ForeColor = Theme.TextNav,
                BackColor = Color.Transparent,
                Location = new Point(x, 25),
                Size = new Size(width, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };

            link.MouseEnter += (s, e) => link.ForeColor = Theme.AccentLight;
            link.MouseLeave += (s, e) => link.ForeColor = Theme.TextNav;

            return link;
        }
        // Левая (главная) колонка лендинга.
        private void BuildHero()
        {
            heroTitle.Text = "Нарезка\nдлинных видео\nна клипы";
            heroTitle.Font = new Font("Segoe UI", 32f, FontStyle.Bold);
            heroTitle.ForeColor = Theme.TextMain;
            heroTitle.BackColor = Color.Transparent;
            heroTitle.Location = new Point(26, 80);
            heroTitle.Size = new Size(570, 168);

            heroSubtitle.Text = "Добавьте ссылку или файл. Vanish найдёт сильные моменты\nи сделает до 10 вертикальных клипов с субтитрами.";
            heroSubtitle.Font = new Font("Segoe UI", 11.5f);
            heroSubtitle.ForeColor = Theme.TextMuted;
            heroSubtitle.BackColor = Color.Transparent;
            heroSubtitle.Location = new Point(30, 258);
            heroSubtitle.Size = new Size(570, 56);

            // Строка ввода больше не прилипает к трём окнам клипов справа:
            // правая граница левой колонки — 600 px, карточки начинаются с 648 px.
            linkPanel.Location = new Point(30, 326);
            linkPanel.Size = new Size(570, 60);
            linkPanel.CornerRadius = 14;
            linkPanel.BorderColor = Color.FromArgb(112, 98, 152);

            linkBox.Location = new Point(16, 17);
            linkBox.Size = new Size(536, 26);
            linkBox.Font = new Font("Segoe UI", 11f);
            linkBox.BackColor = Theme.PillFill;
            linkBox.ForeColor = Color.White;
            linkBox.BorderStyle = BorderStyle.None;
            linkBox.MaxLength = 400;
            linkBox.TextChanged += LinkBoxOnTextChanged;
            linkBox.GotFocus += LinkBoxOnFocusChanged;
            linkBox.LostFocus += LinkBoxOnFocusChanged;

            linkPlaceholder.Text = "🔗  Вставить ссылку на видео";
            linkPlaceholder.Font = new Font("Segoe UI", 11f);
            linkPlaceholder.ForeColor = Color.FromArgb(146, 136, 166);
            linkPlaceholder.BackColor = Theme.PillFill;
            linkPlaceholder.Location = new Point(16, 16);
            linkPlaceholder.Size = new Size(510, 24);
            linkPlaceholder.TextAlign = ContentAlignment.MiddleLeft;
            linkPlaceholder.Cursor = Cursors.IBeam;
            linkPlaceholder.Click += LinkPlaceholderOnClick;

            linkPanel.Controls.Add(linkBox);
            linkPanel.Controls.Add(linkPlaceholder);
            linkPanel.Controls.SetChildIndex(linkPlaceholder, 0);

            uploadButton.Text = "⬆  Загрузить файл";
            uploadButton.Font = new Font("Segoe UI", 11.5f);
            uploadButton.ForeColor = Color.White;
            uploadButton.TopColor = Theme.PillFill;
            uploadButton.BottomColor = Theme.PillFill;
            uploadButton.HoverTopColor = Theme.PillFillHover;
            uploadButton.HoverBottomColor = Theme.PillFillHover;
            uploadButton.BorderColor = Theme.PillBorder;
            uploadButton.BorderWidth = 1;
            uploadButton.CornerRadius = 14;
            uploadButton.Location = new Point(30, 402);
            uploadButton.Size = new Size(265, 56);
            uploadButton.Click += UploadButtonOnClick;

            cutButton.Text = "Нарезать бесплатно  →";
            cutButton.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            cutButton.ForeColor = Theme.DarkText;
            cutButton.TopColor = Theme.AccentLight;
            cutButton.BottomColor = Theme.AccentDark;
            cutButton.HoverTopColor = Theme.AccentHoverLight;
            cutButton.HoverBottomColor = Theme.AccentHoverDark;
            cutButton.PressedTopColor = Theme.AccentPressedLight;
            cutButton.PressedBottomColor = Theme.AccentPressedDark;
            cutButton.CornerRadius = 14;
            cutButton.Location = new Point(315, 402);
            cutButton.Size = new Size(285, 56);
            cutButton.Click += CutButtonOnClick;
            hintLabel.Text = "Подойдёт: VK Видео, Rutube, YouTube, Twitch и другие";
            hintLabel.Font = new Font("Segoe UI", 9.5f);
            hintLabel.ForeColor = Theme.TextMuted;
            hintLabel.BackColor = Color.Transparent;
            hintLabel.Location = new Point(30, 470);
            hintLabel.Size = new Size(570, 20);

            statusLabel.Text = DefaultStatusText;
            statusLabel.Font = new Font("Segoe UI", 9.5f);
            statusLabel.ForeColor = Theme.TextFaint;
            statusLabel.BackColor = Color.Transparent;
            statusLabel.Location = new Point(30, 494);
            statusLabel.Size = new Size(570, 20);

            progress.Location = new Point(30, 520);
            progress.Size = new Size(570, 10);
            progress.Visible = false;

            // Подписи про «первое видео без входа» и юридические строки убраны:
            // под кнопками осталась только строка настроек клипов.
            settingsLabel.Text = "Настройки клипов ⌄      всё «Авто»";
            settingsLabel.Font = new Font("Segoe UI", 9.75f);
            settingsLabel.ForeColor = Theme.TextMain;
            settingsLabel.BackColor = Color.Transparent;
            settingsLabel.Location = new Point(30, 622);
            settingsLabel.Size = new Size(570, 22);
            settingsLabel.Cursor = Cursors.Hand;
            settingsLabel.Click += SettingsLabelOnClick;

            Controls.Add(heroTitle);
            Controls.Add(heroSubtitle);
            Controls.Add(linkPanel);
            Controls.Add(uploadButton);
            Controls.Add(cutButton);
            Controls.Add(hintLabel);
            Controls.Add(statusLabel);
            Controls.Add(progress);
            Controls.Add(settingsLabel);
        }
        // Правая колонка: бейдж подкаста и три вертикальные карточки-клипа.
        private void BuildSidebar()
        {
            clipBadge.Text = DefaultBadgeText;
            clipBadge.Font = new Font("Segoe UI", 9.5f);
            clipBadge.ForeColor = Theme.TextMain;
            clipBadge.FillColor = Theme.ChipFill;
            clipBadge.BorderColor = Theme.PillBorder;
            clipBadge.BorderWidth = 1;
            clipBadge.Location = new Point(648, 86);
            clipBadge.Size = new Size(368, 34);

            // Три пустых окна клипов: ровный ряд, одинаковый размер, без субтитров.
            const int cardWidth = 112;
            const int cardHeight = 302;
            const int cardTop = 176;
            const int cardGap = 16;

            leftCard.Location = new Point(648, cardTop);
            leftCard.Size = new Size(cardWidth, cardHeight);
            leftCard.TopColor = Color.FromArgb(68, 62, 88);
            leftCard.BottomColor = Color.FromArgb(24, 20, 33);

            centerCard.Location = new Point(648 + cardWidth + cardGap, cardTop);
            centerCard.Size = new Size(cardWidth, cardHeight);
            centerCard.TopColor = Color.FromArgb(56, 70, 92);
            centerCard.BottomColor = Color.FromArgb(21, 23, 37);

            rightCard.Location = new Point(648 + (cardWidth + cardGap) * 2, cardTop);
            rightCard.Size = new Size(cardWidth, cardHeight);
            rightCard.TopColor = Color.FromArgb(76, 62, 108);
            rightCard.BottomColor = Color.FromArgb(25, 21, 39);

            leftCard.Click += ClipCardOnClick;
            centerCard.Click += ClipCardOnClick;
            fourthCard.Location = new Point(648 + (cardWidth + cardGap) * 3, cardTop);
            fourthCard.Size = new Size(cardWidth, cardHeight);
            fourthCard.TopColor = Color.FromArgb(62, 82, 76);
            fourthCard.BottomColor = Color.FromArgb(20, 31, 29);
            fifthCard.Location = new Point(648 + (cardWidth + cardGap) * 4, cardTop);
            fifthCard.Size = new Size(cardWidth, cardHeight);
            fifthCard.TopColor = Color.FromArgb(91, 67, 72);
            fifthCard.BottomColor = Color.FromArgb(32, 22, 27);
            clipCards = new[] { leftCard, centerCard, rightCard, fourthCard, fifthCard };
            foreach (ClipCard card in clipCards) card.Click += ClipCardOnClick;

            // Подписи «откуда клип» (источники/лицензии) убраны — под карточками ничего нет.
            Controls.Add(clipBadge);
            foreach (ClipCard card in clipCards) Controls.Add(card);
        }

        // Нижняя строка со статистикой.
        private void BuildFooter()
        {
            statsLabel.Text = "Сделано 6 200 клипов из 680 часов видео";
            statsLabel.Font = new Font("Segoe UI", 9f);
            statsLabel.ForeColor = Theme.TextFaint;
            statsLabel.BackColor = Color.Transparent;
            statsLabel.Location = new Point(0, 642);
            statsLabel.Size = new Size(1040, 18);
            statsLabel.TextAlign = ContentAlignment.MiddleCenter;

            Controls.Add(statsLabel);
        }

        // Фон окна: вертикальный градиент и мягкие фиолетовые «свечения».
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;

            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Theme.BgTop, Theme.BgBottom, 90f))
            {
                g.FillRectangle(background, bounds);
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawGlow(g, new Rectangle(20, -180, 540, 540), Color.FromArgb(28, 139, 112, 255));
            DrawGlow(g, new Rectangle(560, 40, 660, 600), Color.FromArgb(22, 155, 123, 255));
        }

        private static void DrawGlow(Graphics g, Rectangle area, Color color)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(area);

                using (PathGradientBrush glow = new PathGradientBrush(path))
                {
                    glow.CenterColor = color;
                    glow.SurroundColors = new[] { Color.FromArgb(0, color.R, color.G, color.B) };
                    g.FillPath(glow, path);
                }
            }
        }
        // Логотип рисуется прямо на форме: так исключены артефакты наложения контролов.
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle bounds = new Rectangle(24, 14, 132, 40);

            using (GraphicsPath path = GraphicsHelper.RoundedRect(bounds, 20))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(139, 112, 246)))
            {
                g.FillPath(fill, path);
            }

            TextRenderer.DrawText(g, "Vanish", logoFont, bounds, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void NavLinkOnClick(object sender, EventArgs e)
        {
            Label link = sender as Label;
            if (link == null)
            {
                return;
            }

            string title;
            string body;
            GetSectionContent(link.Text, out title, out body);

            using (InfoDialog dialog = new InfoDialog(title, body))
            {
                dialog.ShowDialog(this);
            }
        }

        // Реальное описание разделов меню.
        private static void GetSectionContent(string section, out string title, out string body)
        {
            switch (section)
            {
                case "Примеры":
                    title = "Примеры нарезки";
                    body = "Vanish режет длинное видео (лекцию, стрим, влог) на короткие вертикальные клипы 9:16. Каждый клип — отдельный MP4 длиной 15–60 секунд, готовый для TikTok, Shorts и Reels. Субтитры прожигаются прямо в кадр.";
                    break;
                case "Цены":
                    title = "Цены";
                    body = "Бесплатно: до 3 видео в день, до 5 клипов. Pro (499 ₽/мес): без лимита, до 10 клипов, без водяного знака. Тарифы вступят в силу, когда заработает обработка ссылок.";
                    break;
                case "Вопросы":
                    title = "Частые вопросы";
                    body = "Какие форматы? MP4, MOV, MKV, WebM, AVI и другие. Сколько ждать? Зависит от длины ролика и мощности ПК. Авторские права: нарезайте только то видео, которое принадлежит вам.";
                    break;
                case "Инструменты":
                    title = "Инструменты";
                    body = "ffmpeg — нарезка и кодирование. yt-dlp — скачивание по ссылке. Распознавание речи — автоматические субтитры (появится в веб-версии).";
                    break;
                default:
                    title = section;
                    body = "Раздел в разработке.";
                    break;
            }
        }

        private void AuthPillOnClick(object sender, EventArgs e)
        {
            if (signedIn)
            {
                signedIn = false;
                userName = null;
                authPill.Text = "Вход в сервис";
                authPill.ForeColor = Theme.TextMuted;
                authPill.Size = new Size(authPill.MeasureWidth(), 40);
                authPill.Location = new Point(HeaderRightEdge - authPill.Width, 14);
                SetStatus("Вы вышли из сервиса.", Theme.TextMuted);
                return;
            }

            using (LoginDialog dialog = new LoginDialog())
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    signedIn = true;
                    userName = dialog.UserName;
                    authPill.Text = "Выйти";
                    authPill.ForeColor = Theme.TextMain;
                    authPill.Size = new Size(authPill.MeasureWidth(), 40);
                    authPill.Location = new Point(HeaderRightEdge - authPill.Width, 14);
                    SetStatus("Добро пожаловать, " + userName + "! Вы вошли в сервис.", Theme.Success);
                }
            }
        }


        private void SettingsLabelOnClick(object sender, EventArgs e)
        {
            using (SettingsDialog dialog = new SettingsDialog(clipCount, subtitlesEnabled, aspectRatio, outputQuality, smartHighlights))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    clipCount = dialog.ClipCount;
                    subtitlesEnabled = dialog.Subtitles;
                    aspectRatio = dialog.AspectRatio;
                    outputQuality = dialog.OutputQuality;
                    smartHighlights = dialog.SmartHighlights;
                    UpdateSettingsLabel();
                    SetStatus("Настройки клипов обновлены: " + clipCount + " клипов" +
                        (subtitlesEnabled ? ", субтитры включены." : ", субтитры выключены."), Theme.TextMuted);
                }
            }
        }

        private void UpdateSettingsLabel()
        {
            if (clipCount == 5 && subtitlesEnabled)
            {
                settingsLabel.Text = "Настройки клипов ⌄      всё «Авто»";
            }
            else
            {
                settingsLabel.Text = "Настройки клипов ⌄      " + clipCount + " клипов, " + aspectRatio + ", " + outputQuality +
                    (subtitlesEnabled ? ", субтитры" : ", без субтитров") + (smartHighlights ? ", AI" : ", равные части");
            }
        }

        private void LinkPlaceholderOnClick(object sender, EventArgs e)
        {
            linkBox.Focus();
        }

        private void LinkBoxOnTextChanged(object sender, EventArgs e)
        {
            UpdateLinkPlaceholder();
        }

        private void LinkBoxOnFocusChanged(object sender, EventArgs e)
        {
            UpdateLinkPlaceholder();
        }

        private void UpdateLinkPlaceholder()
        {
            // Подсказка видна всё время, пока поле пустое (как плейсхолдер на лендинге),
            // и исчезает сразу, как только появился текст — в том числе после Esc.
            linkPlaceholder.Visible = linkBox.Text.Length == 0;
        }

        private void UploadButtonOnClick(object sender, EventArgs e)
        {
            if (busy)
            {
                return;
            }

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Выберите видеофайл для нарезки";
                dialog.Filter = "Видеофайлы|*.mp4;*.mov;*.mkv;*.avi;*.webm;*.m4v;*.flv|Все файлы|*.*";

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    linkBox.Text = dialog.FileName;
                    linkBox.SelectionStart = linkBox.Text.Length;

                    FileInfo info = new FileInfo(dialog.FileName);
                    string ext = Path.GetExtension(dialog.FileName).TrimStart('.').ToLowerInvariant();
                    string size = (info.Length / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture);

                    SetStatus("Файл: " + info.Name + " (" + size + " МБ" + (ext.Length > 0 ? ", " + ext : "") + "). Нажмите «Нарезать бесплатно».", Theme.TextMuted);
                }
            }
        }

        private void CutButtonOnClick(object sender, EventArgs e)
        {
            if (busy)
            {
                return;
            }

            string input = linkBox.Text.Trim();
            if (input.Length == 0)
            {
                SetStatus("⚠ Сначала вставьте ссылку на видео или загрузите файл.", Theme.Warning);
                linkBox.Focus();
                return;
            }

            bool isUrl = IsUrl(input);

            if (!isUrl && !File.Exists(input))
            {
                SetStatus("⚠ Файл не найден: " + input, Theme.Warning);
                return;
            }

            if (isUrl && VideoCutter.FindTool("yt-dlp") == null)
            {
                ShowInstall("yt-dlp", "Чтобы скачивать видео по ссылке, нужен yt-dlp.", "https://github.com/yt-dlp/yt-dlp/releases");
                return;
            }

            if (VideoCutter.FindTool("ffmpeg") == null)
            {
                ShowInstall("ffmpeg", "Для нарезки видео нужен ffmpeg.", "https://ffmpeg.org/download.html");
                return;
            }

            StartCutting(input, isUrl);
        }

        private static bool IsUrl(string text)
        {
            return text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                   text.StartsWith("www.", StringComparison.OrdinalIgnoreCase);
        }

        private void ShowInstall(string tool, string reason, string url)
        {
            using (InstallDialog dialog = new InstallDialog(tool, reason, url))
            {
                dialog.ShowDialog(this);
            }
        }

        private void StartCutting(string input, bool isUrl)
        {
            busy = true;
            cancelCut = false;
            clipFiles = null;
            progress.Value = 0;
            progress.Visible = true;
            cutButton.Enabled = false;
            uploadButton.Enabled = false;
            leftCard.Selected = false;
            centerCard.Selected = false;
            rightCard.Selected = false;

            Thread worker = new Thread(() => ProcessWorker(input, isUrl));
            worker.IsBackground = true;
            worker.Start();
        }

        private void ProcessWorker(string input, bool isUrl)
        {
            string outDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Нарезка");

            try
            {
                Directory.CreateDirectory(outDir);
            }
            catch (Exception ex)
            {
                ReportDone(false, null, "Не удалось создать папку «Нарезка»: " + ex.Message);
                return;
            }

            string workFile = input;

            if (isUrl)
            {
                ReportStatus("Скачиваю видео по ссылке...", Theme.Accent);

                string downloaded;
                string downloadError;
                if (!VideoCutter.Download(VideoCutter.FindTool("yt-dlp"), input, outDir,
                        dl => ReportProgress((int)(dl * 0.20)),
                        s => ReportStatus(s, Theme.Accent),
                        out downloaded, out downloadError))
                {
                    ReportDone(false, null, downloadError);
                    return;
                }

                workFile = downloaded;
            }

            string ffmpeg = VideoCutter.FindTool("ffmpeg");
            if (ffmpeg == null)
            {
                ReportDone(false, null, "Не найден ffmpeg — он нужен для нарезки.");
                return;
            }

            string[] outputs;
            string cutError;
            VideoCutter.Cut(ffmpeg, workFile, outDir, clipCount, subtitlesEnabled,
                c => ReportProgress(20 + (int)(c * 0.80)),
                s => ReportStatus(s, Theme.Accent),
                () => cancelCut,
                aspectRatio, outputQuality, smartHighlights,
                out outputs, out cutError);

            if (outputs != null && outputs.Length > 0)
            {
                ReportDone(true, outputs, null);
            }
            else if (cancelCut)
            {
                ReportCancelled();
            }
            else
            {
                ReportDone(false, null, cutError ?? "Нарезка не удалась.");
            }
        }

        private void ReportProgress(int value)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                Invoke((MethodInvoker)(() => ReportProgress(value)));
                return;
            }

            progress.Value = Math.Max(0, Math.Min(100, value));
        }

        private void ReportStatus(string message, Color color)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                Invoke((MethodInvoker)(() => ReportStatus(message, color)));
                return;
            }

            SetStatus(message, color);
        }

        private void ReportDone(bool ok, string[] outputs, string error)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                Invoke((MethodInvoker)(() => ReportDone(ok, outputs, error)));
                return;
            }

            busy = false;
            cutButton.Enabled = true;
            uploadButton.Enabled = true;
            progress.Visible = false;

            if (ok)
            {
                clipFiles = outputs;
                int n = outputs.Length;
                clipBadge.Text = "Готово: " + n + " клип" + (n == 1 ? "" : "ов") + " ✔";
                SetStatus("✔ Готово: " + n + " клипов в папке «Нарезка». Нажмите Play на карточке, чтобы открыть клип.", Theme.Success);
            }
            else
            {
                clipBadge.Text = DefaultBadgeText;
                SetStatus("✖ " + (error ?? "Произошла ошибка."), Theme.Warning);
            }
        }

        private void ReportCancelled()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                Invoke((MethodInvoker)(() => ReportCancelled()));
                return;
            }

            busy = false;
        }
        private void ResetForm()
        {
            cancelCut = true;
            progress.Value = 0;
            progress.Visible = false;
            cutButton.Enabled = true;
            uploadButton.Enabled = true;
            clipBadge.Text = DefaultBadgeText;
            clipFiles = null;
            leftCard.Selected = false;
            centerCard.Selected = false;
            rightCard.Selected = false;
            fourthCard.Selected = false;
            fifthCard.Selected = false;
            linkBox.Clear();
            SetStatus(DefaultStatusText, Theme.TextFaint);
            linkBox.Focus();
            UpdateLinkPlaceholder();
        }

        private void ClipCardOnClick(object sender, EventArgs e)
        {
            ClipCard card = sender as ClipCard;
            if (card == null)
            {
                return;
            }

            SelectCard(card);

            int index = Array.IndexOf(clipCards, card);

            if (clipFiles == null || clipFiles.Length == 0)
            {
                SetStatus("Клипов ещё нет — нарежьте видео, затем нажмите Play на карточке.", Theme.TextMuted);
                return;
            }

            if (index >= clipFiles.Length)
            {
                SetStatus("Клипов меньше, чем карточек. Нарежьте видео ещё раз.", Theme.TextMuted);
                return;
            }

            string file = clipFiles[index];
            try
            {
                Process.Start(file);
                SetStatus("▶ Открываю клип: " + Path.GetFileName(file), Theme.Accent);
            }
            catch (Exception ex)
            {
                SetStatus("Не удалось открыть клип: " + ex.Message, Theme.Warning);
            }
        }

        private void SelectCard(ClipCard card)
        {
            leftCard.Selected = card == leftCard;
            centerCard.Selected = card == centerCard;
            rightCard.Selected = card == rightCard;
            fourthCard.Selected = card == fourthCard;
            fifthCard.Selected = card == fifthCard;
        }

        // Клик по логотипу «Vanish» — то же, что Esc: сброс к исходному виду.
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);

            if (LogoBounds.Contains(e.Location))
            {
                ResetForm();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F11)
            {
                ToggleFullscreen();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                if (fullscreen)
                {
                    ToggleFullscreen();
                }
                else
                {
                    ResetForm();
                }
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        private void SetStatus(string message, Color color)
        {
            statusLabel.Text = message;
            statusLabel.ForeColor = color;
        }

        private void MainFormOnDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.Text) || e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        private void MainFormOnDragDrop(object sender, DragEventArgs e)
        {
            if (busy)
            {
                return;
            }

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0)
                {
                    linkBox.Text = files[0];
                    SetStatus("Файл перетащен: " + Path.GetFileName(files[0]) + ". Нажмите «Нарезать бесплатно».", Theme.TextMuted);
                    return;
                }
            }

            if (e.Data.GetDataPresent(DataFormats.Text))
            {
                string text = (e.Data.GetData(DataFormats.Text) as string ?? string.Empty).Trim();
                if (text.Length > 0)
                {
                    linkBox.Text = text;
                    SetStatus("Ссылка получена. Нажмите «Нарезать бесплатно».", Theme.TextMuted);
                }
            }
        }


        // Иконка окна и панели задач: app.ico вшивается в exe при сборке (build.ps1 + makeicon.ps1).
        private void LoadAppIcon()
        {
            try
            {
                Assembly self = Assembly.GetExecutingAssembly();

                foreach (string name in self.GetManifestResourceNames())
                {
                    if (!name.ToLowerInvariant().EndsWith(".ico"))
                    {
                        continue;
                    }

                    using (Stream stream = self.GetManifestResourceStream(name))
                    {
                        if (stream == null)
                        {
                            continue;
                        }

                        Icon = new Icon(stream);
                        return;
                    }
                }
            }
            catch (Exception)
            {
                // Ресурса нет или он битый — остаётся стандартная иконка окна.
            }
        }
    }

    // Небольшое тёмное окно с текстом раздела (открывается по клику в меню шапки).
    internal sealed class InfoDialog : Form
    {
        public InfoDialog(string title, string body)
        {
            SuspendLayout();
            DoubleBuffered = true;

            Text = title + " — Vanish";
            ClientSize = new Size(480, 320);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.75f);

            Label caption = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Location = new Point(26, 24),
                AutoSize = true
            };

            Label text = new Label
            {
                Text = body,
                Font = new Font("Segoe UI", 11f),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Location = new Point(26, 70),
                Size = new Size(428, 160),
                AutoSize = false
            };

            RoundButton close = new RoundButton
            {
                Text = "Понятно",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Theme.DarkText,
                TopColor = Theme.AccentLight,
                BottomColor = Theme.AccentDark,
                HoverTopColor = Theme.AccentHoverLight,
                HoverBottomColor = Theme.AccentHoverDark,
                PressedTopColor = Theme.AccentPressedLight,
                PressedBottomColor = Theme.AccentPressedDark,
                CornerRadius = 12,
                Location = new Point(26, 250),
                Size = new Size(428, 46)
            };
            close.Click += (s, e) => Close();

            AcceptButton = close;
            CancelButton = close;

            Controls.Add(caption);
            Controls.Add(text);
            Controls.Add(close);
            ResumeLayout(false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowChrome.ApplyDarkTitleBar(Handle);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;

            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Theme.BgTop, Theme.BgBottom, 90f))
            {
                g.FillRectangle(background, bounds);
            }
        }
    }

    // Окно настроек клипов: количество клипов и субтитры.
    internal sealed class SettingsDialog : Form
    {
        public int ClipCount;
        public bool Subtitles;
        public string AspectRatio;
        public string OutputQuality;
        public bool SmartHighlights;

        private readonly RoundButton fiveButton = new RoundButton();
        private readonly RoundButton tenButton = new RoundButton();
        private readonly RoundButton subtitlesButton = new RoundButton();

        public SettingsDialog(int currentCount, bool currentSubtitles, string currentAspectRatio, string currentQuality, bool currentSmartHighlights)
        {
            ClipCount = currentCount;
            Subtitles = currentSubtitles;
            AspectRatio = currentAspectRatio;
            OutputQuality = currentQuality;
            SmartHighlights = currentSmartHighlights;

            SuspendLayout();
            DoubleBuffered = true;

            Text = "Настройки клипов — Vanish";
            ClientSize = new Size(480, 490);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.75f);

            Label countLabel = new Label
            {
                Text = "Количество клипов",
                Font = new Font("Segoe UI", 11f),
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Location = new Point(26, 26),
                AutoSize = true
            };

            ConfigureSegmentButton(fiveButton, "5", new Point(26, 56));
            ConfigureSegmentButton(tenButton, "10", new Point(134, 56));

            fiveButton.Click += (s, e) => { ClipCount = 5; RefreshSelection(); };
            tenButton.Click += (s, e) => { ClipCount = 10; RefreshSelection(); };

            Label subtitlesLabel = new Label
            {
                Text = "Субтитры",
                Font = new Font("Segoe UI", 11f),
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Location = new Point(26, 118),
                AutoSize = true
            };

            subtitlesButton.Text = Subtitles ? "Вкл" : "Выкл";
            subtitlesButton.Font = new Font("Segoe UI", 11f);
            subtitlesButton.ForeColor = Theme.TextMain;
            subtitlesButton.TopColor = Theme.PillFill;
            subtitlesButton.BottomColor = Theme.PillFill;
            subtitlesButton.HoverTopColor = Theme.PillFillHover;
            subtitlesButton.HoverBottomColor = Theme.PillFillHover;
            subtitlesButton.BorderColor = Theme.PillBorder;
            subtitlesButton.BorderWidth = 1;
            subtitlesButton.CornerRadius = 12;
            subtitlesButton.Location = new Point(26, 148);
            subtitlesButton.Size = new Size(204, 40);
            subtitlesButton.Click += (s, e) =>
            {
                Subtitles = !Subtitles;
                subtitlesButton.Text = Subtitles ? "Вкл" : "Выкл";
                subtitlesButton.Invalidate();
            };

            Label formatLabel = new Label { Text = "Соотношение сторон", Font = new Font("Segoe UI", 11f), ForeColor = Theme.TextMain, BackColor = Color.Transparent, Location = new Point(26, 198), AutoSize = true };
            RoundButton verticalButton = new RoundButton();
            RoundButton squareButton = new RoundButton();
            RoundButton wideButton = new RoundButton();
            ConfigureSegmentButton(verticalButton, "9:16", new Point(26, 228));
            ConfigureSegmentButton(squareButton, "1:1", new Point(134, 228));
            ConfigureSegmentButton(wideButton, "16:9", new Point(242, 228));
            verticalButton.Click += (s, e) => { AspectRatio = "9:16"; RefreshFormat(); };
            squareButton.Click += (s, e) => { AspectRatio = "1:1"; RefreshFormat(); };
            wideButton.Click += (s, e) => { AspectRatio = "16:9"; RefreshFormat(); };

            Label qualityLabel = new Label { Text = "Качество", Font = new Font("Segoe UI", 11f), ForeColor = Theme.TextMain, BackColor = Color.Transparent, Location = new Point(26, 276), AutoSize = true };
            RoundButton sdButton = new RoundButton();
            RoundButton hdButton = new RoundButton();
            ConfigureSegmentButton(sdButton, "720p", new Point(26, 306));
            ConfigureSegmentButton(hdButton, "1080p", new Point(134, 306));
            sdButton.Click += (s, e) => { OutputQuality = "720p"; RefreshFormat(); };
            hdButton.Click += (s, e) => { OutputQuality = "1080p"; RefreshFormat(); };

            Label aiLabel = new Label { Text = "AI-нарезка", Font = new Font("Segoe UI", 11f), ForeColor = Theme.TextMain, BackColor = Color.Transparent, Location = new Point(26, 354), AutoSize = true };
            RoundButton aiButton = new RoundButton { Text = SmartHighlights ? "Умный выбор лучших моментов" : "Равные части", Font = new Font("Segoe UI", 10f), ForeColor = Theme.TextMain, TopColor = Theme.PillFill, BottomColor = Theme.PillFill, HoverTopColor = Theme.PillFillHover, HoverBottomColor = Theme.PillFillHover, BorderColor = Theme.PillBorder, BorderWidth = 1, CornerRadius = 12, Location = new Point(26, 384), Size = new Size(428, 40) };
            aiButton.Click += (s, e) => { SmartHighlights = !SmartHighlights; aiButton.Text = SmartHighlights ? "Умный выбор лучших моментов" : "Равные части"; };

            RoundButton cancel = new RoundButton
            {
                Text = "Отмена",
                Font = new Font("Segoe UI", 11.5f),
                ForeColor = Color.White,
                TopColor = Theme.PillFill,
                BottomColor = Theme.PillFill,
                HoverTopColor = Theme.PillFillHover,
                HoverBottomColor = Theme.PillFillHover,
                BorderColor = Theme.PillBorder,
                BorderWidth = 1,
                CornerRadius = 12,
                Location = new Point(26, 438),
                Size = new Size(204, 46)
            };
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            RoundButton save = new RoundButton
            {
                Text = "Сохранить",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Theme.DarkText,
                TopColor = Theme.AccentLight,
                BottomColor = Theme.AccentDark,
                HoverTopColor = Theme.AccentHoverLight,
                HoverBottomColor = Theme.AccentHoverDark,
                PressedTopColor = Theme.AccentPressedLight,
                PressedBottomColor = Theme.AccentPressedDark,
                CornerRadius = 12,
                Location = new Point(242, 438),
                Size = new Size(212, 46)
            };
            save.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };

            AcceptButton = save;
            CancelButton = cancel;

            Controls.Add(countLabel);
            Controls.Add(fiveButton);
            Controls.Add(tenButton);
            Controls.Add(subtitlesLabel);
            Controls.Add(subtitlesButton);
            Controls.Add(formatLabel);
            Controls.Add(verticalButton);
            Controls.Add(squareButton);
            Controls.Add(wideButton);
            Controls.Add(qualityLabel);
            Controls.Add(sdButton);
            Controls.Add(hdButton);
            Controls.Add(aiLabel);
            Controls.Add(aiButton);
            Controls.Add(cancel);
            Controls.Add(save);

            RefreshSelection();
            RefreshFormat();
            ResumeLayout(false);
        }
        private void ConfigureSegmentButton(RoundButton button, string text, Point location)
        {
            button.Text = text;
            button.CornerRadius = 12;
            button.Location = location;
            button.Size = new Size(96, 40);
        }

        private void RefreshSelection()
        {
            StyleSegment(fiveButton, ClipCount == 5);
            StyleSegment(tenButton, ClipCount == 10);
        }

        private void RefreshFormat()
        {
            foreach (Control control in Controls)
            {
                RoundButton button = control as RoundButton;
                if (button == null) continue;
                if (button.Text == "9:16" || button.Text == "1:1" || button.Text == "16:9") StyleSegment(button, button.Text == AspectRatio);
                if (button.Text == "720p" || button.Text == "1080p") StyleSegment(button, button.Text == OutputQuality);
            }
        }

        private static void StyleSegment(RoundButton button, bool selected)
        {
            if (selected)
            {
                button.TopColor = Theme.AccentLight;
                button.BottomColor = Theme.AccentDark;
                button.ForeColor = Theme.DarkText;
                button.BorderWidth = 0;
                button.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
            }
            else
            {
                button.TopColor = Theme.PillFill;
                button.BottomColor = Theme.PillFill;
                button.ForeColor = Theme.TextMuted;
                button.BorderColor = Theme.PillBorder;
                button.BorderWidth = 1;
                button.Font = new Font("Segoe UI", 11f);
            }

            button.Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowChrome.ApplyDarkTitleBar(Handle);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;

            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Theme.BgTop, Theme.BgBottom, 90f))
            {
                g.FillRectangle(background, bounds);
            }
        }
    }

    // Реальная нарезка видео через ffmpeg и скачивание по ссылке через yt-dlp.
    internal static class VideoCutter
    {
        private static string h264Encoder;

        // Возвращает лучший доступный H.264-кодер: libx264 (GPL-сборки) или libopenh264.
        private static string GetH264Encoder(string ffmpeg)
        {
            if (h264Encoder != null)
            {
                return h264Encoder;
            }

            h264Encoder = "libopenh264";

            try
            {
                string list = RunEncoderList(ffmpeg);
                if (list != null && list.IndexOf("libx264", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    h264Encoder = "libx264";
                }
            }
            catch
            {
            }

            return h264Encoder;
        }

        private static string RunEncoderList(string ffmpeg)
        {
            ProcessStartInfo psi = new ProcessStartInfo(ffmpeg)
            {
                Arguments = "-hide_banner -encoders",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.Start();
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                return output;
            }
        }

        // Ищет исполняемый файл рядом с exe или в PATH.
        public static string FindTool(string name)
        {
            string exe = name + ".exe";
            string local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, exe);
            if (File.Exists(local))
            {
                return local;
            }

            string path = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            foreach (string dir in path.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir))
                {
                    continue;
                }

                try
                {
                    string candidate = Path.Combine(dir.Trim(), exe);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch
                {
                }
            }

            return null;
        }

        // Скачивает видео по ссылке в папку outDir и возвращает путь к файлу.
        public static bool Download(string ytdlp, string url, string outDir,
            Action<double> onProgress, Action<string> onStatus,
            out string file, out string error)
        {
            file = null;
            error = null;

            string template = Path.Combine(outDir, "source.%(ext)s");
            string args = "-f \"bestvideo[ext=mp4]+bestaudio[ext=m4a]/best[ext=mp4]/best\" " +
                          "--merge-output-format mp4 --no-playlist --restrict-filenames " +
                          "-o \"" + template + "\" \"" + url + "\"";

            string lastLine = null;
            int exitCode;

            ProcessStartInfo psi = new ProcessStartInfo(ytdlp)
            {
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.ErrorDataReceived += (s, e) =>
                {
                    if (string.IsNullOrEmpty(e.Data))
                    {
                        return;
                    }

                    lastLine = e.Data;
                    Match m = Regex.Match(e.Data, @"\[download\]\s+(\d+(?:\.\d+)?)%");
                    if (m.Success)
                    {
                        double pct;
                        if (double.TryParse(m.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out pct))
                        {
                            onProgress(pct);
                            onStatus("Скачивание: " + m.Groups[1].Value + "%");
                        }
                    }
                };

                p.Start();
                p.BeginErrorReadLine();
                p.WaitForExit();
                p.CancelErrorRead();
                exitCode = p.ExitCode;
            }

            if (exitCode != 0)
            {
                error = "yt-dlp завершился с ошибкой (код " + exitCode + "). " + (lastLine ?? string.Empty);
                return false;
            }

            string best = null;
            long bestSize = -1;
            foreach (string candidate in Directory.GetFiles(outDir, "source.*"))
            {
                if (candidate.EndsWith(".part", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                long size = new FileInfo(candidate).Length;
                if (size > bestSize)
                {
                    bestSize = size;
                    best = candidate;
                }
            }

            if (best == null)
            {
                error = "yt-dlp не создал файл в папке «Нарезка».";
                return false;
            }

            file = best;
            onProgress(100);
            return true;
        }

        // Режет видео на count вертикальных клипов 9:16 и складывает их в outDir.
        public static void Cut(string ffmpeg, string input, string outDir, int count, bool subtitles,
            Action<double> onProgress, Action<string> onStatus, Func<bool> isCancelled,
            string aspectRatio, string quality, bool smartHighlights,
            out string[] outputs, out string error)
        {
            outputs = null;
            error = null;

            double duration = ProbeDuration(ffmpeg, input, out error);
            if (duration <= 0)
            {
                return;
            }

            double segment = duration / count;
            double[] starts = new double[count];
            if (smartHighlights)
            {
                onStatus("AI-анализ: ищу самые активные фрагменты...");
                starts = FindHighlightStarts(ffmpeg, input, duration, count, segment);
            }
            else
            {
                for (int n = 0; n < count; n++) starts[n] = n * segment;
            }
            string baseName = SanitizeFileName(Path.GetFileNameWithoutExtension(input));
            if (baseName.Length == 0)
            {
                baseName = "video";
            }

            outputs = new string[count];

            for (int i = 0; i < count; i++)
            {
                if (isCancelled != null && isCancelled())
                {
                    outputs = null;
                    error = "Отменено.";
                    return;
                }

                double start = starts[i];
                string outFile = Path.Combine(outDir, string.Format("{0}_clip{1:00}.mp4", baseName, i + 1));
                outputs[i] = outFile;

                onStatus("Нарезаю клип " + (i + 1) + " из " + count + "...");

                if (!RunCutClip(ffmpeg, input, outFile, start, segment, subtitles, i + 1, aspectRatio, quality,
                        clipProgress => onProgress((i + clipProgress / 100.0) / count * 100),
                        out error))
                {
                    outputs = null;
                    return;
                }
            }

            onProgress(100);
        }

        private static double[] FindHighlightStarts(string ffmpeg, string input, double duration, int count, double segment)
        {
            List<double> active = new List<double>();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(ffmpeg)
                {
                    Arguments = "-hide_banner -i \"" + input + "\" -af silencedetect=noise=-35dB:d=0.4 -f null NUL",
                    UseShellExecute = false,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                string diagnostics;
                using (Process p = Process.Start(psi))
                {
                    diagnostics = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                }
                List<double> silenceStarts = new List<double>();
                List<double> silenceEnds = new List<double>();
                foreach (Match m in Regex.Matches(diagnostics, @"silence_(start|end):\s*([0-9.]+)"))
                {
                    double value;
                    if (!double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) continue;
                    if (m.Groups[1].Value == "start") silenceStarts.Add(value); else silenceEnds.Add(value);
                }
                double cursor = 0;
                for (int i = 0; i < silenceStarts.Count; i++)
                {
                    double end = silenceStarts[i];
                    if (end - cursor > Math.Max(1.0, segment * 0.35)) active.Add(Math.Min(cursor + Math.Max(0, (end - cursor - segment) / 2), Math.Max(0, duration - segment)));
                    if (i < silenceEnds.Count) cursor = silenceEnds[i];
                }
                if (duration - cursor > Math.Max(1.0, segment * 0.35)) active.Add(Math.Min(cursor + Math.Max(0, (duration - cursor - segment) / 2), Math.Max(0, duration - segment)));
            }
            catch { }
            if (active.Count == 0)
            {
                for (int i = 0; i < count; i++) active.Add(i * segment);
            }
            while (active.Count < count) active.Add(active[active.Count % Math.Max(1, active.Count)]);
            active = active.OrderByDescending(value => value).ToList();
            return active.Take(count).OrderBy(value => value).ToArray();
        }

        private static bool RunCutClip(string ffmpeg, string input, string outFile,
            double start, double duration, bool subtitles, int clipNumber, string aspectRatio, string quality,
            Action<double> onClipProgress, out string error)
        {
            error = null;

            int width = quality == "1080p" ? 1080 : 720;
            int height = aspectRatio == "16:9" ? (quality == "1080p" ? 608 : 405) :
                aspectRatio == "1:1" ? width : (quality == "1080p" ? 1920 : 1280);
            string vf = "scale=" + width + ":" + height + ":force_original_aspect_ratio=increase,crop=" + width + ":" + height;
            if (subtitles)
            {
                string font = "C\\:/Windows/Fonts/arial.ttf";
                if (!File.Exists(@"C:\Windows\Fonts\arial.ttf"))
                {
                    font = "C\\:/Windows/Fonts/segoeui.ttf";
                }

                vf += ",drawtext=fontfile='" + font + "':text='Vanish - clip " + clipNumber +
                      "':fontcolor=white:fontsize=40:box=1:boxcolor=black@0.5:boxborderw=10:x=(w-text_w)/2:y=h-130";
            }

            string encoder = GetH264Encoder(ffmpeg);
            string encArgs = encoder == "libx264"
                ? "-c:v libx264 -preset veryfast -crf 23"
                : "-c:v libopenh264 -b:v 2500k";

            string args = "-hide_banner -y -ss " + start.ToString(CultureInfo.InvariantCulture) +
                          " -i \"" + input + "\" -t " + duration.ToString(CultureInfo.InvariantCulture) +
                          " -vf \"" + vf + "\" " + encArgs + " -c:a aac -b:a 128k \"" + outFile + "\"";

            ProcessStartInfo psi = new ProcessStartInfo(ffmpeg)
            {
                Arguments = args,
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            int exitCode;
            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.ErrorDataReceived += (s, e) =>
                {
                    if (string.IsNullOrEmpty(e.Data))
                    {
                        return;
                    }

                    Match m = Regex.Match(e.Data, @"time=(\d+):(\d+):(\d+)(?:\.(\d+))?");
                    if (m.Success && duration > 0)
                    {
                        double t = int.Parse(m.Groups[1].Value) * 3600 +
                                   int.Parse(m.Groups[2].Value) * 60 +
                                   int.Parse(m.Groups[3].Value);
                        if (m.Groups[4].Value.Length > 0)
                        {
                            t += double.Parse("0." + m.Groups[4].Value, CultureInfo.InvariantCulture);
                        }

                        double pct = Math.Max(0, Math.Min(100, t / duration * 100));
                        onClipProgress(pct);
                    }
                };

                p.Start();
                p.BeginErrorReadLine();
                p.WaitForExit();
                p.CancelErrorRead();
                exitCode = p.ExitCode;
            }

            if (exitCode != 0)
            {
                error = "ffmpeg завершился с ошибкой (код " + exitCode + ") на клипе " + clipNumber + ".";
                return false;
            }

            onClipProgress(100);
            return true;
        }

        private static double ProbeDuration(string ffmpeg, string input, out string error)
        {
            error = null;

            ProcessStartInfo psi = new ProcessStartInfo(ffmpeg)
            {
                Arguments = "-hide_banner -i \"" + input + "\"",
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            string stderr = string.Empty;
            using (Process p = new Process())
            {
                p.StartInfo = psi;
                p.Start();
                stderr = p.StandardError.ReadToEnd();
                p.WaitForExit();
            }

            Match m = Regex.Match(stderr, @"Duration:\s*(\d+):(\d+):(\d+)(?:\.(\d+))?");
            if (m.Success)
            {
                double seconds = int.Parse(m.Groups[1].Value) * 3600 +
                                 int.Parse(m.Groups[2].Value) * 60 +
                                 int.Parse(m.Groups[3].Value);
                if (m.Groups[4].Value.Length > 0)
                {
                    seconds += double.Parse("0." + m.Groups[4].Value, CultureInfo.InvariantCulture);
                }

                return seconds;
            }

            error = "Не удалось определить длительность видео. Убедитесь, что это корректный видеофайл.";
            return -1;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }

            return name.Trim();
        }
    }

    // Окно хранилища: показывает все ранее созданные клипы из папки «Нарезка».
    internal sealed class ClipStorageDialog : Form
    {
        private readonly string directory;
        private readonly ListBox filesList = new ListBox();
        private readonly Label countLabel = new Label();
        private readonly RoundButton openButton = new RoundButton();
        private readonly RoundButton folderButton = new RoundButton();

        public ClipStorageDialog(string directory, string[] files)
        {
            this.directory = directory;
            SuspendLayout();
            Text = "Хранилище клипов — Vanish";
            ClientSize = new Size(620, 430);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.75f);

            Label title = new Label
            {
                Text = "Хранилище клипов",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Location = new Point(24, 18),
                AutoSize = true
            };
            countLabel.Text = "Сохранённые клипы открываются двойным щелчком";
            countLabel.Font = new Font("Segoe UI", 9.5f);
            countLabel.ForeColor = Theme.TextMuted;
            countLabel.Location = new Point(26, 58);
            countLabel.Size = new Size(560, 22);

            filesList.Location = new Point(24, 90);
            filesList.Size = new Size(572, 260);
            filesList.BackColor = Theme.PillFill;
            filesList.ForeColor = Theme.TextMain;
            filesList.BorderStyle = BorderStyle.FixedSingle;
            filesList.Font = new Font("Segoe UI", 10f);
            filesList.HorizontalScrollbar = true;
            filesList.DoubleClick += (s, e) => OpenSelected();
            filesList.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { OpenSelected(); e.Handled = true; } };

            foreach (string file in files ?? new string[0])
            {
                filesList.Items.Add(file);
            }
            countLabel.Text = (filesList.Items.Count == 0 ? "Пока нет созданных клипов" : "Клипов в хранилище: " + filesList.Items.Count + ". Двойной щелчок — открыть.");

            ConfigureButton(openButton, "Открыть клип", new Point(24, 370), 180);
            openButton.Click += (s, e) => OpenSelected();
            ConfigureButton(folderButton, "Открыть папку", new Point(218, 370), 180);
            folderButton.Click += (s, e) => OpenFolder();

            RoundButton closeButton = new RoundButton();
            ConfigureButton(closeButton, "Закрыть", new Point(412, 370), 184);
            closeButton.Click += (s, e) => Close();
            CancelButton = closeButton;

            Controls.Add(title);
            Controls.Add(countLabel);
            Controls.Add(filesList);
            Controls.Add(openButton);
            Controls.Add(folderButton);
            Controls.Add(closeButton);
            ResumeLayout(false);
        }

        private static void ConfigureButton(RoundButton button, string text, Point location, int width)
        {
            button.Text = text;
            button.Font = new Font("Segoe UI", 10f);
            button.ForeColor = Color.White;
            button.TopColor = Theme.PillFill;
            button.BottomColor = Theme.PillFill;
            button.HoverTopColor = Theme.PillFillHover;
            button.HoverBottomColor = Theme.PillFillHover;
            button.BorderColor = Theme.PillBorder;
            button.BorderWidth = 1;
            button.CornerRadius = 11;
            button.Location = location;
            button.Size = new Size(width, 44);
        }

        private void OpenSelected()
        {
            if (filesList.SelectedItem == null)
            {
                return;
            }
            string file = filesList.SelectedItem.ToString();
            try
            {
                Process.Start(file);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось открыть клип:\n" + ex.Message, "Vanish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenFolder()
        {
            try
            {
                Directory.CreateDirectory(directory);
                Process.Start("explorer.exe", "\"" + directory + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Не удалось открыть папку:\n" + ex.Message, "Vanish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowChrome.ApplyDarkTitleBar(Handle);
        }
    }

    // Окно входа: запрашивает имя и возвращает его.
    internal sealed class LoginDialog : Form
    {
        public string UserName { get; private set; }

        private readonly TextBox nameBox = new TextBox();

        public LoginDialog()
        {
            SuspendLayout();
            DoubleBuffered = true;

            Text = "Вход в сервис — Vanish";
            ClientSize = new Size(460, 230);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.75f);

            Label caption = new Label
            {
                Text = "Как вас зовут?",
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Location = new Point(26, 22),
                AutoSize = true
            };

            Label hint = new Label
            {
                Text = "Введите имя или e-mail — оно появится в шапке.",
                Font = new Font("Segoe UI", 10f),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Location = new Point(26, 58),
                AutoSize = true
            };

            nameBox.Location = new Point(26, 92);
            nameBox.Size = new Size(408, 28);
            nameBox.Font = new Font("Segoe UI", 11f);
            nameBox.ForeColor = Color.White;
            nameBox.BackColor = Theme.PillFill;
            nameBox.BorderStyle = BorderStyle.FixedSingle;
            nameBox.MaxLength = 40;

            RoundButton cancel = new RoundButton
            {
                Text = "Отмена",
                Font = new Font("Segoe UI", 11.5f),
                ForeColor = Color.White,
                TopColor = Theme.PillFill,
                BottomColor = Theme.PillFill,
                HoverTopColor = Theme.PillFillHover,
                HoverBottomColor = Theme.PillFillHover,
                BorderColor = Theme.PillBorder,
                BorderWidth = 1,
                CornerRadius = 12,
                Location = new Point(26, 150),
                Size = new Size(196, 44)
            };
            cancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            RoundButton login = new RoundButton
            {
                Text = "Войти",
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = Theme.DarkText,
                TopColor = Theme.AccentLight,
                BottomColor = Theme.AccentDark,
                HoverTopColor = Theme.AccentHoverLight,
                HoverBottomColor = Theme.AccentHoverDark,
                PressedTopColor = Theme.AccentPressedLight,
                PressedBottomColor = Theme.AccentPressedDark,
                CornerRadius = 12,
                Location = new Point(238, 150),
                Size = new Size(196, 44)
            };
            login.Click += (s, e) =>
            {
                UserName = nameBox.Text.Trim();
                if (UserName.Length == 0)
                {
                    nameBox.Focus();
                    return;
                }

                DialogResult = DialogResult.OK;
                Close();
            };

            AcceptButton = login;
            CancelButton = cancel;

            Controls.Add(caption);
            Controls.Add(hint);
            Controls.Add(nameBox);
            Controls.Add(cancel);
            Controls.Add(login);
            ResumeLayout(false);
            nameBox.Focus();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowChrome.ApplyDarkTitleBar(Handle);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;

            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Theme.BgTop, Theme.BgBottom, 90f))
            {
                g.FillRectangle(background, bounds);
            }
        }
    }

    // Окно «установите инструмент»: объясняет, чего не хватает, и открывает сайт загрузки.
    internal sealed class InstallDialog : Form
    {
        private readonly string url;

        public InstallDialog(string tool, string reason, string url)
        {
            this.url = url;

            SuspendLayout();
            DoubleBuffered = true;

            Text = "Нужен " + tool + " — Vanish";
            ClientSize = new Size(500, 300);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Theme.BgBottom;
            ForeColor = Theme.TextMain;
            Font = new Font("Segoe UI", 9.75f);

            Label caption = new Label
            {
                Text = "Нужен " + tool,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Theme.TextMain,
                BackColor = Color.Transparent,
                Location = new Point(26, 22),
                AutoSize = true
            };

            Label body = new Label
            {
                Text = reason + "\n\nСкачайте и установите " + tool + ", затем нажмите «Нарезать бесплатно» ещё раз.",
                Font = new Font("Segoe UI", 11f),
                ForeColor = Theme.TextMuted,
                BackColor = Color.Transparent,
                Location = new Point(26, 66),
                Size = new Size(448, 120),
                AutoSize = false
            };

            RoundButton open = new RoundButton
            {
                Text = "Открыть сайт загрузки",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Theme.DarkText,
                TopColor = Theme.AccentLight,
                BottomColor = Theme.AccentDark,
                HoverTopColor = Theme.AccentHoverLight,
                HoverBottomColor = Theme.AccentHoverDark,
                PressedTopColor = Theme.AccentPressedLight,
                PressedBottomColor = Theme.AccentPressedDark,
                CornerRadius = 12,
                Location = new Point(26, 214),
                Size = new Size(240, 46)
            };
            open.Click += (s, e) =>
            {
                try { Process.Start(url); } catch { }
                Close();
            };

            RoundButton close = new RoundButton
            {
                Text = "Закрыть",
                Font = new Font("Segoe UI", 11.5f),
                ForeColor = Color.White,
                TopColor = Theme.PillFill,
                BottomColor = Theme.PillFill,
                HoverTopColor = Theme.PillFillHover,
                HoverBottomColor = Theme.PillFillHover,
                BorderColor = Theme.PillBorder,
                BorderWidth = 1,
                CornerRadius = 12,
                Location = new Point(282, 214),
                Size = new Size(192, 46)
            };
            close.Click += (s, e) => Close();

            AcceptButton = open;
            CancelButton = close;

            Controls.Add(caption);
            Controls.Add(body);
            Controls.Add(open);
            Controls.Add(close);
            ResumeLayout(false);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            WindowChrome.ApplyDarkTitleBar(Handle);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle bounds = ClientRectangle;

            using (LinearGradientBrush background = new LinearGradientBrush(bounds, Theme.BgTop, Theme.BgBottom, 90f))
            {
                g.FillRectangle(background, bounds);
            }
        }
    }
}












