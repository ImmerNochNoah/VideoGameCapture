using UnityEngine;

public class VolumeBarManager : MonoBehaviour
{
    public GameObject volumeBarScreen;
    public VolumeBar volumeBar;

    private void Start()
    {
        if (volumeBarScreen != null)
        {
            volumeBarScreen.SetActive(false);
        }
    }

    public void updateVolumeBar()
    {
        if (volumeBarScreen == null || volumeBar == null) return;

        if (!volumeBarScreen.activeSelf)
        {
            volumeBarScreen.SetActive(true);
        }
        volumeBar.UpdateVolumeBar();
    }
}
