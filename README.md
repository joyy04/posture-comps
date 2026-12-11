# Posture Coach: A Real-Time Posture Monitoring System with Wearable Motion Sensors

**Joy Botros** · Occidental College · Computer Science Senior Comprehensive Project (2026)

## Overview

Poor posture is a widespread health concern among desk workers and college students, but most wearable posture systems focus on classification accuracy and give less attention to how different bodies affect sensor readings or whether users find the feedback useful.

The Posture Coach is a real-time posture monitoring system built with twelve Sony mocopi IMU sensors and Unity. It streams live sensor data into a 3D avatar, calculates posture angles across the whole body, calibrates to each user's own neutral posture, automatically detects whether the user is sitting or standing, and gives yellow and red alerts along with summaries every five minutes.

The system detects five posture problems:

| Mode | Posture problem | Rule (change from the user's neutral) |
|---|---|---|
| Sitting | Slouching | Forward Lean > 4.5° or Pelvic Tilt < −15° |
| Sitting | Leaning to one side | Shoulder Tilt > 2.4° |
| Sitting | Legs crossed | Thigh Symmetry > 5.1° |
| Standing | Slouching | Forward Lean > 3.0° or Pelvic Tilt < −23° |
| Standing | Shifting weight | Body Sway > 2.7° |

The cutoffs were chosen using recordings from 23 participants. Across all participants, the rules reached 97–100% balanced accuracy, and cross-validation on participants left out of choosing the cutoffs gave 95–100%. In a second round of user testing, the system received an average System Usability Scale score of 75.8.

The full paper is available here: (https://drive.google.com/file/d/1gdFZCKPyTlRFDaxrUsq3CM-BdVIZj3YK/view?usp=sharing)

## Repository Structure

- `Assets/PostureCoach/`: Posture Coach scripts (angles, calibration, sitting/standing detection, rules, alerts, summaries, logging)
- `Assets/Scripts/`: Phase 1 data collection scripts
- `Assets/Scenes/PostureCoach.unity`: main scene
- `Assets/MocopiReceiver/`: Sony mocopi Receiver Plugin for Unity (v1.1.0)
- `Data/Phase1/`: anonymized posture recordings from 23 participants (CSV), one folder per participant
- `Data/Survey/`: anonymized usability survey responses
- `Analysis/`: Python script that reproduces the results in the paper

## Requirements

- Windows 10 or 11 (64-bit)
- Unity 6000.5.5f1
- Two Sony mocopi sets (twelve sensors) and the mocopi PC application
- Python 3 with pandas, NumPy, and SciPy (for the analysis; see `Analysis/requirements.txt`)

## Running the Posture Coach

1. Clone the repository and open it in Unity Hub with **Add → Add project from disk**.
2. Open `Assets/Scenes/PostureCoach.unity`.
3. Put on the sensors, then connect and calibrate them in the mocopi PC application.
4. Set the mocopi PC application to send motion data to this computer on port **12351**.
5. Press **Play** and follow the on-screen calibration, first sitting and then standing.

Session data is saved to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Posture\`.

## Reproducing the Analysis

From the repository root:

```
pip install -r Analysis/requirements.txt
python Analysis/posture_analysis.py
```

The script prints every result reported in the paper and saves them as CSV files in `Analysis/results/`. It takes about a minute to run.

## Data

All participant data is identified only by participant number. `Data/Survey/round1_survey.csv` and `round2_survey.csv` contain the usability scores used by the analysis. `Data/Survey/full/` contains the complete survey responses, including demographic and health questions, with names, IP addresses, and locations removed. Original BVH motion recordings are available at: https://drive.google.com/drive/folders/1vL9ZEYhPQj_ODAwO5vTSDe6ZLIRqVN6I?usp=sharing
