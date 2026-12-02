using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace VGC
{
    /// <summary>
    /// Saves the capture feed (not the window) as PNG at the card's native resolution, with the
    /// picture adjustments applied and without any UI. The GPU copy is read back asynchronously
    /// and the PNG is encoded and written on a worker thread, so taking a screenshot doesn't
    /// stall the frame.
    /// </summary>
    public sealed class ScreenshotService : MonoBehaviour
    {
        VgcApp _app;
        int _inFlight;

        public void Init(VgcApp app) => _app = app;

        public string Folder
        {
            get
            {
                string custom = _app.Settings.Data.screenshotFolder;
                if (!string.IsNullOrWhiteSpace(custom)) return custom;
                string pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                if (string.IsNullOrEmpty(pictures))
                    pictures = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
                return Path.Combine(pictures, "VideoGameCapture");
            }
        }

        public void Take()
        {
            var cap = _app.Capture;
            var src = cap.Texture;
            if (src == null || cap.Width <= 0 || cap.State != CaptureState.Live)
            {
                _app.ShowToast("Nothing to capture: no live video.", ToastKind.Warning);
                return;
            }
            if (_inFlight >= 3) return; // don't let key-repeat queue dozens of 4K readbacks

            int w = cap.Width, h = cap.Height;
            bool flip = src.videoVerticallyMirrored;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            Graphics.Blit(src, rt, _app.Presenter.Material);
            string path = NextPath();
            _app.Audio.PlayUiSound("SCREENSHOT");
            _inFlight++;

            if (!SystemInfo.supportsAsyncGPUReadback)
            {
                // Fallback for old OpenGL drivers: synchronous read, still encoded off-thread.
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                byte[] pixels = tex.GetRawTextureData();
                Destroy(tex);
                EncodeAndSave(pixels, w, h, flip, path);
                return;
            }

            AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, req =>
            {
                RenderTexture.ReleaseTemporary(rt);
                if (req.hasError)
                {
                    _inFlight--;
                    _app.ShowToast("Screenshot failed (GPU readback error).", ToastKind.Error);
                    return;
                }
                // The request's buffer is only valid inside this callback: copy it to a managed
                // array, which the worker thread can use safely.
                EncodeAndSave(req.GetData<byte>().ToArray(), w, h, flip, path);
            });
        }

        void EncodeAndSave(byte[] pixels, int w, int h, bool flip, string path)
        {
            Task.Run(() =>
            {
                string error = null;
                try
                {
                    if (flip) FlipRows(pixels, w, h);
                    byte[] png = ImageConversion.EncodeArrayToPNG(pixels, GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h);
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, png);
                }
                catch (Exception e)
                {
                    error = e.Message;
                }

                VgcApp.RunOnMainThread(() =>
                {
                    _inFlight--;
                    if (error != null)
                        _app.ShowToast("Couldn't save screenshot: " + error, ToastKind.Error);
                    else
                        _app.ShowToast($"Screenshot saved: {Path.GetFileName(path)}", ToastKind.Success,
                            "Open folder", () => VgcApp.OpenFolder(Path.GetDirectoryName(path)));
                });
            });
        }

        static void FlipRows(byte[] pixels, int w, int h)
        {
            int stride = w * 4;
            var tmp = new byte[stride];
            for (int y = 0; y < h / 2; y++)
            {
                int a = y * stride, b = (h - 1 - y) * stride;
                Buffer.BlockCopy(pixels, a, tmp, 0, stride);
                Buffer.BlockCopy(pixels, b, pixels, a, stride);
                Buffer.BlockCopy(tmp, 0, pixels, b, stride);
            }
        }

        string NextPath()
        {
            string folder = Folder;
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string path = Path.Combine(folder, $"VGC_{stamp}.png");
            for (int i = 2; File.Exists(path); i++)
                path = Path.Combine(folder, $"VGC_{stamp}_{i}.png");
            return path;
        }
    }
}
