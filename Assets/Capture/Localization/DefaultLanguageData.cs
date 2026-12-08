using System.Collections.Generic;

/// <summary>
/// Built-in default English and German translation tables seeded into the runtime `languages/` folder.
/// Includes all SampleScene UI strings, dynamic runtime labels, and pre-seeded FirstLaunch wizard keys
/// so the FirstLaunch UI can consume them directly.
/// </summary>
public static class DefaultLanguageData
{
    public const string MetaCodeKey = "_meta.code";
    public const string MetaNameKey = "_meta.name";
    public const string MetaNativeNameKey = "_meta.nativeName";
    public const string MetaAuthorKey = "_meta.author";

    public static IReadOnlyList<KeyValuePair<string, string>> GetEnglishEntries()
    {
        return new List<KeyValuePair<string, string>>
        {
            // Metadata
            new KeyValuePair<string, string>(MetaCodeKey, "en"),
            new KeyValuePair<string, string>(MetaNameKey, "English"),
            new KeyValuePair<string, string>(MetaNativeNameKey, "English"),
            new KeyValuePair<string, string>(MetaAuthorKey, "VGC Built-In"),

            // Main Settings Panel (NormalSettings)
            new KeyValuePair<string, string>("main.close", "Close (ESC)"),
            new KeyValuePair<string, string>("main.screen_size", "Screen Size (F5)"),
            new KeyValuePair<string, string>("main.mute", "Mute (M)"),
            new KeyValuePair<string, string>("main.capture_card", "Capture Card"),
            new KeyValuePair<string, string>("main.capture_card_placeholder", "Select Capture card"),
            new KeyValuePair<string, string>("main.audio_input", "Audio Input"),
            new KeyValuePair<string, string>("main.audio_input_placeholder", "Select Capture card audio input"),
            new KeyValuePair<string, string>("main.audio_output", "Audio Output"),
            new KeyValuePair<string, string>("main.audio_output_placeholder", "Select Audio output"),
            new KeyValuePair<string, string>("main.card_settings", "Card Settings"),
            new KeyValuePair<string, string>("main.screenshot", "Screenshot (F9)"),
            new KeyValuePair<string, string>("main.sync_audio", "Sync Audio"),
            new KeyValuePair<string, string>("main.volume_down", "Volume down"),
            new KeyValuePair<string, string>("main.volume_up", "Volume up"),

            // Overlay / Info Screens
            new KeyValuePair<string, string>("overlay.sound_volume", "Sound Volume"),
            new KeyValuePair<string, string>("overlay.click_to_hear_sound", "Click on the screen to hear the sound again"),

            // Capture Card Settings Panel (SettingsScreen)
            new KeyValuePair<string, string>("settings.retro_settings", "Retro Settings"),
            new KeyValuePair<string, string>("settings.resolution", "Resolution"),
            new KeyValuePair<string, string>("settings.resolution_placeholder", "Select Capture card resolution (Default: FHD)"),
            new KeyValuePair<string, string>("settings.fps", "FPS"),
            new KeyValuePair<string, string>("settings.fps_placeholder", "Select Capture card FPS (Default: 60)"),
            new KeyValuePair<string, string>("settings.aspect_ratio", "Aspect Ratio"),
            new KeyValuePair<string, string>("settings.aspect_ratio_placeholder", "Select aspect ratio (Default 16:9)"),
            new KeyValuePair<string, string>("settings.color_range", "Color\nRange"),
            new KeyValuePair<string, string>("settings.audio_adjustments", "Audio Adjustments"),
            new KeyValuePair<string, string>("settings.video_adjustments", "Video Adjustments"),
            new KeyValuePair<string, string>("settings.sample_rate", "Sample Rate"),
            new KeyValuePair<string, string>("settings.output_type", "Output\nType"),
            new KeyValuePair<string, string>("settings.output_type_hint", "Can't find your Capture Card in the Audio menu? Try changing the output type."),
            new KeyValuePair<string, string>("settings.fmod_debug", "FMOD Debug"),

            // Retro Settings Panel (SettingsRetro)
            new KeyValuePair<string, string>("retro.back", "Back"),
            new KeyValuePair<string, string>("retro.deinterlace", "Deinterlace"),
            new KeyValuePair<string, string>("retro.field_order", "Field Order"),
            new KeyValuePair<string, string>("retro.scaling", "Scaling"),
            new KeyValuePair<string, string>("retro.retro_pack", "Retro Pack"),
            new KeyValuePair<string, string>("retro.open_packs_folder", "Open Packs Folder"),
            new KeyValuePair<string, string>("retro.reload_packs", "Reload Packs"),
            new KeyValuePair<string, string>("retro.deinterlace.off", "Off"),
            new KeyValuePair<string, string>("retro.deinterlace.blend", "Blend"),
            new KeyValuePair<string, string>("retro.deinterlace.bob", "Bob (2x)"),
            new KeyValuePair<string, string>("retro.deinterlace.motion_adaptive", "Motion-Adaptive"),
            new KeyValuePair<string, string>("retro.field_order.top", "Top Field First"),
            new KeyValuePair<string, string>("retro.field_order.bottom", "Bottom Field First"),
            new KeyValuePair<string, string>("retro.scaling.bilinear", "Smooth (Bilinear)"),
            new KeyValuePair<string, string>("retro.scaling.pixel", "Sharp (Pixel)"),
            new KeyValuePair<string, string>("retro.pack_none", "None"),

            // Audio Adjustments Panel (GroundSettings/AudioSettings)
            new KeyValuePair<string, string>("audio_settings.title", "Audio Adjustments"),
            new KeyValuePair<string, string>("audio_settings.latency", "Latency"),
            new KeyValuePair<string, string>("audio_settings.buffer", "Buffer"),
            new KeyValuePair<string, string>("audio_settings.warning", "Setting the latency too low can cause audio distortion or crackling. If you experience any audio artifacts, please increase the latency and buffer size. To apply these changes, click 'Sync Audio' or restart VGC."),

            // Video / Color Adjustments Panel (GroundSettings/ColorSettings)
            new KeyValuePair<string, string>("video_settings.title", "Video Adjustments"),
            new KeyValuePair<string, string>("video_settings.brightness", "Brightness"),
            new KeyValuePair<string, string>("video_settings.contrast", "Contrast"),
            new KeyValuePair<string, string>("video_settings.saturation", "Saturation"),
            new KeyValuePair<string, string>("video_settings.no_shader", "No Shader"),

            // Common Controls & Dynamic Dropdown Options
            new KeyValuePair<string, string>("common.reset", "Reset"),
            new KeyValuePair<string, string>("common.or", "or"),
            new KeyValuePair<string, string>("capture.no_capture_card", "No Capture Card"),
            new KeyValuePair<string, string>("audio.no_audio_input", "No Audio Input"),
            new KeyValuePair<string, string>("audio.default_output", "Default Output"),
            new KeyValuePair<string, string>("color_range.none", "None"),
            new KeyValuePair<string, string>("color_range.expand", "Expand"),
            new KeyValuePair<string, string>("color_range.compress", "Compress"),

            // Auto Updater Popup
            new KeyValuePair<string, string>("update.title", "Update available!"),
            new KeyValuePair<string, string>("update.body", "Always stay updated for the best experience.\nWhere do you want to download it from?"),
            new KeyValuePair<string, string>("update.version_transition", "{0} to {1}"),
            new KeyValuePair<string, string>("update.never_check", "Never check for Updates again. (Not Recommended!)"),
            new KeyValuePair<string, string>("update.rate_hint", "If you like this software, please consider leaving a rating on Itch.io! :)"),

            // FirstLaunch Setup Wizard (pre-seeded for FirstLaunch UI integration)
            new KeyValuePair<string, string>("firstLaunch.title", "VideoGameCapture Setup"),
            new KeyValuePair<string, string>("firstLaunch.step_counter", "Step {0} of {1}"),
            new KeyValuePair<string, string>("firstLaunch.back", "Back"),
            new KeyValuePair<string, string>("firstLaunch.next", "Next"),
            new KeyValuePair<string, string>("firstLaunch.finish", "Finish & Start VGC"),
            new KeyValuePair<string, string>("firstLaunch.language.title", "Choose your Language"),
            new KeyValuePair<string, string>("firstLaunch.language.subtitle", "Select the language you want to use in VideoGameCapture."),
            new KeyValuePair<string, string>("firstLaunch.language.badge", "Language"),
            new KeyValuePair<string, string>("firstLaunch.video.title", "Select your Capture Card"),
            new KeyValuePair<string, string>("firstLaunch.video.subtitle", "Choose the video input device connected to your console or PC."),
            new KeyValuePair<string, string>("firstLaunch.video.badge", "Capture Card"),
            new KeyValuePair<string, string>("firstLaunch.video.refresh", "Refresh Devices"),
            new KeyValuePair<string, string>("firstLaunch.video.show_preview", "Show Video Preview"),
            new KeyValuePair<string, string>("firstLaunch.video.preview_hidden", "Video preview hidden\nEnable 'Show Video Preview' below to test"),
            new KeyValuePair<string, string>("firstLaunch.video.preview_none", "No capture card selected.\nChoose a device below to preview."),
            new KeyValuePair<string, string>("firstLaunch.video.preview_connecting", "Connecting to {0}..."),
            new KeyValuePair<string, string>("firstLaunch.video.preview_error", "Could not start preview for this device.\nIt may be in use by another app."),
            new KeyValuePair<string, string>("firstLaunch.video.preview_waiting", "Waiting for video signal...\nMake sure your console/device is powered on."),
            new KeyValuePair<string, string>("firstLaunch.video.status_none", "No capture devices detected. Connect your capture card and click Refresh."),
            new KeyValuePair<string, string>("firstLaunch.video.status_one", "1 video device detected."),
            new KeyValuePair<string, string>("firstLaunch.video.status_many", "{0} video devices detected."),
            new KeyValuePair<string, string>("firstLaunch.audio_in.title", "Capture Card Audio"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.subtitle", "Should VGC automatically detect your Capture Card's audio, or would you like to select it manually?"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.badge", "Capture Audio"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.auto_button", "Auto-Detect (Recommended)"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.manual_button", "Select Manually"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.detected", "Detected Capture Card Audio:\n<b>{0}</b>"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.auto_failed", "Could not auto-detect matching audio for this device. Please choose it manually above (check Windows Microphone Privacy & Recording Devices if missing)."),
            new KeyValuePair<string, string>("firstLaunch.audio_in.manual_hint", "Select the audio input belonging to your Capture Card (not your voice microphone)."),
            new KeyValuePair<string, string>("firstLaunch.audio_out.title", "Select Audio Output"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.subtitle", "Should VGC use your Windows default audio output, or would you like to choose a custom device?"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.badge", "Audio Output"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.default_button", "Use System Default"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.custom_button", "Select Custom Output"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.system_default", "System Default"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.using_default", "Using Windows Default Output:\n<b>{0}</b>"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.custom_hint", "Choose the speakers or headphones where VGC should play your game audio.")
        };
    }

    public static IReadOnlyList<KeyValuePair<string, string>> GetGermanEntries()
    {
        return new List<KeyValuePair<string, string>>
        {
            // Metadata
            new KeyValuePair<string, string>(MetaCodeKey, "de"),
            new KeyValuePair<string, string>(MetaNameKey, "German"),
            new KeyValuePair<string, string>(MetaNativeNameKey, "Deutsch"),
            new KeyValuePair<string, string>(MetaAuthorKey, "VGC Built-In"),

            // Main Settings Panel (NormalSettings)
            new KeyValuePair<string, string>("main.close", "Schließen (ESC)"),
            new KeyValuePair<string, string>("main.screen_size", "Vollbild (F5)"),
            new KeyValuePair<string, string>("main.mute", "Stumm (M)"),
            new KeyValuePair<string, string>("main.capture_card", "Capture Card"),
            new KeyValuePair<string, string>("main.capture_card_placeholder", "Capture Card wählen"),
            new KeyValuePair<string, string>("main.audio_input", "Audio-Eingang"),
            new KeyValuePair<string, string>("main.audio_input_placeholder", "Capture-Card-Audio wählen"),
            new KeyValuePair<string, string>("main.audio_output", "Audio-Ausgang"),
            new KeyValuePair<string, string>("main.audio_output_placeholder", "Audio-Ausgang wählen"),
            new KeyValuePair<string, string>("main.card_settings", "Einstellungen"),
            new KeyValuePair<string, string>("main.screenshot", "Screenshot (F9)"),
            new KeyValuePair<string, string>("main.sync_audio", "Audio synchron."),
            new KeyValuePair<string, string>("main.volume_down", "Leiser"),
            new KeyValuePair<string, string>("main.volume_up", "Lauter"),

            // Overlay / Info Screens
            new KeyValuePair<string, string>("overlay.sound_volume", "Lautstärke"),
            new KeyValuePair<string, string>("overlay.click_to_hear_sound", "Klicke auf den Bildschirm, um wieder Ton zu hören"),

            // Capture Card Settings Panel (SettingsScreen)
            new KeyValuePair<string, string>("settings.retro_settings", "Retro-Einstellungen"),
            new KeyValuePair<string, string>("settings.resolution", "Auflösung"),
            new KeyValuePair<string, string>("settings.resolution_placeholder", "Auflösung wählen (Standard: FHD)"),
            new KeyValuePair<string, string>("settings.fps", "FPS"),
            new KeyValuePair<string, string>("settings.fps_placeholder", "FPS wählen (Standard: 60)"),
            new KeyValuePair<string, string>("settings.aspect_ratio", "Seitenverhältnis"),
            new KeyValuePair<string, string>("settings.aspect_ratio_placeholder", "Seitenverhältnis wählen (Standard: 16:9)"),
            new KeyValuePair<string, string>("settings.color_range", "Farb-\nbereich"),
            new KeyValuePair<string, string>("settings.audio_adjustments", "Audio-Anpassungen"),
            new KeyValuePair<string, string>("settings.video_adjustments", "Video-Anpassungen"),
            new KeyValuePair<string, string>("settings.sample_rate", "Abtastrate"),
            new KeyValuePair<string, string>("settings.output_type", "Ausgabe-\ntyp"),
            new KeyValuePair<string, string>("settings.output_type_hint", "Deine Capture Card fehlt im Audio-Menü? Versuche den Ausgabetyp zu ändern."),
            new KeyValuePair<string, string>("settings.fmod_debug", "FMOD-Debug"),

            // Retro Settings Panel (SettingsRetro)
            new KeyValuePair<string, string>("retro.back", "Zurück"),
            new KeyValuePair<string, string>("retro.deinterlace", "Deinterlace"),
            new KeyValuePair<string, string>("retro.field_order", "Halbbildfolge"),
            new KeyValuePair<string, string>("retro.scaling", "Skalierung"),
            new KeyValuePair<string, string>("retro.retro_pack", "Retro-Pack"),
            new KeyValuePair<string, string>("retro.open_packs_folder", "Packs-Ordner öffnen"),
            new KeyValuePair<string, string>("retro.reload_packs", "Packs neu laden"),
            new KeyValuePair<string, string>("retro.deinterlace.off", "Aus"),
            new KeyValuePair<string, string>("retro.deinterlace.blend", "Mischen (Blend)"),
            new KeyValuePair<string, string>("retro.deinterlace.bob", "Bob (2x)"),
            new KeyValuePair<string, string>("retro.deinterlace.motion_adaptive", "Bewegungsadaptiv"),
            new KeyValuePair<string, string>("retro.field_order.top", "Oberes Halbbild zuerst"),
            new KeyValuePair<string, string>("retro.field_order.bottom", "Unteres Halbbild zuerst"),
            new KeyValuePair<string, string>("retro.scaling.bilinear", "Weich (Bilinear)"),
            new KeyValuePair<string, string>("retro.scaling.pixel", "Scharf (Pixel)"),
            new KeyValuePair<string, string>("retro.pack_none", "Keines"),

            // Audio Adjustments Panel (GroundSettings/AudioSettings)
            new KeyValuePair<string, string>("audio_settings.title", "Audio-Anpassungen"),
            new KeyValuePair<string, string>("audio_settings.latency", "Latenz"),
            new KeyValuePair<string, string>("audio_settings.buffer", "Puffer"),
            new KeyValuePair<string, string>("audio_settings.warning", "Eine zu niedrige Latenz kann zu Audioverzerrungen oder Knacken führen. Wenn Störungen auftreten, erhöhe bitte Latenz und Puffergröße. Klicke zum Übernehmen auf 'Audio synchron.' oder starte VGC neu."),

            // Video / Color Adjustments Panel (GroundSettings/ColorSettings)
            new KeyValuePair<string, string>("video_settings.title", "Video-Anpassungen"),
            new KeyValuePair<string, string>("video_settings.brightness", "Helligkeit"),
            new KeyValuePair<string, string>("video_settings.contrast", "Kontrast"),
            new KeyValuePair<string, string>("video_settings.saturation", "Sättigung"),
            new KeyValuePair<string, string>("video_settings.no_shader", "Kein Shader"),

            // Common Controls & Dynamic Dropdown Options
            new KeyValuePair<string, string>("common.reset", "Zurücksetzen"),
            new KeyValuePair<string, string>("common.or", "oder"),
            new KeyValuePair<string, string>("capture.no_capture_card", "Keine Capture Card"),
            new KeyValuePair<string, string>("audio.no_audio_input", "Kein Audio-Eingang"),
            new KeyValuePair<string, string>("audio.default_output", "Standard-Ausgang"),
            new KeyValuePair<string, string>("color_range.none", "Standard"),
            new KeyValuePair<string, string>("color_range.expand", "Erweitern (Full)"),
            new KeyValuePair<string, string>("color_range.compress", "Komprimieren (Limited)"),

            // Auto Updater Popup
            new KeyValuePair<string, string>("update.title", "Update verfügbar!"),
            new KeyValuePair<string, string>("update.body", "Bleibe immer aktuell für das beste Erlebnis.\nWo möchtest du das Update herunterladen?"),
            new KeyValuePair<string, string>("update.version_transition", "{0} auf {1}"),
            new KeyValuePair<string, string>("update.never_check", "Nie wieder nach Updates suchen. (Nicht empfohlen!)"),
            new KeyValuePair<string, string>("update.rate_hint", "Wenn dir diese Software gefällt, hinterlasse gerne eine Bewertung auf Itch.io! :)"),

            // FirstLaunch Setup Wizard (pre-seeded for FirstLaunch UI integration)
            new KeyValuePair<string, string>("firstLaunch.title", "VideoGameCapture Einrichtung"),
            new KeyValuePair<string, string>("firstLaunch.step_counter", "Schritt {0} von {1}"),
            new KeyValuePair<string, string>("firstLaunch.back", "Zurück"),
            new KeyValuePair<string, string>("firstLaunch.next", "Weiter"),
            new KeyValuePair<string, string>("firstLaunch.finish", "Fertig & VGC starten"),
            new KeyValuePair<string, string>("firstLaunch.language.title", "Sprache wählen"),
            new KeyValuePair<string, string>("firstLaunch.language.subtitle", "Wähle die Sprache aus, die du in VideoGameCapture verwenden möchtest."),
            new KeyValuePair<string, string>("firstLaunch.language.badge", "Sprache"),
            new KeyValuePair<string, string>("firstLaunch.video.title", "Capture Card auswählen"),
            new KeyValuePair<string, string>("firstLaunch.video.subtitle", "Wähle das Video-Eingabegerät aus, das mit deiner Konsole oder deinem PC verbunden ist."),
            new KeyValuePair<string, string>("firstLaunch.video.badge", "Capture Card"),
            new KeyValuePair<string, string>("firstLaunch.video.refresh", "Geräte aktualisieren"),
            new KeyValuePair<string, string>("firstLaunch.video.show_preview", "Videovorschau anzeigen"),
            new KeyValuePair<string, string>("firstLaunch.video.preview_hidden", "Videovorschau ausgeblendet\nAktiviere unten 'Videovorschau anzeigen' zum Testen"),
            new KeyValuePair<string, string>("firstLaunch.video.preview_none", "Keine Capture Card ausgewählt.\nWähle unten ein Gerät für die Vorschau."),
            new KeyValuePair<string, string>("firstLaunch.video.preview_connecting", "Verbinde mit {0}..."),
            new KeyValuePair<string, string>("firstLaunch.video.preview_error", "Vorschau konnte für dieses Gerät nicht gestartet werden.\nEventuell wird es von einer anderen App verwendet."),
            new KeyValuePair<string, string>("firstLaunch.video.preview_waiting", "Warte auf Videosignal...\nStelle sicher, dass deine Konsole/dein Gerät eingeschaltet ist."),
            new KeyValuePair<string, string>("firstLaunch.video.status_none", "Keine Capture-Geräte erkannt. Verbinde deine Capture Card und klicke auf Aktualisieren."),
            new KeyValuePair<string, string>("firstLaunch.video.status_one", "1 Videogerät erkannt."),
            new KeyValuePair<string, string>("firstLaunch.video.status_many", "{0} Videogeräte erkannt."),
            new KeyValuePair<string, string>("firstLaunch.audio_in.title", "Capture Card Audio"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.subtitle", "Soll VGC das Audio deiner Capture Card automatisch erkennen oder möchtest du es manuell auswählen?"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.badge", "Capture Audio"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.auto_button", "Automatisch (Empfohlen)"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.manual_button", "Manuell wählen"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.detected", "Erkanntes Capture-Card-Audio:\n<b>{0}</b>"),
            new KeyValuePair<string, string>("firstLaunch.audio_in.auto_failed", "Kein passendes Audio für dieses Gerät erkannt. Bitte wähle es oben manuell aus (prüfe ggf. Windows-Mikrofon-Datenschutz & Aufnahmegeräte)."),
            new KeyValuePair<string, string>("firstLaunch.audio_in.manual_hint", "Wähle den Audio-Eingang deiner Capture Card aus (nicht dein Sprachmikrofon)."),
            new KeyValuePair<string, string>("firstLaunch.audio_out.title", "Audio-Ausgang wählen"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.subtitle", "Soll VGC den Windows-Standard-Audioausgang verwenden oder möchtest du ein eigenes Gerät wählen?"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.badge", "Audio-Ausgang"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.default_button", "Systemstandard nutzen"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.custom_button", "Eigenes Gerät wählen"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.system_default", "Systemstandard"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.using_default", "Verwende Windows-Standardausgang:\n<b>{0}</b>"),
            new KeyValuePair<string, string>("firstLaunch.audio_out.custom_hint", "Wähle die Lautsprecher oder Kopfhörer aus, über die VGC den Spielton abspielen soll.")
        };
    }

    public static string BuildReadmeContent()
    {
        return
@"VideoGameCapture (VGC) - Languages Folder
=========================================

How to add a custom language:
1. Copy 'en.json' and rename it using your language code (e.g. 'fr.json', 'es.json', 'pl.json').
2. Update the '_meta.*' fields at the top of the file:
   - _meta.code       : Language code (e.g. ""fr"")
   - _meta.name       : English language name (e.g. ""French"")
   - _meta.nativeName : Native language name shown in the UI (e.g. ""Français"")
   - _meta.author     : Your name or handle
3. Translate the values on the right side of each key (keep placeholders like {0}, {1} and \n intact).
4. Save the file as UTF-8. Missing keys automatically fall back to English.

Note on built-in files (en.json, de.json):
- Existing edits are preserved across updates.
- When VGC adds new UI strings in future versions, only the missing new keys are appended automatically.
";
    }
}
