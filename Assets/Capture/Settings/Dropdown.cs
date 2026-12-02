using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Dropdown : MonoBehaviour
{
    public TMP_Dropdown captureCards;
    public VideoGameCaptureController videoGameCaptureController;
    public List<string> cards = new List<string>();

    private bool _initialized;

    void Start()
    {
        EnsureInitialized();
        if (videoGameCaptureController != null &&
            videoGameCaptureController.startCapture != null &&
            videoGameCaptureController.startCapture.webCameraTexture != null)
        {
            SyncSelection(videoGameCaptureController.startCapture.webCameraTexture.deviceName);
        }
    }

    public void EnsureInitialized()
    {
        if (_initialized && cards.Count > 0)
        {
            return;
        }
        RefreshDeviceList();
        _initialized = true;
    }

    public void RefreshDeviceList()
    {
        cards.Clear();
        cards.Add("No Capture Card");

        WebCamDevice[] devices = WebCamTexture.devices;
        for (int i = 0; i < devices.Length; i++)
        {
            cards.Add(devices[i].name);
        }

        if (captureCards != null)
        {
            captureCards.options.Clear();
            foreach (string cardName in cards)
            {
                captureCards.options.Add(new TMP_Dropdown.OptionData { text = cardName });
            }
            captureCards.RefreshShownValue();
        }
    }

    public void SyncSelection(string deviceName)
    {
        EnsureInitialized();
        if (captureCards == null) return;

        int index = !string.IsNullOrEmpty(deviceName) ? cards.IndexOf(deviceName) : 0;
        if (index < 0) index = 0;

        captureCards.SetValueWithoutNotify(index);
        captureCards.RefreshShownValue();
    }

    public void HandleInputData(int val)
    {
        EnsureInitialized();
        if (val < 0 || val >= cards.Count) return;

        Debug.Log($"[VGC Capture] Selected device: {cards[val]}");
        if (videoGameCaptureController != null && videoGameCaptureController.startCapture != null)
        {
            videoGameCaptureController.startCapture.setCaptureCard(cards[val]);
        }
    }
}
