using FMOD;
using FMODUnity;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class AudioPureFMOD : MonoBehaviour
{
    public const float MinLatencySeconds = 0.01f;
    public const float MaxLatencySeconds = 0.20f;
    public const float MinBufferSeconds = 0.50f;
    public const float MaxBufferSeconds = 5.00f;
    public const float MaxVolume = 1.50f; // Supports up to 150% volume boost

    // Range(0.01f, 0.20f) - The delay in seconds before the sound plays.
    public float targetLatencySeconds = 0.08f;

    // Range(0.5f, 5.0f) - How much audio is kept in the ring buffer.
    public float bufferSizeSeconds = 1f;

    // Range(0f, 1.5f)
    public float volume = 1.0f;

    public string lastUsedAudioSource;
    public string lastUsedAudioOutput;
    public TMP_Text audioInputdropdownLabel;
    public TMP_Text audioOutputdropdownLabel;

    private FMOD.Sound _captureSound;
    private FMOD.Channel _captureChannel;
    private int _recordDeviceIndex = -1;
    private Coroutine _captureCoroutine;

    public bool IsCapturing => _recordDeviceIndex >= 0;
    public int CurrentRecordDeviceIndex => _recordDeviceIndex;

    public void ApplyAudioConfig(int outputDeviceIndex, int recordDeviceIndex, float latencySeconds, float bufferSeconds, float initialVolume)
    {
        StopCapture();

        bufferSizeSeconds = Mathf.Clamp(bufferSeconds > 0f ? bufferSeconds : getDefaultBufferSize(), MinBufferSeconds, MaxBufferSeconds);
        targetLatencySeconds = Mathf.Clamp(latencySeconds > 0f ? latencySeconds : getDefaultLatency(), MinLatencySeconds, MaxLatencySeconds);
        SetVolume(initialVolume);

        if (outputDeviceIndex >= 0)
        {
            SetAudioOutputDeviceInternal(outputDeviceIndex, restartCapture: false);
        }

        if (recordDeviceIndex >= 0)
        {
            StartCaptureEngine(recordDeviceIndex);
        }
        else
        {
            lastUsedAudioSource = "No Audio Input";
            if (audioInputdropdownLabel != null)
            {
                audioInputdropdownLabel.text = "No Audio Input";
            }
        }
    }

    public void StartCaptureEngine(int fmodDeviceIndex)
    {
        StopCapture();

        if (!RuntimeManager.IsInitialized)
        {
            Debug.LogWarning("[FMOD] RuntimeManager is not initialized yet.");
            return;
        }

        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        FMOD.RESULT countRes = coreSystem.getRecordNumDrivers(out int numRecordDrivers, out _);
        if (countRes != FMOD.RESULT.OK || fmodDeviceIndex < 0 || fmodDeviceIndex >= numRecordDrivers)
        {
            Debug.LogWarning($"[FMOD] Audio input index {fmodDeviceIndex} is unavailable (drivers found: {numRecordDrivers}).");
            if (audioInputdropdownLabel != null)
            {
                audioInputdropdownLabel.text = "No Audio Input";
            }
            return;
        }

        FMOD.RESULT infoRes = coreSystem.getRecordDriverInfo(
            fmodDeviceIndex,
            out string deviceName,
            256,
            out _,
            out int sampleRate,
            out _,
            out int channels,
            out FMOD.DRIVER_STATE state);

        if (infoRes != FMOD.RESULT.OK)
        {
            Debug.LogError($"[FMOD] Failed to query record driver {fmodDeviceIndex}: {infoRes}");
            return;
        }

        if ((state & FMOD.DRIVER_STATE.CONNECTED) == 0)
        {
            Debug.LogWarning($"[FMOD] Record device '{deviceName}' does not report CONNECTED flag; attempting capture anyway.");
        }

        // Fallbacks for UVC/UAC capture cards that report 0Hz or 0 channels before stream open
        if (sampleRate <= 0) sampleRate = 48000;
        if (channels <= 0) channels = 2;

        bufferSizeSeconds = Mathf.Clamp(bufferSizeSeconds, MinBufferSeconds, MaxBufferSeconds);
        targetLatencySeconds = Mathf.Clamp(targetLatencySeconds, MinLatencySeconds, Mathf.Min(MaxLatencySeconds, bufferSizeSeconds * 0.45f));

        uint bufferSamples = (uint)Mathf.Max(sampleRate / 2, Mathf.RoundToInt(sampleRate * bufferSizeSeconds));

        FMOD.CREATESOUNDEXINFO exinfo = new FMOD.CREATESOUNDEXINFO
        {
            cbsize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(FMOD.CREATESOUNDEXINFO)),
            numchannels = channels,
            format = FMOD.SOUND_FORMAT.PCM16,
            defaultfrequency = sampleRate,
            length = bufferSamples * sizeof(short) * (uint)channels
        };

        FMOD.RESULT createRes = coreSystem.createSound(
            "FMOD_Capture",
            FMOD.MODE.OPENUSER | FMOD.MODE.LOOP_NORMAL | FMOD.MODE._2D,
            ref exinfo,
            out _captureSound);

        if (createRes != FMOD.RESULT.OK)
        {
            Debug.LogError($"[FMOD] createSound failed for '{deviceName}': {createRes}");
            ReleaseCaptureSound();
            return;
        }

        FMOD.RESULT recRes = coreSystem.recordStart(fmodDeviceIndex, _captureSound, true);
        if (recRes != FMOD.RESULT.OK)
        {
            Debug.LogError($"[FMOD] recordStart failed for '{deviceName}' (index {fmodDeviceIndex}): {recRes}");
            ReleaseCaptureSound();
            return;
        }

        _recordDeviceIndex = fmodDeviceIndex;
        lastUsedAudioSource = deviceName;

        if (audioInputdropdownLabel != null)
        {
            audioInputdropdownLabel.text = lastUsedAudioSource;
        }

        _captureCoroutine = StartCoroutine(WaitAndPlay(sampleRate, bufferSamples));
    }

    private IEnumerator WaitAndPlay(int sampleRate, uint bufferSamples)
    {
        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        uint safeDelaySamples = (uint)Mathf.Clamp(
            Mathf.RoundToInt(sampleRate * targetLatencySeconds),
            Mathf.Max(32, sampleRate / 200),
            (int)(bufferSamples / 2));

        uint recordPosition = 0;
        while (recordPosition < safeDelaySamples)
        {
            if (_recordDeviceIndex < 0 || !_captureSound.hasHandle())
            {
                yield break;
            }

            FMOD.RESULT posRes = coreSystem.getRecordPosition(_recordDeviceIndex, out recordPosition);
            if (posRes != FMOD.RESULT.OK)
            {
                Debug.LogWarning($"[FMOD] Stopping WaitAndPlay because getRecordPosition returned {posRes}.");
                StopCapture();
                yield break;
            }

            yield return null;
        }

        FMOD.RESULT playRes = coreSystem.playSound(_captureSound, default, true, out _captureChannel);
        if (playRes != FMOD.RESULT.OK || !_captureChannel.hasHandle())
        {
            Debug.LogError($"[FMOD] playSound failed: {playRes}");
            StopCapture();
            yield break;
        }

        coreSystem.getRecordPosition(_recordDeviceIndex, out uint currentRecordPos);
        uint startPlayPos = (currentRecordPos + bufferSamples - safeDelaySamples) % bufferSamples;

        _captureChannel.setPosition(startPlayPos, FMOD.TIMEUNIT.PCM);
        _captureChannel.setVolume(volume);
        _captureChannel.setPaused(false);

        yield return MonitorDrift(sampleRate, bufferSamples, safeDelaySamples);
    }

    private IEnumerator MonitorDrift(int sampleRate, uint bufferSamples, uint idealDelay)
    {
        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        float baseFrequency = sampleRate;
        var waitInterval = new WaitForSecondsRealtime(0.1f);

        while (_recordDeviceIndex >= 0 && _captureChannel.hasHandle() && _captureSound.hasHandle())
        {
            // Recover automatically if Windows WASAPI / Linux audio dropped recording on Alt-Tab or device glitch
            if (coreSystem.isRecording(_recordDeviceIndex, out bool isRec) == FMOD.RESULT.OK && !isRec)
            {
                Debug.LogWarning("[VGC Audio] Recording stopped unexpectedly (e.g. focus/driver reset). Recovering...");
                if (coreSystem.recordStart(_recordDeviceIndex, _captureSound, true) != FMOD.RESULT.OK)
                {
                    StopCapture();
                    yield break;
                }
            }

            // Recompute bounds dynamically if user adjusted targetLatencySeconds in UI
            idealDelay = (uint)Mathf.Clamp(
                Mathf.RoundToInt(sampleRate * targetLatencySeconds),
                Mathf.Max(32, sampleRate / 200),
                (int)(bufferSamples / 2));

            uint minSafeDistance = (uint)Mathf.Min(idealDelay / 3u, (uint)Mathf.Max(64, Mathf.RoundToInt(sampleRate * 0.004f)));
            uint maxSafeDistance = (uint)Mathf.Min(
                bufferSamples - (uint)Mathf.Max(128, sampleRate / 50),
                Mathf.Max(Mathf.RoundToInt(idealDelay * 2.5f), Mathf.RoundToInt(sampleRate * 0.15f)));

            if (coreSystem.getRecordPosition(_recordDeviceIndex, out uint recordPos) != FMOD.RESULT.OK ||
                _captureChannel.getPosition(out uint playPos, FMOD.TIMEUNIT.PCM) != FMOD.RESULT.OK)
            {
                break;
            }

            uint distance = (recordPos >= playPos)
                ? (recordPos - playPos)
                : (bufferSamples - playPos + recordPos);

            if (distance < minSafeDistance || distance > maxSafeDistance)
            {
                Debug.LogWarning($"[VGC Audio] Drift out of bounds ({distance} samples, target {idealDelay}). Performing clean resync.");
                uint newPlayPos = (recordPos + bufferSamples - idealDelay) % bufferSamples;
                _captureChannel.setPosition(newPlayPos, FMOD.TIMEUNIT.PCM);
                _captureChannel.setFrequency(baseFrequency);
            }
            else if (distance < (uint)(idealDelay * 0.80f))
            {
                _captureChannel.setFrequency(baseFrequency * 0.9985f);
            }
            else if (distance > (uint)(idealDelay * 1.20f))
            {
                _captureChannel.setFrequency(baseFrequency * 1.0015f);
            }
            else
            {
                _captureChannel.setFrequency(baseFrequency);
            }

            yield return waitInterval;
        }
    }

    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp(newVolume, 0f, MaxVolume);
        if (_captureChannel.hasHandle())
        {
            _captureChannel.setVolume(volume);
        }
    }

    public void StopCapture()
    {
        if (_captureCoroutine != null)
        {
            StopCoroutine(_captureCoroutine);
            _captureCoroutine = null;
        }
        StopAllCoroutines();

        bool hadActiveResources = _recordDeviceIndex != -1 || _captureChannel.hasHandle() || _captureSound.hasHandle();

        if (_captureChannel.hasHandle())
        {
            _captureChannel.setVolume(0f);
            _captureChannel.setPaused(true);
            _captureChannel.stop();
            _captureChannel.clearHandle();
        }

        if (_recordDeviceIndex >= 0 && RuntimeManager.IsInitialized)
        {
            RuntimeManager.CoreSystem.recordStop(_recordDeviceIndex);
        }

        ReleaseCaptureSound();
        _recordDeviceIndex = -1;

        if (hadActiveResources)
        {
            Debug.Log("[FMOD] The capture stream has been completely shut down.");
        }
    }

    private void ReleaseCaptureSound()
    {
        if (_captureSound.hasHandle())
        {
            _captureSound.release();
            _captureSound.clearHandle();
        }
    }

    public void RestartAudio()
    {
        if (_recordDeviceIndex >= 0)
        {
            int lastDeviceIndex = _recordDeviceIndex;
            StopCapture();
            StartCaptureEngine(lastDeviceIndex);
        }
    }

    public List<string> getAudioSources()
    {
        List<string> options = new List<string>();
        if (!RuntimeManager.IsInitialized) return options;

        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        if (coreSystem.getRecordNumDrivers(out int numRecordDrivers, out _) != FMOD.RESULT.OK)
        {
            return options;
        }

        for (int i = 0; i < numRecordDrivers; i++)
        {
            if (coreSystem.getRecordDriverInfo(i, out string name, 256, out _, out _, out _, out _, out _) == FMOD.RESULT.OK)
            {
                options.Add(name);
            }
        }
        return options;
    }

    public List<string> getOutputSources()
    {
        List<string> options = new List<string>();
        if (!RuntimeManager.IsInitialized) return options;

        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        if (coreSystem.getNumDrivers(out int numDrivers) != FMOD.RESULT.OK)
        {
            return options;
        }

        for (int i = 0; i < numDrivers; i++)
        {
            if (coreSystem.getDriverInfo(i, out string name, 256, out _, out _, out _, out _) == FMOD.RESULT.OK)
            {
                options.Add(name);
            }
        }
        return options;
    }

    public string getOutputSourceById(int id)
    {
        if (!RuntimeManager.IsInitialized || id < 0) return string.Empty;

        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        if (coreSystem.getDriverInfo(id, out string name, 256, out _, out _, out _, out _) == FMOD.RESULT.OK)
        {
            return name;
        }
        return string.Empty;
    }

    public void SetAudioOutputDevice(int deviceIndex)
    {
        SetAudioOutputDeviceInternal(deviceIndex, restartCapture: true);
    }

    private void SetAudioOutputDeviceInternal(int deviceIndex, bool restartCapture)
    {
        if (!RuntimeManager.IsInitialized) return;

        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        if (coreSystem.getNumDrivers(out int numDrivers) != FMOD.RESULT.OK || deviceIndex < 0 || deviceIndex >= numDrivers)
        {
            Debug.LogWarning($"[FMOD] Invalid audio output device index: {deviceIndex}");
            return;
        }

        FMOD.RESULT result = coreSystem.setDriver(deviceIndex);
        if (result == FMOD.RESULT.OK)
        {
            coreSystem.getDriverInfo(deviceIndex, out lastUsedAudioOutput, 256, out _, out _, out _, out _);
            Debug.Log($"[FMOD] Audio output switched to index {deviceIndex}: '{lastUsedAudioOutput}'");

            if (audioOutputdropdownLabel != null)
            {
                audioOutputdropdownLabel.text = lastUsedAudioOutput;
            }

            if (restartCapture && _recordDeviceIndex >= 0)
            {
                Debug.Log("[FMOD] Restarting audio capture after output device switch.");
                RestartAudio();
            }
        }
        else
        {
            Debug.LogError($"[FMOD] Error when switching audio output to index {deviceIndex}: {result}");
        }
    }

    public void PlaySoundEffektByName(string name)
    {
        if (string.IsNullOrEmpty(name) || !RuntimeManager.IsInitialized) return;

        try
        {
            FMOD.Studio.EventInstance myEvent = RuntimeManager.CreateInstance($"event:/{name}");
            if (myEvent.isValid())
            {
                myEvent.setVolume(Mathf.Clamp01(volume));
                myEvent.start();
                myEvent.release();
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[FMOD] Could not play event 'event:/{name}': {ex.Message}");
        }
    }

    public void PrintFMODDebugInfo()
    {
        if (!RuntimeManager.IsInitialized) return;

        FMOD.System coreSystem = RuntimeManager.CoreSystem;
        coreSystem.getRecordNumDrivers(out int numRecordDrivers, out int numConnected);

        Debug.Log("--- FMOD AUDIO DIAGNOSTICS ---");
        Debug.Log($"Total devices found: {numRecordDrivers}");
        Debug.Log($"Devices recognized as connected: {numConnected}");

        for (int i = 0; i < numRecordDrivers; i++)
        {
            coreSystem.getRecordDriverInfo(
                i,
                out string name,
                256,
                out _,
                out int sampleRate,
                out _,
                out int channels,
                out FMOD.DRIVER_STATE state);

            Debug.Log($"[Index {i}] Name: {name} | Channels: {channels}, SampleRate: {sampleRate}Hz");

            if ((state & FMOD.DRIVER_STATE.DEFAULT) == FMOD.DRIVER_STATE.DEFAULT)
            {
                Debug.Log("   -> Info: Current OS default recording device.");
            }

            if ((state & FMOD.DRIVER_STATE.CONNECTED) == FMOD.DRIVER_STATE.CONNECTED)
            {
                Debug.Log("   -> Status: Connected and ready.");
            }
            else
            {
                Debug.Log("   -> WARNING: Device is registered, but NOT reporting CONNECTED or is blocked.");
            }
        }
        Debug.Log("------------------------------");
    }

    public float getDefaultBufferSize()
    {
        return 1f;
    }

    public float getDefaultLatency()
    {
        return 0.08f;
    }

    private void OnApplicationQuit()
    {
        try
        {
            StopCapture();
        }
        catch (System.Exception)
        {
            // Ignore shutdown order exceptions if FMOD Studio has already unloaded
        }
    }

    private void OnDestroy()
    {
        try
        {
            StopCapture();
        }
        catch (System.Exception)
        {
            // Ignore shutdown order exceptions if FMOD Studio has already unloaded
        }
    }
}
