using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using VIVE.OpenXR;
using VIVE.OpenXR.EyeTracker;


public class GazeRaycaster : MonoBehaviour
{
    [Header("References")]
    public InputActionReference eyePose;

    public IVTFixationDetector fixationDetector;

    public EyeTrackingLogger logger;


    [Header("Raycast Settings")]
    public float maxDistance = 10f;

    public LayerMask aoiLayers;


    private bool previousTrialState = false;
    private bool loggedViveApiError = false;


    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }


    private void OnEnable()
    {
        if (eyePose != null)
        {
            eyePose.action.Enable();

            Debug.Log(
                "[GAZE] OpenXR EyeGaze action enabled | " +
                "enabled=" + eyePose.action.enabled +
                " | phase=" + eyePose.action.phase
            );
        }
        else
        {
            Debug.LogWarning(
                "[GAZE] Eye Pose action reference is NULL; " +
                "VIVE Eye Tracker API will still be used for gaze."
            );
        }
    }


    private void OnDisable()
    {
        if (eyePose != null)
        {
            eyePose.action.Disable();
        }
    }


    private void Update()
    {
        if (logger == null || fixationDetector == null)
        {
            return;
        }

        bool trialActive = logger.TrialActive;

        if (trialActive && !previousTrialState)
        {
            fixationDetector.ResetDetector();
        }

        previousTrialState = trialActive;

        if (!trialActive)
        {
            return;
        }

        // Keep the generic OpenXR pose flags for diagnosis. The gaze ray itself
        // comes from VIVE's per-eye API, which provides an explicit isValid flag.
        bool poseTracked = false;
        int trackingState = 0;
        var action = eyePose != null ? eyePose.action : null;
        if (action != null && action.enabled)
        {
            PoseState poseState = action.ReadValue<PoseState>();
            poseTracked = poseState.isTracked;
            trackingState = (int)poseState.trackingState;
        }

        Vector3 gazeOrigin;
        Vector3 gazeDirection;
        bool viveApiAvailable;
        bool leftEyeValid;
        bool rightEyeValid;

        bool gazeValid = TryReadViveGaze(
            out gazeOrigin,
            out gazeDirection,
            out viveApiAvailable,
            out leftEyeValid,
            out rightEyeValid
        );

        if (!gazeValid)
        {
            fixationDetector.ResetDetector();
            logger.LogInvalidGaze(
                poseTracked,
                trackingState,
                viveApiAvailable,
                leftEyeValid,
                rightEyeValid
            );
            return;
        }

        gazeDirection.Normalize();

        bool isFixation = fixationDetector.IsFixating(gazeDirection);
        Ray ray = new Ray(gazeOrigin, gazeDirection);

        RaycastHit hit;
        if (Physics.Raycast(
            ray,
            out hit,
            maxDistance,
            aoiLayers,
            QueryTriggerInteraction.Collide
        ))
        {
            ObjectAOI aoi = hit.collider.GetComponentInParent<ObjectAOI>();
            string aoiID = aoi != null ? aoi.objectID : "UNKNOWN";

            logger.LogGaze(
                gazeOrigin,
                gazeDirection,
                hit.point,
                aoiID,
                isFixation,
                poseTracked,
                trackingState,
                viveApiAvailable,
                leftEyeValid,
                rightEyeValid
            );
        }
        else
        {
            Vector3 noHitPoint = gazeOrigin + gazeDirection * maxDistance;

            logger.LogGaze(
                gazeOrigin,
                gazeDirection,
                noHitPoint,
                "NONE",
                isFixation,
                poseTracked,
                trackingState,
                viveApiAvailable,
                leftEyeValid,
                rightEyeValid
            );
        }
    }


    private bool TryReadViveGaze(
        out Vector3 gazeOrigin,
        out Vector3 gazeDirection,
        out bool apiAvailable,
        out bool leftEyeValid,
        out bool rightEyeValid
    )
    {
        gazeOrigin = Vector3.zero;
        gazeDirection = Vector3.zero;
        apiAvailable = false;
        leftEyeValid = false;
        rightEyeValid = false;

        try
        {
            XR_HTC_eye_tracker.Interop.GetEyeGazeData(
                out XrSingleEyeGazeDataHTC[] eyeGazes
            );

            if (eyeGazes == null)
            {
                return false;
            }

            apiAvailable = true;

            int leftIndex = (int)XrEyePositionHTC.XR_EYE_POSITION_LEFT_HTC;
            int rightIndex = (int)XrEyePositionHTC.XR_EYE_POSITION_RIGHT_HTC;

            XrSingleEyeGazeDataHTC leftGaze = default(XrSingleEyeGazeDataHTC);
            XrSingleEyeGazeDataHTC rightGaze = default(XrSingleEyeGazeDataHTC);

            if (eyeGazes.Length > leftIndex)
            {
                leftGaze = eyeGazes[leftIndex];
                leftEyeValid = leftGaze.isValid;
            }

            if (eyeGazes.Length > rightIndex)
            {
                rightGaze = eyeGazes[rightIndex];
                rightEyeValid = rightGaze.isValid;
            }

            if (!leftEyeValid && !rightEyeValid)
            {
                return false;
            }

            Vector3 leftOrigin = Vector3.zero;
            Vector3 leftDirection = Vector3.zero;
            Vector3 rightOrigin = Vector3.zero;
            Vector3 rightDirection = Vector3.zero;

            if (leftEyeValid)
            {
                leftOrigin = leftGaze.gazePose.position.ToUnityVector();
                leftDirection = leftGaze.gazePose.orientation.ToUnityQuaternion() * Vector3.forward;
            }

            if (rightEyeValid)
            {
                rightOrigin = rightGaze.gazePose.position.ToUnityVector();
                rightDirection = rightGaze.gazePose.orientation.ToUnityQuaternion() * Vector3.forward;
            }

            if (leftEyeValid && rightEyeValid)
            {
                gazeOrigin = (leftOrigin + rightOrigin) * 0.5f;
                gazeDirection = leftDirection.normalized + rightDirection.normalized;
            }
            else if (leftEyeValid)
            {
                gazeOrigin = leftOrigin;
                gazeDirection = leftDirection;
            }
            else
            {
                gazeOrigin = rightOrigin;
                gazeDirection = rightDirection;
            }

            return
                IsFinite(gazeOrigin.x) && IsFinite(gazeOrigin.y) && IsFinite(gazeOrigin.z) &&
                IsFinite(gazeDirection.x) && IsFinite(gazeDirection.y) && IsFinite(gazeDirection.z) &&
                gazeDirection.sqrMagnitude > 0.0001f;
        }
        catch (Exception exception)
        {
            if (!loggedViveApiError)
            {
                Debug.LogError(
                    "[GAZE] VIVE Eye Tracker API failed. Check that VIVE OpenXR " +
                    "2.5.0+ is installed and VIVE XR Eye Tracker is enabled. " +
                    exception.Message
                );
                loggedViveApiError = true;
            }

            return false;
        }
    }
}
