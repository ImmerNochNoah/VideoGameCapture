VideoGameCapture (VGC) - Languages Folder
=========================================

How to add a custom language:
1. Copy 'en.json' and rename it using your language code (e.g. 'fr.json', 'es.json', 'pl.json').
2. Update the '_meta.*' fields at the top of the file:
   - _meta.code       : Language code (e.g. "fr")
   - _meta.name       : English language name (e.g. "French")
   - _meta.nativeName : Native language name shown in the UI (e.g. "Français")
   - _meta.author     : Your name or handle
3. Translate the values on the right side of each key (keep placeholders like {0}, {1} and \n intact).
4. Save the file as UTF-8. Missing keys automatically fall back to English.

Note on built-in files (en.json, de.json):
- Existing edits are preserved across updates.
- When VGC adds new UI strings in future versions, only the missing new keys are appended automatically.
