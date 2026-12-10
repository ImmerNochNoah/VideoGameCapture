using UnityEngine;

namespace VGC
{
    /// <summary>
    /// Starts the app. RuntimeInitializeOnLoadMethod(AfterSceneLoad) runs once the scene is loaded
    /// but before any Start(), so every service is up before the first frame is drawn.
    /// The scene is empty on purpose: VgcApp builds the video camera, its canvas and the whole
    /// interface in code, which keeps the UI reviewable as text instead of as scene YAML.
    /// </summary>
    static class AppBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<VgcApp>() != null) return;

            var root = new GameObject("VGC");
            Object.DontDestroyOnLoad(root);
            root.AddComponent<VgcApp>();
        }
    }
}
