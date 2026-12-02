using System;
using System.Collections;
using TMPro;
using UnityEngine;

/*
 * Legacy Unity Microphone fallback kept for scene serialization compatibility.
 * Active audio capture uses AudioPureFMOD.
 */
public class StartAudio : MonoBehaviour
{
    public AudioSource audioSource;
    public VideoGameCaptureController videoGameCaptureController;
    public string microfoneUsed;
    public TMP_Text dropdownLabel;
    public float audioDelayFormCaptureCard = 0.1f;

    private Coroutine _waitCoroutine;

    public void startSound(string name)
    {
        if (string.IsNullOrEmpty(name)) return;

        stopSound();

        if (name.Equals("No Audio Input"))
        {
            microfoneUsed = name;
            return;
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
        if (audioSource == null) return;

        Microphone.GetDeviceCaps(name, out int minFreq, out int maxFreq);
        int freq = maxFreq > 0 ? Mathf.Max(minFreq, maxFreq / 2) : 44100;

        audioSource.clip = Microphone.Start(name, true, 10, freq);
        audioSource.loop = true;
        microfoneUsed = name;

        if (videoGameCaptureController != null)
        {
            videoGameCaptureController.soundVolume = audioSource.volume;
        }

        _waitCoroutine = StartCoroutine(PlayWhenReady(name));

        if (dropdownLabel != null)
        {
            dropdownLabel.text = name;
        }
    }

    private IEnumerator PlayWhenReady(string deviceName)
    {
        float timeout = Time.unscaledTime + 2.0f;
        while (Microphone.GetPosition(deviceName) <= 0)
        {
            if (Time.unscaledTime > timeout)
            {
                Debug.LogWarning($"[Legacy Audio] Timeout waiting for microphone '{deviceName}'.");
                yield break;
            }
            yield return null;
        }

        if (audioSource != null)
        {
            audioSource.PlayDelayed(audioDelayFormCaptureCard);
        }
    }

    public void stopSound()
    {
        if (_waitCoroutine != null)
        {
            StopCoroutine(_waitCoroutine);
            _waitCoroutine = null;
        }

        if (!string.IsNullOrEmpty(microfoneUsed) && microfoneUsed != "No Audio Input" && Microphone.IsRecording(microfoneUsed))
        {
            Microphone.End(microfoneUsed);
        }

        if (audioSource != null)
        {
            audioSource.Stop();
            if (audioSource.clip != null)
            {
                Destroy(audioSource.clip);
                audioSource.clip = null;
            }
        }
    }

    public void audioRestart()
    {
        if (!string.IsNullOrEmpty(microfoneUsed) && microfoneUsed != "No Audio Input")
        {
            startSound(microfoneUsed);
        }
    }

    private void OnDestroy()
    {
        stopSound();
    }
}
