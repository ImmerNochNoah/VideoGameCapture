using UnityEngine;
using UnityEngine.UI;

namespace VGC
{
    /// <summary>
    /// Renders the capture texture full-window. It uses a "Screen Space - Camera" canvas on a dedicated
    /// camera, so the video is drawn in the camera pass and the UI Toolkit overlay always renders on top.
    /// Layout (fit/fill/stretch/integer, aspect) is computed in pixels and only recalculated when the
    /// window size, video format or settings change.
    /// </summary>
    public sealed class VideoPresenter : MonoBehaviour
    {
        static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
        static readonly int ContrastId = Shader.PropertyToID("_Contrast");
        static readonly int SaturationId = Shader.PropertyToID("_Saturation");

        public Material Material { get; private set; }

        VgcApp _app;
        Camera _camera;
        RawImage _image;
        RectTransform _rect;
        int _lastScreenW, _lastScreenH;

        public void Init(VgcApp app)
        {
            _app = app;
            BuildRenderingObjects();

            app.Capture.FormatChanged += Relayout;
            app.Capture.StateChanged += Relayout;
            app.Settings.Changed += ApplySettings;
            ApplySettings();
        }

        void BuildRenderingObjects()
        {
            const int layer = 5; // built-in "UI" layer
            var camGo = new GameObject("VGC Video Camera");
            camGo.transform.SetParent(transform, false);
            _camera = camGo.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.black;
            _camera.cullingMask = 1 << layer;
            _camera.orthographic = true;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 10f;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.useOcclusionCulling = false;

            var canvasGo = new GameObject("VGC Video Canvas") { layer = layer };
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1f;
            canvas.pixelPerfect = false;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            var imgGo = new GameObject("Video") { layer = layer };
            imgGo.transform.SetParent(canvasGo.transform, false);
            _image = imgGo.AddComponent<RawImage>();
            _image.raycastTarget = false;
            _rect = _image.rectTransform;
            _rect.anchorMin = _rect.anchorMax = _rect.pivot = new Vector2(0.5f, 0.5f);

            var shader = Resources.Load<Shader>("VGC/VGC_Capture");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogError("[VGC] VGC/Capture shader missing or unsupported; picture adjustments disabled.");
                shader = Shader.Find("UI/Default");
            }
            Material = new Material(shader) { name = "VGC Capture (runtime)" };
            _image.material = Material;
            _image.enabled = false;
        }

        void Update()
        {
            if (_app == null) return;
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH) Relayout();
        }

        void ApplySettings()
        {
            var s = _app.Settings.Data;
            Material.SetFloat(BrightnessId, s.brightness);
            Material.SetFloat(ContrastId, s.contrast);
            Material.SetFloat(SaturationId, s.saturation);
            SetKeyword("VGC_RANGE_EXPAND", s.rangeMode == (int)ColorRange.Expand);
            SetKeyword("VGC_RANGE_COMPRESS", s.rangeMode == (int)ColorRange.Compress);
            bool neutral = Mathf.Approximately(s.brightness, 0f) && Mathf.Approximately(s.contrast, 1f) && Mathf.Approximately(s.saturation, 1f);
            SetKeyword("VGC_ADJUST", !neutral);
            _app.Capture.ApplyFilterMode();
            Relayout();
        }

        void SetKeyword(string keyword, bool on)
        {
            if (on) Material.EnableKeyword(keyword);
            else Material.DisableKeyword(keyword);
        }

        /// <summary>Source aspect ratio after the user's aspect override.</summary>
        public float DisplayAspect
        {
            get
            {
                var cap = _app.Capture;
                switch ((AspectMode)_app.Settings.Data.aspectMode)
                {
                    case AspectMode.Wide16x9: return 16f / 9f;
                    case AspectMode.Classic4x3: return 4f / 3f;
                    default: return cap.Width > 0 && cap.Height > 0 ? (float)cap.Width / cap.Height : 16f / 9f;
                }
            }
        }

        void Relayout()
        {
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;

            var cap = _app.Capture;
            var tex = cap.Texture;
            bool visible = tex != null && cap.Width > 0 && cap.State != CaptureState.Error;
            _image.enabled = visible;
            _image.texture = tex;
            if (!visible) return;

            _image.uvRect = tex.videoVerticallyMirrored ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);

            float sw = _lastScreenW, sh = _lastScreenH;
            float aspect = DisplayAspect;
            Vector2 size;
            switch ((VideoScale)_app.Settings.Data.scaleMode)
            {
                case VideoScale.Stretch:
                    size = new Vector2(sw, sh);
                    break;
                case VideoScale.Fill:
                    size = sw / sh > aspect ? new Vector2(sw, sw / aspect) : new Vector2(sh * aspect, sh);
                    break;
                case VideoScale.Integer:
                {
                    float srcH = cap.Height;
                    float srcW = srcH * aspect;
                    int k = Mathf.Max(1, Mathf.FloorToInt(Mathf.Min(sw / srcW, sh / srcH)));
                    // If even 1x doesn't fit, fall back to fit so nothing is cropped.
                    size = (srcW > sw || srcH > sh)
                        ? (sw / sh > aspect ? new Vector2(sh * aspect, sh) : new Vector2(sw, sw / aspect))
                        : new Vector2(srcW * k, srcH * k);
                    break;
                }
                default: // Fit
                    size = sw / sh > aspect ? new Vector2(sh * aspect, sh) : new Vector2(sw, sw / aspect);
                    break;
            }
            _rect.sizeDelta = new Vector2(Mathf.Round(size.x), Mathf.Round(size.y));
            _rect.anchoredPosition = Vector2.zero;
        }

        void OnDestroy()
        {
            if (Material != null) Destroy(Material);
        }
    }
}
