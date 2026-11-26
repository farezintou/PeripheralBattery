# Third-party software

- **HaloBattery providers**, https://github.com/HeyOkay/HaloBattery,
  commit `3c2a07260ee0946879dbf4851939506ee20ef72f`, MIT,
  copyright 2026 Halo Battery contributors. Source is in `backend/providers/` and the
  license is in `third_party/HaloBattery-LICENSE`. Local change: the package's eager
  provider imports are replaced with an empty initializer. `backend/snapshot.py` is
  our adapter and selects which provider modules execute. UI, phone and controller
  integrations are not launched. Original source documentation is retained.
- **HeadsetControl 4.3.0**, https://github.com/Sapd/HeadsetControl, GPL-3.0.
  The official Windows x86_64 portable executable is distributed unchanged. Its exact
  corresponding source archive is included beside it in `third_party/source/` in
  the portable ZIP, and its license in `third_party/HeadsetControl-LICENSE`.
- **CPython 3.13.12 embeddable x64**, https://www.python.org/, Python Software Foundation
  license. Distributed unmodified except for `python313._pth` to use our backend folder.
  Its license is `runtime/LICENSE.txt` in the portable ZIP.
- **hidapi Python binding 0.15.0**, https://pypi.org/project/hidapi/, and its bundled HIDAPI.
  See the wheel's `runtime/hidapi-0.15.0.dist-info/licenses/` for the applicable license texts.
- **pyserial 3.5**, https://pypi.org/project/pyserial/, BSD license. Its license and
  metadata are retained under `runtime/pyserial-3.5.dist-info/` in the portable ZIP.

Exact binary source URLs and SHA256 digests: `dependencies.lock.json`.
The native G435 and passive Xenta readers use published protocol descriptions:
https://github.com/deddroid/logitech-g435-battery/blob/main/docs/PROTOCOL.md and
https://github.com/daeoxide/attackshark-battery-windows/blob/main/docs/PROTOCOL.md.
