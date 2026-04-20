# Mixed Reality Surgical Navigation System for Soft Tissue

A self-contained mixed-reality surgical navigation platform that runs entirely on a Microsoft HoloLens 2 and provides image-guided intraoperative support for open hepatic interventions. The system integrates retro-reflective instrument tracking via the HoloLens 2 AHAT depth camera, an external reference tool for stable holographic anchoring, biomechanical soft-tissue deformation correction, real-time microwave (MW) probe trajectory visualization with live probe-tip-to-tumor distance readout, and an ablation-zone prediction overlay.

This repository contains the **Unity (HoloLens 2) client** portion of the system developed by Bowen Xiang (Vanderbilt Biomedical Modeling Lab, Miga Group). The deformation-correction back-end is an independent C++/MATLAB library (**BMLToolkit**) and is not distributed here; see the "External dependency" section below.

---

## Publications

If you use this system, please cite:

1. **Xiang B., Heiselman J. S., Miga M. I.** "Comprehensive mixed reality surgical navigation system for liver surgery." *Journal of Medical Imaging* **12**(5), 055001 (2025). DOI: [10.1117/1.JMI.12.5.055001](https://doi.org/10.1117/1.JMI.12.5.055001)
2. **Xiang B., Heiselman J. S., Su D., Miga M. I.** "Mixed Reality Surgical Navigation System for Liver Interventions with Comprehensive Validation using Subsurface Target Localization." *IEEE Transactions on Biomedical Engineering* (in review, 2026).

---

## Repository contents

```
Assets/
├── HoloLensIRTracking/          # IR-marker tool tracking (based on Martin-Gomez et al., STTAR)
│   ├── Plugins/WSA/ARM64/       # Native tracking DLL (HoloLens 2, ARM64)
│   └── Scripts/IRToolTrack/     # IRToolController.cs, IRToolTracking.cs
├── Scripts/                     # Application-level logic
│   ├── DisplayController.cs     # Server/client networking, voice commands, model dispatch
│   ├── DistanceDisplay.cs       # On-device distance HUD
│   ├── NeedleTumorTracker.cs    # MW probe -> nearest tumor centroid trajectory + distance
│   ├── ProbeFreezManager.cs     # Ablation-zone visualization
│   ├── model_server.py          # PC-side server: streams registered models + transforms
│   ├── udp.py, udpliver.py      # UDP helpers
│   ├── LIBR.bat, RunAll.bat     # Local orchestration that invokes BMLToolkit's LIBR pipeline
│   ├── AnalyzeData.m, plot.m    # Offline analysis (MATLAB) for paper figures/tables
│   └── *.txt, *.png, *.vtk      # Measurement artifacts produced during validation studies
├── Scenes/TrackingSample.unity  # Main scene
├── MRTK/, XR/, XRI/             # Mixed Reality Toolkit + XR Interaction
├── AzureObjectAnchors.SDK/
├── Materials/, Models/, Configs/
└── TextMesh Pro/
Packages/                        # Unity package manifest
ProjectSettings/
```

---

## System architecture

Three phases:

1. **Preoperative** — CT/MRI of the liver is segmented in 3D Slicer. BMLToolkit pre-computes a linearized iterative boundary reconstruction (**LIBR**) deformation basis from ~45 surface control points.
2. **Intraoperative** — HoloLens 2 tracks (a) a stylus, (b) an external retro-reflective reference tool that serves as the fixed world origin, and (c) a microwave ablation probe. The stylus acquires anterior surface and salient-feature points (falciform, left/right inferior ridge, posterior patches). These are transmitted to the PC via UDP; the PC runs weighted ICP (wICP) + LIBR non-rigid registration and streams the deformation-corrected liver, vasculature, and tumor meshes back to the headset over TCP.
3. **Display** — the HoloLens client renders the aligned models in the surgeon's field of view, clusters tumor centroids, draws a live probe-tip-to-nearest-tumor line with a numeric distance readout, and optionally overlays a predicted ablation-zone ellipsoid. Voice commands toggle rigid/non-rigid views and ablation visibility.

Coordinate chain: the external reference tool defines the HoloLens world origin; all tracked tools and displayed meshes are expressed in that frame, mitigating the drift inherent to the HoloLens built-in SLAM.

---

## External dependency: BMLToolkit (not included)

The deformation-correction pipeline (wICP rigid registration, LIBR non-rigid registration, and mesh deformation) is **not part of this repository**. It is implemented in an independent library — **BMLToolkit**, developed by Jon S. Heiselman in the Vanderbilt Biomedical Modeling Lab — which is a C++/VTK/MATLAB code base with the following executables used by this project:

- `LIBR_GeneralWeightedPatchICP.exe` — weighted ICP with salient-feature patches (rigid initialization)
- `LIBR_NonrigidCXX_LIBR_LIVR_scaling_Tikhonov.exe` — non-rigid LIBR optimizer
- `LIBR_DeformIntraOpTarget2.exe` — warps preoperative meshes into the intraoperative configuration

These are invoked from [`Assets/Scripts/LIBR.bat`](Assets/Scripts/LIBR.bat) and [`Assets/Scripts/RunAll.bat`](Assets/Scripts/RunAll.bat). To reproduce the full pipeline you will need a BMLToolkit build; contact the authors.

Relevant citations for the deformation-correction methods:

- Clements L. W., *et al.* "Robust surface registration using salient anatomical features for image-guided liver surgery." *Med. Phys.* **35**(6), 2528–2540 (2008).
- Heiselman J. S., Jarnagin W. R., Miga M. I. "Intraoperative correction of liver deformation using sparse surface and vascular features via linearized iterative boundary reconstruction." *IEEE Trans. Med. Imaging* **39**(6), 2223–2234 (2020).

The IR tool-tracking component (under `Assets/HoloLensIRTracking/`) is adapted from:

- Martin-Gomez A., *et al.* "STTAR: Surgical Tool Tracking using Off-the-Shelf Augmented Reality Head-Mounted Displays." *IEEE Trans. Vis. Comput. Graph.* **30**(7), 3578–3593 (2024).

---

## Build & deploy

1. **Unity** 2021.3 LTS or compatible, with UWP Build Support + IL2CPP.
2. **Visual Studio 2022** with "Universal Windows Platform development" + ARM64 tools.
3. Open the project in Unity, load `Assets/Scenes/TrackingSample.unity`, and build for **UWP / ARM64 / Release**.
4. Open the generated `.sln` in Visual Studio and deploy to a **research-mode-enabled** HoloLens 2 over USB or remote machine.
5. Research mode is required for AHAT depth-camera access.

---

## Local configuration — you will need to edit these for your setup

This repository is published as-is from the development machine used for the JMI 2025 / TBME 2026 studies. Several paths and addresses are hard-coded to that specific environment; **review and adjust them before running on your own hardware**:

| File | What to update |
|---|---|
| [`Assets/Scripts/DisplayController.cs`](Assets/Scripts/DisplayController.cs) | `hostIPAddress` / `port` — IP of the PC running `model_server.py`. Exposed as a `[SerializeField]` and so can also be set from the Unity Inspector. |
| [`Assets/Scripts/model_server.py`](Assets/Scripts/model_server.py), [`udpliver.py`](Assets/Scripts/udpliver.py) | Dataset paths and UDP port. |
| [`Assets/Scripts/LIBR.bat`](Assets/Scripts/LIBR.bat), [`RunAll.bat`](Assets/Scripts/RunAll.bat) | `INTRAOP_FOLDER`, `PREOP_FOLDER`, `BUILD_DIR` (BMLToolkit install), and case prefix (`CY`). |

No patient data is included in this repository — only path placeholders that refer to a study case on the development machine.

---

## Hardware

- Microsoft HoloLens 2 (research mode enabled)
- Custom retro-reflective reference tool, tracked stylus, and microwave probe with sphere markers (6.5 mm IR-retroreflective, or adjust in `SampleTool` GameObject)
- Optional: Polaris Vega optical tracker (NDI) for validation / ground-truth measurement

---

## License

**Copyright (c) 2025 Bowen Xiang. All Rights Reserved.**

This repository is made publicly visible for academic reference and to support
the publications listed above. No right to use, copy, modify, redistribute, or
create derivative works is granted. See [`LICENSE`](LICENSE) for the full
notice and contact information for licensing inquiries.

Third-party components incorporated in this project (the HoloLens 2 IR tracking
library, Mixed Reality Toolkit, XR Interaction Toolkit, TextMesh Pro, Azure
Object Anchors SDK, OpenCV, libtiff, zlib, etc.) remain subject to their
original licenses; those notices are preserved in
[`LICENSE-THIRD-PARTY.md`](LICENSE-THIRD-PARTY.md).

## Acknowledgements

This work was supported by NIH/NIBIB grant **R01EB027498**. The IR tracking component builds on Wenhao Gu's [HoloLens2-ResearchMode-Unity](https://github.com/petergu684/HoloLens2-ResearchMode-Unity) and Andreas Keller's [HoloLens2-IRTracking](https://github.com/andreaskeller96/HoloLens2-IRTracking). Third-party libraries used inside the tracking DLL include [OpenCV](https://github.com/opencv/opencv), [libtiff](https://gitlab.com/libtiff/libtiff), and [zlib](https://github.com/madler/zlib).

## Contact

Bowen Xiang — `bowen.xiang@vanderbilt.edu`
