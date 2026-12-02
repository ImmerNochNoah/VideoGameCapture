using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsManager : MonoBehaviour
{
    public VideoGameCaptureController vgcc;

    public TMP_InputField latencyInput;
    public TMP_InputField bufferInput;

    public Slider latencySlider;
    public Slider bufferSlider;

    private Coroutine _bufferRestartDebounce;

    void Start()
    {
        SyncUI();
    }

    public void SyncUI()
    {
        if (vgcc == null || vgcc.audioPureFMOD == null) return;

        float latency = vgcc.audioPureFMOD.targetLatencySeconds;
        float buffer = vgcc.audioPureFMOD.bufferSizeSeconds;

        if (latencySlider != null)
        {
            latencySlider.SetValueWithoutNotify(latency);
        }
        if (bufferSlider != null)
        {
            bufferSlider.SetValueWithoutNotify(buffer);
        }
        if (latencyInput != null)
        {
            latencyInput.SetTextWithoutNotify(latency.ToString("0.###", CultureInfo.InvariantCulture));
        }
        if (bufferInput != null)
        {
            bufferInput.SetTextWithoutNotify(buffer.ToString("0.##", CultureInfo.InvariantCulture));
        }
    }

    public void SetLatency(float latency)
    {
        if (vgcc == null || vgcc.audioPureFMOD == null) return;

        float clamped = Mathf.Clamp(latency, AudioPureFMOD.MinLatencySeconds, AudioPureFMOD.MaxLatencySeconds);
        vgcc.audioPureFMOD.targetLatencySeconds = clamped;

        if (latencySlider != null)
        {
            latencySlider.SetValueWithoutNotify(clamped);
        }
        if (latencyInput != null)
        {
            latencyInput.SetTextWithoutNotify(clamped.ToString("0.###", CultureInfo.InvariantCulture));
        }
    }

    public void SetBuffer(float buffer)
    {
        if (vgcc == null || vgcc.audioPureFMOD == null) return;

        float clamped = Mathf.Clamp(buffer, AudioPureFMOD.MinBufferSeconds, AudioPureFMOD.MaxBufferSeconds);
        bool changed = !Mathf.Approximately(vgcc.audioPureFMOD.bufferSizeSeconds, clamped);
        vgcc.audioPureFMOD.bufferSizeSeconds = clamped;

        if (bufferSlider != null)
        {
            bufferSlider.SetValueWithoutNotify(clamped);
        }
        if (bufferInput != null)
        {
            bufferInput.SetTextWithoutNotify(clamped.ToString("0.##", CultureInfo.InvariantCulture));
        }

        // Buffer length requires reallocating FMOD's PCM ring buffer; debounce while dragging slider
        if (changed && isActiveAndEnabled && vgcc.audioPureFMOD.IsCapturing)
        {
            if (_bufferRestartDebounce != null)
            {
                StopCoroutine(_bufferRestartDebounce);
            }
            _bufferRestartDebounce = StartCoroutine(DebouncedAudioRestart());
        }
    }

    private IEnumerator DebouncedAudioRestart()
    {
        yield return new WaitForSecondsRealtime(0.35f);
        _bufferRestartDebounce = null;
        if (vgcc != null && vgcc.audioPureFMOD != null && vgcc.audioPureFMOD.IsCapturing)
        {
            vgcc.audioPureFMOD.RestartAudio();
        }
    }

    public void OnLatencyInputEndEdit(string rawInput)
    {
        if (vgcc == null || vgcc.audioPureFMOD == null) return;

        float validatedValue = vgcc.ValidateAndClamp(
            rawInput,
            AudioPureFMOD.MinLatencySeconds,
            AudioPureFMOD.MaxLatencySeconds,
            vgcc.audioPureFMOD.getDefaultLatency());
        SetLatency(validatedValue);
    }

    public void OnBufferInputEndEdit(string rawInput)
    {
        if (vgcc == null || vgcc.audioPureFMOD == null) return;

        float validatedValue = vgcc.ValidateAndClamp(
            rawInput,
            AudioPureFMOD.MinBufferSeconds,
            AudioPureFMOD.MaxBufferSeconds,
            vgcc.audioPureFMOD.getDefaultBufferSize());
        SetBuffer(validatedValue);
    }

    public void SetDefaultLatency()
    {
        if (vgcc != null && vgcc.audioPureFMOD != null)
        {
            SetLatency(vgcc.audioPureFMOD.getDefaultLatency());
        }
    }

    public void SetDefaultBuffer()
    {
        if (vgcc != null && vgcc.audioPureFMOD != null)
        {
            SetBuffer(vgcc.audioPureFMOD.getDefaultBufferSize());
        }
    }
}
