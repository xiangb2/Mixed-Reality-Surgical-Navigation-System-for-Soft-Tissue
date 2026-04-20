# Third-Party License Notices

This repository incorporates software released by third parties under their own
licenses. The relevant notices are reproduced below. These licenses apply **only
to the specific third-party components they cover**; all other content in this
repository is subject to the terms of the top-level `LICENSE` file.

---

## HoloLens2-IRTracking (Andreas Keller, 2023)

Applies to content under `Assets/HoloLensIRTracking/` and the associated native
tracking library, which are derived from
<https://github.com/andreaskeller96/HoloLens2-IRTracking>.

```
MIT License

Copyright (c) 2023 Andreas Keller

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

---

## HoloLens2-ResearchMode-Unity (Wenhao Gu / petergu684)

The native tracking DLL is built on Wenhao Gu's HoloLens 2 research-mode plugin,
available at <https://github.com/petergu684/HoloLens2-ResearchMode-Unity>.
Please refer to that repository for its license terms.

---

## Mixed Reality Toolkit (MRTK), XR Interaction Toolkit, TextMesh Pro, Azure Object Anchors SDK

The contents of `Assets/MRTK/`, `Assets/XR/`, `Assets/XRI/`, `Assets/TextMesh Pro/`,
and `Assets/AzureObjectAnchors.SDK/` are Microsoft / Unity Technologies components
distributed under their respective end-user license agreements. Please refer to
the original Unity Package Manager sources for their canonical license terms.

---

## Libraries bundled inside the native tracking DLL

The precompiled tracking library under `Assets/HoloLensIRTracking/Plugins/`
internally links against:

* [OpenCV](https://github.com/opencv/opencv) — Apache License 2.0
* [libtiff](https://gitlab.com/libtiff/libtiff) — libtiff license
* [zlib](https://github.com/madler/zlib) — zlib license

Please refer to the upstream projects for their full license texts.
