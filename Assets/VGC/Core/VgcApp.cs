using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace VGC
{
    public enum ToastKind { Info, Success, Warning, Error }

    public readonly struct Toast
    {
        public readonly string Message;
        public readonly ToastKind Kind;
        public readonly string ActionLabel;
        public readonly Action Action;

        public Toast(string message, ToastKind kind, string actionLabel = null, Action action = null)
        {
            Message = message;
            Kind = kind;
            ActionLabel = actionLabel;
            Action = action;
        }
    }

    /// <summary>
    /// Composition root. Creates every service in a fixed order (no more race between Start() methods),
    /// owns the settings store and offers a couple of app-wide helpers (toasts, main-thread dispatch).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class VgcApp : MonoBehaviour
    {
        public const string RepoOwner = "ImmerNochNoah";
        public const string RepoName = "VideoGameCapture";
        public const string GitHubUrl = "https://github.com/ImmerNochNoah/VideoGameCapture";
        public const string ItchUrl = "https://immernochnoah.itch.io/videogamecapture";

        public static VgcApp Instance { get; private set; }

        public SettingsStore Settings { get; private set; }
        public CaptureService Capture { get; private set; }
        public VideoPresenter Presenter { get; private set; }
        public AudioPassthrough Audio { get; private set; }
        public ScreenshotService Screenshots { get; private set; }
        public DisplayService Display { get; private set; }
        public HotkeyService Hotkeys { get; private set; }
        public UpdateChecker Updates { get; private set; }
        public MainView View { get; private set; }

        public event Action<Toast> ToastRaised;

        static readonly ConcurrentQueue<Action> MainThreadQueue = new ConcurrentQueue<Action>();

        void Awake()
        {
            Instance = this;
            Settings = new SettingsStore();

            // Order matters: later services subscribe to events of earlier ones.
            Display = gameObject.AddComponent<DisplayService>();
            Capture = gameObject.AddComponent<CaptureService>();
            Presenter = gameObject.AddComponent<VideoPresenter>();
            Audio = gameObject.AddComponent<AudioPassthrough>();
            Screenshots = gameObject.AddComponent<ScreenshotService>();
            Updates = gameObject.AddComponent<UpdateChecker>();
            View = gameObject.AddComponent<MainView>();
            Hotkeys = gameObject.AddComponent<HotkeyService>();

            // Each service starts in isolation: one failing (e.g. no FMOD) must not take the others down.
            SafeInit("Display", () => Display.Init(this));
            SafeInit("Capture", () => Capture.Init(this));
            SafeInit("Presenter", () => Presenter.Init(this));
            SafeInit("Audio", () => Audio.Init(this));
            SafeInit("Screenshots", () => Screenshots.Init(this));
            SafeInit("Updates", () => Updates.Init(this));
            SafeInit("UI", () => View.Init(this));
            SafeInit("Hotkeys", () => Hotkeys.Init(this));

            Debug.Log($"[VGC] VideoGameCapture {Application.version} started. Settings: {Settings.FilePath}");
        }

        static void SafeInit(string name, Action init)
        {
            try { init(); }
            catch (Exception e)
            {
                Debug.LogError($"[VGC] {name} failed to start: {e.Message}");
                Debug.LogException(e);
            }
        }

        void Update()
        {
            while (MainThreadQueue.TryDequeue(out var action))
            {
                try { action(); }
                catch (Exception e) { Debug.LogException(e); }
            }
            Settings.Tick();
        }

        void OnApplicationQuit() => Settings.SaveNow();

        public void ShowToast(string message, ToastKind kind = ToastKind.Info, string actionLabel = null, Action action = null)
        {
            if (kind == ToastKind.Error) Debug.LogWarning("[VGC] " + message);
            ToastRaised?.Invoke(new Toast(message, kind, actionLabel, action));
        }

        /// <summary>Queue work from a worker thread to run on Unity's main thread next frame.</summary>
        public static void RunOnMainThread(Action action) => MainThreadQueue.Enqueue(action);

        public static void OpenFolder(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { System.IO.Directory.CreateDirectory(path); } catch { /* best effort */ }
            Application.OpenURL(new Uri(System.IO.Path.GetFullPath(path)).AbsoluteUri);
        }
    }
}
