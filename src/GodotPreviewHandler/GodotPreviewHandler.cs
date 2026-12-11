using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using ComIStream = System.Runtime.InteropServices.ComTypes.IStream;

namespace GodotPreviewHandler;

[ComVisible(true)]
[Guid("A4D8F2E1-7C3B-4E9A-9D1F-5B6C8E2A3F10")]
[ClassInterface(ClassInterfaceType.None)]
[ProgId("GodotPreviewHandler.GodotScenePreviewHandler")]
public sealed class GodotPreviewHandler :
    IPreviewHandler,
    IInitializeWithStream,
    IInitializeWithFile,
    IOleWindow,
    IPreviewHandlerVisuals,
    IDisposable
{
    private const int MaxReadBytes = 10 * 1024 * 1024;

    private IntPtr _parentHwnd;
    private RECT _windowRect;
    private GodotPreviewControl? _previewControl;
    private string? _loadedContent;
    private string _fileName = string.Empty;
    private Color? _pendingBgColor;
    private bool _disposed;

    public void Initialize(ComIStream pstream, uint grfMode)
    {
        try
        {
            pstream.Stat(out STATSTG stat, 0);
            _fileName = stat.pwcsName ?? string.Empty;

            using var ms = new MemoryStream();
            byte[] buffer = new byte[8192];
            int totalRead = 0;

            IntPtr bytesReadPtr = Marshal.AllocCoTaskMem(sizeof(int));
            try
            {
                while (totalRead < MaxReadBytes)
                {
                    int toRead = Math.Min(buffer.Length, MaxReadBytes - totalRead);
                    pstream.Read(buffer, toRead, bytesReadPtr);
                    int bytesRead = Marshal.ReadInt32(bytesReadPtr);
                    if (bytesRead <= 0)
                        break;

                    ms.Write(buffer, 0, bytesRead);
                    totalRead += bytesRead;
                }
            }
            finally
            {
                Marshal.FreeCoTaskMem(bytesReadPtr);
            }

            _loadedContent = Encoding.UTF8.GetString(ms.ToArray());
        }
        catch (Exception ex)
        {
            _loadedContent = null;
            _fileName = $"Error reading stream: {ex.Message}";
        }
    }

    public void Initialize(string pszFilePath, uint grfMode)
    {
        try
        {
            _fileName = Path.GetFileName(pszFilePath);
            using var fs = new FileStream(pszFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            int length = (int)Math.Min(fs.Length, MaxReadBytes);
            byte[] data = new byte[length];
            int offset = 0;
            while (offset < length)
            {
                int read = fs.Read(data, offset, length - offset);
                if (read <= 0) break;
                offset += read;
            }
            _loadedContent = Encoding.UTF8.GetString(data, 0, offset);
        }
        catch (Exception ex)
        {
            _loadedContent = null;
            _fileName = $"Error reading file: {ex.Message}";
        }
    }

    public void SetWindow(IntPtr hwnd, ref RECT rect)
    {
        _parentHwnd = hwnd;
        _windowRect = rect;
        UpdateControlBounds();
    }

    public void SetRect(ref RECT rect)
    {
        _windowRect = rect;
        UpdateControlBounds();
    }

    public void DoPreview()
    {
        if (_parentHwnd == IntPtr.Zero)
            return;

        EnsureControlCreated();

        if (_previewControl == null)
            return;

        if (_pendingBgColor.HasValue)
            _previewControl.ApplyExplorerBackground(_pendingBgColor.Value);

        if (string.IsNullOrEmpty(_loadedContent))
        {
            _previewControl.ShowError($"Unable to preview Godot file.\n{_fileName}");
        }
        else
        {
            try
            {
                var doc = GodotTextParser.Parse(_loadedContent, _fileName);
                _previewControl.LoadDocument(doc);
            }
            catch (Exception ex)
            {
                _previewControl.ShowError($"Failed to parse Godot file:\n{ex.Message}");
            }
        }

        UpdateControlBounds();
        NativeMethods.ShowWindow(_previewControl.Handle, NativeMethods.SW_SHOW);
    }

    public void Unload()
    {
        _loadedContent = null;
        if (_previewControl != null)
        {
            if (!_previewControl.IsDisposed)
                _previewControl.Dispose();
            _previewControl = null;
        }
    }

    public void SetFocus()
    {
        if (_previewControl != null && !_previewControl.IsDisposed)
            NativeMethods.SetFocus(_previewControl.Handle);
    }

    public void QueryFocus(out IntPtr phwnd)
    {
        phwnd = _previewControl != null && !_previewControl.IsDisposed
            ? _previewControl.Handle
            : IntPtr.Zero;
    }

    public uint TranslateAccelerator(ref MSG pmsg) => NativeMethods.S_FALSE;

    public void GetWindow(out IntPtr phwnd)
    {
        phwnd = _previewControl != null && !_previewControl.IsDisposed
            ? _previewControl.Handle
            : _parentHwnd;
    }

    public void ContextSensitiveHelp(bool fEnterMode)
    {
    }

    public void SetBackgroundColor(COLORREF color)
    {
        _pendingBgColor = color.ToColor();
        if (_previewControl != null && !_previewControl.IsDisposed)
            _previewControl.ApplyExplorerBackground(_pendingBgColor.Value);
    }

    public void SetFont(ref LOGFONT plf)
    {
    }

    public void SetTextColor(COLORREF color)
    {
    }

    private void EnsureControlCreated()
    {
        if (_previewControl != null && !_previewControl.IsDisposed)
            return;

        _previewControl = new GodotPreviewControl();
        var handle = _previewControl.Handle;
        NativeMethods.SetParent(handle, _parentHwnd);
    }

    private void UpdateControlBounds()
    {
        if (_previewControl == null || _previewControl.IsDisposed)
            return;

        NativeMethods.MoveWindow(
            _previewControl.Handle,
            _windowRect.Left,
            _windowRect.Top,
            Math.Max(1, _windowRect.Width),
            Math.Max(1, _windowRect.Height),
            true);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Unload();
    }
}
