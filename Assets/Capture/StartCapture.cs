using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
 * Grabs the video stream from the capture card via Unity's WebCamTexture
 * and ensures deterministic cleanup of native GPU/UVC resources.
 */
public class StartCapture : MonoBehaviour
{
    public WebCamTexture webCameraTexture;
    public RawImage webCamImage;
    public CanvasScaler userCanvas;

    public Texture2D noSignalImage;
    public GameObject noCaptureCardConnected;

    public int targetFPS = 60;
    [HideInInspector] public float targetFPSFloat = 60f;

    public int requestedHeight = 1080;
    public int requestedWidth = 1920;

    public StartAudio startAudio;
    public AspectRatioDropdown aspectRatioDropdown;
    public VideoGameCaptureController videoGameCaptureController;

    public TMP_Text captureCardDropdownLabel;
    public TMP_Text resolutionDropdownLabel;
    public TMP_Text fpsDropdownLabel;

    public AspectRatioFitter aspectRatioFitter;

    private Coroutine _initWatchdogCoroutine;
    private bool _attemptedFallback1080p;

    public void ApplyCaptureSettings(string deviceName, int width, int height, float fps)
    {
        requestedWidth = width > 0 ? width : 1920;
        requestedHeight = height > 0 ? height : 1080;
        targetFPSFloat = fps > 0f ? fps : 60f;
        targetFPS = Mathf.RoundToInt(targetFPSFloat);
        _attemptedFallback1080p = false;

        setCaptureCard(deviceName);
    }

    public void setCaptureCard(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Equals("No Capture Card"))
        {
            ReleaseWebCamTexture();
            if (noCaptureCardConnected != null)
            {
                noCaptureCardConnected.SetActive(true);
            }
            if (captureCardDropdownLabel != null)
            {
                captureCardDropdownLabel.text = "No Capture Card";
            }
            return;
        }

        if (!IsDeviceAvailable(name))
        {
            Debug.LogWarning($"[VGC Capture] Capture card '{name}' not found among connected devices. Showing No Capture Card screen.");
            ReleaseWebCamTexture();
            if (noCaptureCardConnected != null)
            {
                noCaptureCardConnected.SetActive(true);
            }
            if (captureCardDropdownLabel != null)
            {
                captureCardDropdownLabel.text = "No Capture Card";
            }
            return;
        }

        if (noCaptureCardConnected != null)
        {
            noCaptureCardConnected.SetActive(false);
        }

        // Properly stop AND destroy any existing WebCamTexture to prevent native VRAM/driver leaks
        ReleaseWebCamTexture();

        int width = requestedWidth > 0 ? requestedWidth : 1920;
        int height = requestedHeight > 0 ? requestedHeight : 1080;
        float fpsToUse = targetFPSFloat > 0f ? targetFPSFloat : (targetFPS > 0 ? targetFPS : 60f);

        requestedWidth = width;
        requestedHeight = height;
        targetFPSFloat = fpsToUse;
        targetFPS = Mathf.RoundToInt(fpsToUse);

        webCameraTexture = new WebCamTexture(width, height);
        webCameraTexture.deviceName = name;
        webCameraTexture.requestedFPS = fpsToUse;

        if (webCamImage != null)
        {
            webCamImage.texture = webCameraTexture;
        }

        Debug.Log($"[VGC Capture] Starting '{name}' at {webCameraTexture.requestedWidth}x{webCameraTexture.requestedHeight} @ {fpsToUse.ToString(CultureInfo.InvariantCulture)} FPS");

        webCameraTexture.Play();

        UpdateLabels(name, width, height, fpsToUse);

        // Apply initial aspect ratio estimate immediately, then refine once the camera reports real dimensions (>16x16)
        if (aspectRatioDropdown != null)
        {
            aspectRatioDropdown.ReapplyCurrentAspectRatio();
        }
        else
        {
            SetNativeAspectFromWebcam(webCameraTexture);
        }

        _initWatchdogCoroutine = StartCoroutine(WaitForValidVideoFrame(name, width, height));
    }

    private IEnumerator WaitForValidVideoFrame(string deviceName, int reqWidth, int reqHeight)
    {
        float deadline = Time.unscaledTime + 3.0f;

        while (Time.unscaledTime < deadline)
        {
            if (webCameraTexture == null || !webCameraTexture.isPlaying)
            {
                yield break;
            }

            if (webCameraTexture.width > 16 && webCameraTexture.height > 16)
            {
                Debug.Log($"[VGC Capture] Active stream negotiated: {webCameraTexture.width}x{webCameraTexture.height}");
                _attemptedFallback1080p = false;

                if (aspectRatioDropdown != null)
                {
                    aspectRatioDropdown.ReapplyCurrentAspectRatio();
                }
                else
                {
                    SetNativeAspectFromWebcam(webCameraTexture);
                }
                yield break;
            }

            yield return null;
        }

        // Timeout: card failed to deliver valid dimensions (e.g. Elgato UVC blocking >1080p)
        if (webCameraTexture != null && webCameraTexture.width <= 16)
        {
            if (!_attemptedFallback1080p && (reqWidth > 1920 || reqHeight > 1080))
            {
                _attemptedFallback1080p = true;
                Debug.LogWarning($"[VGC Capture] '{deviceName}' returned no video signal at {reqWidth}x{reqHeight}. Automatically falling back to 1920x1080.");
                requestedWidth = 1920;
                requestedHeight = 1080;
                setCaptureCard(deviceName);

                if (videoGameCaptureController != null)
                {
                    videoGameCaptureController.SyncVideoUIControls();
                }
            }
            else
            {
                Debug.LogWarning($"[VGC Capture] '{deviceName}' did not deliver video frames within 3 seconds (reported size: {webCameraTexture.width}x{webCameraTexture.height}).");
            }
        }
    }

    private static bool IsDeviceAvailable(string deviceName)
    {
        WebCamDevice[] currentDevices = WebCamTexture.devices;
        for (int i = 0; i < currentDevices.Length; i++)
        {
            if (currentDevices[i].name == deviceName)
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateLabels(string deviceName, int width, int height, float fps)
    {
        if (captureCardDropdownLabel != null)
        {
            captureCardDropdownLabel.text = deviceName;
        }
        if (resolutionDropdownLabel != null)
        {
            resolutionDropdownLabel.text = width + " x " + height;
        }
        if (fpsDropdownLabel != null)
        {
            fpsDropdownLabel.text = FormatFps(fps);
        }
    }

    public static string FormatFps(float fps)
    {
        return Mathf.Approximately(fps, Mathf.Round(fps))
            ? Mathf.RoundToInt(fps).ToString(CultureInfo.InvariantCulture)
            : fps.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public void setFps(int fps)
    {
        setFpsFloat(fps);
    }

    public void setFpsFloat(float fps)
    {
        if (fps <= 0f) return;
        targetFPSFloat = fps;
        targetFPS = Mathf.RoundToInt(fps);
        reloadCaptureCardSettings();
    }

    public void setResolution(int widht, int hight)
    {
        if (widht <= 0 || hight <= 0) return;
        requestedHeight = hight;
        requestedWidth = widht;
        _attemptedFallback1080p = false;
        reloadCaptureCardSettings();
    }

    public void reloadCaptureCardSettings()
    {
        if (webCameraTexture != null && !string.IsNullOrEmpty(webCameraTexture.deviceName))
        {
            setCaptureCard(webCameraTexture.deviceName);
        }
    }

    public void SetAspect43()
    {
        if (aspectRatioFitter == null) return;
        aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspectRatioFitter.aspectRatio = 4f / 3f;
    }

    public void SetNativeAspectFromWebcam(WebCamTexture cam)
    {
        if (aspectRatioFitter == null) return;
        aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        if (cam != null && cam.width > 16 && cam.height > 16)
        {
            aspectRatioFitter.aspectRatio = (float)cam.width / cam.height;
        }
        else if (requestedWidth > 0 && requestedHeight > 0)
        {
            aspectRatioFitter.aspectRatio = (float)requestedWidth / requestedHeight;
        }
        else
        {
            aspectRatioFitter.aspectRatio = 16f / 9f;
        }
    }

    public void ReleaseWebCamTexture()
    {
        if (_initWatchdogCoroutine != null)
        {
            StopCoroutine(_initWatchdogCoroutine);
            _initWatchdogCoroutine = null;
        }

        if (webCameraTexture != null)
        {
            if (webCamImage != null && ReferenceEquals(webCamImage.texture, webCameraTexture))
            {
                webCamImage.texture = noSignalImage;
            }

            if (webCameraTexture.isPlaying)
            {
                webCameraTexture.Stop();
            }

            Destroy(webCameraTexture);
            webCameraTexture = null;
        }
    }

    private void OnApplicationQuit()
    {
        ReleaseWebCamTexture();
    }

    private void OnDestroy()
    {
        ReleaseWebCamTexture();
    }
}
