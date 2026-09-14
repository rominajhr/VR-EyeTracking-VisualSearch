# VR Eye-Tracking Visual Search Task

A Unity-based VR visual search task developed for an eye-tracking experiment using the HTC VIVE Focus Vision.

The application presents participants with a target object among related and neutral distractors. Participants search for and grab the target while gaze and trial-level behavioral data are recorded.

## Tech Stack

- Unity 2022.3 LTS
- C#
- OpenXR
- VIVE OpenXR
- XR Interaction Toolkit
- Unity Input System
- HTC VIVE Focus Vision

## Task Setup

The current experiment consists of:

| Parameter | Value |
|---|---:|
| Practice trials | 5 |
| Experimental trials | 40 |
| Experimental blocks | 2 |
| Trials per block | 20 |
| Objects per trial | 16 |
| Target | 1 |
| Related distractors | 4 |
| Neutral distractors | 11 |
| Trial time limit | 15 s |
| Inter-trial delay | 2 s |
| Block break | 180 s |

Each experimental trial contains one target, four related distractors, and eleven neutral distractors.

## Trial Flow

For each trial:

1. A target is selected.
2. Distractors are selected.
3. The objects are spawned in the VR scene.
4. The target identity is recorded.
5. Eye-tracking and trial logging start.
6. The participant searches for the target.
7. The participant grabs the target to complete the trial.
8. The trial is recorded as `SUCCESS`.

If the target is not found within the time limit, the trial ends as a timeout.

After each trial, the spawned objects are cleared before the next trial begins. A break is provided between the two experimental blocks.

## Eye Tracking

Eye-gaze data are obtained through the VIVE OpenXR eye-gaze input.

`GazeRaycaster` uses the eye-gaze pose to generate a gaze ray and determine which object or AOI the participant is looking at.

The system records:

- Gaze origin
- Gaze direction
- Gaze hit position
- AOI
- Target
- Target/non-target status
- Fixation status
- Trial time

## AOI Detection

Each task object has a dedicated `AOI_Collider` used for gaze detection.

The AOI collider is separate from the physical interaction collider so that gaze detection and object grabbing can operate independently.

The current AOI categories are:

- Target
- Related distractor
- Neutral distractor
- Background / no hit

## Fixation Detection

The task includes an I-VT-style fixation detector based on gaze angular velocity.

Current velocity threshold:

30 degrees/second

## Data Logging

The application generates two CSV files for each session.

### Eye-Tracking Data

Sample-level gaze data are stored with fields including:

- Time
- TrialTime
- Trial
- Block
- Practice
- GazeOriginX
- GazeOriginY
- GazeOriginZ
- GazeDirectionX
- GazeDirectionY
- GazeDirectionZ
- HitX
- HitY
- HitZ
- AOI
- Target
- IsTarget
- IsFixation

Each row represents one gaze sample recorded during an active trial.

### Trial Data

Trial-level information is stored with fields including:

- Trial
- Block
- Practice
- Target
- Outcome
- RT
- SampleCount
- TargetSampleCount
- FirstTargetHitTime

## Project Structure

The main task scripts are located in:

Assets/
├── Scenes/
│   └── Main VR Scene.unity
│
└── Scripts/
    ├── GameManager.cs
    ├── GazeRaycaster.cs
    ├── EyeTrackingLogger.cs
    ├── IVTFixationDetector.cs
    └── ObjectAOI.cs

## Main Scripts

### GameManager.cs

Controls the experiment flow, including:

- Trial generation
- Target and distractor selection
- Object spawning
- Trial timing
- Practice trials
- Experimental blocks
- Block breaks
- Trial completion
- Scene cleanup

### GazeRaycaster.cs

Handles eye-gaze processing and AOI detection.

It:

- Reads the eye-gaze pose
- Generates the gaze ray
- Performs AOI raycasting
- Identifies the gazed object
- Sends gaze samples to the logger
- Sends gaze direction to the fixation detector

### EyeTrackingLogger.cs

Handles sample-level and trial-level data logging.

### IVTFixationDetector.cs

Calculates gaze angular velocity and classifies gaze samples as fixation/non-fixation according to the configured threshold.

### ObjectAOI.cs

Creates and manages the dedicated AOI collider used for gaze detection.

## Running the Task

1. Open the project in Unity 2022.3 LTS.
2. Open the main experimental scene:
   `Assets/Scenes/Main VR Scene.unity`
3. Configure OpenXR and VIVE OpenXR.
4. Connect the HTC VIVE Focus Vision.
5. Build and deploy the application to the headset.
6. Run the task and complete the practice and experimental trials.

## Output

At runtime, the application generates two CSV files:

- EyeTracking_YYYYMMDD_HHMMSS.csv
- Trials_YYYYMMDD_HHMMSS.csv

The eye-tracking file contains sample-level gaze information, while the trials file contains trial-level performance information.

Raw participant data are not intended to be stored in this repository.

## Status

The current implementation includes:

- VR visual search task
- Target/distractor generation
- Practice and experimental trials
- Multiple experimental blocks
- Trial timing
- Target interaction
- Eye tracking
- AOI detection
- Fixation detection
- Eye-tracking logging
- Trial-level logging
- Automatic trial and block progression
