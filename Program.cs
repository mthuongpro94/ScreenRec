// ScreenRec v5.3 - Flat Dark Mode + Setup Dialog + Multi-language (EN / VI / ZH) + Tray status icons
// Written in C# 5 so it compiles with the csc.exe that ships with Windows (.NET 4.0+).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        try { SetProcessDPIAware(); } catch { }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        bool created;
        using (Mutex single = new Mutex(true, "Local\\ScreenRec_Timmy_SingleInstance", out created))
        {
            if (!created)
            {
                MessageBox.Show(Lang.T("running"), "ScreenRec");
                return;
            }
            Application.Run(new MainForm());
        }
    }
}

// ============================================================
// Dark Mode Theme & Localization (EN / VI / ZH)
// ============================================================
static class Theme
{
    public static readonly Color Bg = Color.FromArgb(24, 24, 28);
    public static readonly Color Card = Color.FromArgb(34, 34, 40);
    public static readonly Color Input = Color.FromArgb(46, 46, 54);
    public static readonly Color Btn = Color.FromArgb(52, 52, 62);
    public static readonly Color BtnHover = Color.FromArgb(66, 66, 78);
    public static readonly Color Border = Color.FromArgb(64, 64, 76);
    public static readonly Color Text = Color.FromArgb(240, 240, 245);
    public static readonly Color Muted = Color.FromArgb(155, 155, 170);
    public static readonly Color Red = Color.FromArgb(220, 53, 69);
    public static readonly Color RedHover = Color.FromArgb(235, 70, 85);
    public static readonly Color Orange = Color.FromArgb(217, 119, 6);
    public static readonly Color Green = Color.FromArgb(52, 211, 153);
    public static readonly Color Blue = Color.FromArgb(59, 130, 246);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    public static void ApplyDarkTitleBar(Form f)
    {
        try
        {
            int val = 1;
            if (DwmSetWindowAttribute(f.Handle, 20, ref val, sizeof(int)) != 0)
                DwmSetWindowAttribute(f.Handle, 19, ref val, sizeof(int));
        }
        catch { }
    }

    public static void StyleButton(Button b, Color bg, Color hover, Color fg)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = hover;
        b.BackColor = bg;
        b.ForeColor = fg;
        b.Cursor = Cursors.Hand;
    }

    public static void StyleInput(Control c)
    {
        c.BackColor = Input;
        c.ForeColor = Text;
    }
}

// ============================================================
// Icons drawn in code: app icon + tray status icons
// state: 0 = idle, 1 = recording, 2 = paused
// ============================================================
static class AppIcons
{
    static Icon appIcon;

    // Window / taskbar icon (cached, created once).
    public static Icon App()
    {
        if (appIcon == null) appIcon = Make(Math.Max(32, SystemInformation.IconSize.Width), 0);
        return appIcon;
    }

    static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        float d = rad * 2f;
        GraphicsPath p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // The returned icon owns a GDI handle that lives as long as the process
    // (only a handful of icons are ever created, so this is intentional).
    public static Icon Make(int size, int state)
    {
        using (Bitmap bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float s = size;
                float pad = s * 0.04f;
                RectangleF r = new RectangleF(pad, pad, s - pad * 2f, s - pad * 2f);
                Color bg = state == 1 ? Theme.Red : (state == 2 ? Theme.Orange : Color.FromArgb(34, 34, 40));
                using (GraphicsPath p = RoundRect(r, s * 0.22f))
                using (SolidBrush b = new SolidBrush(bg))
                    g.FillPath(b, p);

                float c = s / 2f;
                if (state == 0)
                {
                    // white ring + red record dot
                    float rr = s * 0.31f;
                    using (Pen pen = new Pen(Color.FromArgb(240, 240, 245), Math.Max(1.5f, s * 0.085f)))
                        g.DrawEllipse(pen, c - rr, c - rr, rr * 2f, rr * 2f);
                    float dr = s * 0.15f;
                    using (SolidBrush b = new SolidBrush(Theme.Red))
                        g.FillEllipse(b, c - dr, c - dr, dr * 2f, dr * 2f);
                }
                else if (state == 1)
                {
                    // recording: red tile with a solid white dot
                    float dr = s * 0.23f;
                    g.FillEllipse(Brushes.White, c - dr, c - dr, dr * 2f, dr * 2f);
                }
                else
                {
                    // paused: orange tile with two white bars
                    float bw = Math.Max(2f, s * 0.13f), bh = s * 0.44f, gap = s * 0.12f;
                    g.FillRectangle(Brushes.White, c - gap / 2f - bw, c - bh / 2f, bw, bh);
                    g.FillRectangle(Brushes.White, c + gap / 2f, c - bh / 2f, bw, bh);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }
}

static class Lang
{
    public static string Code = "vi"; // "en", "vi", "zh"

    static readonly Dictionary<string, string[]> Dict = new Dictionary<string, string[]>()
    {
        // Key -> { EN, VI, ZH }
        { "title",      new string[] { "Screen Recorder - by Timmy", "Quay Màn Hình - by Timmy", "屏幕录像 - by Timmy" } },
        { "setup",      new string[] { "Setup", "Cài đặt", "设置" } },
        { "setupTitle", new string[] { "Recording Setup", "Cài đặt ghi hình", "录制设置" } },
        { "area",       new string[] { "CAPTURE AREA", "VÙNG QUAY", "录制区域" } },
        { "screen",     new string[] { "Screen:", "Màn hình:", "屏幕:" } },
        { "region",     new string[] { "Region:", "Vùng chọn:", "区域:" } },
        { "select",     new string[] { "Select...", "Chọn vùng...", "选择区域..." } },
        { "noRegion",   new string[] { "No region selected", "Chưa chọn vùng", "未选择区域" } },
        { "saveTo",     new string[] { "SAVE FOLDER", "THƯ MỤC LƯU", "保存目录" } },
        { "open",       new string[] { "Open", "Mở", "打开" } },
        { "playLast",   new string[] { "Play last", "Xem lại", "播放最近" } },
        { "showFolder", new string[] { "Show in folder", "Mở thư mục", "打开位置" } },
        { "start",      new string[] { "START", "BẮT ĐẦU", "开始录制" } },
        { "stop",       new string[] { "STOP", "DỪNG", "停止录制" } },
        { "pause",      new string[] { "PAUSE", "TẠM DỪNG", "暂停" } },
        { "resume",     new string[] { "RESUME", "TIẾP TỤC", "继续" } },
        { "ready",      new string[] { "Ready.", "Sẵn sàng.", "就绪。" } },
        { "paused",     new string[] { "PAUSED", "TẠM DỪNG", "已暂停" } },
        { "saved",      new string[] { "Saved: ", "Đã lưu: ", "已保存: " } },
        { "stopped",    new string[] { "Stopped.", "Đã dừng.", "已停止。" } },
        { "trayStart",  new string[] { "Start Recording", "Bắt đầu quay", "开始录制" } },
        { "trayStop",   new string[] { "Stop Recording", "Dừng quay", "停止录制" } },
        { "trayShow",   new string[] { "Show Window", "Hiện cửa sổ", "显示窗口" } },
        { "trayExit",   new string[] { "Exit", "Thoát", "退出" } },
        { "ballTitle",  new string[] { "Recording saved", "Đã lưu video", "录像已保存" } },
        { "ballClick",  new string[] { "Click to show in folder.", "Bấm để mở thư mục chứa file.", "点击打开所在文件夹。" } },
        { "regHint",    new string[] { "Drag to select area. Esc / Right-click to cancel. (min 64 x 64)",
                                       "Kéo chuột để chọn vùng quay. Esc / Chuột phải để hủy. (tối thiểu 64 x 64)",
                                       "拖动鼠标选择区域。按 Esc 或右键取消。(最小 64 x 64)" } },
        { "grpVideo",   new string[] { "VIDEO & QUALITY", "VIDEO & CHẤT LƯỢNG", "视频与画质" } },
        { "fps",        new string[] { "FPS:", "FPS:", "帧率:" } },
        { "quality",    new string[] { "Quality (30-100):", "Chất lượng (30-100):", "画质 (30-100):" } },
        { "gpu",        new string[] { "Prefer hardware (GPU) encoder", "Ưu tiên mã hóa phần cứng (GPU)", "优先使用硬件 (GPU) 编码" } },
        { "grpOpts",    new string[] { "RECORDING OPTIONS", "TÙY CHỌN GHI HÌNH", "录制选项" } },
        { "cursor",     new string[] { "Record mouse cursor", "Ghi con trỏ chuột", "录制鼠标指针" } },
        { "click",      new string[] { "Highlight mouse clicks", "Hiệu ứng click chuột", "高亮鼠标点击" } },
        { "countdown",  new string[] { "Countdown 3-2-1", "Đếm ngược 3-2-1", "倒计时 3-2-1" } },
        { "border",     new string[] { "Show recording border", "Hiện khung viền quay", "显示录制边框" } },
        { "grpAudio",   new string[] { "AUDIO", "ÂM THANH", "音频" } },
        { "sysAudio",   new string[] { "Record system audio", "Ghi âm thanh hệ thống", "录制系统声音" } },
        { "mic",        new string[] { "Record microphone", "Ghi âm microphone", "录制麦克风" } },
        { "grpHk",      new string[] { "HOTKEYS", "PHÍM TẮT", "快捷键" } },
        { "hkRec",      new string[] { "Rec / Stop:", "Quay / Dừng:", "开始 / 停止:" } },
        { "hkPause",    new string[] { "Pause / Resume:", "Tạm dừng:", "暂停 / 继续:" } },
        { "saveBtn",    new string[] { "Save", "Lưu lại", "保存" } },
        { "cancelBtn",  new string[] { "Cancel", "Hủy", "取消" } },
        { "monitor",    new string[] { "Monitor ", "Màn hình ", "显示器 " } },
        { "primary",    new string[] { " [Primary]", " [Chính]", " [主屏]" } },
        { "noFile",     new string[] { "The last recording no longer exists.", "File quay gần nhất không còn tồn tại.", "最近的录像文件不存在。" } },
        { "hkUsed",     new string[] { " is used by another app", " đang bị app khác chiếm", " 已被其他程序占用" } },
        { "hkSame",     new string[] { "Pause key must differ from Rec key", "Phím Pause phải khác phím Rec", "暂停键不能与录制键相同" } },
        { "errStart",   new string[] { "Could not start: ", "Không thể bắt đầu quay: ", "无法开始录制: " } },
        { "errPrefix",  new string[] { "Error: ", "Lỗi: ", "错误: " } },
        { "errSmall",   new string[] { "Capture area is too small (minimum 64 x 64).", "Vùng quay quá nhỏ (tối thiểu 64 x 64).", "录制区域太小(最小 64 x 64)。" } },
        { "saving",     new string[] { "Saving video...", "Đang lưu video...", "正在保存视频..." } },
        { "running",    new string[] { "ScreenRec is already running.", "ScreenRec đang chạy rồi.", "ScreenRec 已在运行。" } }
    };

    public static string T(string key)
    {
        string[] arr;
        if (!Dict.TryGetValue(key, out arr)) return key;
        int idx = (Code == "vi") ? 1 : (Code == "zh" ? 2 : 0);
        return arr[idx];
    }
}

// ============================================================
// Media Foundation interop
// ============================================================
[ComImport, Guid("2CD2D921-C447-44A7-A13C-4ADABFC247E3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFAttributes
{
    void p01(); void p02(); void p03(); void p04(); void p05(); void p06();
    void p07(); void p08(); void p09(); void p10(); void p11(); void p12();
    void p13(); void p14(); void p15(); void p16(); void p17(); void p18();
    void SetUINT32([In] ref Guid guidKey, int value);
    void SetUINT64([In] ref Guid guidKey, long value);
    void p21();
    void SetGUID([In] ref Guid guidKey, [In] ref Guid value);
    void p23(); void p24(); void p25(); void p26(); void p27(); void p28(); void p29(); void p30();
}

[ComImport, Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaType
{
    void p01(); void p02(); void p03(); void p04(); void p05(); void p06();
    void p07(); void p08(); void p09(); void p10(); void p11(); void p12();
    void p13(); void p14(); void p15(); void p16(); void p17(); void p18();
    void SetUINT32([In] ref Guid guidKey, int value);
    void SetUINT64([In] ref Guid guidKey, long value);
    void p21();
    void SetGUID([In] ref Guid guidKey, [In] ref Guid value);
    void p23(); void p24(); void p25(); void p26(); void p27(); void p28(); void p29(); void p30();
}

[ComImport, Guid("045FA593-8799-42B8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaBuffer
{
    void Lock(out IntPtr buffer, out int maxLength, out int currentLength);
    void Unlock();
    void GetCurrentLength(out int length);
    void SetCurrentLength(int length);
    void GetMaxLength(out int length);
}

[ComImport, Guid("C40A00F2-B93A-4D80-AE8C-5A1C634F58E4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFSample
{
    void p01(); void p02(); void p03(); void p04(); void p05(); void p06();
    void p07(); void p08(); void p09(); void p10(); void p11(); void p12();
    void p13(); void p14(); void p15(); void p16(); void p17(); void p18();
    void p19(); void p20(); void p21(); void p22(); void p23(); void p24();
    void p25(); void p26(); void p27(); void p28(); void p29(); void p30();
    void GetSampleFlags(out int flags);
    void SetSampleFlags(int flags);
    void GetSampleTime(out long time);
    void SetSampleTime(long time);
    void GetSampleDuration(out long duration);
    void SetSampleDuration(long duration);
    void GetBufferCount(out int count);
    void GetBufferByIndex(int index, out IMFMediaBuffer buffer);
    void ConvertToContiguousBuffer(out IMFMediaBuffer buffer);
    void AddBuffer(IMFMediaBuffer buffer);
    void RemoveBufferByIndex(int index);
    void RemoveAllBuffers();
    void GetTotalLength(out int length);
    void CopyToBuffer(IMFMediaBuffer buffer);
}

[ComImport, Guid("3137F1CD-FE5E-4805-A5D8-FB477448CB3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFSinkWriter
{
    void AddStream(IMFMediaType targetMediaType, out int streamIndex);
    void SetInputMediaType(int streamIndex, IMFMediaType inputMediaType, IMFAttributes encodingParameters);
    void BeginWriting();
    void WriteSample(int streamIndex, IMFSample sample);
    void SendStreamTick(int streamIndex, long timestamp);
    void PlaceMarker(int streamIndex, IntPtr context);
    void NotifyEndOfSegment(int streamIndex);
    void Flush(int streamIndex);
    void DoFinalize();
    void GetServiceForStream(int streamIndex, ref Guid service, ref Guid riid, out IntPtr obj);
    void GetStatistics(int streamIndex, IntPtr stats);
}

static class MF
{
    [DllImport("mfplat.dll")]
    public static extern int MFStartup(int version, int flags);
    [DllImport("mfplat.dll")]
    public static extern int MFShutdown();
    [DllImport("mfplat.dll", PreserveSig = false)]
    public static extern void MFCreateAttributes(out IMFAttributes attributes, int initialSize);
    [DllImport("mfplat.dll", PreserveSig = false)]
    public static extern void MFCreateMediaType(out IMFMediaType type);
    [DllImport("mfplat.dll", PreserveSig = false)]
    public static extern void MFCreateMemoryBuffer(int cbMaxLength, out IMFMediaBuffer buffer);
    [DllImport("mfplat.dll", PreserveSig = false)]
    public static extern void MFCreateSample(out IMFSample sample);
    [DllImport("mfreadwrite.dll", PreserveSig = false, CharSet = CharSet.Unicode)]
    public static extern void MFCreateSinkWriterFromURL(string url, IntPtr byteStream, IMFAttributes attributes, out IMFSinkWriter writer);

    public const int MF_VERSION = 0x00020070;

    public static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    public static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    public static readonly Guid MF_MT_AVG_BITRATE = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    public static readonly Guid MF_MT_INTERLACE_MODE = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    public static readonly Guid MF_MT_FRAME_SIZE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
    public static readonly Guid MF_MT_FRAME_RATE = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    public static readonly Guid MF_MT_PIXEL_ASPECT_RATIO = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    public static readonly Guid MF_MT_MPEG2_PROFILE = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036");

    public static readonly Guid MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");
    public static readonly Guid CODECAPI_AVEncCommonRateControlMode = new Guid("1c0608e9-370c-4710-8a58-cb6181c42423");
    public static readonly Guid CODECAPI_AVEncCommonQuality = new Guid("fcbf57a3-7ea5-4b0c-9644-69b40c39c391");

    public static readonly Guid MFMediaType_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
    public static readonly Guid MFVideoFormat_H264 = new Guid("34363248-0000-0010-8000-00AA00389B71");
    public static readonly Guid MFVideoFormat_RGB32 = new Guid("00000016-0000-0010-8000-00AA00389B71");

    public static readonly Guid MFMediaType_Audio = new Guid("73647561-0000-0010-8000-00AA00389B71");
    public static readonly Guid MFAudioFormat_AAC = new Guid("00001610-0000-0010-8000-00AA00389B71");
    public static readonly Guid MFAudioFormat_PCM = new Guid("00000001-0000-0010-8000-00AA00389B71");
    public static readonly Guid MF_MT_AUDIO_NUM_CHANNELS = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    public static readonly Guid MF_MT_AUDIO_SAMPLES_PER_SECOND = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    public static readonly Guid MF_MT_AUDIO_AVG_BYTES_PER_SECOND = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    public static readonly Guid MF_MT_AUDIO_BLOCK_ALIGNMENT = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");
    public static readonly Guid MF_MT_AUDIO_BITS_PER_SAMPLE = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    public static readonly Guid MF_MT_AAC_PAYLOAD_TYPE = new Guid("bfbabe79-7434-4d1c-94f0-72a3b9e17188");
    public static readonly Guid MF_MT_AAC_AUDIO_PROFILE_LEVEL_INDICATION = new Guid("7632f0e6-9538-4d61-acda-ea29c8c14456");

    public static IMFMediaType NewVideoType(Guid subtype, int w, int h, int fps, int bitrate, bool isOutput)
    {
        IMFMediaType t;
        MFCreateMediaType(out t);
        Guid k = MF_MT_MAJOR_TYPE; Guid v = MFMediaType_Video;
        t.SetGUID(ref k, ref v);
        k = MF_MT_SUBTYPE; v = subtype;
        t.SetGUID(ref k, ref v);
        if (isOutput)
        {
            k = MF_MT_AVG_BITRATE; t.SetUINT32(ref k, bitrate);
            k = MF_MT_MPEG2_PROFILE; t.SetUINT32(ref k, 77);
        }
        k = MF_MT_INTERLACE_MODE; t.SetUINT32(ref k, 2);
        k = MF_MT_FRAME_SIZE; t.SetUINT64(ref k, ((long)w << 32) | (uint)h);
        k = MF_MT_FRAME_RATE; t.SetUINT64(ref k, ((long)fps << 32) | 1u);
        k = MF_MT_PIXEL_ASPECT_RATIO; t.SetUINT64(ref k, (1L << 32) | 1u);
        return t;
    }

    public static IMFMediaType NewAudioType(Guid subtype, int rate, int channels, int bits, int avgBytes, bool aac)
    {
        IMFMediaType t;
        MFCreateMediaType(out t);
        Guid k = MF_MT_MAJOR_TYPE; Guid v = MFMediaType_Audio;
        t.SetGUID(ref k, ref v);
        k = MF_MT_SUBTYPE; v = subtype;
        t.SetGUID(ref k, ref v);
        k = MF_MT_AUDIO_BITS_PER_SAMPLE; t.SetUINT32(ref k, bits);
        k = MF_MT_AUDIO_SAMPLES_PER_SECOND; t.SetUINT32(ref k, rate);
        k = MF_MT_AUDIO_NUM_CHANNELS; t.SetUINT32(ref k, channels);
        k = MF_MT_AUDIO_AVG_BYTES_PER_SECOND; t.SetUINT32(ref k, avgBytes);
        k = MF_MT_AUDIO_BLOCK_ALIGNMENT; t.SetUINT32(ref k, aac ? 1 : channels * bits / 8);
        if (aac)
        {
            k = MF_MT_AAC_PAYLOAD_TYPE; t.SetUINT32(ref k, 0);
            k = MF_MT_AAC_AUDIO_PROFILE_LEVEL_INDICATION; t.SetUINT32(ref k, 0x29);
        }
        return t;
    }

    static void Rel(object o)
    {
        if (o != null) { try { Marshal.ReleaseComObject(o); } catch { } }
    }

    public static IMFSinkWriter OpenWriter(string path, int w, int h, int fps, int quality,
        int cbrKbps, bool hw, bool qvbr, int audioRate, out int stream, out int audioStream)
    {
        stream = 0;
        audioStream = -1;
        IMFAttributes wa = null, ep = null;
        IMFSinkWriter wr = null;
        IMFMediaType outType = null, inType = null, ao = null, ai = null;
        try
        {
            if (hw)
            {
                MFCreateAttributes(out wa, 1);
                Guid k = MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS;
                wa.SetUINT32(ref k, 1);
            }
            MFCreateSinkWriterFromURL(path, IntPtr.Zero, wa, out wr);

            outType = NewVideoType(MFVideoFormat_H264, w, h, fps, cbrKbps * 1000, true);
            wr.AddStream(outType, out stream);

            inType = NewVideoType(MFVideoFormat_RGB32, w, h, fps, 0, false);
            if (qvbr)
            {
                MFCreateAttributes(out ep, 2);
                Guid k1 = CODECAPI_AVEncCommonRateControlMode;
                ep.SetUINT32(ref k1, 3);
                Guid k2 = CODECAPI_AVEncCommonQuality;
                ep.SetUINT32(ref k2, quality);
            }
            wr.SetInputMediaType(stream, inType, ep);

            if (audioRate > 0)
            {
                int outRate = (audioRate == 44100 || audioRate == 48000) ? audioRate : 48000;
                ao = NewAudioType(MFAudioFormat_AAC, outRate, 2, 16, 16000, true);
                wr.AddStream(ao, out audioStream);
                ai = NewAudioType(MFAudioFormat_PCM, audioRate, 2, 16, audioRate * 4, false);
                wr.SetInputMediaType(audioStream, ai, null);
            }

            wr.BeginWriting();
            return wr;
        }
        catch
        {
            Rel(wr);
            throw;
        }
        finally
        {
            Rel(wa); Rel(ep); Rel(outType); Rel(inType); Rel(ao); Rel(ai);
        }
    }
}

// ============================================================
// WASAPI interop
// ============================================================
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumeratorComObject { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
    void GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    void RegisterEndpointNotificationCallback(IntPtr client);
    void UnregisterEndpointNotificationCallback(IntPtr client);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    void Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    void OpenPropertyStore(int access, out IntPtr properties);
    void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    void GetState(out int state);
}

[ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient
{
    void Initialize(int shareMode, int streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, IntPtr audioSessionGuid);
    void GetBufferSize(out uint bufferFrameCount);
    void GetStreamLatency(out long latency);
    void GetCurrentPadding(out uint padding);
    void IsFormatSupported(int shareMode, IntPtr pFormat, out IntPtr closestMatch);
    void GetMixFormat(out IntPtr deviceFormat);
    void GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
    void Start();
    void Stop();
    void Reset();
    void SetEventHandle(IntPtr eventHandle);
    void GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
}

[ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioCaptureClient
{
    void GetBuffer(out IntPtr data, out int numFramesToRead, out int flags, out long devicePosition, out long qpcPosition);
    void ReleaseBuffer(int numFramesRead);
    void GetNextPacketSize(out int numFramesInNextPacket);
}

class ByteQueue
{
    byte[] buf = new byte[1 << 18];
    int head, count;
    public int Count { get { return count; } }

    void Ensure(int extra)
    {
        if (head + count + extra <= buf.Length) return;
        if (count + extra > buf.Length)
        {
            byte[] nb = new byte[Math.Max(buf.Length * 2, count + extra)];
            Buffer.BlockCopy(buf, head, nb, 0, count);
            buf = nb;
        }
        else if (count > 0) Buffer.BlockCopy(buf, head, buf, 0, count);
        head = 0;
    }

    public void Write(byte[] src, int off, int len)
    {
        Ensure(len);
        Buffer.BlockCopy(src, off, buf, head + count, len);
        count += len;
    }

    public void PrependZeros(int len)
    {
        byte[] nb = new byte[Math.Max(1 << 18, count + len + (1 << 16))];
        if (count > 0) Buffer.BlockCopy(buf, head, nb, len, count);
        buf = nb; head = 0; count += len;
    }

    public void Read(byte[] dst, int off, int len)
    {
        Buffer.BlockCopy(buf, head, dst, off, len);
        head += len; count -= len;
        if (count == 0) head = 0;
    }

    public void Drop(int len)
    {
        if (len > count) len = count;
        head += len; count -= len;
        if (count == 0) head = 0;
    }

    public void Clear() { head = 0; count = 0; }
}

class AudioSource : IDisposable
{
    static readonly Guid IID_IAudioClient = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
    static readonly Guid IID_IAudioCaptureClient = new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");

    IAudioClient client;
    IAudioCaptureClient cap;
    bool started;
    bool convert;
    int srcCh, srcBits, srcBlock;
    bool srcFloat;
    public int Rate;
    public bool Loopback;

    static IAudioClient NewClient(bool loopback)
    {
        IMMDeviceEnumerator en = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
        IMMDevice dev = null;
        try
        {
            en.GetDefaultAudioEndpoint(loopback ? 0 : 1, 0, out dev);
            Guid iid = IID_IAudioClient;
            object o;
            dev.Activate(ref iid, 23, IntPtr.Zero, out o);
            return (IAudioClient)o;
        }
        finally
        {
            if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
            try { Marshal.ReleaseComObject(en); } catch { }
        }
    }

    public static AudioSource Open(bool loopback)
    {
        AudioSource s = new AudioSource();
        s.Loopback = loopback;
        int loopFlag = loopback ? 0x00020000 : 0;

        IAudioClient c = NewClient(loopback);
        IntPtr fmt = Marshal.AllocHGlobal(18);
        try
        {
            Marshal.WriteInt16(fmt, 0, 1);
            Marshal.WriteInt16(fmt, 2, 2);
            Marshal.WriteInt32(fmt, 4, 48000);
            Marshal.WriteInt32(fmt, 8, 192000);
            Marshal.WriteInt16(fmt, 12, 4);
            Marshal.WriteInt16(fmt, 14, 16);
            Marshal.WriteInt16(fmt, 16, 0);
            c.Initialize(0, loopFlag | unchecked((int)0x80000000) | 0x08000000, 2000000L, 0L, fmt, IntPtr.Zero);
            s.client = c; s.Rate = 48000; s.convert = false;
        }
        catch
        {
            try { Marshal.ReleaseComObject(c); } catch { }
            s.client = null;
        }
        finally { Marshal.FreeHGlobal(fmt); }

        if (s.client == null)
        {
            c = NewClient(loopback);
            IntPtr mf = IntPtr.Zero;
            try
            {
                c.GetMixFormat(out mf);
                short tag = Marshal.ReadInt16(mf, 0);
                s.srcCh = Marshal.ReadInt16(mf, 2);
                s.Rate = Marshal.ReadInt32(mf, 4);
                s.srcBlock = Marshal.ReadInt16(mf, 12);
                s.srcBits = Marshal.ReadInt16(mf, 14);
                s.srcFloat = (tag == 3);
                if (tag == unchecked((short)0xFFFE)) s.srcFloat = (Marshal.ReadInt32(mf, 24) == 3);
                c.Initialize(0, loopFlag, 2000000L, 0L, mf, IntPtr.Zero);
                s.client = c; s.convert = true;
            }
            finally { if (mf != IntPtr.Zero) Marshal.FreeCoTaskMem(mf); }
        }

        object o;
        Guid g = IID_IAudioCaptureClient;
        s.client.GetService(ref g, out o);
        s.cap = (IAudioCaptureClient)o;
        return s;
    }

    public void Start()
    {
        if (started) return;
        client.Start();
        started = true;
    }

    byte[] ConvertPacket(IntPtr data, int frames)
    {
        byte[] src = new byte[frames * srcBlock];
        Marshal.Copy(data, src, 0, src.Length);
        byte[] o = new byte[frames * 4];
        int bp = srcBits / 8;
        for (int f = 0; f < frames; f++)
        {
            for (int c = 0; c < 2; c++)
            {
                int ch = (c < srcCh) ? c : 0;
                int off = f * srcBlock + ch * bp;
                short v;
                if (srcFloat && bp == 4)
                {
                    float x = BitConverter.ToSingle(src, off);
                    if (x > 1f) x = 1f; else if (x < -1f) x = -1f;
                    v = (short)(x * 32767f);
                }
                else if (bp == 2) v = BitConverter.ToInt16(src, off);
                else if (bp == 3) v = (short)(src[off + 1] | (src[off + 2] << 8));
                else if (bp == 4) v = (short)(BitConverter.ToInt32(src, off) >> 16);
                else v = 0;
                o[f * 4 + c * 2] = (byte)(v & 0xFF);
                o[f * 4 + c * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }
        }
        return o;
    }

    public int Read(ByteQueue dst)
    {
        int total = 0, n;
        cap.GetNextPacketSize(out n);
        while (n > 0)
        {
            IntPtr data; int frames, flags; long dp, qp;
            cap.GetBuffer(out data, out frames, out flags, out dp, out qp);
            byte[] ob;
            if ((flags & 2) != 0) ob = new byte[frames * 4];
            else if (!convert)
            {
                ob = new byte[frames * 4];
                Marshal.Copy(data, ob, 0, ob.Length);
            }
            else ob = ConvertPacket(data, frames);
            cap.ReleaseBuffer(frames);
            dst.Write(ob, 0, ob.Length);
            total += frames;
            cap.GetNextPacketSize(out n);
        }
        return total;
    }

    public void Dispose()
    {
        try { if (started) client.Stop(); } catch { }
        started = false;
        try { if (cap != null) Marshal.ReleaseComObject(cap); } catch { }
        try { if (client != null) Marshal.ReleaseComObject(client); } catch { }
        cap = null; client = null;
    }
}

// ============================================================
// Simple Portable INI Config & Settings Model
// ============================================================
class AppSettings
{
    public int Fps = 25;
    public int Quality = 75;
    public bool Cursor = true;
    public bool HighlightClicks = true;
    public bool Countdown = true;
    public bool ShowBorder = true;
    public bool PreferGpu = true;
    public bool SysAudio = false;
    public bool Mic = false;
    public int HotkeyRec = 8;   // F9
    public int HotkeyPause = 9; // F10
    public string LangCode = "vi";
    public string SaveDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
    public string LastFile = "";
    public int Monitor = 0;
    public Rectangle Region = Rectangle.Empty;
}

static class Config
{
    static string iniPath;
    static string IniPath
    {
        get { if (iniPath == null) iniPath = ResolveIni(); return iniPath; }
    }

    static string ResolveIni()
    {
        string dir = AppDomain.CurrentDomain.BaseDirectory;
        string local = Path.Combine(dir, "ScreenRec.ini");
        try
        {
            string probe = Path.Combine(dir, "~screenrec_probe.tmp");
            File.WriteAllText(probe, "x");
            File.Delete(probe);
            return local;
        }
        catch { }
        string app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ScreenRec");
        try { Directory.CreateDirectory(app); } catch { }
        return Path.Combine(app, "ScreenRec.ini");
    }

    public static Dictionary<string, string> Load()
    {
        Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(IniPath)) return map;
            string[] lines = File.ReadAllLines(IniPath);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq > 0) map[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
        }
        catch { }
        return map;
    }

    public static void Save(Dictionary<string, string> map)
    {
        try
        {
            List<string> lines = new List<string>();
            foreach (KeyValuePair<string, string> kv in map)
                lines.Add(kv.Key + "=" + kv.Value);
            string tmp = IniPath + ".tmp";
            File.WriteAllLines(tmp, lines.ToArray());
            if (File.Exists(IniPath)) File.Replace(tmp, IniPath, null);
            else File.Move(tmp, IniPath);
        }
        catch { }
    }

    public static int GetInt(Dictionary<string, string> m, string k, int def)
    {
        string v; int n;
        return (m.TryGetValue(k, out v) && int.TryParse(v, out n)) ? n : def;
    }

    public static bool GetBool(Dictionary<string, string> m, string k, bool def)
    {
        string v; bool b;
        return (m.TryGetValue(k, out v) && bool.TryParse(v, out b)) ? b : def;
    }

    public static string GetStr(Dictionary<string, string> m, string k, string def)
    {
        string v;
        return (m.TryGetValue(k, out v) && v.Length > 0) ? v : def;
    }
}

// ============================================================
// Recorder (Video + Audio)
// ============================================================
class Recorder
{
    Thread th;
    volatile bool stop;
    volatile bool paused;
    volatile bool audioStop;
    public Exception Error;
    public string OutPath;
    public volatile string Mode = "";
    Stopwatch recClock = new Stopwatch();

    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hWnd);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    [DllImport("gdi32.dll")]
    static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int w, int h,
        IntPtr hdcSrc, int xSrc, int ySrc, int rop);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER pbmi, uint usage,
        out IntPtr bits, IntPtr section, uint offset);
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CURSORINFO pci);
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO piconinfo);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")]
    static extern bool DrawIconEx(IntPtr hdc, int x, int y, IntPtr hIcon, int cx, int cy,
        int step, IntPtr brush, int flags);
    [DllImport("kernel32.dll", EntryPoint = "RtlMoveMemory")]
    static extern void CopyMemory(IntPtr dst, IntPtr src, UIntPtr len);
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] static extern int memcmp(IntPtr a, IntPtr b, UIntPtr n);
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);

    [StructLayout(LayoutKind.Sequential)]
    struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight;
        public short biPlanes, biBitCount;
        public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int x, y; }
    [StructLayout(LayoutKind.Sequential)]
    struct CURSORINFO { public int cbSize, flags; public IntPtr hCursor; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)]
    struct ICONINFO
    {
        [MarshalAs(UnmanagedType.Bool)] public bool fIcon;
        public int xHotspot, yHotspot;
        public IntPtr hbmMask, hbmColor;
    }

    public bool IsPaused { get { return paused; } }
    public void SetPaused(bool p) { paused = p; }

    public void Start(string path, int fps, int quality, Rectangle area, bool drawCursor,
        bool highlightClicks, bool preferGpu, bool sysAudio, bool mic)
    {
        OutPath = path; stop = false; paused = false; Error = null; Mode = "";
        th = new Thread(delegate() { Loop(path, fps, quality, area, drawCursor, highlightClicks, preferGpu, sysAudio, mic); });
        th.IsBackground = true;
        th.Priority = ThreadPriority.AboveNormal;
        th.Start();
    }

    public void Stop()
    {
        stop = true;
        paused = false;
        if (th != null) th.Join();
    }

    static void Check(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

    const int MAX_QUEUE = 3;
    const int VK_LBUTTON = 0x01;
    const int VK_RBUTTON = 0x02;
    const long CLICK_FADE = 3500000L;

    void AudioLoop(List<AudioSource> srcs, int rate, Queue<IMFSample> qa, object qlock, Stopwatch clk)
    {
        int n = srcs.Count;
        ByteQueue[] bufs = new ByteQueue[n];
        bool[] starved = new bool[n];
        bool[] loops = new bool[n];
        int[] retryAt = new int[n];
        for (int i = 0; i < n; i++) { bufs[i] = new ByteQueue(); loops[i] = srcs[i].Loopback; }

        int lag = rate / 10;
        int minChunk = rate / 50;
        long framesWritten = 0;

        while (!audioStop)
        {
            Thread.Sleep(10);
            for (int i = 0; i < n; i++)
            {
                AudioSource s = srcs[i];
                if (s == null)
                {
                    // Device lost (unplugged / default device changed): try to reopen once per second.
                    if (unchecked(Environment.TickCount - retryAt[i]) < 0) continue;
                    retryAt[i] = Environment.TickCount + 1000;
                    try
                    {
                        AudioSource ns = AudioSource.Open(loops[i]);
                        if (ns.Rate == rate) { ns.Start(); srcs[i] = ns; starved[i] = true; }
                        else ns.Dispose();
                    }
                    catch { }
                    continue;
                }

                int got = 0;
                try { got = s.Read(bufs[i]); }
                catch
                {
                    s.Dispose();
                    srcs[i] = null;
                    bufs[i].Clear();
                    starved[i] = true;
                    retryAt[i] = Environment.TickCount + 300;
                    continue;
                }
                if (got > 0 && starved[i])
                {
                    bufs[i].PrependZeros(lag * 4);
                    starved[i] = false;
                }
            }
            if (paused)
            {
                for (int i = 0; i < n; i++) { bufs[i].Clear(); starved[i] = true; }
                continue;
            }
            long elapsed = (long)(clk.ElapsedTicks * (double)rate / Stopwatch.Frequency);
            long owed = elapsed - lag - framesWritten;
            if (owed < minChunk) continue;

            framesWritten += EmitAudio(n, bufs, starved, (int)Math.Min(owed, (long)rate), rate, framesWritten, qa, qlock);

            for (int i = 0; i < n; i++)
                if (bufs[i].Count > lag * 4 * 3) bufs[i].Drop(bufs[i].Count - lag * 4 * 2);
        }

        if (!paused)
        {
            for (int i = 0; i < n; i++) { try { if (srcs[i] != null) srcs[i].Read(bufs[i]); } catch { } }
            long elapsed2 = (long)(clk.ElapsedTicks * (double)rate / Stopwatch.Frequency);
            long owed2 = elapsed2 - framesWritten;
            if (owed2 >= minChunk)
                EmitAudio(n, bufs, starved, (int)Math.Min(owed2, (long)rate), rate, framesWritten, qa, qlock);
        }
    }

    static int EmitAudio(int n, ByteQueue[] bufs, bool[] starved, int frames, int rate,
        long framesWritten, Queue<IMFSample> qa, object qlock)
    {
        int bytes = frames * 4;
        byte[] outb = new byte[bytes];
        byte[] tmp = new byte[bytes];

        for (int i = 0; i < n; i++)
        {
            int take = Math.Min(bufs[i].Count, bytes);
            take -= take % 4;
            Array.Clear(tmp, 0, bytes);
            if (take > 0) bufs[i].Read(tmp, 0, take);
            if (take < bytes) starved[i] = true;

            if (i == 0) Buffer.BlockCopy(tmp, 0, outb, 0, bytes);
            else
            {
                for (int j = 0; j < bytes; j += 2)
                {
                    int a = (short)(outb[j] | (outb[j + 1] << 8));
                    int b = (short)(tmp[j] | (tmp[j + 1] << 8));
                    int m = a + b;
                    if (m > 32767) m = 32767; else if (m < -32768) m = -32768;
                    outb[j] = (byte)(m & 0xFF);
                    outb[j + 1] = (byte)((m >> 8) & 0xFF);
                }
            }
        }

        IMFMediaBuffer buf;
        MF.MFCreateMemoryBuffer(bytes, out buf);
        IntPtr dst; int max, cur;
        buf.Lock(out dst, out max, out cur);
        Marshal.Copy(outb, 0, dst, bytes);
        buf.Unlock();
        buf.SetCurrentLength(bytes);

        IMFSample smp;
        MF.MFCreateSample(out smp);
        smp.AddBuffer(buf);
        Marshal.ReleaseComObject(buf);
        smp.SetSampleTime(framesWritten * 10000000L / rate);
        smp.SetSampleDuration((long)frames * 10000000L / rate);
        lock (qlock) { qa.Enqueue(smp); Monitor.Pulse(qlock); }
        return frames;
    }

    void Loop(string path, int fps, int quality, Rectangle area, bool drawCursor,
        bool highlightClicks, bool preferGpu, bool sysAudio, bool mic)
    {
        IMFSinkWriter writer = null;
        bool mfOn = false, timerOn = false;
        IntPtr hdcScreen = IntPtr.Zero, memDC = IntPtr.Zero, dib = IntPtr.Zero, oldObj = IntPtr.Zero;
        IntPtr prev = IntPtr.Zero;

        Queue<IMFSample> q = new Queue<IMFSample>();
        Queue<IMFSample> qa = new Queue<IMFSample>();
        object qlock = new object();
        bool qDone = false;
        Thread wt = null, at = null;
        List<AudioSource> srcs = new List<AudioSource>();
        audioStop = false;

        try
        {
            Rectangle b = area;
            int w = b.Width & ~1;
            int h = b.Height & ~1;
            if (w < 64 || h < 64) throw new Exception(Lang.T("errSmall"));

            Check(MF.MFStartup(MF.MF_VERSION, 0));
            mfOn = true;

            string audioNote = "";
            if (sysAudio) { try { srcs.Add(AudioSource.Open(true)); } catch { audioNote += "no sys audio; "; } }
            if (mic) { try { srcs.Add(AudioSource.Open(false)); } catch { audioNote += "no mic; "; } }
            if (srcs.Count == 2 && srcs[0].Rate != srcs[1].Rate)
            {
                srcs[1].Dispose(); srcs.RemoveAt(1);
                audioNote += "mic rate mismatch; ";
            }
            int audioRate = srcs.Count > 0 ? srcs[0].Rate : 0;

            double kb = (double)w * h * fps * 0.12 * (quality / 70.0) / 1000.0;
            int cbrKbps = (int)Math.Max(800, Math.Min(25000, kb));

            int stream = 0, aStream = -1;
            bool audioUsed = false;
            Exception lastErr = null;
            for (int attempt = 0; attempt < 4 && writer == null; attempt++)
            {
                bool hw = (attempt == 0);
                bool qvbr = (attempt < 2);
                bool useAudio = (audioRate > 0 && attempt < 3);
                if (hw && !preferGpu) continue;
                if (attempt == 3 && audioRate == 0) continue;
                try
                {
                    writer = MF.OpenWriter(path, w, h, fps, quality, cbrKbps, hw, qvbr,
                        useAudio ? audioRate : 0, out stream, out aStream);
                    audioUsed = useAudio;
                    Mode = (hw ? "GPU" : "CPU") + (qvbr ? " VBR" : " CBR");
                }
                catch (Exception ex) { lastErr = ex; writer = null; }
            }
            if (writer == null)
            {
                try { File.Delete(path); } catch { }
                throw (lastErr != null ? lastErr : new Exception("Could not open H.264 encoder."));
            }

            if (audioRate > 0 && !audioUsed) audioNote += "no AAC; ";
            if (audioUsed) Mode += " + Audio";
            else { foreach (AudioSource a0 in srcs) a0.Dispose(); srcs.Clear(); }
            if (audioNote.Length > 0) Mode += " (" + audioNote.TrimEnd(' ', ';') + ")";

            int vIdx = stream, aIdx = aStream;
            IMFSinkWriter wr2 = writer;
            wt = new Thread(delegate()
            {
                try
                {
                    while (true)
                    {
                        IMFSample s; int si;
                        lock (qlock)
                        {
                            while (q.Count == 0 && qa.Count == 0 && !qDone) Monitor.Wait(qlock);
                            if (qa.Count > 0) { s = qa.Dequeue(); si = aIdx; }
                            else if (q.Count > 0) { s = q.Dequeue(); si = vIdx; }
                            else break;
                        }
                        wr2.WriteSample(si, s);
                        Marshal.ReleaseComObject(s);
                    }
                }
                catch (Exception ex) { Error = ex; stop = true; }
            });
            wt.IsBackground = true;
            wt.Start();

            hdcScreen = GetDC(IntPtr.Zero);
            memDC = CreateCompatibleDC(hdcScreen);
            BITMAPINFOHEADER bi = new BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(BITMAPINFOHEADER));
            bi.biWidth = w; bi.biHeight = h; bi.biPlanes = 1; bi.biBitCount = 32;
            IntPtr bits;
            dib = CreateDIBSection(hdcScreen, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero) throw new Exception("Could not create frame buffer.");
            oldObj = SelectObject(memDC, dib);

            int frameBytes = w * h * 4;
            prev = Marshal.AllocHGlobal(frameBytes);
            bool havePrev = false;
            long interval = 10000000L / fps;
            long nextDue = 0, lastTs = -1;
            const int ROP = 0x00CC0020;

            Dictionary<IntPtr, Point> hotCache = new Dictionary<IntPtr, Point>();
            int clickX = 0, clickY = 0;
            bool clickLeft = false, clickActive = false;
            long clickTs = 0;

            timeBeginPeriod(1); timerOn = true;
            recClock = new Stopwatch();
            recClock.Start();
            Stopwatch clock = recClock;

            if (srcs.Count > 0)
            {
                foreach (AudioSource a1 in srcs) a1.Start();
                int ar = audioRate;
                at = new Thread(delegate()
                {
                    try { AudioLoop(srcs, ar, qa, qlock, clock); }
                    catch { Mode = Mode + " (audio err)"; }
                });
                at.IsBackground = true;
                at.Start();
            }

            while (!stop)
            {
                if (paused)
                {
                    if (clock.IsRunning) clock.Stop();
                    Thread.Sleep(25);
                    continue;
                }
                else if (!clock.IsRunning) clock.Start();

                long now = (long)(clock.ElapsedTicks * 10000000.0 / Stopwatch.Frequency);
                if (now < nextDue) { Thread.Sleep(1); continue; }

                bool full;
                lock (qlock) { full = (q.Count >= MAX_QUEUE); }
                if (full) { Thread.Sleep(2); continue; }

                BitBlt(memDC, 0, 0, w, h, hdcScreen, b.X, b.Y, ROP);

                CURSORINFO ci = new CURSORINFO();
                ci.cbSize = Marshal.SizeOf(typeof(CURSORINFO));
                bool haveCi = GetCursorInfo(ref ci);

                if (highlightClicks && haveCi)
                {
                    bool leftDown = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
                    bool rightDown = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;
                    if (leftDown || rightDown)
                    {
                        clickX = ci.pt.x - b.X; clickY = ci.pt.y - b.Y;
                        clickLeft = leftDown; clickTs = now; clickActive = true;
                    }
                    if (clickActive)
                    {
                        long age = now - clickTs;
                        if (age > CLICK_FADE) clickActive = false;
                        else
                        {
                            double t = (double)age / CLICK_FADE;
                            int alpha = (int)(220 * (1.0 - t));
                            int rad = 16 + (int)(12 * t);
                            using (Graphics g = Graphics.FromHdc(memDC))
                            {
                                g.SmoothingMode = SmoothingMode.AntiAlias;
                                Color c0 = clickLeft ? Color.FromArgb(alpha, 255, 50, 50) : Color.FromArgb(alpha, 30, 144, 255);
                                using (Pen pen = new Pen(c0, 3f))
                                    g.DrawEllipse(pen, clickX - rad, clickY - rad, rad * 2, rad * 2);
                            }
                        }
                    }
                }

                if (drawCursor && haveCi && (ci.flags & 1) != 0)
                {
                    int cx = ci.pt.x - b.X, cy = ci.pt.y - b.Y;
                    Point hot;
                    if (!hotCache.TryGetValue(ci.hCursor, out hot))
                    {
                        hot = Point.Empty;
                        ICONINFO ii;
                        if (GetIconInfo(ci.hCursor, out ii))
                        {
                            hot = new Point(ii.xHotspot, ii.yHotspot);
                            if (ii.hbmMask != IntPtr.Zero) DeleteObject(ii.hbmMask);
                            if (ii.hbmColor != IntPtr.Zero) DeleteObject(ii.hbmColor);
                        }
                        hotCache[ci.hCursor] = hot;
                    }
                    DrawIconEx(memDC, cx - hot.X, cy - hot.Y, ci.hCursor, 0, 0, 0, IntPtr.Zero, 3);
                }

                if (havePrev && lastTs >= 0 && (now - lastTs) < 10000000L &&
                    memcmp(bits, prev, (UIntPtr)(uint)frameBytes) == 0)
                {
                    nextDue += interval;
                    if (nextDue < now) nextDue = now;
                    continue;
                }
                CopyMemory(prev, bits, (UIntPtr)(uint)frameBytes);
                havePrev = true;

                IMFMediaBuffer buf;
                MF.MFCreateMemoryBuffer(frameBytes, out buf);
                IntPtr dst; int max, cur;
                buf.Lock(out dst, out max, out cur);
                CopyMemory(dst, bits, (UIntPtr)(uint)frameBytes);
                buf.Unlock();
                buf.SetCurrentLength(frameBytes);

                IMFSample sample;
                MF.MFCreateSample(out sample);
                sample.AddBuffer(buf);
                Marshal.ReleaseComObject(buf);
                if (now <= lastTs) now = lastTs + 1;
                sample.SetSampleTime(now);
                sample.SetSampleDuration(interval);
                lastTs = now;

                lock (qlock) { q.Enqueue(sample); Monitor.Pulse(qlock); }
                nextDue += interval;
                if (nextDue < now) nextDue = now;
            }
        }
        catch (Exception ex) { Error = ex; }
        finally
        {
            audioStop = true;
            if (at != null) at.Join();
            foreach (AudioSource a2 in srcs) { if (a2 != null) a2.Dispose(); }
            lock (qlock) { qDone = true; Monitor.PulseAll(qlock); }
            if (wt != null) wt.Join();
            lock (qlock)
            {
                while (q.Count > 0) { try { Marshal.ReleaseComObject(q.Dequeue()); } catch { } }
                while (qa.Count > 0) { try { Marshal.ReleaseComObject(qa.Dequeue()); } catch { } }
            }
            if (writer != null)
            {
                try { writer.DoFinalize(); }
                catch (Exception ex) { if (Error == null) Error = ex; }
                try { Marshal.ReleaseComObject(writer); } catch { }
            }
            if (memDC != IntPtr.Zero)
            {
                if (oldObj != IntPtr.Zero) SelectObject(memDC, oldObj);
                DeleteDC(memDC);
            }
            if (dib != IntPtr.Zero) DeleteObject(dib);
            if (prev != IntPtr.Zero) Marshal.FreeHGlobal(prev);
            if (hdcScreen != IntPtr.Zero) ReleaseDC(IntPtr.Zero, hdcScreen);
            if (mfOn) MF.MFShutdown();
            if (timerOn) timeEndPeriod(1);
        }
    }
}

// ============================================================
// Region Selector, Border Overlay, Countdown Form
// ============================================================
class RegionSelector : Form
{
    Point start, cur;
    bool dragging;
    Rectangle virt;
    public Rectangle Result = Rectangle.Empty;

    public RegionSelector()
    {
        virt = SystemInformation.VirtualScreen;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Location = virt.Location; Size = virt.Size;
        TopMost = true; ShowInTaskbar = false;
        BackColor = Color.Black; Opacity = 0.35;
        Cursor = Cursors.Cross; DoubleBuffered = true; KeyPreview = true;
    }

    static Rectangle Norm(Point a, Point b)
    {
        int x = Math.Min(a.X, b.X), y = Math.Min(a.Y, b.Y);
        return new Rectangle(x, y, Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        base.OnKeyDown(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { DialogResult = DialogResult.Cancel; Close(); return; }
        if (e.Button != MouseButtons.Left) return;
        start = cur = e.Location; dragging = true; Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!dragging) return;
        cur = e.Location; Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!dragging || e.Button != MouseButtons.Left) return;
        dragging = false;
        Rectangle r = Norm(start, cur);
        if (r.Width >= 64 && r.Height >= 64)
        {
            Result = new Rectangle(r.X + virt.X, r.Y + virt.Y, r.Width & ~1, r.Height & ~1);
            DialogResult = DialogResult.OK; Close();
        }
        else Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Rectangle pb = Screen.PrimaryScreen.Bounds;
        using (Font f = new Font("Segoe UI", 14, FontStyle.Bold))
            e.Graphics.DrawString(Lang.T("regHint"), f, Brushes.White, pb.X - virt.X + 24, pb.Y - virt.Y + 24);
        if (!dragging) return;
        Rectangle r = Norm(start, cur);
        e.Graphics.FillRectangle(Brushes.White, r);
        using (Pen p = new Pen(Color.Red, 2)) e.Graphics.DrawRectangle(p, r);
        using (Font f = new Font("Segoe UI", 12, FontStyle.Bold))
            e.Graphics.DrawString((r.Width & ~1) + " x " + (r.Height & ~1), f, Brushes.Red, r.X + 6, r.Y + 6);
    }
}

class BorderOverlay : Form
{
    const int BORDER = 3;
    Color borderColor = Color.Red;

    public BorderOverlay(Rectangle recArea)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false; TopMost = true;
        BackColor = Color.Magenta; TransparencyKey = Color.Magenta;
        Location = new Point(recArea.X - BORDER, recArea.Y - BORDER);
        Size = new Size(recArea.Width + BORDER * 2, recArea.Height + BORDER * 2);
    }

    public void SetPaused(bool paused) { borderColor = paused ? Color.DarkOrange : Color.Red; Invalidate(); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x20 | 0x80;
            return cp;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        using (Pen p = new Pen(borderColor, BORDER))
            e.Graphics.DrawRectangle(p, BORDER / 2, BORDER / 2, Width - BORDER, Height - BORDER);
    }
}

class CountdownForm : Form
{
    int count = 3;
    Label lbl;
    System.Windows.Forms.Timer tm;

    public CountdownForm(Rectangle area)
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false; TopMost = true; KeyPreview = true;
        BackColor = Color.Black; Opacity = 0.78;
        Size = new Size(140, 140);
        Location = new Point(area.X + (area.Width - Width) / 2, area.Y + (area.Height - Height) / 2);

        lbl = new Label();
        lbl.Dock = DockStyle.Fill;
        lbl.TextAlign = ContentAlignment.MiddleCenter;
        lbl.ForeColor = Color.White;
        lbl.Font = new Font("Segoe UI", 56, FontStyle.Bold);
        lbl.Text = count.ToString();
        Controls.Add(lbl);

        tm = new System.Windows.Forms.Timer();
        tm.Interval = 1000;
        tm.Tick += delegate
        {
            count--;
            if (count <= 0) { tm.Stop(); DialogResult = DialogResult.OK; Close(); }
            else lbl.Text = count.ToString();
        };
        tm.Start();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) { tm.Stop(); DialogResult = DialogResult.Cancel; Close(); }
        base.OnKeyDown(e);
    }
}

// ============================================================
// Setup Dialog (Dark Mode - Spacious)
// ============================================================
class SetupForm : Form
{
    NumericUpDown nudFps, nudQ;
    CheckBox chkGpu, chkCursor, chkClick, chkCountdown, chkBorder, chkSys, chkMic;
    ComboBox cmbHkRec, cmbHkPause;
    AppSettings cfg;
    Keys[] fKeys;

    public SetupForm(AppSettings settings, Keys[] keys)
    {
        cfg = settings;
        fKeys = keys;

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;

        Text = Lang.T("setupTitle");
        Icon = AppIcons.App();
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Bg; ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9.5f);
        ClientSize = new Size(460, 470);

        int y = 16;
        // Card 1: Video & Quality
        Panel pVid = MakeCard(18, y, 424, 104, Lang.T("grpVideo"));
        Label lFps = MakeLabel(Lang.T("fps"), 16, 36, Theme.Text);
        nudFps = new NumericUpDown(); nudFps.Left = 72; nudFps.Top = 33; nudFps.Width = 68;
        nudFps.Minimum = 5; nudFps.Maximum = 60; nudFps.Value = cfg.Fps;
        Theme.StyleInput(nudFps);

        Label lQ = MakeLabel(Lang.T("quality"), 168, 36, Theme.Text);
        nudQ = new NumericUpDown(); nudQ.Left = 336; nudQ.Top = 33; nudQ.Width = 72;
        nudQ.Minimum = 30; nudQ.Maximum = 100; nudQ.Increment = 5; nudQ.Value = cfg.Quality;
        Theme.StyleInput(nudQ);

        chkGpu = MakeCheck(Lang.T("gpu"), 16, 68, 390, cfg.PreferGpu);
        pVid.Controls.AddRange(new Control[] { lFps, nudFps, lQ, nudQ, chkGpu });

        // Card 2: Recording Options
        y += 116;
        Panel pOpt = MakeCard(18, y, 424, 98, Lang.T("grpOpts"));
        chkCursor = MakeCheck(Lang.T("cursor"), 16, 34, 195, cfg.Cursor);
        chkClick = MakeCheck(Lang.T("click"), 216, 34, 195, cfg.HighlightClicks);
        chkCountdown = MakeCheck(Lang.T("countdown"), 16, 64, 195, cfg.Countdown);
        chkBorder = MakeCheck(Lang.T("border"), 216, 64, 195, cfg.ShowBorder);
        pOpt.Controls.AddRange(new Control[] { chkCursor, chkClick, chkCountdown, chkBorder });

        // Card 3: Audio
        y += 110;
        Panel pAud = MakeCard(18, y, 424, 70, Lang.T("grpAudio"));
        chkSys = MakeCheck(Lang.T("sysAudio"), 16, 34, 195, cfg.SysAudio);
        chkMic = MakeCheck(Lang.T("mic"), 216, 34, 195, cfg.Mic);
        pAud.Controls.AddRange(new Control[] { chkSys, chkMic });

        // Card 4: Hotkeys
        y += 82;
        Panel pHk = MakeCard(18, y, 424, 76, Lang.T("grpHk"));
        Label lHk1 = MakeLabel(Lang.T("hkRec"), 16, 38, Theme.Text);
        cmbHkRec = new ComboBox(); cmbHkRec.Left = 128; cmbHkRec.Top = 34; cmbHkRec.Width = 74;
        cmbHkRec.DropDownStyle = ComboBoxStyle.DropDownList; cmbHkRec.FlatStyle = FlatStyle.Flat;
        Theme.StyleInput(cmbHkRec);

        Label lHk2 = MakeLabel(Lang.T("hkPause"), 220, 38, Theme.Text);
        cmbHkPause = new ComboBox(); cmbHkPause.Left = 334; cmbHkPause.Top = 34; cmbHkPause.Width = 74;
        cmbHkPause.DropDownStyle = ComboBoxStyle.DropDownList; cmbHkPause.FlatStyle = FlatStyle.Flat;
        Theme.StyleInput(cmbHkPause);

        for (int i = 0; i < fKeys.Length; i++)
        {
            cmbHkRec.Items.Add(fKeys[i].ToString());
            cmbHkPause.Items.Add(fKeys[i].ToString());
        }
        cmbHkRec.SelectedIndex = cfg.HotkeyRec;
        cmbHkPause.SelectedIndex = cfg.HotkeyPause;
        pHk.Controls.AddRange(new Control[] { lHk1, cmbHkRec, lHk2, cmbHkPause });

        // Buttons
        y += 92;
        Button btnOk = new Button(); btnOk.Text = Lang.T("saveBtn");
        btnOk.Left = 240; btnOk.Top = y; btnOk.Width = 96; btnOk.Height = 36;
        btnOk.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        Theme.StyleButton(btnOk, Theme.Blue, Color.FromArgb(75, 145, 255), Color.White);
        btnOk.Click += delegate
        {
            if (cmbHkRec.SelectedIndex == cmbHkPause.SelectedIndex)
            {
                MessageBox.Show(this, Lang.T("hkSame"), Text);
                return;
            }
            cfg.Fps = (int)nudFps.Value;
            cfg.Quality = (int)nudQ.Value;
            cfg.PreferGpu = chkGpu.Checked;
            cfg.Cursor = chkCursor.Checked;
            cfg.HighlightClicks = chkClick.Checked;
            cfg.Countdown = chkCountdown.Checked;
            cfg.ShowBorder = chkBorder.Checked;
            cfg.SysAudio = chkSys.Checked;
            cfg.Mic = chkMic.Checked;
            cfg.HotkeyRec = cmbHkRec.SelectedIndex;
            cfg.HotkeyPause = cmbHkPause.SelectedIndex;
            DialogResult = DialogResult.OK;
            Close();
        };

        Button btnCancel = new Button(); btnCancel.Text = Lang.T("cancelBtn");
        btnCancel.Left = 346; btnCancel.Top = y; btnCancel.Width = 96; btnCancel.Height = 36;
        Theme.StyleButton(btnCancel, Theme.Btn, Theme.BtnHover, Theme.Text);
        btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[] { pVid, pOpt, pAud, pHk, btnOk, btnCancel });
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
    }

    Panel MakeCard(int x, int y, int w, int h, string header)
    {
        Panel p = new Panel();
        p.Left = x; p.Top = y; p.Width = w; p.Height = h;
        p.BackColor = Theme.Card;
        Label l = new Label();
        l.Text = header; l.Left = 14; l.Top = 10; l.AutoSize = true;
        l.Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        l.ForeColor = Theme.Muted;
        p.Controls.Add(l);
        return p;
    }

    Label MakeLabel(string text, int x, int y, Color fg)
    {
        Label l = new Label(); l.Text = text; l.Left = x; l.Top = y; l.AutoSize = true; l.ForeColor = fg;
        return l;
    }

    CheckBox MakeCheck(string text, int x, int y, int w, bool chk)
    {
        CheckBox c = new CheckBox(); c.Text = text; c.Left = x; c.Top = y; c.Width = w;
        c.Checked = chk; c.ForeColor = Theme.Text; c.Height = 24;
        return c;
    }
}

// ============================================================
// Main UI (Minimal Flat Dark Mode - Spacious)
// ============================================================
class MainForm : Form
{
    const int HK_REC = 1;
    const int HK_PAUSE = 2;
    const int WM_HOTKEY = 0x0312;

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    AppSettings cfg = new AppSettings();
    Recorder rec = new Recorder();
    BorderOverlay borderOverlay = null;
    bool recording, paused, starting, stopping, closing, loading;
    Stopwatch clock = new Stopwatch();
    string recFile = "";
    Rectangle recArea = Rectangle.Empty;

    ComboBox cmbLang, cmbMonitor;
    RadioButton rbFull, rbRegion;
    Button btnSetup, btnSelect, btnBrowse, btnOpen, btnRec, btnPause, btnPlay, btnReveal;
    Label lblAreaHdr, lblSaveHdr, lblRegion, lblTime, lblInfo;
    TextBox txtDir;
    System.Windows.Forms.Timer tick;
    NotifyIcon tray;
    Icon icoIdle, icoRec, icoPause;
    ToolStripMenuItem miTrayRec, miTrayPause, miTrayShow, miTrayExit;

    static readonly Keys[] FKeys = new Keys[] {
        Keys.F1, Keys.F2, Keys.F3, Keys.F4, Keys.F5, Keys.F6,
        Keys.F7, Keys.F8, Keys.F9, Keys.F10, Keys.F11, Keys.F12
    };

    public MainForm()
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9.5f);
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(520, 462);
        Icon = AppIcons.App();

        // Top Bar: Language + Setup
        cmbLang = new ComboBox();
        cmbLang.Left = 18; cmbLang.Top = 16; cmbLang.Width = 136;
        cmbLang.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbLang.FlatStyle = FlatStyle.Flat;
        Theme.StyleInput(cmbLang);
        cmbLang.Items.AddRange(new object[] { "English", "Tiếng Việt", "中文" });
        cmbLang.SelectedIndexChanged += delegate
        {
            if (loading) return;
            cfg.LangCode = (cmbLang.SelectedIndex == 1) ? "vi" : (cmbLang.SelectedIndex == 2 ? "zh" : "en");
            Lang.Code = cfg.LangCode;
            ApplyLanguage();
            SaveSettings();
        };

        btnSetup = new Button();
        btnSetup.Left = 374; btnSetup.Top = 14; btnSetup.Width = 128; btnSetup.Height = 32;
        Theme.StyleButton(btnSetup, Theme.Btn, Theme.BtnHover, Theme.Text);
        btnSetup.Click += delegate { OpenSetup(); };

        // Card 1: Area
        Panel pArea = new Panel();
        pArea.Left = 18; pArea.Top = 60; pArea.Width = 484; pArea.Height = 122;
        pArea.BackColor = Theme.Card;

        lblAreaHdr = new Label(); lblAreaHdr.Left = 16; lblAreaHdr.Top = 10; lblAreaHdr.AutoSize = true;
        lblAreaHdr.Font = new Font("Segoe UI", 8f, FontStyle.Bold); lblAreaHdr.ForeColor = Theme.Muted;

        rbFull = new RadioButton(); rbFull.Left = 16; rbFull.Top = 40; rbFull.AutoSize = true;
        rbFull.ForeColor = Theme.Text; rbFull.Checked = true;

        cmbMonitor = new ComboBox(); cmbMonitor.Left = 140; cmbMonitor.Top = 37; cmbMonitor.Width = 328;
        cmbMonitor.DropDownStyle = ComboBoxStyle.DropDownList; cmbMonitor.FlatStyle = FlatStyle.Flat;
        Theme.StyleInput(cmbMonitor);

        rbRegion = new RadioButton(); rbRegion.Left = 16; rbRegion.Top = 80; rbRegion.AutoSize = true;
        rbRegion.ForeColor = Theme.Text;

        btnSelect = new Button(); btnSelect.Left = 140; btnSelect.Top = 75; btnSelect.Width = 126; btnSelect.Height = 32;
        Theme.StyleButton(btnSelect, Theme.Btn, Theme.BtnHover, Theme.Text);
        btnSelect.Click += delegate { SelectRegion(); };

        lblRegion = new Label(); lblRegion.Left = 276; lblRegion.Top = 82; lblRegion.Width = 194; lblRegion.Height = 24; lblRegion.AutoEllipsis = true;
        lblRegion.ForeColor = Theme.Muted;

        pArea.Controls.AddRange(new Control[] { lblAreaHdr, rbFull, cmbMonitor, rbRegion, btnSelect, lblRegion });

        // Card 2: Save Folder
        Panel pSave = new Panel();
        pSave.Left = 18; pSave.Top = 194; pSave.Width = 484; pSave.Height = 82;
        pSave.BackColor = Theme.Card;

        lblSaveHdr = new Label(); lblSaveHdr.Left = 16; lblSaveHdr.Top = 10; lblSaveHdr.AutoSize = true;
        lblSaveHdr.Font = new Font("Segoe UI", 8f, FontStyle.Bold); lblSaveHdr.ForeColor = Theme.Muted;

        txtDir = new TextBox(); txtDir.Left = 16; txtDir.Top = 37; txtDir.Width = 324;
        txtDir.BorderStyle = BorderStyle.FixedSingle;
        Theme.StyleInput(txtDir);

        btnBrowse = new Button(); btnBrowse.Text = "...";
        btnBrowse.Left = 348; btnBrowse.Top = 35; btnBrowse.Width = 44; btnBrowse.Height = 30;
        Theme.StyleButton(btnBrowse, Theme.Btn, Theme.BtnHover, Theme.Text);
        btnBrowse.Click += delegate
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                d.SelectedPath = txtDir.Text;
                if (d.ShowDialog() == DialogResult.OK) { txtDir.Text = d.SelectedPath; cfg.SaveDir = d.SelectedPath; }
            }
        };

        btnOpen = new Button();
        btnOpen.Left = 400; btnOpen.Top = 35; btnOpen.Width = 68; btnOpen.Height = 30;
        Theme.StyleButton(btnOpen, Theme.Btn, Theme.BtnHover, Theme.Text);
        btnOpen.Click += delegate
        {
            try { Directory.CreateDirectory(txtDir.Text); Process.Start("explorer.exe", "\"" + txtDir.Text + "\""); }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        };

        pSave.Controls.AddRange(new Control[] { lblSaveHdr, txtDir, btnBrowse, btnOpen });

        // Controls: REC + PAUSE
        btnRec = new Button();
        btnRec.Left = 18; btnRec.Top = 290; btnRec.Width = 286; btnRec.Height = 48;
        btnRec.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        Theme.StyleButton(btnRec, Theme.Red, Theme.RedHover, Color.White);
        btnRec.Click += delegate { ToggleRec(); };

        btnPause = new Button();
        btnPause.Left = 314; btnPause.Top = 290; btnPause.Width = 188; btnPause.Height = 48;
        btnPause.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        Theme.StyleButton(btnPause, Theme.Btn, Theme.BtnHover, Theme.Muted);
        btnPause.Enabled = false;
        btnPause.Click += delegate { TogglePause(); };

        // Quick actions: Play last / Show in folder
        btnPlay = new Button();
        btnPlay.Left = 18; btnPlay.Top = 350; btnPlay.Width = 236; btnPlay.Height = 34; btnPlay.Enabled = false;
        Theme.StyleButton(btnPlay, Theme.Card, Theme.Btn, Theme.Text);
        btnPlay.Click += delegate { PlayLast(); };

        btnReveal = new Button();
        btnReveal.Left = 266; btnReveal.Top = 350; btnReveal.Width = 236; btnReveal.Height = 34; btnReveal.Enabled = false;
        Theme.StyleButton(btnReveal, Theme.Card, Theme.Btn, Theme.Text);
        btnReveal.Click += delegate { RevealLast(); };

        // Timer & Status
        lblTime = new Label(); lblTime.Text = "00:00:00";
        lblTime.Left = 18; lblTime.Top = 394; lblTime.Width = 484; lblTime.Height = 34;
        lblTime.AutoSize = false; lblTime.TextAlign = ContentAlignment.MiddleCenter;
        lblTime.Font = new Font("Consolas", 16f, FontStyle.Bold);
        lblTime.ForeColor = Theme.Text;

        lblInfo = new Label();
        lblInfo.Left = 18; lblInfo.Top = 430; lblInfo.Width = 484; lblInfo.Height = 24;
        lblInfo.AutoSize = false; lblInfo.TextAlign = ContentAlignment.MiddleCenter;
        lblInfo.Font = new Font("Segoe UI", 8.5f); lblInfo.AutoEllipsis = true;
        lblInfo.ForeColor = Theme.Muted;

        Controls.AddRange(new Control[] {
            cmbLang, btnSetup, pArea, pSave, btnRec, btnPause, btnPlay, btnReveal, lblTime, lblInfo
        });

        // System Tray
        ContextMenuStrip trayMenu = new ContextMenuStrip();
        miTrayRec = new ToolStripMenuItem("", null, delegate { ToggleRec(); });
        miTrayPause = new ToolStripMenuItem("", null, delegate { TogglePause(); });
        miTrayPause.Enabled = false;
        miTrayShow = new ToolStripMenuItem("", null, delegate { RestoreFromTray(); });
        miTrayExit = new ToolStripMenuItem("", null, delegate { Close(); });
        trayMenu.Items.AddRange(new ToolStripItem[] { miTrayRec, miTrayPause, new ToolStripSeparator(), miTrayShow, miTrayExit });

        tray = new NotifyIcon();
        int ts = Math.Max(16, SystemInformation.SmallIconSize.Width);
        icoIdle = AppIcons.Make(ts, 0);
        icoRec = AppIcons.Make(ts, 1);
        icoPause = AppIcons.Make(ts, 2);
        tray.Icon = icoIdle;
        tray.ContextMenuStrip = trayMenu;
        tray.Visible = true;
        tray.DoubleClick += delegate { RestoreFromTray(); };
        tray.BalloonTipClicked += delegate { RevealLast(); };

        LoadSettings();
        ApplyLanguage();

        tick = new System.Windows.Forms.Timer();
        tick.Interval = 250;
        tick.Tick += delegate
        {
            if (!recording) return;
            lblTime.Text = clock.Elapsed.ToString(@"hh\:mm\:ss");
            lblTime.ForeColor = paused ? Theme.Orange : Theme.Red;
            if (paused)
            {
                lblInfo.Text = Lang.T("paused") + "  [" + rec.Mode + "]";
                tray.Text = "ScreenRec - " + Lang.T("paused") + " (" + lblTime.Text + ")";
            }
            else if (rec.Mode.Length > 0)
            {
                lblInfo.Text = "REC " + (recArea.Width & ~1) + "x" + (recArea.Height & ~1) + "  [" + rec.Mode + "]";
                tray.Text = "ScreenRec - REC (" + lblTime.Text + ")";
            }
            if (rec.Error != null) StopRec();
        };
        tick.Start();
    }

    void PopulateMonitors()
    {
        int prev = cmbMonitor.SelectedIndex;
        cmbMonitor.Items.Clear();
        Screen[] screens = Screen.AllScreens;
        for (int i = 0; i < screens.Length; i++)
        {
            Rectangle sb = screens[i].Bounds;
            string tag = screens[i].Primary ? Lang.T("primary") : "";
            cmbMonitor.Items.Add(Lang.T("monitor") + (i + 1) + " (" + sb.Width + "x" + sb.Height + ")" + tag);
        }
        if (prev >= 0 && prev < cmbMonitor.Items.Count) cmbMonitor.SelectedIndex = prev;
        else if (cfg.Monitor >= 0 && cfg.Monitor < cmbMonitor.Items.Count) cmbMonitor.SelectedIndex = cfg.Monitor;
        else if (cmbMonitor.Items.Count > 0) cmbMonitor.SelectedIndex = 0;
    }

    void ApplyLanguage()
    {
        Text = Lang.T("title");
        btnSetup.Text = "⚙  " + Lang.T("setup");
        lblAreaHdr.Text = Lang.T("area");
        rbFull.Text = Lang.T("screen");
        rbRegion.Text = Lang.T("region");
        btnSelect.Text = Lang.T("select");
        if (cfg.Region.IsEmpty) lblRegion.Text = Lang.T("noRegion");
        lblSaveHdr.Text = Lang.T("saveTo");
        btnOpen.Text = Lang.T("open");
        btnPlay.Text = Lang.T("playLast");
        btnReveal.Text = Lang.T("showFolder");
        miTrayShow.Text = Lang.T("trayShow");
        miTrayExit.Text = Lang.T("trayExit");
        if (!recording) { lblInfo.Text = Lang.T("ready"); tray.Text = Lang.T("title"); }
        PopulateMonitors();
        UpdateButtonLabels();
    }

    void OpenSetup()
    {
        using (SetupForm sf = new SetupForm(cfg, FKeys))
        {
            if (sf.ShowDialog(this) == DialogResult.OK)
            {
                ApplyHotkeys();
                UpdateButtonLabels();
                SaveSettings();
            }
        }
    }

    void LoadSettings()
    {
        loading = true;
        Dictionary<string, string> m = Config.Load();
        cfg.Fps = Math.Max(5, Math.Min(60, Config.GetInt(m, "FPS", 25)));
        cfg.Quality = Math.Max(30, Math.Min(100, Config.GetInt(m, "Quality", 75)));
        cfg.Cursor = Config.GetBool(m, "Cursor", true);
        cfg.HighlightClicks = Config.GetBool(m, "HighlightClicks", true);
        cfg.Countdown = Config.GetBool(m, "Countdown", true);
        cfg.ShowBorder = Config.GetBool(m, "ShowBorder", true);
        cfg.PreferGpu = Config.GetBool(m, "PreferGpu", true);
        cfg.SysAudio = Config.GetBool(m, "SysAudio", false);
        cfg.Mic = Config.GetBool(m, "Mic", false);
        cfg.LastFile = Config.GetStr(m, "LastFile", "");
        cfg.SaveDir = Config.GetStr(m, "SaveDir", cfg.SaveDir);
        cfg.Monitor = Config.GetInt(m, "Monitor", 0);
        cfg.HotkeyRec = Math.Max(0, Math.Min(FKeys.Length - 1, Config.GetInt(m, "HotkeyRec", 8)));
        cfg.HotkeyPause = Math.Max(0, Math.Min(FKeys.Length - 1, Config.GetInt(m, "HotkeyPause", 9)));
        cfg.LangCode = Config.GetStr(m, "Lang", "vi");
        if (cfg.LangCode != "vi" && cfg.LangCode != "zh") cfg.LangCode = "en";
        Lang.Code = cfg.LangCode;

        txtDir.Text = cfg.SaveDir;
        cmbLang.SelectedIndex = (cfg.LangCode == "vi") ? 1 : (cfg.LangCode == "zh" ? 2 : 0);

        int rx = Config.GetInt(m, "RegX", 0), ry = Config.GetInt(m, "RegY", 0);
        int rw = Config.GetInt(m, "RegW", 0), rh = Config.GetInt(m, "RegH", 0);
        if (rw >= 64 && rh >= 64 && SystemInformation.VirtualScreen.Contains(new Rectangle(rx, ry, rw, rh)))
        {
            cfg.Region = new Rectangle(rx, ry, rw, rh);
            lblRegion.Text = cfg.Region.Width + "x" + cfg.Region.Height + " (" + cfg.Region.X + "," + cfg.Region.Y + ")";
            lblRegion.ForeColor = Theme.Green;
        }
        btnPlay.Enabled = btnReveal.Enabled = (cfg.LastFile.Length > 0 && File.Exists(cfg.LastFile));
        loading = false;
    }

    void SaveSettings()
    {
        cfg.SaveDir = txtDir.Text;
        cfg.Monitor = cmbMonitor.SelectedIndex;
        Dictionary<string, string> m = new Dictionary<string, string>();
        m["FPS"] = cfg.Fps.ToString();
        m["Quality"] = cfg.Quality.ToString();
        m["Cursor"] = cfg.Cursor.ToString();
        m["HighlightClicks"] = cfg.HighlightClicks.ToString();
        m["Countdown"] = cfg.Countdown.ToString();
        m["ShowBorder"] = cfg.ShowBorder.ToString();
        m["PreferGpu"] = cfg.PreferGpu.ToString();
        m["SysAudio"] = cfg.SysAudio.ToString();
        m["Mic"] = cfg.Mic.ToString();
        m["LastFile"] = cfg.LastFile;
        m["SaveDir"] = cfg.SaveDir;
        m["Monitor"] = cfg.Monitor.ToString();
        m["HotkeyRec"] = cfg.HotkeyRec.ToString();
        m["HotkeyPause"] = cfg.HotkeyPause.ToString();
        m["Lang"] = cfg.LangCode;
        if (!cfg.Region.IsEmpty)
        {
            m["RegX"] = cfg.Region.X.ToString();
            m["RegY"] = cfg.Region.Y.ToString();
            m["RegW"] = cfg.Region.Width.ToString();
            m["RegH"] = cfg.Region.Height.ToString();
        }
        Config.Save(m);
    }

    void UpdateButtonLabels()
    {
        string hk1 = FKeys[cfg.HotkeyRec].ToString();
        string hk2 = FKeys[cfg.HotkeyPause].ToString();
        if (!recording)
        {
            btnRec.Text = "●  " + Lang.T("start") + " (" + hk1 + ")";
            Theme.StyleButton(btnRec, Theme.Red, Theme.RedHover, Color.White);
            btnPause.Text = Lang.T("pause") + " (" + hk2 + ")";
            Theme.StyleButton(btnPause, Theme.Btn, Theme.BtnHover, Theme.Muted);
            miTrayRec.Text = Lang.T("trayStart") + " (" + hk1 + ")";
            miTrayPause.Text = Lang.T("pause") + " (" + hk2 + ")";
        }
        else
        {
            btnRec.Text = "■  " + Lang.T("stop") + " (" + hk1 + ")";
            Theme.StyleButton(btnRec, Color.FromArgb(180, 35, 50), Theme.Red, Color.White);
            btnPause.Text = (paused ? Lang.T("resume") : Lang.T("pause")) + " (" + hk2 + ")";
            Theme.StyleButton(btnPause, paused ? Theme.Orange : Theme.Btn, Theme.BtnHover, Color.White);
            miTrayRec.Text = Lang.T("trayStop") + " (" + hk1 + ")";
            miTrayPause.Text = (paused ? Lang.T("resume") : Lang.T("pause")) + " (" + hk2 + ")";
        }
    }

    void ApplyHotkeys()
    {
        if (!IsHandleCreated) return;
        UnregisterHotKey(Handle, HK_REC);
        UnregisterHotKey(Handle, HK_PAUSE);
        List<string> problems = new List<string>();
        if (!RegisterHotKey(Handle, HK_REC, 0, (uint)FKeys[cfg.HotkeyRec]))
            problems.Add(FKeys[cfg.HotkeyRec] + Lang.T("hkUsed"));
        if (cfg.HotkeyPause == cfg.HotkeyRec)
            problems.Add(Lang.T("hkSame"));
        else if (!RegisterHotKey(Handle, HK_PAUSE, 0, (uint)FKeys[cfg.HotkeyPause]))
            problems.Add(FKeys[cfg.HotkeyPause] + Lang.T("hkUsed"));

        if (problems.Count > 0)
        {
            lblInfo.ForeColor = Theme.Red;
            lblInfo.Text = string.Join("; ", problems.ToArray());
        }
        else lblInfo.ForeColor = Theme.Muted;
    }

    void RestoreFromTray() { Show(); WindowState = FormWindowState.Normal; Activate(); }

    void SelectRegion()
    {
        Hide(); Application.DoEvents(); Thread.Sleep(200);
        try
        {
            using (RegionSelector sel = new RegionSelector())
            {
                if (sel.ShowDialog() == DialogResult.OK)
                {
                    cfg.Region = sel.Result;
                    lblRegion.Text = cfg.Region.Width + "x" + cfg.Region.Height + " (" + cfg.Region.X + "," + cfg.Region.Y + ")";
                    lblRegion.ForeColor = Theme.Green;
                    rbRegion.Checked = true;
                }
            }
        }
        finally { Show(); Activate(); }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyDarkTitleBar(this);
        ApplyHotkeys();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        UnregisterHotKey(Handle, HK_REC);
        UnregisterHotKey(Handle, HK_PAUSE);
        base.OnHandleDestroyed(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == HK_REC) ToggleRec();
            else if (id == HK_PAUSE && recording) TogglePause();
        }
        base.WndProc(ref m);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        closing = true;
        if (recording) StopRec();
        else if (stopping) { rec.Stop(); FinishStop(); }
        SaveSettings();
        tray.Visible = false; tray.Dispose();
        base.OnFormClosing(e);
    }

    void ToggleRec() { if (!starting && !stopping) { if (recording) StopRec(); else StartRec(); } }

    void TogglePause()
    {
        if (!recording) return;
        paused = !paused;
        rec.SetPaused(paused);
        SetTrayState();
        if (paused) clock.Stop(); else clock.Start();
        if (borderOverlay != null) borderOverlay.SetPaused(paused);
        UpdateButtonLabels();
    }

    void SetControlsEnabled(bool on)
    {
        cmbLang.Enabled = btnSetup.Enabled = rbFull.Enabled = cmbMonitor.Enabled =
            rbRegion.Enabled = btnSelect.Enabled = txtDir.Enabled = btnBrowse.Enabled = on;
    }

    void StartRec()
    {
        if (starting || recording || stopping) return;
        starting = true;
        try
        {
            Rectangle area;
            if (rbRegion.Checked)
            {
                if (!cfg.Region.IsEmpty && !SystemInformation.VirtualScreen.Contains(cfg.Region))
                {
                    cfg.Region = Rectangle.Empty;
                    lblRegion.Text = Lang.T("noRegion");
                    lblRegion.ForeColor = Theme.Muted;
                }
                if (cfg.Region.IsEmpty) SelectRegion();
                if (cfg.Region.IsEmpty) return;
                area = cfg.Region;
            }
            else
            {
                Screen[] screens = Screen.AllScreens;
                int idx = cmbMonitor.SelectedIndex;
                area = (idx >= 0 && idx < screens.Length) ? screens[idx].Bounds : Screen.PrimaryScreen.Bounds;
            }

            SaveSettings();
            if (string.IsNullOrWhiteSpace(txtDir.Text))
                txtDir.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            Directory.CreateDirectory(txtDir.Text);
            recFile = Path.Combine(txtDir.Text, "rec_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".mp4");
            recArea = area;

            Hide();
            if (cfg.ShowBorder) { borderOverlay = new BorderOverlay(area); borderOverlay.Show(); }

            if (cfg.Countdown)
            {
                using (CountdownForm cd = new CountdownForm(area))
                {
                    if (cd.ShowDialog() == DialogResult.Cancel)
                    {
                        if (borderOverlay != null) { borderOverlay.Close(); borderOverlay = null; }
                        RestoreFromTray();
                        return;
                    }
                }
            }

            rec.Start(recFile, cfg.Fps, cfg.Quality, area,
                cfg.Cursor, cfg.HighlightClicks, cfg.PreferGpu, cfg.SysAudio, cfg.Mic);
            recording = true; paused = false;
            SetTrayState();
            clock.Reset(); clock.Start();
            lblTime.Text = "00:00:00"; lblTime.ForeColor = Theme.Red;
            SetControlsEnabled(false);
            btnPause.Enabled = true; miTrayPause.Enabled = true;
            UpdateButtonLabels();
        }
        catch (Exception ex)
        {
            if (borderOverlay != null) { borderOverlay.Close(); borderOverlay = null; }
            RestoreFromTray();
            MessageBox.Show(Lang.T("errStart") + ex.Message);
        }
        finally { starting = false; }
    }

    void SetTrayState()
    {
        tray.Icon = recording ? (paused ? icoPause : icoRec) : icoIdle;
    }

    void StopRec()
    {
        if (!recording || stopping) return;
        stopping = true;
        recording = false; paused = false;
        SetTrayState();
        clock.Stop();
        if (borderOverlay != null) { borderOverlay.Close(); borderOverlay = null; }
        btnRec.Enabled = false; miTrayRec.Enabled = false;
        btnPause.Enabled = false; miTrayPause.Enabled = false;
        lblInfo.ForeColor = Theme.Muted;
        lblInfo.Text = Lang.T("saving");

        if (closing) { rec.Stop(); FinishStop(); return; }

        // Finalizing the MP4 can take a few seconds on long recordings: do it off the UI thread.
        Thread t = new Thread(delegate()
        {
            rec.Stop();
            try { BeginInvoke(new MethodInvoker(FinishStop)); } catch { }
        });
        t.IsBackground = true;
        t.Start();
    }

    void FinishStop()
    {
        if (!stopping) return;
        stopping = false;
        btnRec.Enabled = true; miTrayRec.Enabled = true;
        SetControlsEnabled(true);
        UpdateButtonLabels();
        tray.Text = Lang.T("title");
        lblTime.ForeColor = Theme.Text;

        string file = rec.OutPath;
        Exception err = rec.Error;
        bool saved = (err == null && file != null && File.Exists(file));
        if (saved)
        {
            cfg.LastFile = file;
            btnPlay.Enabled = btnReveal.Enabled = true;
            lblInfo.ForeColor = Theme.Green;
            lblInfo.Text = Lang.T("saved") + Path.GetFileName(file);
        }
        else { lblInfo.ForeColor = Theme.Muted; lblInfo.Text = Lang.T("stopped"); }

        if (closing) return;
        RestoreFromTray();
        if (err != null) MessageBox.Show(Lang.T("errPrefix") + err.Message);
        else if (saved)
            tray.ShowBalloonTip(5000, Lang.T("ballTitle"),
                Path.GetFileName(file) + "\n" + Lang.T("ballClick"), ToolTipIcon.Info);
    }

    void PlayLast()
    {
        try
        {
            if (cfg.LastFile.Length > 0 && File.Exists(cfg.LastFile)) Process.Start(cfg.LastFile);
            else MessageBox.Show(Lang.T("noFile"));
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }

    void RevealLast()
    {
        try
        {
            if (cfg.LastFile.Length > 0 && File.Exists(cfg.LastFile))
                Process.Start("explorer.exe", "/select,\"" + cfg.LastFile + "\"");
            else MessageBox.Show(Lang.T("noFile"));
        }
        catch (Exception ex) { MessageBox.Show(ex.Message); }
    }
}