"""Build a Debian package with Linux modes even on a Windows build host."""
import io
import sys
import tarfile
from pathlib import Path

binary, icon, output = map(Path, sys.argv[1:4])
version = sys.argv[4]
control = f"""Package: hannah
Version: {version}
Section: utils
Priority: optional
Architecture: amd64
Maintainer: 4Raisan <4Raisan@users.noreply.github.com>
Depends: tesseract-ocr, tesseract-ocr-eng, scrot | grim | gnome-screenshot, xdg-utils, libfontconfig1, libx11-6, libice6, libsm6, libxext6, libxrandr2, libicu74 | libicu72 | libicu76 | libicu70
Recommends: pulseaudio-utils | alsa-utils
Description: Hannah lecture panel monitor
"""
desktop = """[Desktop Entry]
Name=Hannah
Exec=/usr/bin/hannah
Icon=hannah
Terminal=false
Type=Application
Categories=Education;Utility;
"""

def archive(entries):
    buf = io.BytesIO()
    with tarfile.open(fileobj=buf, mode="w:xz", format=tarfile.GNU_FORMAT) as tar:
        for name, data, mode in entries:
            info = tarfile.TarInfo("./" + name)
            info.mode = mode
            info.size = len(data)
            tar.addfile(info, io.BytesIO(data))
    return buf.getvalue()

def member(name, data):
    header = f"{name:<16}{0:<12}{0:<6}{0:<6}{'100644':<8}{len(data):<10}" + chr(96) + "\n"
    return header.encode() + data + (b"\n" if len(data) % 2 else b"")

payload = archive([
    ("usr/bin/hannah", binary.read_bytes(), 0o755),
    ("usr/share/applications/hannah.desktop", desktop.encode(), 0o644),
    ("usr/share/icons/hicolor/scalable/apps/hannah.svg", icon.read_bytes(), 0o644),
])
output.write_bytes(b"!<arch>\n" + member("debian-binary", b"2.0\n")
                   + member("control.tar.xz", archive([("control", control.encode(), 0o644)]))
                   + member("data.tar.xz", payload))
