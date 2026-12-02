using UnityEngine;

public class SettingsAnimation : MonoBehaviour
{
    public void showSettings(bool show)
    {
        if (!show)
        {
            stopAnimation();
            return;
        }
        startAnimation();
    }

    private void startAnimation()
    {
        LeanTween.cancel(gameObject);
        gameObject.SetActive(true);
        Vector3 pos = transform.position;
        pos.x = -512f;
        transform.position = pos;

        LeanTween.moveX(gameObject, 0f, 0.15f).setIgnoreTimeScale(true);
    }

    private void stopAnimation()
    {
        if (!gameObject.activeSelf) return;

        LeanTween.cancel(gameObject);
        LeanTween.moveX(gameObject, -512f, 0.15f)
            .setIgnoreTimeScale(true)
            .setOnComplete(hideSettingsMenu);
    }

    private void hideSettingsMenu()
    {
        if (this != null && gameObject != null)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        LeanTween.cancel(gameObject);
    }
}
