using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runtime GPU video pipeline for VGC Retro Support:
/// - Applies Point/Bilinear FilterMode to WebCamTexture
/// - Drives GPU Deinterlacing uniforms (Off, Blend, Bob 2x, Motion-Adaptive with lazy ping-pong RenderTextures)
/// - Applies active RetroPack shader uniforms, optional 256x16 Color LUT, and optional PNG Bezel overlay.
/// </summary>
public class RetroVideoPipeline : MonoBehaviour
{
    public StartCapture startCapture;
    public CcColorController colorController;
    public RetroPackManager packManager;

    [Header("Optional Bezel Overlay (CaptureCanvas)")]
    public RawImage bezelOverlayImage;
    public AspectRatioFitter bezelAspectFitter;

    public DeinterlaceMode CurrentDeinterlaceMode { get; private set; } = DeinterlaceMode.Off;
    public FieldOrderMode CurrentFieldOrderMode { get; private set; } = FieldOrderMode.TopFieldFirst;
    public ScalingFilterMode CurrentScalingFilterMode { get; private set; } = ScalingFilterMode.Smooth;
    public string CurrentPackId { get; private set; } = RetroPackManager.NonePackId;

    private RenderTexture _historyRtA;
    private RenderTexture _historyRtB;
    private bool _useRtAAsPrevious = true;
    private bool _hasValidHistoryFrame;
    private int _historyWidth;
    private int _historyHeight;

    private int _bobFieldParity;
    private bool _bobPendingSecondField;

    private Texture2D _activeLutTexture;
    private Texture2D _activeBezelTexture;
    private bool _subscribedToCapture;

    private void OnEnable()
    {
        EnsureSubscribed();
    }

    private void Start()
    {
        EnsureSubscribed();
        if (packManager != null)
        {
            packManager.Initialize();
        }
        ApplyAllToMaterial();
    }

    private void EnsureSubscribed()
    {
        if (!_subscribedToCapture && startCapture != null)
        {
            startCapture.OnWebCamTextureCreated += HandleWebCamTextureCreated;
            _subscribedToCapture = true;
        }
    }

    private void HandleWebCamTextureCreated(WebCamTexture tex)
    {
        _hasValidHistoryFrame = false;
        _bobFieldParity = 0;
        _bobPendingSecondField = false;

        if (tex != null)
        {
            ApplyScalingFilterToTexture(tex);
        }
        else
        {
            ReleaseHistoryRenderTextures();
        }

        ApplyDeinterlaceUniforms();
    }

    public void ApplySettings(DeinterlaceMode deinterlace, FieldOrderMode fieldOrder, ScalingFilterMode scalingFilter, string packId)
    {
        CurrentDeinterlaceMode = deinterlace;
        CurrentFieldOrderMode = fieldOrder;
        CurrentScalingFilterMode = scalingFilter;
        CurrentPackId = string.IsNullOrEmpty(packId) ? RetroPackManager.NonePackId : packId;

        if (CurrentDeinterlaceMode != DeinterlaceMode.MotionAdaptive)
        {
            ReleaseHistoryRenderTextures();
        }

        if (startCapture != null && startCapture.webCameraTexture != null)
        {
            ApplyScalingFilterToTexture(startCapture.webCameraTexture);
        }

        ApplyDeinterlaceUniforms();
        ApplyRetroPack(CurrentPackId);
    }

    public void SetDeinterlaceMode(DeinterlaceMode mode)
    {
        CurrentDeinterlaceMode = mode;
        _hasValidHistoryFrame = false;
        _bobFieldParity = 0;
        _bobPendingSecondField = false;

        if (mode != DeinterlaceMode.MotionAdaptive)
        {
            ReleaseHistoryRenderTextures();
        }

        ApplyDeinterlaceUniforms();
        Debug.Log($"[VGC Retro] Deinterlace mode set to: {mode}");
    }

    public void SetFieldOrderMode(FieldOrderMode mode)
    {
        CurrentFieldOrderMode = mode;
        ApplyDeinterlaceUniforms();
        Debug.Log($"[VGC Retro] Field order set to: {mode}");
    }

    public void SetScalingFilterMode(ScalingFilterMode mode)
    {
        CurrentScalingFilterMode = mode;
        if (startCapture != null && startCapture.webCameraTexture != null)
        {
            ApplyScalingFilterToTexture(startCapture.webCameraTexture);
        }
        Debug.Log($"[VGC Retro] Scaling filter set to: {mode}");
    }

    public void ApplyRetroPack(string packId)
    {
        CurrentPackId = string.IsNullOrEmpty(packId) ? RetroPackManager.NonePackId : packId;

        if (packManager != null)
        {
            packManager.Initialize();
        }

        RetroPackEntry entry = packManager != null
            ? packManager.FindPackById(CurrentPackId)
            : RetroPackEntry.CreateNone();

        CurrentPackId = entry.Id;

        ReleaseLoadedPackTextures();

        Material mat = GetCaptureMaterial();
        if (entry.IsNone || entry.Preset == null)
        {
            if (mat != null)
            {
                mat.SetFloat("_RetroEnabled", 0f);
                mat.SetFloat("_RetroLutStrength", 0f);
                mat.SetTexture("_RetroLutTex", Texture2D.whiteTexture);
            }

            UpdateBezelOverlay(null, 0f, false);
            Debug.Log("[VGC Retro] Retro Pack disabled (None).");
            return;
        }

        RetroPackPreset p = entry.Preset;
        if (packManager != null)
        {
            packManager.LoadPackTextures(entry, out _activeLutTexture, out _activeBezelTexture);
        }

        if (mat != null)
        {
            mat.SetFloat("_RetroEnabled", 1f);
            mat.SetFloat("_RetroCurvature", Mathf.Clamp01(p.curvature));
            mat.SetFloat("_RetroCornerRadius", Mathf.Clamp(p.cornerRadius, 0f, 0.15f));
            mat.SetFloat("_RetroVignette", Mathf.Clamp01(p.vignette));
            mat.SetFloat("_RetroScanlineStrength", Mathf.Clamp01(p.scanlineStrength));
            mat.SetFloat("_RetroScanlineDensity", Mathf.Clamp(p.scanlineDensity, 60f, 1080f));
            mat.SetFloat("_RetroMaskType", Mathf.Clamp(p.maskType, 0, 3));
            mat.SetFloat("_RetroMaskStrength", Mathf.Clamp01(p.maskStrength));
            mat.SetFloat("_RetroChromaShift", Mathf.Clamp(p.chromaShift, 0f, 0.015f));
            mat.SetFloat("_RetroCompositeBleed", Mathf.Clamp01(p.compositeBleed));
            mat.SetFloat("_RetroHalation", Mathf.Clamp01(p.halation));
            mat.SetFloat("_RetroNoise", Mathf.Clamp(p.noise, 0f, 0.25f));
            mat.SetFloat("_RetroLcdGrid", Mathf.Clamp01(p.lcdGrid));
            mat.SetFloat("_RetroPixelScale", Mathf.Max(0f, p.pixelScale));

            if (_activeLutTexture != null && p.lutStrength > 0.001f)
            {
                mat.SetTexture("_RetroLutTex", _activeLutTexture);
                mat.SetFloat("_RetroLutStrength", Mathf.Clamp01(p.lutStrength));
            }
            else
            {
                mat.SetTexture("_RetroLutTex", Texture2D.whiteTexture);
                mat.SetFloat("_RetroLutStrength", 0f);
            }
        }

        UpdateBezelOverlay(_activeBezelTexture, Mathf.Clamp01(p.bezelOpacity), p.bezelPreserveAspect);
        Debug.Log($"[VGC Retro] Applied Retro Pack: {entry.DisplayName} (LUT: {_activeLutTexture != null}, Bezel: {_activeBezelTexture != null})");
    }

    private void LateUpdate()
    {
        if (CurrentDeinterlaceMode != DeinterlaceMode.Bob &&
            CurrentDeinterlaceMode != DeinterlaceMode.MotionAdaptive)
        {
            return;
        }

        if (startCapture == null || startCapture.webCameraTexture == null)
        {
            return;
        }

        WebCamTexture cam = startCapture.webCameraTexture;
        if (!cam.isPlaying || cam.width <= 16 || cam.height <= 16)
        {
            return;
        }

        Material mat = GetCaptureMaterial();
        if (mat == null)
        {
            return;
        }

        // Bob (2x) alternates Top & Bottom field between capture updates for smooth 50/59.94 field motion
        if (CurrentDeinterlaceMode == DeinterlaceMode.Bob)
        {
            if (cam.didUpdateThisFrame)
            {
                _bobFieldParity = 0;
                _bobPendingSecondField = true;
            }
            else if (_bobPendingSecondField)
            {
                _bobFieldParity = 1;
                _bobPendingSecondField = false;
            }

            mat.SetFloat("_BobFieldParity", _bobFieldParity);
            return;
        }

        // Motion-Adaptive (Yadif-lite): ping-pong previous frame RenderTexture on GPU
        if (CurrentDeinterlaceMode == DeinterlaceMode.MotionAdaptive)
        {
            EnsureHistoryRenderTextures(cam.width, cam.height);

            if (cam.didUpdateThisFrame)
            {
                RenderTexture prevRt = _useRtAAsPrevious ? _historyRtA : _historyRtB;
                RenderTexture currRt = _useRtAAsPrevious ? _historyRtB : _historyRtA;

                if (_hasValidHistoryFrame && prevRt != null)
                {
                    mat.SetTexture("_PrevFrameTex", prevRt);
                    mat.SetFloat("_HasPrevFrame", 1f);
                    mat.SetFloat("_PrevFrameFlipY", cam.videoVerticallyMirrored ? 1f : 0f);
                }
                else
                {
                    mat.SetFloat("_HasPrevFrame", 0f);
                }

                if (currRt != null)
                {
                    Graphics.Blit(cam, currRt);
                    _useRtAAsPrevious = !_useRtAAsPrevious;
                    _hasValidHistoryFrame = true;
                }
            }
        }
    }

    private void ApplyAllToMaterial()
    {
        if (startCapture != null && startCapture.webCameraTexture != null)
        {
            ApplyScalingFilterToTexture(startCapture.webCameraTexture);
        }
        ApplyDeinterlaceUniforms();
        ApplyRetroPack(CurrentPackId);
    }

    private void ApplyDeinterlaceUniforms()
    {
        Material mat = GetCaptureMaterial();
        if (mat == null) return;

        mat.SetFloat("_DeinterlaceMode", (float)CurrentDeinterlaceMode);
        mat.SetFloat("_FieldOrder", (float)CurrentFieldOrderMode);
        mat.SetFloat("_BobFieldParity", _bobFieldParity);
        if (CurrentDeinterlaceMode != DeinterlaceMode.MotionAdaptive || !_hasValidHistoryFrame)
        {
            mat.SetFloat("_HasPrevFrame", 0f);
        }
    }

    private void ApplyScalingFilterToTexture(WebCamTexture tex)
    {
        if (tex == null) return;
        tex.filterMode = CurrentScalingFilterMode == ScalingFilterMode.Sharp
            ? FilterMode.Point
            : FilterMode.Bilinear;
    }

    private void UpdateBezelOverlay(Texture2D bezelTex, float opacity, bool preserveAspect)
    {
        if (bezelOverlayImage == null)
        {
            return;
        }

        if (bezelTex == null || opacity <= 0.001f)
        {
            bezelOverlayImage.texture = null;
            bezelOverlayImage.gameObject.SetActive(false);
            return;
        }

        bezelOverlayImage.texture = bezelTex;
        bezelOverlayImage.color = new Color(1f, 1f, 1f, opacity);
        bezelOverlayImage.raycastTarget = false;

        if (bezelAspectFitter != null)
        {
            bezelAspectFitter.enabled = preserveAspect;
            if (preserveAspect && bezelTex.height > 0)
            {
                bezelAspectFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                bezelAspectFitter.aspectRatio = (float)bezelTex.width / bezelTex.height;
            }
        }

        bezelOverlayImage.gameObject.SetActive(true);
    }

    private void EnsureHistoryRenderTextures(int width, int height)
    {
        if (_historyRtA != null && _historyRtB != null && _historyWidth == width && _historyHeight == height)
        {
            return;
        }

        ReleaseHistoryRenderTextures();

        _historyWidth = width;
        _historyHeight = height;

        _historyRtA = CreateHistoryRT(width, height, "VGC_Deinterlace_HistoryA");
        _historyRtB = CreateHistoryRT(width, height, "VGC_Deinterlace_HistoryB");
        _useRtAAsPrevious = true;
        _hasValidHistoryFrame = false;
    }

    private static RenderTexture CreateHistoryRT(int width, int height, string rtName)
    {
        RenderTexture rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
        {
            name = rtName,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = false,
            autoGenerateMips = false
        };
        rt.Create();
        return rt;
    }

    private void ReleaseHistoryRenderTextures()
    {
        Material mat = GetCaptureMaterial();
        if (mat != null)
        {
            mat.SetFloat("_HasPrevFrame", 0f);
            mat.SetTexture("_PrevFrameTex", Texture2D.blackTexture);
        }

        if (_historyRtA != null)
        {
            _historyRtA.Release();
            Destroy(_historyRtA);
            _historyRtA = null;
        }

        if (_historyRtB != null)
        {
            _historyRtB.Release();
            Destroy(_historyRtB);
            _historyRtB = null;
        }

        _hasValidHistoryFrame = false;
        _historyWidth = 0;
        _historyHeight = 0;
    }

    private void ReleaseLoadedPackTextures()
    {
        if (_activeLutTexture != null)
        {
            Destroy(_activeLutTexture);
            _activeLutTexture = null;
        }

        if (_activeBezelTexture != null)
        {
            Destroy(_activeBezelTexture);
            _activeBezelTexture = null;
        }
    }

    private Material GetCaptureMaterial()
    {
        return colorController != null ? colorController.GetOrCreateCaptureMaterial() : null;
    }

    private void OnDestroy()
    {
        if (_subscribedToCapture && startCapture != null)
        {
            startCapture.OnWebCamTextureCreated -= HandleWebCamTextureCreated;
            _subscribedToCapture = false;
        }

        ReleaseHistoryRenderTextures();
        ReleaseLoadedPackTextures();
    }
}
