# VR Eye-Tracking Visual Search Task

A Unity-based Virtual Reality (VR) visual search task developed for collecting eye-tracking and behavioral data during object search.

The task is designed for use with the **HTC VIVE Focus Vision** and its integrated eye-tracking system through the VIVE OpenXR framework.

## Overview

In each trial, participants are presented with a set of objects in a virtual environment and are instructed to search for a specific target object.

The task records:

- Eye-gaze position and direction
- Gaze intersections with objects
- Areas of Interest (AOIs)
- Target and non-target gaze samples
- Fixation status
- Trial reaction time
- Trial outcome
- Number of gaze samples
- Target-related gaze measures

The project is intended specifically for the implementation and execution of the VR experimental task.

## Hardware

- HTC VIVE Focus Vision
- Integrated eye-tracking system
- VR-compatible computer

## Software

- Unity 2022.3 LTS
- Unity Input System
- OpenXR Plugin
- VIVE OpenXR Plugin
- XR Interaction Toolkit
- C#

## Task Structure

The current task consists of a practice phase followed by two experimental blocks.

### Practice Phase

- 5 practice trials

### Experimental Phase

- 40 experimental trials
- 2 experimental blocks
- 20 trials per block
- 180-second break between blocks

## Trial Configuration

Each trial contains 16 objects:

| Parameter | Value |
|---|---:|
| Total objects | 16 |
| Target objects | 1 |
| Related distractors | 4 |
| Neutral distractors | 11 |
| Maximum trial duration | 15 seconds |
| Inter-trial delay | 2 seconds |

The target and distractor objects are selected and spawned at the beginning of each trial.

## Trial Flow

Each trial follows this general sequence:

1. Select the target object.
2. Select related distractors.
3. Select neutral distractors.
4. Spawn the objects in the VR scene.
5. Present the target information.
6. Start eye-tracking and trial logging.
7. Participant searches for the target.
8. Participant grabs the target object.
9. Trial ends when the target is successfully found or the time limit is reached.
10. Objects are cleared before the next trial.

A successful target interaction is recorded as `SUCCESS`.

If the participant does not find the target within 15 seconds, the trial is recorded as a timeout.

## Eye Tracking

Eye-gaze data are obtained from the eye-gaze pose provided by the VIVE OpenXR system.

The gaze ray is generated using the eye-gaze pose and is used to determine which object or AOI the participant is looking at.

For each gaze sample, the system records:

- Gaze origin
- Gaze direction
- Gaze hit position
- AOI identifier
- Target identifier
- Target/non-target status
- Fixation status
- Trial time

## Areas of Interest (AOIs)

Each task object has a dedicated AOI collider used for gaze detection.

The AOI collider is separated from the object's physical interaction collider so that gaze detection does not interfere with grabbing or other object interactions.

The task currently distinguishes between:

- Target
- Related distractors
- Neutral distractors
- Background / no object

AOI identification is based on the object intersected by the gaze ray.

## Fixation Detection

The task includes an I-VT-style fixation detector based on gaze angular velocity.

The current velocity threshold is:

```text
30 degrees/second
```

The fixation detector can be adjusted during later validation and preprocessing of the collected data.

## Data Logging

The task generates two CSV files for each experimental session.

### Eye-Tracking CSV

The eye-tracking file contains sample-level gaze data.

The main columns are:

```text
Time
TrialTime
Trial
Block
Practice
GazeOriginX
GazeOriginY
GazeOriginZ
GazeDirectionX
GazeDirectionY
GazeDirectionZ
HitX
HitY
HitZ
AOI
Target
IsTarget
IsFixation
```

Each row represents one gaze sample recorded during an active trial.

### Trials CSV

The trial-level file contains information about each completed trial.

The main columns are:

```text
Trial
Block
Practice
Target
Outcome
RT
SampleCount
TargetSampleCount
FirstTargetHitTime
```

## Main Scripts

The main task-related scripts are located in:

```text
Assets/
└── Scripts/
    ├── GameManager.cs
    ├── GazeRaycaster.cs
    ├── EyeTrackingLogger.cs
    ├── IVTFixationDetector.cs
    └── ObjectAOI.cs
```

Other supporting scripts may also be present in the project.

## Script Responsibilities

### GameManager.cs

Controls the overall task flow, including:

- Practice trials
- Experimental trials
- Target selection
- Distractor selection
- Object spawning
- Trial timing
- Trial completion
- Block progression
- Block breaks
- Experiment completion
- Cleanup of spawned objects

### GazeRaycaster.cs

Handles eye-gaze processing and AOI detection.

Its main responsibilities include:

- Reading the eye-gaze pose
- Generating the gaze ray
- Raycasting against AOI colliders
- Identifying the gazed object
- Sending gaze information to the logger
- Sending gaze direction to the fixation detector

### EyeTrackingLogger.cs

Handles data recording.

It records:

- Sample-level eye-tracking data
- Trial-level behavioral data
- Target information
- Trial reaction time
- Trial outcome
- Fixation information

### ObjectAOI.cs

Creates and manages the dedicated AOI collider for each object.

The AOI collider is configured as a trigger and is used specifically for gaze-based object detection.

### IVTFixationDetector.cs

Implements the current velocity-based fixation detection method.

## Main Scene

The primary experimental scene is:

```text
Assets/Scenes/Main VR Scene.unity
```

This scene contains the environment, task setup, interaction components, eye-tracking components, and experiment controller required to run the task.

## Running the Task

1. Open the project in Unity.
2. Open:

```text
Assets/Scenes/Main VR Scene.unity
```

3. Make sure the required OpenXR and VIVE OpenXR components are installed and configured.
4. Connect the HTC VIVE Focus Vision.
5. Build and deploy the application to the target VR environment.
6. Start the experiment.
7. Complete the practice trials.
8. Complete the two experimental blocks.

## Current Task Status

The current implementation includes:

- VR visual search environment
- Target and distractor generation
- Practice trials
- Experimental blocks
- Trial timing
- Inter-trial delay
- Block breaks
- Target grabbing
- Eye-gaze acquisition
- Gaze raycasting
- AOI detection
- Target identification
- I-VT-style fixation detection
- Trial-level logging
- Sample-level eye-tracking logging
- Automatic trial and block progression

## Data Storage

The experiment generates eye-tracking and trial CSV files during execution.

Experimental participant data should be stored separately from the source-code repository unless explicitly intended to be version-controlled.

## Project Purpose

This repository contains the Unity implementation of the VR visual search task used for the eye-tracking experiment.

It focuses on the **experimental task implementation and data collection pipeline**, rather than the subsequent statistical analysis or machine-learning components.
