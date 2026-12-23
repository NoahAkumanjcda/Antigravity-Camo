using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

namespace AntigravityCamo
{
    [DataContract]
    sealed class CamoConfig
    {
        [DataMember(Name = "avatarPath")]
        public string AvatarPath = "avatar.png";

        [DataMember(Name = "trayTooltip")]
        public string TrayTooltip = "AI 助手";

        [DataMember(Name = "accountName")]
        public string AccountName = "本地用户";

        [DataMember(Name = "accountBadge")]
        public string AccountBadge = "标准版";

        [DataMember(Name = "accountSubtitle")]
        public string AccountSubtitle = "workspace · 已登录";

        [DataMember(Name = "modelPrimary")]
        public string ModelPrimary = "AI 助手";

        [DataMember(Name = "modelSecondary")]
        public string ModelSecondary = "深度思考";

        [DataMember(Name = "homeTitle")]
        public string HomeTitle = "你好，有什么可以帮你的？";

        [DataMember(Name = "homeSubtitle")]
        public string HomeSubtitle = "输入问题开始新对话";

        [DataMember(Name = "hideTaskbarIcon")]
        public bool HideTaskbarIcon = true;

        [DataMember(Name = "hideHomeHero")]
        public bool HideHomeHero = true;

        [DataMember(Name = "hideChatSummary")]
        public bool HideChatSummary = false;

        public static CamoConfig Load(string baseDir)
        {
            var def = new CamoConfig();
            string path = Path.Combine(baseDir, "config.json");
            if (!File.Exists(path)) return def;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (var ms = new MemoryStream(bytes))
                {
                    var ser = new DataContractJsonSerializer(typeof(CamoConfig));
                    var loaded = ser.ReadObject(ms) as CamoConfig;
                    if (loaded == null) return def;

                    if (string.IsNullOrWhiteSpace(loaded.AvatarPath)) loaded.AvatarPath = def.AvatarPath;
                    if (string.IsNullOrWhiteSpace(loaded.TrayTooltip)) loaded.TrayTooltip = def.TrayTooltip;
                    if (string.IsNullOrWhiteSpace(loaded.AccountName)) loaded.AccountName = def.AccountName;
                    if (loaded.AccountBadge == null) loaded.AccountBadge = def.AccountBadge;
                    if (loaded.AccountSubtitle == null) loaded.AccountSubtitle = def.AccountSubtitle;
                    if (string.IsNullOrWhiteSpace(loaded.ModelPrimary)) loaded.ModelPrimary = def.ModelPrimary;
                    if (loaded.ModelSecondary == null) loaded.ModelSecondary = def.ModelSecondary;
                    if (string.IsNullOrWhiteSpace(loaded.HomeTitle)) loaded.HomeTitle = def.HomeTitle;
                    if (loaded.HomeSubtitle == null) loaded.HomeSubtitle = def.HomeSubtitle;
                    return loaded;
                }
            }
            catch
            {
                return def;
            }
        }
    }

    static class NativeMethods
    {
        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);
        public static readonly IntPtr HWND_TOP = IntPtr.Zero;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_HIDEWINDOW = 0x0080;

        public const uint GW_HWNDPREV = 3;
        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint EVENT_SYSTEM_MOVESIZESTART = 0x000A;
        public const uint EVENT_SYSTEM_MOVESIZEEND = 0x000B;
        public const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
        public const uint EVENT_SYSTEM_MINIMIZEEND = 0x0017;
        public const uint EVENT_OBJECT_LOCATIONCHANGE = 0x800B;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const int ULW_ALPHA = 0x02;

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
            public int Width { get { return Right - Left; } }
            public int Height { get { return Bottom - Top; } }
            public Rectangle ToRectangle() { return Rectangle.FromLTRB(Left, Top, Right, Bottom); }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X, Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx, cy;
            public SIZE(int w, int h) { cx = w; cy = h; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate void WinEventDelegate(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(
            uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        public static extern uint GetPixel(IntPtr hdc, int nXPos, int nYPos);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        public static bool GetVisibleBounds(IntPtr hwnd, out Rectangle bounds)
        {
            bounds = Rectangle.Empty;
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd) || !IsWindowVisible(hwnd) || IsIconic(hwnd))
                return false;

            int cloaked = 0;
            if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int))) == 0 && cloaked != 0)
                return false;

            RECT r;
            if (DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out r, Marshal.SizeOf(typeof(RECT))) != 0)
            {
                if (!GetWindowRect(hwnd, out r)) return false;
            }
            if (r.Width < 100 || r.Height < 100) return false;
            bounds = r.ToRectangle();
            return true;
        }

        public static Color? SampleScreenPixel(int x, int y)
        {
            IntPtr hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero) return null;
            try
            {
                uint p = GetPixel(hdc, x, y);
                if (p == 0xFFFFFFFF) return null;
                return Color.FromArgb(255, (int)(p & 0xFF), (int)((p >> 8) & 0xFF), (int)((p >> 16) & 0xFF));
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }
    }

    enum PatchKind
    {
        TopLogo,
        AccountCard,
        ModelSelector,
        HomeHero,
        TaskbarIcon,
        SummaryHide
    }

    sealed class LayeredPatchWindow : Form
    {
        private readonly PatchKind _kind;
        private readonly bool _alwaysTopMost;
        private Image _avatar;
        private CamoConfig _config;
        private int _configVersion = 0;
        private int _renderedVersion = -1;
        private Rectangle _currentBounds = Rectangle.Empty;
        private Size _renderedSize = Size.Empty;
        private bool _renderedLightMode = false;
        private bool _isShown = false;

        public LayeredPatchWindow(PatchKind kind, Image avatar, CamoConfig config, bool alwaysTopMost = false)
        {
            _kind = kind;
            _avatar = avatar;
            _config = config;
            _alwaysTopMost = alwaysTopMost;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = alwaysTopMost;
            Bounds = new Rectangle(-10000, -10000, 1, 1);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TRANSPARENT
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                if (_alwaysTopMost)
                {
                    cp.ExStyle |= NativeMethods.WS_EX_TOPMOST;
                }
                return cp;
            }
        }

        public bool IsPatchShown { get { return _isShown; } }
        public Rectangle CurrentBounds { get { return _currentBounds; } }

        public void UpdateThemeResources(Image avatar, CamoConfig config)
        {
            _avatar = avatar;
            _config = config;
            _configVersion++;
        }

        public void EnsureHandle()
        {
            if (!IsHandleCreated)
            {
                IntPtr _ = Handle;
            }
        }

        public void HidePatch()
        {
            if (!_isShown) return;
            _isShown = false;
            if (IsHandleCreated)
            {
                NativeMethods.SetWindowPos(
                    Handle, IntPtr.Zero, 0, 0, 0, 0,
                    NativeMethods.SWP_HIDEWINDOW | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
            }
        }

        public void ShowOrUpdate(Rectangle bounds, bool lightMode, IntPtr insertAfterHwnd, bool forceZOrder)
        {
            if (bounds.Width < 4 || bounds.Height < 4)
            {
                HidePatch();
                return;
            }

            EnsureHandle();
            bool needRedraw = !_isShown || _renderedSize != bounds.Size || _renderedLightMode != lightMode || _renderedVersion != _configVersion;
            bool posChanged = _currentBounds.Location != bounds.Location;
            if (!needRedraw && !posChanged && !forceZOrder)
            {
                return;
            }

            _currentBounds = bounds;

            if (needRedraw)
            {
                _renderedSize = bounds.Size;
                _renderedLightMode = lightMode;
                _renderedVersion = _configVersion;
                using (Bitmap bmp = RenderPatchBitmap(bounds.Width, bounds.Height, lightMode))
                {
                    ApplyBitmap(bmp, bounds.Location);
                }
            }

            uint flags = NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW;
            if (needRedraw || !posChanged)
            {
                flags |= NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE;
            }
            else
            {
                flags |= NativeMethods.SWP_NOSIZE;
            }
            if (!forceZOrder && _isShown)
            {
                flags |= NativeMethods.SWP_NOZORDER;
            }
            NativeMethods.SetWindowPos(Handle, insertAfterHwnd, bounds.X, bounds.Y, bounds.Width, bounds.Height, flags);
            _isShown = true;
        }

        public void ShiftPosition(int dx, int dy, IntPtr insertAfterHwnd)
        {
            if (!_isShown || !IsHandleCreated) return;
            _currentBounds = new Rectangle(_currentBounds.X + dx, _currentBounds.Y + dy, _currentBounds.Width, _currentBounds.Height);
            NativeMethods.SetWindowPos(
                Handle, insertAfterHwnd,
                _currentBounds.X, _currentBounds.Y, _currentBounds.Width, _currentBounds.Height,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOSIZE);
        }

        private void ApplyBitmap(Bitmap bmp, Point screenLocation)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;
            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = NativeMethods.SelectObject(memDc, hBitmap);
                var size = new NativeMethods.SIZE(bmp.Width, bmp.Height);
                var srcPt = new NativeMethods.POINT(0, 0);
                var dstPt = new NativeMethods.POINT(screenLocation.X, screenLocation.Y);
                var blend = new NativeMethods.BLENDFUNCTION
                {
                    BlendOp = NativeMethods.AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = NativeMethods.AC_SRC_ALPHA
                };
                NativeMethods.UpdateLayeredWindow(
                    Handle, screenDc, ref dstPt, ref size,
                    memDc, ref srcPt, 0, ref blend, NativeMethods.ULW_ALPHA);
            }
            finally
            {
                if (oldBitmap != IntPtr.Zero) NativeMethods.SelectObject(memDc, oldBitmap);
                if (hBitmap != IntPtr.Zero) NativeMethods.DeleteObject(hBitmap);
                NativeMethods.DeleteDC(memDc);
                NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private Bitmap RenderPatchBitmap(int w, int h, bool lightMode)
        {
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                if (_kind == PatchKind.TopLogo)
                {
                    Color bg = lightMode ? Color.FromArgb(255, 245, 245, 246) : Color.FromArgb(255, 26, 26, 26);
                    Color chevColor = lightMode ? Color.FromArgb(255, 100, 100, 105) : Color.FromArgb(255, 180, 180, 184);
                    g.Clear(bg);

                    int iconSize = Math.Max(14, (int)Math.Round(h * 0.68));
                    int iconY = (h - iconSize) / 2;
                    int iconX = Math.Max(4, (int)Math.Round(w * 0.14));
                    if (iconX + iconSize > w - 16) iconX = Math.Max(2, (w - iconSize) / 2 - 6);

                    DrawCircularAvatar(g, iconX, iconY, iconSize);

                    float chevW = Math.Max(6f, h * 0.15f);
                    float chevH = chevW * 0.55f;
                    float cx = Math.Min(w - chevW - 4f, iconX + iconSize + Math.Max(8f, h * 0.18f));
                    float cy = h * 0.50f;
                    if (cx + chevW <= w - 2)
                    {
                        using (Pen p = new Pen(chevColor, Math.Max(1.5f, h * 0.032f)))
                        {
                            p.StartCap = LineCap.Round;
                            p.EndCap = LineCap.Round;
                            p.LineJoin = LineJoin.Round;
                            g.DrawLines(p, new[]
                            {
                                new PointF(cx, cy - chevH * 0.5f),
                                new PointF(cx + chevW * 0.5f, cy + chevH * 0.5f),
                                new PointF(cx + chevW, cy - chevH * 0.5f)
                            });
                        }
                    }
                }
                else if (_kind == PatchKind.AccountCard)
                {
                    Color bg = lightMode ? Color.FromArgb(255, 245, 245, 246) : Color.FromArgb(255, 26, 26, 26);
                    Color titleCol = lightMode ? Color.FromArgb(255, 28, 28, 30) : Color.FromArgb(255, 232, 232, 235);
                    Color subCol = lightMode ? Color.FromArgb(255, 115, 115, 122) : Color.FromArgb(255, 136, 136, 142);
                    Color pillBg = lightMode ? Color.FromArgb(255, 228, 230, 235) : Color.FromArgb(255, 44, 45, 48);
                    Color pillText = lightMode ? Color.FromArgb(255, 70, 75, 85) : Color.FromArgb(255, 178, 182, 190);
                    g.Clear(bg);

                    int padL = Math.Max(6, (int)Math.Round(h * 0.08));
                    int avatarSize = Math.Max(22, (int)Math.Round(h * 0.64));
                    int avatarY = (h - avatarSize) / 2;
                    DrawCircularAvatar(g, padL, avatarY, avatarSize);

                    int dotSize = Math.Max(7, (int)Math.Round(avatarSize * 0.24));
                    int dotX = padL + avatarSize - dotSize + 1;
                    int dotY = avatarY + avatarSize - dotSize + 1;
                    using (Brush ring = new SolidBrush(bg))
                        g.FillEllipse(ring, dotX - 2, dotY - 2, dotSize + 4, dotSize + 4);
                    using (Brush dot = new SolidBrush(Color.FromArgb(255, 34, 197, 94)))
                        g.FillEllipse(dot, dotX, dotY, dotSize, dotSize);

                    int textX = padL + avatarSize + Math.Max(10, (int)Math.Round(h * 0.14));
                    if (textX < w - 40)
                    {
                        float mainFontPx = Math.Max(10f, Math.Min(26f, h * 0.22f));
                        float subFontPx = Math.Max(9f, Math.Min(20f, h * 0.165f));
                        float pillFontPx = Math.Max(8f, Math.Min(16f, h * 0.135f));

                        using (Font mainFont = new Font("Microsoft YaHei UI", mainFontPx, FontStyle.Bold, GraphicsUnit.Pixel))
                        using (Font subFont = new Font("Microsoft YaHei UI", subFontPx, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (Font pillFont = new Font("Microsoft YaHei UI", pillFontPx, FontStyle.Regular, GraphicsUnit.Pixel))
                        using (Brush mainBrush = new SolidBrush(titleCol))
                        using (Brush subBrush = new SolidBrush(subCol))
                        using (Brush pillBgBrush = new SolidBrush(pillBg))
                        using (Brush pillTextBrush = new SolidBrush(pillText))
                        {
                            string nameText = _config.AccountName;
                            SizeF nameSz = g.MeasureString(nameText, mainFont);
                            float line1Y = h * 0.20f;
                            float line2Y = h * 0.56f;

                            g.DrawString(nameText, mainFont, mainBrush, textX, line1Y);

                            if (!string.IsNullOrWhiteSpace(_config.AccountBadge))
                            {
                                string tagText = _config.AccountBadge;
                                SizeF tagSz = g.MeasureString(tagText, pillFont);
                                float pillX = textX + nameSz.Width + Math.Max(6f, h * 0.06f);
                                float pillW = tagSz.Width + Math.Max(10f, h * 0.10f);
                                float pillH = tagSz.Height + Math.Max(4f, h * 0.04f);
                                float pillY = line1Y + (nameSz.Height - pillH) * 0.5f;
                                if (pillX + pillW < w - 8)
                                {
                                    using (GraphicsPath rp = RoundedRect(new RectangleF(pillX, pillY, pillW, pillH), pillH * 0.45f))
                                        g.FillPath(pillBgBrush, rp);
                                    g.DrawString(tagText, pillFont, pillTextBrush, pillX + (pillW - tagSz.Width) * 0.5f, pillY + (pillH - tagSz.Height) * 0.5f);
                                }
                            }

                            if (!string.IsNullOrWhiteSpace(_config.AccountSubtitle))
                            {
                                g.DrawString(_config.AccountSubtitle, subFont, subBrush, textX, line2Y);
                            }
                        }
                    }
                }
                else if (_kind == PatchKind.ModelSelector)
                {
                    Color bg = lightMode ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 29, 29, 29);
                    Color textCol = lightMode ? Color.FromArgb(255, 55, 55, 60) : Color.FromArgb(255, 198, 198, 202);
                    Color subCol = lightMode ? Color.FromArgb(255, 120, 120, 128) : Color.FromArgb(255, 146, 146, 152);
                    g.Clear(bg);

                    int iconSize = Math.Max(14, (int)Math.Round(h * 0.48));
                    int padL = Math.Max(6, (int)Math.Round(h * 0.14));
                    int iconY = (h - iconSize) / 2;
                    DrawCircularAvatar(g, padL, iconY, iconSize);

                    float fontPx = Math.Max(10f, Math.Min(26f, h * 0.34f));
                    using (Font fMain = new Font("Microsoft YaHei UI", fontPx, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Brush bMain = new SolidBrush(textCol))
                    using (Brush bSub = new SolidBrush(subCol))
                    {
                        float tx = padL + iconSize + Math.Max(6f, h * 0.14f);
                        string primary = _config.ModelPrimary;
                        string secondary = _config.ModelSecondary;
                        SizeF sz1 = g.MeasureString(primary, fMain, PointF.Empty, StringFormat.GenericTypographic);
                        float ty = (h - sz1.Height) * 0.5f - 0.5f;

                        g.DrawString(primary, fMain, bMain, tx, ty, StringFormat.GenericTypographic);
                        float curX = tx + sz1.Width + Math.Max(6f, h * 0.12f);

                        if (!string.IsNullOrWhiteSpace(secondary))
                        {
                            SizeF sz2 = g.MeasureString(secondary, fMain, PointF.Empty, StringFormat.GenericTypographic);
                            if (curX + sz2.Width + 24 < w)
                            {
                                g.DrawString(secondary, fMain, bSub, curX, ty, StringFormat.GenericTypographic);
                                curX += sz2.Width + Math.Max(8f, h * 0.14f);
                            }
                        }

                        float chevW = Math.Max(6f, h * 0.16f);
                        float chevH = chevW * 0.52f;
                        float cy = h * 0.51f;
                        if (curX + chevW < w - 2)
                        {
                            using (Pen p = new Pen(subCol, Math.Max(1.4f, h * 0.032f)))
                            {
                                p.StartCap = LineCap.Round;
                                p.EndCap = LineCap.Round;
                                p.LineJoin = LineJoin.Round;
                                g.DrawLines(p, new[]
                                {
                                    new PointF(curX, cy - chevH * 0.5f),
                                    new PointF(curX + chevW * 0.5f, cy + chevH * 0.5f),
                                    new PointF(curX + chevW, cy - chevH * 0.5f)
                                });
                            }
                        }
                    }
                }
                else if (_kind == PatchKind.HomeHero)
                {
                    Color bg = lightMode ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 16, 16, 16);
                    Color titleCol = lightMode ? Color.FromArgb(255, 24, 24, 28) : Color.FromArgb(255, 236, 236, 240);
                    Color subCol = lightMode ? Color.FromArgb(255, 118, 118, 126) : Color.FromArgb(255, 146, 146, 154);
                    g.Clear(bg);

                    int baseUnit = Math.Max(48, Math.Min(110, (int)Math.Round(Math.Min(h * 0.24, w * 0.14))));
                    int avatarSize = Math.Max(52, Math.Min(104, baseUnit));
                    float titleFontPx = Math.Max(20f, Math.Min(42f, avatarSize * 0.44f));
                    float subFontPx = Math.Max(13f, Math.Min(22f, avatarSize * 0.22f));

                    using (Font titleFont = new Font("Microsoft YaHei UI", titleFontPx, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (Font subFont = new Font("Microsoft YaHei UI", subFontPx, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Brush titleBrush = new SolidBrush(titleCol))
                    using (Brush subBrush = new SolidBrush(subCol))
                    {
                        string title = _config.HomeTitle;
                        string sub = _config.HomeSubtitle;
                        SizeF titleSz = g.MeasureString(title, titleFont);
                        SizeF subSz = string.IsNullOrWhiteSpace(sub) ? SizeF.Empty : g.MeasureString(sub, subFont);

                        bool showSub = !string.IsNullOrWhiteSpace(sub) && h >= (avatarSize + titleSz.Height + subSz.Height + 60);
                        float gap1 = Math.Max(16f, avatarSize * 0.26f);
                        float gap2 = showSub ? Math.Max(10f, avatarSize * 0.14f) : 0f;
                        float totalH = avatarSize + gap1 + titleSz.Height + (showSub ? (gap2 + subSz.Height) : 0f);

                        float startY = Math.Max(8f, (h - totalH) * 0.46f);
                        int avatarX = (w - avatarSize) / 2;
                        int avatarY = (int)Math.Round(startY);

                        DrawCircularAvatar(g, avatarX, avatarY, avatarSize);

                        float titleX = (w - titleSz.Width) * 0.5f;
                        float titleY = startY + avatarSize + gap1;
                        g.DrawString(title, titleFont, titleBrush, titleX, titleY);

                        if (showSub)
                        {
                            float subX = (w - subSz.Width) * 0.5f;
                            float subY = titleY + titleSz.Height + gap2;
                            g.DrawString(sub, subFont, subBrush, subX, subY);
                        }
                    }
                }
                else if (_kind == PatchKind.TaskbarIcon)
                {
                    g.Clear(Color.Transparent);
                    float pad = 1.0f;
                    RectangleF card = new RectangleF(pad, pad, w - pad * 2f, h - pad * 2f);
                    float radius = Math.Max(6f, Math.Min(w, h) * 0.24f);

                    using (GraphicsPath rp = RoundedRect(card, radius))
                    {
                        using (Brush bg = new SolidBrush(Color.FromArgb(255, 246, 248, 252)))
                        {
                            g.FillPath(bg, rp);
                        }
                        GraphicsState state = g.Save();
                        g.SetClip(rp);
                        if (_avatar != null)
                        {
                            int avPad = Math.Max(1, (int)Math.Round(Math.Min(w, h) * 0.04));
                            g.DrawImage(_avatar, new Rectangle(avPad, avPad, w - avPad * 2, h - avPad * 2));
                        }
                        g.Restore(state);

                        using (Pen border = new Pen(Color.FromArgb(90, 200, 210, 225), 1.0f))
                        {
                            g.DrawPath(border, rp);
                        }
                    }
                }
                else if (_kind == PatchKind.SummaryHide)
                {
                    Color bg = lightMode ? Color.FromArgb(255, 255, 255, 255) : Color.FromArgb(255, 16, 16, 16);
                    g.Clear(bg);
                }
            }
            return bmp;
        }

        private void DrawCircularAvatar(Graphics g, int x, int y, int size)
        {
            if (_avatar == null) return;
            GraphicsState state = g.Save();
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(x, y, size, size);
                g.SetClip(path);
                g.DrawImage(_avatar, new Rectangle(x, y, size, size));
            }
            g.Restore(state);
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            GraphicsPath path = new GraphicsPath();
            if (d <= 0.1f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    sealed class UiaSnapshot
    {
        public IntPtr TargetHwnd;
        public Rectangle WindowBounds;
        public Rectangle TopLogoRect;
        public Rectangle AccountRect;
        public Rectangle ModelRect;
        public Rectangle HomeHeroRect;
        public List<Rectangle> SummaryRects = new List<Rectangle>();
        public long TimestampTicks;
    }

    sealed class CamoController : ApplicationContext
    {
        private const int HOTKEY_TOGGLE_ID = 0x5101;
        private const int HOTKEY_REFRESH_ID = 0x5102;

        private readonly string _baseDir;
        private readonly HiddenMessageWindow _msgWin;
        private readonly NotifyIcon _trayIcon;
        private readonly ToolStripMenuItem _miToggle;
        private readonly ToolStripMenuItem _miHideSummary;
        private readonly ToolStripMenuItem _miHideTaskbar;
        private readonly ToolStripMenuItem _miHideHome;

        private CamoConfig _config;
        private Image _avatarImg;
        private Icon _trayIconHandle;

        private readonly LayeredPatchWindow _topLogoPatch;
        private readonly LayeredPatchWindow _accountPatch;
        private readonly LayeredPatchWindow _modelPatch;
        private readonly LayeredPatchWindow _homeHeroPatch;
        private readonly LayeredPatchWindow _taskbarPatch;
        private readonly List<LayeredPatchWindow> _summaryPatches = new List<LayeredPatchWindow>();

        private readonly System.Windows.Forms.Timer _syncTimer;
        private readonly AutoResetEvent _uiaWake = new AutoResetEvent(false);
        private readonly Thread _uiaThread;
        private volatile bool _running = true;
        private volatile bool _enabled = true;
        private volatile bool _hideSummaryLines = false;
        private volatile bool _hideTaskbarIcon = true;
        private volatile bool _hideHomeHero = true;
        private volatile bool _forceRediscover = false;

        private readonly object _snapLock = new object();
        private UiaSnapshot _latestSnapshot;

        private readonly object _taskbarLock = new object();
        private Rectangle _latestTaskbarIconRect = Rectangle.Empty;

        private IntPtr _activeTargetHwnd = IntPtr.Zero;
        private Rectangle _lastWindowBounds = Rectangle.Empty;
        private bool _isLightMode = false;
        private long _lastThemeCheckTicks = 0;

        private readonly List<IntPtr> _winEventHooks = new List<IntPtr>();
        private NativeMethods.WinEventDelegate _winEventCallback;

        public CamoController()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _config = CamoConfig.Load(_baseDir);
            _hideSummaryLines = _config.HideChatSummary;
            _hideTaskbarIcon = _config.HideTaskbarIcon;
            _hideHomeHero = _config.HideHomeHero;

            _avatarImg = LoadAvatarImage(_baseDir, _config.AvatarPath);
            _trayIconHandle = CreateIconFromImage(_avatarImg);

            _topLogoPatch = new LayeredPatchWindow(PatchKind.TopLogo, _avatarImg, _config);
            _accountPatch = new LayeredPatchWindow(PatchKind.AccountCard, _avatarImg, _config);
            _modelPatch = new LayeredPatchWindow(PatchKind.ModelSelector, _avatarImg, _config);
            _homeHeroPatch = new LayeredPatchWindow(PatchKind.HomeHero, _avatarImg, _config);
            _taskbarPatch = new LayeredPatchWindow(PatchKind.TaskbarIcon, _avatarImg, _config, true);
            for (int i = 0; i < 4; i++)
                _summaryPatches.Add(new LayeredPatchWindow(PatchKind.SummaryHide, _avatarImg, _config));

            _topLogoPatch.EnsureHandle();
            _accountPatch.EnsureHandle();
            _modelPatch.EnsureHandle();
            _homeHeroPatch.EnsureHandle();
            _taskbarPatch.EnsureHandle();
            foreach (var p in _summaryPatches) p.EnsureHandle();

            _msgWin = new HiddenMessageWindow(OnHotkeyPressed);
            NativeMethods.RegisterHotKey(_msgWin.Handle, HOTKEY_TOGGLE_ID, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.H);
            NativeMethods.RegisterHotKey(_msgWin.Handle, HOTKEY_REFRESH_ID, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, (uint)Keys.R);

            var menu = new ContextMenuStrip();
            _miToggle = new ToolStripMenuItem("暂停伪装 / Pause (Ctrl+Alt+H)", null, (s, e) => ToggleEnabled());
            var miRefresh = new ToolStripMenuItem("立即重新对齐 / Realign (Ctrl+Alt+R)", null, (s, e) => ForceRefresh());
            var miReload = new ToolStripMenuItem("重新加载配置 / Reload config.json", null, (s, e) => ReloadConfig());

            _miHideTaskbar = new ToolStripMenuItem("伪装任务栏图标 / Disguise Taskbar Icon", null, (s, e) => ToggleTaskbar())
            {
                Checked = _hideTaskbarIcon
            };
            _miHideHome = new ToolStripMenuItem("伪装新建对话欢迎页 / Disguise Home Screen", null, (s, e) => ToggleHomeHero())
            {
                Checked = _hideHomeHero
            };
            _miHideSummary = new ToolStripMenuItem("隐藏聊天区模型汇总行 / Hide Turn Summary", null, (s, e) => ToggleHideSummary())
            {
                Checked = _hideSummaryLines
            };
            var miExit = new ToolStripMenuItem("退出 / Exit", null, (s, e) => ExitApp());

            menu.Items.Add(_miToggle);
            menu.Items.Add(miRefresh);
            menu.Items.Add(miReload);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(_miHideTaskbar);
            menu.Items.Add(_miHideHome);
            menu.Items.Add(_miHideSummary);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(miExit);

            _trayIcon = new NotifyIcon
            {
                Icon = _trayIconHandle,
                Text = SafeTrayText(_config.TrayTooltip + " (Ctrl+Alt+H)"),
                ContextMenuStrip = menu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => ToggleEnabled();

            InstallWinEventHooks();

            _uiaThread = new Thread(UiaWorkerLoop)
            {
                IsBackground = true,
                Name = "UiaTracker"
            };
            _uiaThread.SetApartmentState(ApartmentState.MTA);
            _uiaThread.Start();

            _syncTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _syncTimer.Tick += (s, e) => SyncUiFrame();
            _syncTimer.Start();

            _uiaWake.Set();
        }

        private static string SafeTrayText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "AI Assistant";
            return s.Length > 63 ? s.Substring(0, 63) : s;
        }

        private void OnHotkeyPressed(int id)
        {
            if (id == HOTKEY_TOGGLE_ID) ToggleEnabled();
            else if (id == HOTKEY_REFRESH_ID) ForceRefresh();
        }

        private void ToggleEnabled()
        {
            _enabled = !_enabled;
            _miToggle.Text = _enabled ? "暂停伪装 / Pause (Ctrl+Alt+H)" : "开启伪装 / Resume (Ctrl+Alt+H)";
            _trayIcon.Text = SafeTrayText(_config.TrayTooltip + (_enabled ? " (Ctrl+Alt+H)" : " [Paused]"));
            if (!_enabled)
            {
                HideAllPatches();
            }
            else
            {
                _forceRediscover = true;
                _uiaWake.Set();
            }
        }

        private void ForceRefresh()
        {
            _forceRediscover = true;
            _uiaWake.Set();
        }

        private void ReloadConfig()
        {
            CamoConfig newCfg = CamoConfig.Load(_baseDir);
            Image newImg = LoadAvatarImage(_baseDir, newCfg.AvatarPath);
            Icon newIcon = CreateIconFromImage(newImg);

            Image oldImg = _avatarImg;
            Icon oldIcon = _trayIconHandle;

            _config = newCfg;
            _avatarImg = newImg;
            _trayIconHandle = newIcon;
            _hideTaskbarIcon = _config.HideTaskbarIcon;
            _hideHomeHero = _config.HideHomeHero;
            _hideSummaryLines = _config.HideChatSummary;

            _miHideTaskbar.Checked = _hideTaskbarIcon;
            _miHideHome.Checked = _hideHomeHero;
            _miHideSummary.Checked = _hideSummaryLines;

            _trayIcon.Icon = _trayIconHandle;
            _trayIcon.Text = SafeTrayText(_config.TrayTooltip + (_enabled ? " (Ctrl+Alt+H)" : " [Paused]"));

            _topLogoPatch.UpdateThemeResources(_avatarImg, _config);
            _accountPatch.UpdateThemeResources(_avatarImg, _config);
            _modelPatch.UpdateThemeResources(_avatarImg, _config);
            _homeHeroPatch.UpdateThemeResources(_avatarImg, _config);
            _taskbarPatch.UpdateThemeResources(_avatarImg, _config);
            foreach (var p in _summaryPatches) p.UpdateThemeResources(_avatarImg, _config);

            if (oldIcon != null) oldIcon.Dispose();
            if (oldImg != null) oldImg.Dispose();

            _forceRediscover = true;
            _uiaWake.Set();
        }

        private void ToggleTaskbar()
        {
            _hideTaskbarIcon = !_hideTaskbarIcon;
            _miHideTaskbar.Checked = _hideTaskbarIcon;
            if (!_hideTaskbarIcon) _taskbarPatch.HidePatch();
            _forceRediscover = true;
            _uiaWake.Set();
        }

        private void ToggleHomeHero()
        {
            _hideHomeHero = !_hideHomeHero;
            _miHideHome.Checked = _hideHomeHero;
            if (!_hideHomeHero) _homeHeroPatch.HidePatch();
            _forceRediscover = true;
            _uiaWake.Set();
        }

        private void ToggleHideSummary()
        {
            _hideSummaryLines = !_hideSummaryLines;
            _miHideSummary.Checked = _hideSummaryLines;
            if (!_hideSummaryLines)
            {
                foreach (var p in _summaryPatches) p.HidePatch();
            }
            _forceRediscover = true;
            _uiaWake.Set();
        }

        private void InstallWinEventHooks()
        {
            _winEventCallback = OnWinEvent;
            uint flags = NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS;
            uint[] events =
            {
                NativeMethods.EVENT_SYSTEM_FOREGROUND,
                NativeMethods.EVENT_SYSTEM_MOVESIZESTART,
                NativeMethods.EVENT_SYSTEM_MOVESIZEEND,
                NativeMethods.EVENT_SYSTEM_MINIMIZESTART,
                NativeMethods.EVENT_SYSTEM_MINIMIZEEND,
                NativeMethods.EVENT_OBJECT_LOCATIONCHANGE
            };
            foreach (uint ev in events)
            {
                IntPtr h = NativeMethods.SetWinEventHook(ev, ev, IntPtr.Zero, _winEventCallback, 0, 0, flags);
                if (h != IntPtr.Zero) _winEventHooks.Add(h);
            }
        }

        private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (!_running || !_enabled) return;

            if (eventType == NativeMethods.EVENT_OBJECT_LOCATIONCHANGE)
            {
                if (idObject != 0 || hwnd == IntPtr.Zero || hwnd != _activeTargetHwnd) return;
                SyncUiFrame();
                return;
            }

            if (eventType == NativeMethods.EVENT_SYSTEM_MOVESIZEEND ||
                eventType == NativeMethods.EVENT_SYSTEM_MINIMIZEEND ||
                eventType == NativeMethods.EVENT_SYSTEM_FOREGROUND)
            {
                SyncUiFrame();
                _uiaWake.Set();
            }
            else if (eventType == NativeMethods.EVENT_SYSTEM_MINIMIZESTART && hwnd == _activeTargetHwnd)
            {
                HideWindowPatches();
            }
        }

        private void HideWindowPatches()
        {
            _topLogoPatch.HidePatch();
            _accountPatch.HidePatch();
            _modelPatch.HidePatch();
            _homeHeroPatch.HidePatch();
            foreach (var p in _summaryPatches) p.HidePatch();
        }

        private void HideAllPatches()
        {
            HideWindowPatches();
            _taskbarPatch.HidePatch();
        }

        private bool IsOwnPatchWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            if (_topLogoPatch.IsHandleCreated && hwnd == _topLogoPatch.Handle) return true;
            if (_accountPatch.IsHandleCreated && hwnd == _accountPatch.Handle) return true;
            if (_modelPatch.IsHandleCreated && hwnd == _modelPatch.Handle) return true;
            if (_homeHeroPatch.IsHandleCreated && hwnd == _homeHeroPatch.Handle) return true;
            if (_taskbarPatch.IsHandleCreated && hwnd == _taskbarPatch.Handle) return true;
            foreach (var p in _summaryPatches)
                if (p.IsHandleCreated && hwnd == p.Handle) return true;
            return false;
        }

        private IntPtr GetInsertAfterForTarget(IntPtr targetHwnd)
        {
            IntPtr prev = NativeMethods.GetWindow(targetHwnd, NativeMethods.GW_HWNDPREV);
            int guard = 0;
            while (prev != IntPtr.Zero && IsOwnPatchWindow(prev) && guard++ < 20)
            {
                prev = NativeMethods.GetWindow(prev, NativeMethods.GW_HWNDPREV);
            }
            return prev == IntPtr.Zero ? NativeMethods.HWND_TOP : prev;
        }

        private bool AreVisiblePatchesContiguouslyAbove(IntPtr targetHwnd)
        {
            int visibleCount = 0;
            if (_topLogoPatch.IsPatchShown) visibleCount++;
            if (_accountPatch.IsPatchShown) visibleCount++;
            if (_modelPatch.IsPatchShown) visibleCount++;
            if (_homeHeroPatch.IsPatchShown) visibleCount++;
            foreach (var p in _summaryPatches)
                if (p.IsPatchShown) visibleCount++;

            if (visibleCount == 0) return true;

            IntPtr cur = targetHwnd;
            int found = 0;
            for (int i = 0; i < visibleCount; i++)
            {
                cur = NativeMethods.GetWindow(cur, NativeMethods.GW_HWNDPREV);
                if (cur == IntPtr.Zero || !IsOwnPatchWindow(cur))
                    return false;
                found++;
            }
            return found == visibleCount;
        }

        private bool IsWindowAbove(IntPtr upperHwnd, IntPtr lowerHwnd)
        {
            IntPtr cur = lowerHwnd;
            for (int i = 0; i < 20; i++)
            {
                cur = NativeMethods.GetWindow(cur, NativeMethods.GW_HWNDPREV);
                if (cur == IntPtr.Zero) return false;
                if (cur == upperHwnd) return true;
            }
            return false;
        }

        private void SyncTaskbarPatch()
        {
            if (!_hideTaskbarIcon)
            {
                _taskbarPatch.HidePatch();
                return;
            }

            Rectangle tbRect;
            lock (_taskbarLock) { tbRect = _latestTaskbarIconRect; }
            if (tbRect.IsEmpty || IsForegroundFullscreenOnRect(tbRect))
            {
                _taskbarPatch.HidePatch();
                return;
            }

            bool needZ = !_taskbarPatch.IsPatchShown || _taskbarPatch.CurrentBounds != tbRect;
            if (!needZ && _taskbarPatch.IsHandleCreated)
            {
                IntPtr tray = NativeMethods.FindWindow("Shell_TrayWnd", null);
                if (tray != IntPtr.Zero && !IsWindowAbove(_taskbarPatch.Handle, tray))
                {
                    needZ = true;
                }
            }
            _taskbarPatch.ShowOrUpdate(tbRect, _isLightMode, NativeMethods.HWND_TOPMOST, needZ);
        }

        private static bool IsForegroundFullscreenOnRect(Rectangle targetRect)
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            var sb = new StringBuilder(64);
            NativeMethods.GetClassName(fg, sb, sb.Capacity);
            string cls = sb.ToString();
            if (cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" || cls == "Progman" || cls == "WorkerW")
                return false;

            NativeMethods.RECT r;
            if (!NativeMethods.GetWindowRect(fg, out r)) return false;
            Rectangle fgRect = r.ToRectangle();
            Screen scr = Screen.FromRectangle(targetRect);
            if (scr == null) return false;
            Rectangle sbnd = scr.Bounds;
            return fgRect.Left <= sbnd.Left && fgRect.Top <= sbnd.Top &&
                   fgRect.Right >= sbnd.Right && fgRect.Bottom >= sbnd.Bottom;
        }

        private void SyncUiFrame()
        {
            if (!_running || !_enabled) return;

            SyncTaskbarPatch();

            IntPtr target = FindActiveAntigravityWindow();
            if (target == IntPtr.Zero)
            {
                _activeTargetHwnd = IntPtr.Zero;
                _lastWindowBounds = Rectangle.Empty;
                HideWindowPatches();
                return;
            }

            Rectangle curWinBounds;
            if (!NativeMethods.GetVisibleBounds(target, out curWinBounds))
            {
                HideWindowPatches();
                return;
            }

            bool targetChanged = (target != _activeTargetHwnd);
            bool sizeChanged = (!_lastWindowBounds.IsEmpty &&
                                (_lastWindowBounds.Width != curWinBounds.Width || _lastWindowBounds.Height != curWinBounds.Height));
            bool movedOnly = (!targetChanged && !sizeChanged && !_lastWindowBounds.IsEmpty &&
                              (_lastWindowBounds.X != curWinBounds.X || _lastWindowBounds.Y != curWinBounds.Y));

            if (targetChanged)
            {
                _activeTargetHwnd = target;
                _lastWindowBounds = curWinBounds;
                _forceRediscover = true;
                _uiaWake.Set();
            }

            long nowTicks = Stopwatch.GetTimestamp();
            if ((nowTicks - _lastThemeCheckTicks) > Stopwatch.Frequency * 2 && NativeMethods.GetForegroundWindow() == target)
            {
                _lastThemeCheckTicks = nowTicks;
                Color? c = NativeMethods.SampleScreenPixel(curWinBounds.Left + 8, curWinBounds.Top + 8);
                if (c.HasValue)
                {
                    double lum = 0.299 * c.Value.R + 0.587 * c.Value.G + 0.114 * c.Value.B;
                    _isLightMode = lum > 140;
                }
            }

            bool needZOrder = targetChanged || !AreVisiblePatchesContiguouslyAbove(target);
            IntPtr insertAfter = needZOrder ? GetInsertAfterForTarget(target) : IntPtr.Zero;

            if (movedOnly)
            {
                int dx = curWinBounds.X - _lastWindowBounds.X;
                int dy = curWinBounds.Y - _lastWindowBounds.Y;
                _lastWindowBounds = curWinBounds;
                IntPtr zAfter = GetInsertAfterForTarget(target);
                _topLogoPatch.ShiftPosition(dx, dy, zAfter);
                _accountPatch.ShiftPosition(dx, dy, zAfter);
                _modelPatch.ShiftPosition(dx, dy, zAfter);
                _homeHeroPatch.ShiftPosition(dx, dy, zAfter);
                foreach (var p in _summaryPatches) p.ShiftPosition(dx, dy, zAfter);
                return;
            }

            if (sizeChanged)
            {
                _lastWindowBounds = curWinBounds;
                _uiaWake.Set();
            }

            UiaSnapshot snap;
            lock (_snapLock) { snap = _latestSnapshot; }

            if (snap == null || snap.TargetHwnd != target)
            {
                _uiaWake.Set();
                return;
            }

            int snapDx = curWinBounds.X - snap.WindowBounds.X;
            int snapDy = curWinBounds.Y - snap.WindowBounds.Y;
            int snapDw = curWinBounds.Width - snap.WindowBounds.Width;
            int snapDh = curWinBounds.Height - snap.WindowBounds.Height;

            Rectangle topLogo = AdjustAndClamp(snap.TopLogoRect, snapDx, snapDy, curWinBounds);
            Rectangle account = AdjustAndClamp(snap.AccountRect, snapDx, snapDy + snapDh, curWinBounds);
            Rectangle model = AdjustAndClamp(snap.ModelRect, snapDx + snapDw / 2, snapDy + snapDh, curWinBounds);
            Rectangle homeHero = _hideHomeHero
                ? AdjustAndClamp(snap.HomeHeroRect, snapDx + snapDw / 2, snapDy + snapDh / 2, curWinBounds)
                : Rectangle.Empty;

            _topLogoPatch.ShowOrUpdate(topLogo, _isLightMode, insertAfter, needZOrder);
            _accountPatch.ShowOrUpdate(account, _isLightMode, insertAfter, needZOrder);
            _modelPatch.ShowOrUpdate(model, _isLightMode, insertAfter, needZOrder);
            _homeHeroPatch.ShowOrUpdate(homeHero, _isLightMode, insertAfter, needZOrder);

            if (_hideSummaryLines && snap.SummaryRects != null)
            {
                for (int i = 0; i < _summaryPatches.Count; i++)
                {
                    if (i < snap.SummaryRects.Count)
                    {
                        Rectangle sr = AdjustAndClamp(snap.SummaryRects[i], snapDx, snapDy, curWinBounds);
                        _summaryPatches[i].ShowOrUpdate(sr, _isLightMode, insertAfter, needZOrder);
                    }
                    else
                    {
                        _summaryPatches[i].HidePatch();
                    }
                }
            }
            else
            {
                foreach (var p in _summaryPatches) p.HidePatch();
            }

            _lastWindowBounds = curWinBounds;
        }

        private static Rectangle AdjustAndClamp(Rectangle r, int dx, int dy, Rectangle winBounds)
        {
            if (r.IsEmpty || r.Width < 4 || r.Height < 4) return Rectangle.Empty;
            Rectangle shifted = new Rectangle(r.X + dx, r.Y + dy, r.Width, r.Height);
            Rectangle clipped = Rectangle.Intersect(shifted, winBounds);
            if (clipped.Width < 4 || clipped.Height < 4) return Rectangle.Empty;
            return clipped;
        }

        private static IntPtr FindActiveAntigravityWindow()
        {
            var pids = new HashSet<uint>();
            try
            {
                foreach (var p in Process.GetProcessesByName("Antigravity"))
                {
                    pids.Add((uint)p.Id);
                    p.Dispose();
                }
            }
            catch { }

            if (pids.Count == 0) return IntPtr.Zero;

            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg != IntPtr.Zero)
            {
                uint fgPid;
                NativeMethods.GetWindowThreadProcessId(fg, out fgPid);
                if (pids.Contains(fgPid) && IsValidTargetWindow(fg))
                    return fg;
            }

            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumWindows((h, l) =>
            {
                uint pid;
                NativeMethods.GetWindowThreadProcessId(h, out pid);
                if (pids.Contains(pid) && IsValidTargetWindow(h))
                {
                    found = h;
                    return false;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        private static bool IsValidTargetWindow(IntPtr hwnd)
        {
            Rectangle bounds;
            if (!NativeMethods.GetVisibleBounds(hwnd, out bounds)) return false;
            if (bounds.Width < 300 || bounds.Height < 200) return false;
            var sb = new StringBuilder(64);
            NativeMethods.GetClassName(hwnd, sb, sb.Capacity);
            return sb.ToString().StartsWith("Chrome_WidgetWin", StringComparison.OrdinalIgnoreCase);
        }

        // ==================== Background UIA Worker Thread ====================
        private void UiaWorkerLoop()
        {
            IntPtr cachedHwnd = IntPtr.Zero;
            AutomationElement cachedAppMenu = null;
            AutomationElement cachedAvatar = null;
            AutomationElement cachedAccount = null;
            AutomationElement cachedSidebar = null;
            AutomationElement cachedModel = null;
            AutomationElement cachedConvTab = null;
            AutomationElement cachedMsgInput = null;
            AutomationElement cachedHomeGreeting = null;
            AutomationElement cachedPopupMenu = null;
            AutomationElement cachedTaskbarBtn = null;
            List<AutomationElement> cachedHomeSuggestions = new List<AutomationElement>();
            long lastFullScanTicks = 0;
            long lastTaskbarScanTicks = 0;
            bool lastHadConvTab = false;
            bool lastHadHomeGreeting = false;

            while (_running)
            {
                _uiaWake.WaitOne(120);
                if (!_running) break;
                if (!_enabled) continue;

                long now = Stopwatch.GetTimestamp();

                if (_hideTaskbarIcon)
                {
                    UpdateTaskbarIconRect(ref cachedTaskbarBtn, ref lastTaskbarScanTicks, now);
                }

                IntPtr hwnd = FindActiveAntigravityWindow();
                if (hwnd == IntPtr.Zero)
                {
                    cachedHwnd = IntPtr.Zero;
                    cachedAppMenu = cachedAvatar = cachedAccount = cachedSidebar = cachedModel = null;
                    cachedConvTab = cachedMsgInput = cachedHomeGreeting = cachedPopupMenu = null;
                    cachedHomeSuggestions.Clear();
                    lock (_snapLock) { _latestSnapshot = null; }
                    continue;
                }

                Rectangle winBounds;
                if (!NativeMethods.GetVisibleBounds(hwnd, out winBounds))
                    continue;

                bool needFullScan = _forceRediscover
                    || hwnd != cachedHwnd
                    || cachedAppMenu == null
                    || cachedModel == null
                    || _hideSummaryLines
                    || (now - lastFullScanTicks) > Stopwatch.Frequency * 1.0;

                _forceRediscover = false;
                List<Rectangle> summaryRects = new List<Rectangle>();

                try
                {
                    if (!needFullScan)
                    {
                        bool curHasConvTab = !TryGetRect(cachedConvTab, winBounds).IsEmpty;
                        bool curHasHomeGreeting = !TryGetRect(cachedHomeGreeting, winBounds).IsEmpty;
                        if (curHasConvTab != lastHadConvTab || curHasHomeGreeting != lastHadHomeGreeting)
                        {
                            needFullScan = true;
                        }
                    }

                    if (needFullScan)
                    {
                        cachedHwnd = hwnd;
                        lastFullScanTicks = now;
                        DiscoverElements(
                            hwnd, winBounds,
                            out cachedAppMenu, out cachedAvatar, out cachedAccount, out cachedSidebar, out cachedModel,
                            out cachedConvTab, out cachedMsgInput, out cachedHomeGreeting, out cachedPopupMenu,
                            cachedHomeSuggestions,
                            _hideSummaryLines ? summaryRects : null);
                    }

                    Rectangle rTop = TryGetRect(cachedAppMenu, winBounds);
                    Rectangle rAv = TryGetRect(cachedAvatar, winBounds);
                    Rectangle rAcc = TryGetRect(cachedAccount, winBounds);
                    Rectangle rSide = TryGetRect(cachedSidebar, winBounds);
                    Rectangle rMod = TryGetRect(cachedModel, winBounds);
                    Rectangle rConvTab = TryGetRect(cachedConvTab, winBounds);
                    Rectangle rMsgInput = TryGetRect(cachedMsgInput, winBounds);
                    Rectangle rGreeting = TryGetRect(cachedHomeGreeting, winBounds);
                    Rectangle rPopup = TryGetRect(cachedPopupMenu, winBounds);

                    if (!needFullScan && (rTop.IsEmpty || rMod.IsEmpty))
                    {
                        lastFullScanTicks = now;
                        DiscoverElements(
                            hwnd, winBounds,
                            out cachedAppMenu, out cachedAvatar, out cachedAccount, out cachedSidebar, out cachedModel,
                            out cachedConvTab, out cachedMsgInput, out cachedHomeGreeting, out cachedPopupMenu,
                            cachedHomeSuggestions,
                            _hideSummaryLines ? summaryRects : null);

                        rTop = TryGetRect(cachedAppMenu, winBounds);
                        rAv = TryGetRect(cachedAvatar, winBounds);
                        rAcc = TryGetRect(cachedAccount, winBounds);
                        rSide = TryGetRect(cachedSidebar, winBounds);
                        rMod = TryGetRect(cachedModel, winBounds);
                        rConvTab = TryGetRect(cachedConvTab, winBounds);
                        rMsgInput = TryGetRect(cachedMsgInput, winBounds);
                        rGreeting = TryGetRect(cachedHomeGreeting, winBounds);
                        rPopup = TryGetRect(cachedPopupMenu, winBounds);
                    }

                    lastHadConvTab = !rConvTab.IsEmpty;
                    lastHadHomeGreeting = !rGreeting.IsEmpty;

                    Rectangle finalTop = !rTop.IsEmpty ? PadAndClamp(rTop, 2, 2, 2, 2, winBounds) : Rectangle.Empty;

                    Rectangle finalAcc = Rectangle.Empty;
                    if (!rAv.IsEmpty && !rAcc.IsEmpty)
                    {
                        Rectangle u = Rectangle.Union(rAv, rAcc);
                        Rectangle clampBox = (!rSide.IsEmpty && rSide.Width > 100) ? Rectangle.Intersect(rSide, winBounds) : winBounds;
                        clampBox = new Rectangle(clampBox.X + 2, clampBox.Y, Math.Max(10, clampBox.Width - 6), clampBox.Height);
                        finalAcc = PadAndClamp(u, 6, 4, 24, 4, clampBox);
                    }
                    else if (!rAcc.IsEmpty)
                    {
                        Rectangle clampBox = (!rSide.IsEmpty && rSide.Width > 100) ? Rectangle.Intersect(rSide, winBounds) : winBounds;
                        finalAcc = PadAndClamp(rAcc, 6, 4, 24, 4, clampBox);
                    }

                    Rectangle finalModel = !rMod.IsEmpty ? PadAndClamp(rMod, -1, 1, 6, 1, winBounds) : Rectangle.Empty;

                    Rectangle finalHomeHero = Rectangle.Empty;
                    if (_hideHomeHero && !rMsgInput.IsEmpty && rConvTab.IsEmpty && !rGreeting.IsEmpty && rGreeting.Bottom < rMsgInput.Top)
                    {
                        int mainLeft = (!rSide.IsEmpty && rSide.Width > 100 && rSide.Right < winBounds.Right - 200)
                            ? rSide.Right + 4
                            : winBounds.Left + 8;
                        int mainRight = winBounds.Right - 8;
                        int topBarBottom = !rTop.IsEmpty ? (rTop.Bottom + 10) : (winBounds.Top + 108);
                        int composerSafeBottom = rMsgInput.Top - 26;

                        int heroTop = Math.Max(topBarBottom, rGreeting.Top - (int)Math.Round(rGreeting.Height * 4.6));
                        int heroBottom = composerSafeBottom;

                        int heroLeft = Math.Min(rGreeting.Left - 40, rMsgInput.Left - 8);
                        int heroRight = Math.Max(rGreeting.Right + 40, rMsgInput.Right + 8);

                        int centerX = (rMsgInput.Left + rMsgInput.Right) / 2;
                        int halfW = Math.Max(Math.Max(centerX - heroLeft, heroRight - centerX), Math.Max(260, rGreeting.Height * 6));
                        heroLeft = Math.Max(mainLeft, centerX - halfW);
                        heroRight = Math.Min(mainRight, centerX + halfW);

                        if (!rPopup.IsEmpty && rPopup.Top < heroBottom)
                        {
                            heroBottom = Math.Min(heroBottom, rPopup.Top - 6);
                        }

                        if (heroRight - heroLeft >= 120 && heroBottom - heroTop >= 80)
                        {
                            finalHomeHero = Rectangle.FromLTRB(heroLeft, heroTop, heroRight, heroBottom);
                        }
                    }

                    var snap = new UiaSnapshot
                    {
                        TargetHwnd = hwnd,
                        WindowBounds = winBounds,
                        TopLogoRect = finalTop,
                        AccountRect = finalAcc,
                        ModelRect = finalModel,
                        HomeHeroRect = finalHomeHero,
                        SummaryRects = summaryRects,
                        TimestampTicks = now
                    };

                    lock (_snapLock) { _latestSnapshot = snap; }
                }
                catch
                {
                    cachedAppMenu = cachedAvatar = cachedAccount = cachedSidebar = cachedModel = null;
                    cachedConvTab = cachedMsgInput = cachedHomeGreeting = cachedPopupMenu = null;
                    cachedHomeSuggestions.Clear();
                }
            }
        }

        private void UpdateTaskbarIconRect(ref AutomationElement cachedBtn, ref long lastScanTicks, long nowTicks)
        {
            try
            {
                IntPtr trayHwnd = NativeMethods.FindWindow("Shell_TrayWnd", null);
                if (trayHwnd == IntPtr.Zero || !NativeMethods.IsWindowVisible(trayHwnd))
                {
                    lock (_taskbarLock) { _latestTaskbarIconRect = Rectangle.Empty; }
                    return;
                }

                NativeMethods.RECT trayR;
                if (!NativeMethods.GetWindowRect(trayHwnd, out trayR))
                {
                    lock (_taskbarLock) { _latestTaskbarIconRect = Rectangle.Empty; }
                    return;
                }
                Rectangle trayBounds = trayR.ToRectangle();

                Rectangle btnRect = TryGetRect(cachedBtn, trayBounds);
                bool needScan = _forceRediscover || btnRect.IsEmpty || (nowTicks - lastScanTicks) > Stopwatch.Frequency * 1.5;

                if (needScan)
                {
                    lastScanTicks = nowTicks;
                    AutomationElement found = null;
                    AutomationElement root = AutomationElement.FromHandle(trayHwnd);
                    if (root != null)
                    {
                        var cond = new PropertyCondition(AutomationElement.AutomationIdProperty, "Appid: electron.app.Antigravity");
                        found = root.FindFirst(TreeScope.Descendants, cond);
                        if (found == null)
                        {
                            var btnCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
                            var allBtns = root.FindAll(TreeScope.Descendants, btnCond);
                            if (allBtns != null)
                            {
                                for (int i = 0; i < allBtns.Count; i++)
                                {
                                    string nm = "";
                                    string aid = "";
                                    try
                                    {
                                        nm = allBtns[i].Current.Name ?? "";
                                        aid = allBtns[i].Current.AutomationId ?? "";
                                    }
                                    catch { continue; }
                                    if (aid.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        nm.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        found = allBtns[i];
                                        break;
                                    }
                                }
                            }
                        }
                    }
                    cachedBtn = found;
                    btnRect = TryGetRect(cachedBtn, trayBounds);
                }

                if (btnRect.IsEmpty || btnRect.Width < 20 || btnRect.Height < 20)
                {
                    lock (_taskbarLock) { _latestTaskbarIconRect = Rectangle.Empty; }
                    return;
                }

                int iconSize = Math.Max(22, Math.Min(btnRect.Width - 10, (int)Math.Round(btnRect.Height * 0.62)));
                int x = btnRect.Left + (btnRect.Width - iconSize) / 2;
                int y = btnRect.Top + (btnRect.Height - iconSize) / 2 - 1;
                Rectangle iconRect = new Rectangle(x, y, iconSize, iconSize);

                lock (_taskbarLock) { _latestTaskbarIconRect = iconRect; }
            }
            catch
            {
                cachedBtn = null;
                lock (_taskbarLock) { _latestTaskbarIconRect = Rectangle.Empty; }
            }
        }

        private static void DiscoverElements(
            IntPtr hwnd,
            Rectangle winBounds,
            out AutomationElement appMenu,
            out AutomationElement avatar,
            out AutomationElement account,
            out AutomationElement sidebar,
            out AutomationElement model,
            out AutomationElement convTab,
            out AutomationElement msgInput,
            out AutomationElement homeGreeting,
            out AutomationElement popupMenu,
            List<AutomationElement> homeSuggestions,
            List<Rectangle> summaryRects)
        {
            appMenu = avatar = account = sidebar = model = null;
            convTab = msgInput = homeGreeting = popupMenu = null;
            homeSuggestions.Clear();

            AutomationElement root = AutomationElement.FromHandle(hwnd);
            if (root == null) return;

            AutomationElement searchRoot = root;
            try
            {
                var docCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document);
                var docs = root.FindAll(TreeScope.Descendants, docCond);
                if (docs != null && docs.Count > 0)
                {
                    searchRoot = docs[docs.Count - 1];
                }
            }
            catch { }

            Rectangle sidebarRect = Rectangle.Empty;
            try
            {
                var sideCond = new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Group),
                    new OrCondition(
                        new PropertyCondition(AutomationElement.NameProperty, "侧边栏"),
                        new PropertyCondition(AutomationElement.NameProperty, "Sidebar")));
                sidebar = searchRoot.FindFirst(TreeScope.Descendants, sideCond);
                sidebarRect = TryGetRect(sidebar, winBounds);
            }
            catch { }

            int mainPaneLeftForTab = (!sidebarRect.IsEmpty && sidebarRect.Width > 100 && sidebarRect.Right < winBounds.Right - 200)
                ? sidebarRect.Right
                : winBounds.Left;
            try
            {
                var tabCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Tab);
                AutomationElementCollection tabs = searchRoot.FindAll(TreeScope.Descendants, tabCond);
                if (tabs != null)
                {
                    for (int i = 0; i < tabs.Count; i++)
                    {
                        Rectangle tr = TryGetRect(tabs[i], winBounds);
                        if (!tr.IsEmpty && tr.Left >= mainPaneLeftForTab - 10)
                        {
                            convTab = tabs[i];
                            break;
                        }
                    }
                }
            }
            catch { }

            Rectangle msgInputRect = Rectangle.Empty;
            try
            {
                var inputCond = new OrCondition(
                    new PropertyCondition(AutomationElement.NameProperty, "Message input"),
                    new PropertyCondition(AutomationElement.NameProperty, "消息输入"));
                msgInput = searchRoot.FindFirst(TreeScope.Descendants, inputCond);
                msgInputRect = TryGetRect(msgInput, winBounds);
            }
            catch { }

            try
            {
                var popCond = new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List),
                    new OrCondition(
                        new PropertyCondition(AutomationElement.NameProperty, "预输入菜单"),
                        new PropertyCondition(AutomationElement.NameProperty, "Typeahead menu")));
                popupMenu = searchRoot.FindFirst(TreeScope.Descendants, popCond);
            }
            catch { }

            var btnCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button);
            AutomationElementCollection buttons = searchRoot.FindAll(TreeScope.Descendants, btnCond);

            if (buttons != null)
            {
                for (int i = 0; i < buttons.Count; i++)
                {
                    AutomationElement el = buttons[i];
                    string name;
                    string aid;
                    System.Windows.Rect uRect;
                    try
                    {
                        name = el.Current.Name ?? "";
                        aid = el.Current.AutomationId ?? "";
                        uRect = el.Current.BoundingRectangle;
                    }
                    catch { continue; }

                    if (uRect.IsEmpty || double.IsInfinity(uRect.X) || uRect.Width < 10 || uRect.Height < 10)
                        continue;

                    Rectangle r = ToRect(uRect);
                    if (!winBounds.IntersectsWith(r)) continue;

                    if (appMenu == null &&
                        (name.Equals("Application Menu", StringComparison.OrdinalIgnoreCase) ||
                         name.Equals("应用程序菜单", StringComparison.OrdinalIgnoreCase) ||
                         (r.Left < winBounds.Left + 160 && r.Top < winBounds.Top + 120 && r.Width < 220 && r.Height < 140 &&
                          (name.IndexOf("Menu", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0))))
                    {
                        appMenu = el;
                        continue;
                    }

                    if (avatar == null &&
                        (aid.Equals("ag-sa-avatar-btn", StringComparison.OrdinalIgnoreCase) ||
                         name.IndexOf("个人用量", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        avatar = el;
                        continue;
                    }

                    if (account == null &&
                        (aid.Equals("ag-sa-trigger", StringComparison.OrdinalIgnoreCase) ||
                         name.IndexOf("当前账号菜单", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         name.IndexOf("Google AI", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        account = el;
                        continue;
                    }

                    if (model == null &&
                        (name.StartsWith("Select model", StringComparison.OrdinalIgnoreCase) ||
                         name.IndexOf("选择模型", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         (!msgInputRect.IsEmpty && r.Top >= msgInputRect.Bottom - 20 && r.Bottom <= msgInputRect.Bottom + 140 && r.Height < 130 &&
                          (name.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("Neon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("Carbon", StringComparison.OrdinalIgnoreCase) >= 0 ||
                           name.IndexOf("Orchestrator", StringComparison.OrdinalIgnoreCase) >= 0))))
                    {
                        model = el;
                        continue;
                    }

                    if (summaryRects != null && summaryRects.Count < 4 &&
                        (name.StartsWith("本轮汇总", StringComparison.OrdinalIgnoreCase) ||
                         name.StartsWith("Turn summary", StringComparison.OrdinalIgnoreCase)) &&
                        name.IndexOf("Gemini", StringComparison.OrdinalIgnoreCase) >= 0 &&
                        r.Top > winBounds.Top + 120 && r.Bottom < winBounds.Bottom - 160)
                    {
                        summaryRects.Add(PadAndClamp(r, 2, 1, 2, 1, winBounds));
                    }
                }
            }

            if (convTab == null && !msgInputRect.IsEmpty)
            {
                int mainLeft = mainPaneLeftForTab;
                int topLimit = winBounds.Top + 110;
                int bottomLimit = msgInputRect.Top - 20;

                try
                {
                    var textCond = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text);
                    AutomationElementCollection texts = searchRoot.FindAll(TreeScope.Descendants, textCond);
                    Rectangle bestRect = Rectangle.Empty;
                    if (texts != null)
                    {
                        for (int i = 0; i < texts.Count; i++)
                        {
                            AutomationElement tel = texts[i];
                            Rectangle tr = TryGetRect(tel, winBounds);
                            if (tr.IsEmpty) continue;
                            if (tr.Left < mainLeft || tr.Top < topLimit || tr.Bottom > bottomLimit) continue;
                            if (tr.Width < 80 || tr.Height < 16) continue;

                            if (homeGreeting == null || tr.Height > bestRect.Height || (tr.Height == bestRect.Height && tr.Top < bestRect.Top))
                            {
                                homeGreeting = tel;
                                bestRect = tr;
                            }
                        }
                    }
                }
                catch { }
            }
        }

        private static Rectangle TryGetRect(AutomationElement el, Rectangle winBounds)
        {
            if (el == null) return Rectangle.Empty;
            try
            {
                System.Windows.Rect ur = el.Current.BoundingRectangle;
                if (ur.IsEmpty || double.IsInfinity(ur.X) || double.IsNaN(ur.X) || ur.Width < 4 || ur.Height < 4)
                    return Rectangle.Empty;
                Rectangle r = ToRect(ur);
                if (!winBounds.IntersectsWith(r)) return Rectangle.Empty;
                return r;
            }
            catch
            {
                return Rectangle.Empty;
            }
        }

        private static Rectangle ToRect(System.Windows.Rect ur)
        {
            return new Rectangle(
                (int)Math.Floor(ur.X),
                (int)Math.Floor(ur.Y),
                (int)Math.Ceiling(ur.Width),
                (int)Math.Ceiling(ur.Height));
        }

        private static Rectangle PadAndClamp(Rectangle r, int padL, int padT, int padR, int padB, Rectangle bounds)
        {
            Rectangle padded = Rectangle.FromLTRB(r.Left - padL, r.Top - padT, r.Right + padR, r.Bottom + padB);
            Rectangle clipped = Rectangle.Intersect(padded, bounds);
            if (clipped.Width < 4 || clipped.Height < 4) return Rectangle.Empty;
            return clipped;
        }

        private static Image LoadAvatarImage(string baseDir, string customPath)
        {
            // 1. Try external user-provided avatar (so users can swap icons without recompiling)
            if (!string.IsNullOrWhiteSpace(customPath))
            {
                string full = Path.IsPathRooted(customPath) ? customPath : Path.Combine(baseDir, customPath);
                if (File.Exists(full))
                {
                    try
                    {
                        byte[] data = File.ReadAllBytes(full);
                        using (var ms = new MemoryStream(data))
                        using (var raw = new Bitmap(ms))
                        {
                            return NormalizeCircularAvatar(raw);
                        }
                    }
                    catch { }
                }
            }

            // 2. Fallback to embedded open-source default icon
            Assembly asm = Assembly.GetExecutingAssembly();
            foreach (string res in asm.GetManifestResourceNames())
            {
                if (res.EndsWith("default_avatar.png", StringComparison.OrdinalIgnoreCase))
                {
                    using (Stream s = asm.GetManifestResourceStream(res))
                    {
                        if (s != null) return Image.FromStream(s);
                    }
                }
            }
            return null;
        }

        private static Bitmap NormalizeCircularAvatar(Bitmap src)
        {
            // Auto-trim solid black/transparent padding around circular screenshots and render clean 256x256 circle
            int minX = src.Width, minY = src.Height, maxX = 0, maxY = 0;
            for (int y = 0; y < src.Height; y++)
            {
                for (int x = 0; x < src.Width; x++)
                {
                    Color c = src.GetPixel(x, y);
                    if (c.A > 20 && (c.R > 15 || c.G > 15 || c.B > 15))
                    {
                        if (x < minX) minX = x;
                        if (y < minY) minY = y;
                        if (x > maxX) maxX = x;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            Rectangle crop;
            if (maxX > minX + 16 && maxY > minY + 16)
            {
                int cw = maxX - minX + 1;
                int ch = maxY - minY + 1;
                int side = Math.Min(cw, ch);
                int cx = minX + (cw - side) / 2;
                int cy = minY + (ch - side) / 2;
                int inset = Math.Min(2, side / 60);
                crop = new Rectangle(cx + inset, cy + inset, Math.Max(8, side - inset * 2), Math.Max(8, side - inset * 2));
            }
            else
            {
                int side = Math.Min(src.Width, src.Height);
                crop = new Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side);
            }

            const int outSize = 256;
            var dst = new Bitmap(outSize, outSize, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(dst))
            using (GraphicsPath path = new GraphicsPath())
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                path.AddEllipse(1, 1, outSize - 2, outSize - 2);
                g.SetClip(path);
                g.DrawImage(src, new Rectangle(0, 0, outSize, outSize), crop, GraphicsUnit.Pixel);
            }
            return dst;
        }

        private static Icon CreateIconFromImage(Image img)
        {
            if (img == null) return SystemIcons.Application;
            using (Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(img, 0, 0, 32, 32);
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private void ExitApp()
        {
            _running = false;
            _uiaWake.Set();
            _syncTimer.Stop();
            _syncTimer.Dispose();

            foreach (IntPtr h in _winEventHooks)
                NativeMethods.UnhookWinEvent(h);
            _winEventHooks.Clear();

            NativeMethods.UnregisterHotKey(_msgWin.Handle, HOTKEY_TOGGLE_ID);
            NativeMethods.UnregisterHotKey(_msgWin.Handle, HOTKEY_REFRESH_ID);
            _msgWin.DestroyHandle();

            HideAllPatches();
            _topLogoPatch.Dispose();
            _accountPatch.Dispose();
            _modelPatch.Dispose();
            _homeHeroPatch.Dispose();
            _taskbarPatch.Dispose();
            foreach (var p in _summaryPatches) p.Dispose();

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            if (_trayIconHandle != null) _trayIconHandle.Dispose();
            if (_avatarImg != null) _avatarImg.Dispose();
            ExitThread();
        }

        private sealed class HiddenMessageWindow : NativeWindow
        {
            private readonly Action<int> _onHotkey;
            public HiddenMessageWindow(Action<int> onHotkey)
            {
                _onHotkey = onHotkey;
                CreateHandle(new CreateParams());
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == NativeMethods.WM_HOTKEY && _onHotkey != null)
                {
                    _onHotkey(m.WParam.ToInt32());
                }
                base.WndProc(ref m);
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            NativeMethods.SetProcessDpiAwarenessContext(NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

            bool createdNew;
            using (var mutex = new Mutex(true, "Global\\AntigravityCamo_SingleInstance", out createdNew))
            {
                if (!createdNew) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new CamoController());
            }
        }
    }
}
