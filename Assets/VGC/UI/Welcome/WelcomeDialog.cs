using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The first-run dialog: pick a capture card and its audio input, press Start.
    ///
    /// It is the only screen a new user sees before there is any picture, so it asks for
    /// the two things nothing else can guess and says plainly that everything else can be
    /// changed later. Everything beyond those two choices belongs in settings, not here.
    /// </summary>
    public sealed class WelcomeDialog : VisualElement
    {
        public const string UssClass = "vgc-welcome";

        /// <summary>Raised when Start is pressed, with the chosen list positions (0 = none).</summary>
        public event Action<int, int> Started;

        readonly VgcDropdown _video, _audio;
        readonly Button _start;

        public WelcomeDialog()
        {
            AddToClassList(UssClass);
            AddToClassList("hidden");

            var card = new VisualElement();
            card.AddToClassList("vgc-welcome__card");
            Add(card);

            var logo = new VisualElement { pickingMode = PickingMode.Ignore };
            logo.AddToClassList("vgc-welcome__logo");
            card.Add(logo);

            var title = new Label("Welcome to VideoGameCapture") { pickingMode = PickingMode.Ignore };
            title.AddToClassList("vgc-welcome__title");
            card.Add(title);

            // Two sentences rather than one: a single line broke across "near-zero",
            // which is the one phrase in it worth reading whole.
            var subtitle = new Label("Pick your capture card and its audio input.\nThe picture arrives with near-zero delay.")
            { pickingMode = PickingMode.Ignore };
            subtitle.AddToClassList("vgc-welcome__subtitle");
            card.Add(subtitle);

            _video = VgcDropdown.Create(card, "Capture device", new List<string> { "Choose…" }, 0, null);
            _audio = VgcDropdown.Create(card, "Audio input", new List<string> { "None" }, 0, null);

            _start = new Button(() => Started?.Invoke(_video.index, _audio.index)) { text = "Start" };
            _start.AddToClassList("btn");
            _start.AddToClassList("btn-primary");
            _start.AddToClassList("btn-wide");
            card.Add(_start);

            var hint = new Label("You can change everything later in Settings (Esc).") { pickingMode = PickingMode.Ignore };
            hint.AddToClassList("vgc-welcome__hint");
            card.Add(hint);
        }

        public bool IsOpen => !ClassListContains("hidden");

        public void SetOpen(bool open)
        {
            EnableInClassList("hidden", !open);
            // Start is where the eye goes and where Return should land, so the dialog takes
            // the focus itself rather than leaving it wherever it was when the app opened.
            if (open) schedule.Execute(() => _start.Focus()).StartingIn(16);
        }

        public void SetVideoChoices(List<string> items, int index) => _video.SetChoices(items, index);
        public void SetAudioChoices(List<string> items, int index) => _audio.SetChoices(items, index);
    }
}
