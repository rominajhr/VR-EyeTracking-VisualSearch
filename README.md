# VR Eye-Tracking Visual Search Task

A Unity VR visual-search task for the HTC VIVE Focus Vision. Participants search for a named target among distractor objects and pick it up. The application records gaze samples, AOI hits, trial outcomes, and incorrect object pickups.

## Tested Setup

- Unity 6.2 (`6000.2.8f1`)
- HTC VIVE Focus Vision
- Android APK build
- VIVE OpenXR Plugin `2.5.0`
- Unity OpenXR and XR Interaction Toolkit

Keep the project on the tested Unity and package versions during data collection. If a package, scene, or task script changes, make a new build and verify it before using it with participants.

## Task Design

| Parameter | Value |
|---|---:|
| Practice trials | 5 |
| Experimental blocks | 2 |
| Experimental trials per block | 20 |
| Total experimental trials | 40 |
| Objects per trial | 16 |
| Target | 1 |
| Related distractors | 4 |
| Neutral distractors | 11 |
| Trial time limit | 15 s |
| Inter-trial delay | 2 s |
| Break between experimental blocks | 10 s |

A trial ends when the participant picks up the target or the time limit expires. Picking up a distractor does not end the trial; each incorrect pickup increments `WrongGrabCount`. Participants may move objects during a trial. Gaze AOIs are attached to their objects and move with them.

## Layout Sets

At the run setup screen, select one of three fixed-seed layouts:

| Set | Seed |
|---|---:|
| A | `20261122` |
| B | `20261123` |
| C | `20261124` |

The selected set and seed are written to the output files. Use the same application build, object assets, and scene settings when repeating a set. A/B/C are layout choices; they do not select handedness.

Hand use is managed by the researcher according to the study protocol. The application does not ask for or automatically record the participant's dominant hand or hand condition. Record the coded participant ID, dominant hand, hand used, and selected set in the study's separate session log. The app-generated filenames use timestamps and do not contain a participant ID.

### Setup controls

- **VR:** use the primary button to choose a set; press a trigger to start.
- **Unity Editor/PC:** use the arrow keys to choose; press Enter to start.

## Eye Tracking and AOIs

The gaze ray is obtained from VIVE's per-eye eye-tracking API. The application records gaze origin and direction, ray-hit position, the hit AOI, target identity, and per-eye validity flags. `GazeRaycaster` performs the AOI raycast, and `ObjectAOI` supplies the gaze collider attached to each task object.

AOI values include task-object names, `CUE` for the target cue, and `NONE` when the gaze ray does not hit a labelled AOI. `IsTarget` indicates whether the hit AOI is the current target. Fixations are classified by the included I-VT-style detector using a 30 degrees/second velocity threshold.

`ViveLeftGazeValid`, `ViveRightGazeValid`, and `ViveAnyEyeValid` describe validity from the VIVE eye-gaze API. `PoseTracked` and `TrackingState` are additional generic OpenXR pose diagnostics; they are not substitutes for the VIVE eye-validity fields and should not be used alone to discard gaze rows.

## Output Files

The app writes three timestamped CSV files to its Android app data folder (under `Android/data/<application-id>/files/`, when accessible):

- `EyeTracking_YYYYMMDD_HHMMSS.csv` — one row per gaze sample during a trial.
- `Trials_YYYYMMDD_HHMMSS.csv` — one row per trial.
- `RunDiagnostics_YYYYMMDD_HHMMSS.csv` — run selection, target selection, trial setup, and trial-start events.

### Eye-tracking fields

The sample-level file includes time, trial time, trial/block/practice identifiers, gaze origin and direction, hit position, `AOI`, `Target`, `IsTarget`, `IsFixation`, `LayoutSet`, `RandomSeed`, gaze-ray status, OpenXR pose diagnostics, and VIVE per-eye validity flags.

### Trial fields

The trial-level file includes `Trial`, `Block`, `Practice`, `Target`, `Outcome`, `RT`, `SampleCount`, `ValidGazeSampleCount`, `TargetSampleCount`, `FirstTargetHitTime`, `WrongGrabCount`, `LayoutSet`, and `RandomSeed`.

Keep the three CSVs from each session together. Do not commit participant-level CSVs or other identifiable research data to the public repository.

## Unity Project Structure

Main task scripts are in `Assets/Scripts/`:

- `GameManager.cs` — setup screen, seeded trial generation, spawning, timing, and task flow.
- `GazeRaycaster.cs` — eye-gaze input, raycasting, and AOI identification.
- `EyeTrackingLogger.cs` — sample-level and trial-level CSV logging.
- `ObjectAOI.cs` — gaze AOI colliders.
- `IVTFixationDetector.cs` — I-VT-style fixation classification.
- `TrackableObject.cs`, `ObjectFamily.cs`, and `GrabChacker.cs` — object metadata and interaction support.

The main scene is `Assets/Scenes/Main VR Scene.unity`.

## Build and Run

1. Open the project with Unity `6000.2.8f1` and let package import finish.
2. Confirm the Android build target is active.
3. In **Project Settings → XR Plug-in Management → Android**, enable OpenXR and VIVE XR Support.
4. In **Project Settings → XR Plug-in Management → OpenXR → Android**, enable the VIVE XR Eye Tracker feature required by the VIVE eye-gaze API.
5. Open `Assets/Scenes/Main VR Scene.unity` and confirm it is included in the Android scene list.
6. Build an APK from **File → Build Profiles → Android → Build** and install it on the headset.
7. At the setup screen, select the planned layout set before starting the run.

## Repository Hygiene

Unity regenerates `Library`, `Temp`, `Logs`, and build intermediates. Do not add these, Windows player builds (for example, `test/` containing an `.exe` and `*_Data/`), APKs, local Gradle diagnostic logs, patch-transfer files, or participant data to Git. Keep Unity `.meta` files for assets that are committed.
