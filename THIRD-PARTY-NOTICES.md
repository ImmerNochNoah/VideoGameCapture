# Third-party notices

VideoGameCapture is licensed under GPLv3 and builds on the work below, each under its own licence.
Add a row whenever you add a package, vendor a library, or bundle a font, icon or image; remove the
row when the component goes.

| Component | Use | Licence |
| --- | --- | --- |
| [Unity](https://unity.com/) | Engine and player runtime | [Unity Companion License / Unity Terms of Service](https://unity.com/legal) |
| [FMOD Studio and FMOD for Unity](https://www.fmod.com/) | Audio capture and passthrough. Vendored in `Assets/Plugins/FMOD`; see `Assets/Plugins/FMOD/LICENSE.txt` | Proprietary, free for qualifying indie use under the [FMOD EULA](https://www.fmod.com/licensing) |
| [Inter](https://rsms.me/inter/) 4.1 | Interface typeface. `Assets/VGC/UI/Fonts`; see `Inter-OFL.txt` | [SIL Open Font License 1.1](https://openfontlicense.org/) |
| [JetBrains Mono](https://www.jetbrains.com/lp/mono/) 2.304 | Monospaced face for the F3 stats overlay. `Assets/VGC/UI/Fonts`; see `JetBrainsMono-OFL.txt` | [SIL Open Font License 1.1](https://openfontlicense.org/) |
| [Lucide](https://lucide.dev/) 1.89.0 | Interface icons, rendered to 48px PNGs in `Assets/VGC/UI/Icons`; see `Lucide-LICENSE.txt` | ISC. Icons derived from [Feather](https://feathericons.com/) are MIT |

FMOD is not open source. It is redistributed here under the FMOD licence, which GPLv3 permits as a
[system library style exception only when you hold a compatible FMOD licence](https://www.fmod.com/licensing);
if you ship your own build of VGC, check that your use qualifies.

## Rules for this file

- Every component that ships inside the app or the installers has a row.
- Vendored code keeps its own licence file beside it, and the row says where.
- Fonts, icons and images keep their licence files beside them.
- A new licence must be compatible with GPLv3. MIT, BSD, Apache-2.0, ISC and the SIL Open Font
  License are fine. Anything "non-commercial", source-available only, or with no licence at all needs
  the owner's decision before it goes in.
