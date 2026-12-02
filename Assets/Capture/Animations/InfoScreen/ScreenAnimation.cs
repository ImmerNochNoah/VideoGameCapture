using UnityEngine;

/*
 * Animator for the Settings, CaptureCardSettings, and Info UI panels using LeanTween.
 */
public class ScreenAnimation : MonoBehaviour
{
    public GameObject startAnimationPoint;
    public GameObject endAnimationPoint;

    public float time = 0.15f;

    public void show(bool show)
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

        if (startAnimationPoint != null && endAnimationPoint != null)
        {
            Vector3 pos = transform.position;
            pos.y = startAnimationPoint.transform.position.y;
            transform.position = pos;

            LeanTween.move(gameObject, endAnimationPoint.transform.position, time).setIgnoreTimeScale(true);
        }
    }

    private void stopAnimation()
    {
        if (gameObject.activeSelf)
        {
            LeanTween.cancel(gameObject);
            if (startAnimationPoint != null)
            {
                LeanTween.move(gameObject, startAnimationPoint.transform.position, time)
                    .setIgnoreTimeScale(true)
                    .setOnComplete(hideSettingsMenu);
            }
            else
            {
                hideSettingsMenu();
            }
        }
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
