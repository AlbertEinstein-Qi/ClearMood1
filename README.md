# ClearMood1

Unity VR research project for anxiety induction and guided recovery, targeting Meta Quest 2.

## Open the project

1. Install Git and Git LFS. Run `git lfs install` before cloning.
2. Clone this repository, then run `git lfs pull` inside the checkout to download the scene and model assets.
3. Add the checkout directory in Unity Hub and open it with **Unity 2022.3.62f3c1**.
4. Allow Unity to restore the dependencies listed in `Packages/manifest.json` and rebuild its asset cache. The Unity MCP dependency uses a Git URL, so Git and network access are needed during package restoration.

Project scenes include `Assets/Scenes/the hall.unity` and `Assets/Space2.unity`. The existing Build Settings are preserved. Main dependencies include XR Interaction Toolkit 2.6.5, TextMeshPro 3.0.7, OpenXR 1.14.3 and URP 14.0.12.

## Repository contents

`Assets`, all asset `.meta` files, `Packages`, `ProjectSettings` and project documentation are included. Generated Unity caches, IDE files, builds, credentials and participant measurement exports are excluded. Large PLY and FBX assets are stored through Git LFS.

## Research data

The Windows questionnaire loggers currently use `D:\AA-My_research_project\PolarBridge\exports`. Polar acquisition is an external program and is not part of this Unity directory. Review the data paths before running on another computer. Standalone Quest builds use their application persistent-data directory where supported by the existing scripts.

This repository contains the game project, not participant data or the external PolarBridge program. STAI wording and scoring are preserved as configured in the supplied project; no new validation claim is made by this upload.

## Third-party assets

Existing third-party notices and licenses are retained with their assets. No additional redistribution license is granted by this repository.
