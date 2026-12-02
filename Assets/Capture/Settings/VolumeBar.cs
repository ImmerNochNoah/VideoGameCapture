using UnityEngine;
using UnityEngine.UI;

public class VolumeBar : MonoBehaviour
{
    private const float AutoHideDelaySeconds = 1.5f;

    public Slider volumeBar;
    public VideoGameCaptureController vgc;
    public ScreenAnimation screenAnimation;

    private float _hideAtUnscaledTime;
    private bool _isHiding;

    public void UpdateVolumeBar()
    {
        SyncSliderValue();
        if (vgc != null && vgc.audioPureFMOD != null)
        {
            vgc.audioPureFMOD.PlaySoundEffektByName("UI_CLICK");
        }

        _hideAtUnscaledTime = Time.unscaledTime + AutoHideDelaySeconds;
        if (_isHiding)
        {
            _isHiding = false;
            if (screenAnimation != null)
            {
                screenAnimation.show(true);
            }
        }
    }

    private void OnEnable()
    {
        _isHiding = false;
        _hideAtUnscaledTime = Time.unscaledTime + AutoHideDelaySeconds;
        SyncSliderValue();

        if (screenAnimation != null)
        {
            screenAnimation.show(true);
        }
    }

    private void Update()
    {
        if (!_isHiding && Time.unscaledTime >= _hideAtUnscaledTime)
        {
            _isHiding = true;
            if (screenAnimation != null)
            {
                screenAnimation.show(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    private void SyncSliderValue()
    {
        if (volumeBar == null || vgc == null) return;

        float currentVolume = vgc.audioPureFMOD != null ? vgc.audioPureFMOD.volume : vgc.soundVolume;
        volumeBar.SetValueWithoutNotify(Mathf.Clamp(currentVolume, volumeBar.minValue, volumeBar.maxValue));
    }
}
