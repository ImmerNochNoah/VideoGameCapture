using System;
using UnityEngine.UIElements;

namespace VGC
{
    /// <summary>
    /// The centred state screen, shown whenever there is no picture: no device chosen,
    /// connecting, no signal, the device unplugged, or a failure to open it.
    ///
    /// One element for all five. The caller supplies the words and the action, because
    /// those belong to the app; this decides how a state looks, so the icon and the tone
    /// cannot drift apart from the state they stand for.
    /// </summary>
    public sealed class MessageOverlay : VisualElement
    {
        public const string UssClass = "vgc-message";

        /// <summary>One turn of the connecting spinner, in milliseconds.</summary>
        const long SpinPeriodMs = 1000;
        const long SpinStepMs = 32;

        readonly VisualElement _card, _icon;
        readonly Label _title, _detail;
        readonly Button _action;

        Action _onAction;
        string _iconClass, _toneClass;
        IVisualElementScheduledItem _spin;
        float _angle;

        public MessageOverlay()
        {
            AddToClassList(UssClass);
            AddToClassList("hidden");
            pickingMode = PickingMode.Ignore;

            // A card rather than bare text: these words sit over whatever the capture is
            // showing, which on a stuck frame can be anything at all.
            _card = new VisualElement { pickingMode = PickingMode.Ignore };
            _card.AddToClassList("vgc-message__card");
            Add(_card);

            _icon = new VisualElement { pickingMode = PickingMode.Ignore };
            _icon.AddToClassList("vgc-message__icon");
            _card.Add(_icon);

            _title = new Label { pickingMode = PickingMode.Ignore };
            _title.AddToClassList("vgc-message__title");
            _card.Add(_title);

            _detail = new Label { pickingMode = PickingMode.Ignore };
            _detail.AddToClassList("vgc-message__detail");
            _card.Add(_detail);

            _action = new Button(() => _onAction?.Invoke());
            _action.AddToClassList("btn");
            _action.AddToClassList("btn-primary");
            _action.AddToClassList("hidden");
            _card.Add(_action);
        }

        /// <summary>
        /// The icon and tone each state is drawn with. Connecting is the only one that
        /// moves, because it is the only one where something is still happening.
        /// </summary>
        static (string icon, string tone) Look(CaptureState state) => state switch
        {
            CaptureState.Idle => ("gamepad-2", null),
            CaptureState.Opening => ("loader-circle", null),
            // No signal is the normal state of a console that is off, not a fault.
            CaptureState.NoSignal => ("monitor", null),
            CaptureState.DeviceMissing => ("unplug", "is-warn"),
            CaptureState.Error => ("circle-exclamation-point", "is-err"),
            _ => (null, null),
        };

        /// <summary>Shows the screen for a state. A null action label leaves the button off.</summary>
        public void Show(CaptureState state, string title, string detail, string actionLabel, Action onAction)
        {
            RemoveFromClassList("hidden");

            var (icon, tone) = Look(state);

            // Swapped rather than accumulated: these classes carry the image and the
            // colour, so leaving the previous one on would show the previous state.
            if (_iconClass != null) _icon.RemoveFromClassList(_iconClass);
            _iconClass = icon != null ? "vgc-i-" + icon : null;
            if (_iconClass != null) _icon.AddToClassList(_iconClass);
            _icon.EnableInClassList("hidden", icon == null);

            if (_toneClass != null) _card.RemoveFromClassList(_toneClass);
            _toneClass = tone;
            if (_toneClass != null) _card.AddToClassList(_toneClass);

            _title.text = title;
            _detail.text = detail ?? "";
            _detail.EnableInClassList("hidden", string.IsNullOrEmpty(detail));

            _onAction = onAction;
            _action.text = actionLabel ?? "";
            _action.EnableInClassList("hidden", actionLabel == null);

            SetSpinning(state == CaptureState.Opening);
        }

        public void Hide()
        {
            AddToClassList("hidden");
            SetSpinning(false);
        }

        /// <summary>
        /// USS has no keyframe animations, so the one moving thing in the interface is
        /// turned from a scheduler. It runs only while connecting, which the capture
        /// service bounds to a few seconds, and it writes one rotation per tick.
        /// </summary>
        void SetSpinning(bool on)
        {
            if (on)
            {
                if (_spin != null) return;
                _angle = 0f;
                _spin = schedule.Execute(() =>
                {
                    _angle = (_angle + 360f * SpinStepMs / SpinPeriodMs) % 360f;
                    _icon.style.rotate = new Rotate(new UnityEngine.UIElements.Angle(_angle, AngleUnit.Degree));
                }).Every(SpinStepMs);
            }
            else
            {
                _spin?.Pause();
                _spin = null;
                _icon.style.rotate = StyleKeyword.Null;
            }
        }
    }
}
