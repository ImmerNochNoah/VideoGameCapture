#!/usr/bin/env bash
# Package a Unity Linux build of VideoGameCapture into a .deb.
#
# Usage: packaging/linux/build-deb.sh [options] <path-to-linux-build-folder>
#
# The build folder is what Unity produces for "Linux x86_64": a *.x86_64 file,
# a matching *_Data folder, UnityPlayer.so, etc.
#
# Options:
#   -v, --version VER     Package version (default: read from <build>/*_Data/app.info)
#   -r, --revision N      Debian revision (default: 1)
#   -i, --icon PNG        Square PNG used for the app icon (default: Assets/Capture/Images/newVGC.png)
#   -o, --output DIR      Where to write the .deb (default: packaging/linux/dist)
#       --keep-window-icon  Don't replace the in-game window icon with the app icon
#
# Environment:
#   DEB_MAINTAINER        Maintainer field (default: "VideoGameCapture packagers <noreply@localhost>")
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO="$(cd "$HERE/../.." && pwd)"

PKG=videogamecapture
APP_DIR=/opt/videogamecapture
VERSION=""
REVISION=1
ICON="$REPO/Assets/Capture/Images/newVGC.png"
OUT="$HERE/dist"
REPLACE_WINDOW_ICON=1
MAINTAINER="${DEB_MAINTAINER:-VideoGameCapture packagers <noreply@localhost>}"
BUILD=""

die() { echo "error: $*" >&2; exit 1; }
usage() { sed -n '2,18p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; exit "${1:-0}"; }

while [ $# -gt 0 ]; do
    case "$1" in
        -v|--version) VERSION="$2"; shift 2 ;;
        -r|--revision) REVISION="$2"; shift 2 ;;
        -i|--icon) ICON="$2"; shift 2 ;;
        -o|--output) OUT="$2"; shift 2 ;;
        --keep-window-icon) REPLACE_WINDOW_ICON=0; shift ;;
        -h|--help) usage 0 ;;
        -*) die "unknown option: $1" ;;
        *) [ -z "$BUILD" ] || die "only one build folder can be given"; BUILD="$1"; shift ;;
    esac
done

[ -n "$BUILD" ] || usage 1
[ -d "$BUILD" ] || die "not a folder: $BUILD"
BUILD="$(cd "$BUILD" && pwd)"
[ -f "$ICON" ] || die "icon not found: $ICON"
for tool in dpkg-deb python3; do
    command -v "$tool" >/dev/null || die "'$tool' is required"
done
python3 -c 'import PIL' 2>/dev/null || die "python3 Pillow is required (sudo apt install python3-pil)"

# --- Find the Unity player in the build folder -------------------------------
shopt -s nullglob
exes=("$BUILD"/*.x86_64)
shopt -u nullglob
[ ${#exes[@]} -eq 1 ] || die "expected exactly one *.x86_64 in $BUILD, found ${#exes[@]}"
EXE_NAME="$(basename "${exes[0]}")"
DATA_NAME="${EXE_NAME%.x86_64}_Data"
[ -d "$BUILD/$DATA_NAME" ] || die "missing $DATA_NAME next to $EXE_NAME"
[ -f "$BUILD/UnityPlayer.so" ] || die "missing UnityPlayer.so in $BUILD"

if [ -z "$VERSION" ]; then
    # app.info is "<company>\n<product name> <version>"
    VERSION="$(sed -n '2p' "$BUILD/$DATA_NAME/app.info" 2>/dev/null | awk '{print $NF}' | tr -d '\r')"
    [[ "$VERSION" =~ ^[0-9][0-9A-Za-z.+~]*$ ]] || die "could not read a version from app.info, pass --version"
fi
DEB_VERSION="$VERSION-$REVISION"

echo "Packaging $EXE_NAME (version $DEB_VERSION)"

# --- Stage the package tree ---------------------------------------------------
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
ROOT="$WORK/root"
mkdir -p "$ROOT$APP_DIR" "$ROOT/DEBIAN" "$ROOT/usr/bin" "$ROOT/usr/share/applications" \
         "$ROOT/usr/share/metainfo" "$ROOT/usr/share/doc/$PKG"

# Copy the game, leaving out Unity's debug-only folders and the upstream
# "run it from a terminal" readme.
for item in "$BUILD"/*; do
    name="$(basename "$item")"
    case "$name" in
        *_DoNotShip|*_BackUpThisFolder_ButDontShipItWithYourGame) continue ;;
        README.txt) cp "$item" "$ROOT/usr/share/doc/$PKG/README.upstream.txt"; continue ;;
    esac
    cp -a "$item" "$ROOT$APP_DIR/"
done

# Normalise permissions: everything readable, binaries executable.
find "$ROOT$APP_DIR" -type d -exec chmod 755 {} +
find "$ROOT$APP_DIR" -type f -exec chmod 644 {} +
chmod 755 "$ROOT$APP_DIR/$EXE_NAME"
find "$ROOT$APP_DIR" -type f -name '*.so*' -exec chmod 755 {} +
find "$ROOT$APP_DIR/$DATA_NAME" -path '*/MonoBleedingEdge/x86_64/*' -type f -exec chmod 755 {} + 2>/dev/null || true

# --- Icons ----------------------------------------------------------------------
python3 - "$ICON" "$ROOT" "$PKG" "$REPLACE_WINDOW_ICON" "$ROOT$APP_DIR/$DATA_NAME/Resources/UnityPlayer.png" <<'PY'
import os, sys
from PIL import Image

src, root, pkg, replace_window_icon, window_icon = sys.argv[1:6]
img = Image.open(src).convert("RGBA")
w, h = img.size
if w != h:  # pad to a square so the icon isn't stretched
    side = max(w, h)
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.paste(img, ((side - w) // 2, (side - h) // 2))
    img = canvas

for size in (16, 22, 24, 32, 48, 64, 128, 256, 512):
    d = os.path.join(root, f"usr/share/icons/hicolor/{size}x{size}/apps")
    os.makedirs(d, exist_ok=True)
    img.resize((size, size), Image.LANCZOS).save(os.path.join(d, f"{pkg}.png"), optimize=True)

# Unity uses <Data>/Resources/UnityPlayer.png as the window icon (alt-tab, title bar).
if replace_window_icon == "1" and os.path.exists(window_icon):
    img.resize((128, 128), Image.LANCZOS).save(window_icon, optimize=True)
PY
find "$ROOT/usr/share/icons" -type f -exec chmod 644 {} +

# --- Launcher, desktop entry, metadata ----------------------------------------
sed -e "s|@APP_DIR@|$APP_DIR|g" -e "s|@APP_EXE@|$EXE_NAME|g" \
    "$HERE/videogamecapture.in" > "$ROOT/usr/bin/$PKG"
chmod 755 "$ROOT/usr/bin/$PKG"

install -m 644 "$HERE/videogamecapture.desktop" "$ROOT/usr/share/applications/$PKG.desktop"
RELEASE_DATE="$(date -u -r "$BUILD/$DATA_NAME/app.info" +%Y-%m-%d 2>/dev/null || date -u +%Y-%m-%d)"
sed -e "s|@VERSION@|$VERSION|g" -e "s|@DATE@|$RELEASE_DATE|g" "$HERE/videogamecapture.metainfo.xml" \
    > "$ROOT/usr/share/metainfo/io.itch.immernochnoah.videogamecapture.metainfo.xml"
chmod 644 "$ROOT/usr/share/metainfo/"*.xml

cat > "$ROOT/usr/share/doc/$PKG/copyright" <<EOF
Format: https://www.debian.org/doc/packaging-manuals/copyright-format/1.0/
Upstream-Name: VideoGameCapture
Upstream-Contact: https://github.com/ImmerNochNoah/VideoGameCapture/issues
Source: https://github.com/ImmerNochNoah/VideoGameCapture

Files: *
Copyright: ImmerNochNoah
License: GPL-3
 On Debian systems the full text of the GNU General Public License
 version 3 can be found in /usr/share/common-licenses/GPL-3.

Files: opt/videogamecapture/*/Plugins/libfmod*
Copyright: Firelight Technologies Pty Ltd.
License: FMOD-EULA
 FMOD is proprietary software, redistributed under the FMOD end user licence.
 See https://www.fmod.com/licensing

Files: opt/videogamecapture/UnityPlayer.so opt/videogamecapture/*_Data/*
Copyright: Unity Technologies
License: Unity-Runtime
 Unity runtime files, redistributed as part of a game built with Unity.
EOF
chmod 644 "$ROOT/usr/share/doc/$PKG/"*

# --- Control file ---------------------------------------------------------------
INSTALLED_SIZE="$(du -sk --exclude=DEBIAN "$ROOT" | cut -f1)"
cat > "$ROOT/DEBIAN/control" <<EOF
Package: $PKG
Version: $DEB_VERSION
Architecture: amd64
Maintainer: $MAINTAINER
Installed-Size: $INSTALLED_SIZE
Section: video
Priority: optional
Homepage: https://immernochnoah.itch.io/videogamecapture
Depends: libc6 (>= 2.17), libstdc++6, libgcc-s1, libgl1, libx11-6, libxext6, libxcursor1, libxi6, libxinerama1, libxrandr2, libxss1, libxxf86vm1, libxkbcommon0, libudev1, libdbus-1-3, libasound2t64 | libasound2, xdg-user-dirs, xdg-utils
Recommends: libpulse0, libvulkan1, libwayland-client0, libwayland-cursor0, libwayland-egl1, libcairo2, libpangocairo-1.0-0
Description: Play your consoles through a capture card with minimal delay
 VideoGameCapture (VGC) shows the video feed from almost any capture card on
 your monitor with minimal to no delay, so you can play directly through it.
 Stream the window on Discord or add it as a source in OBS.
 .
 Settings are stored in ~/.config/unity3d/ImmerNochNoah/VideoGameCapture and
 screenshots are saved to ~/Pictures/VideoGameCapture.
EOF

# Directories must not inherit the build user's umask (e.g. group-writable).
find "$ROOT" -type d -exec chmod 755 {} +

# --- Build ----------------------------------------------------------------------
mkdir -p "$OUT"
OUT="$(cd "$OUT" && pwd)"
DEB="$OUT/${PKG}_${DEB_VERSION}_amd64.deb"
dpkg-deb --root-owner-group -Zxz --build "$ROOT" "$DEB" >/dev/null
echo "Built $DEB ($(du -h "$DEB" | cut -f1))"
echo "Install with: sudo apt install \"$DEB\""
