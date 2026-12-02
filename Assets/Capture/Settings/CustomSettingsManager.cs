using System.Collections.Generic;
using UnityEngine;

public class CustomSettingsManager : MonoBehaviour
{
    public ScreenAnimation sa;
    public GameObject settingsObject;
    public List<GameObject> otherSettingsViews = new List<GameObject>();

    public void OnButtonClose()
    {
        gameObject.SetActive(false);
    }

    public void OnButtonSettingsMenu()
    {
        if (settingsObject != null)
        {
            settingsObject.SetActive(!settingsObject.activeSelf);
        }
    }

    public void CloseMenu()
    {
        if (settingsObject != null)
        {
            settingsObject.SetActive(false);
        }
    }

    public void CloseWithAnimation()
    {
        if (sa != null)
        {
            sa.show(false);
        }
        else
        {
            CloseMenu();
        }
    }

    public bool CloseIfOpen()
    {
        if (settingsObject == null || !settingsObject.activeSelf)
        {
            return false;
        }

        CloseWithAnimation();
        return true;
    }

    public void OnButtonSettingsMenuWithAnimation()
    {
        if (otherSettingsViews != null && otherSettingsViews.Count > 0)
        {
            foreach (GameObject settings in otherSettingsViews)
            {
                if (settings != null && settings.activeSelf)
                {
                    ScreenAnimation saSettings = settings.GetComponent<ScreenAnimation>();
                    if (saSettings != null)
                    {
                        saSettings.show(false);
                    }
                    else
                    {
                        settings.SetActive(false);
                    }
                }
            }
        }

        if (sa != null && settingsObject != null)
        {
            sa.show(!settingsObject.activeSelf);
        }
        else
        {
            OnButtonSettingsMenu();
        }
    }
}
