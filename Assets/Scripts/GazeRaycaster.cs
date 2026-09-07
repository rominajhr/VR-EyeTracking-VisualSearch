using UnityEngine;
using UnityEngine.InputSystem;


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



    private void OnEnable()
    {
        if (eyePose != null)
        {
            eyePose.action.Enable();

            Debug.Log(
                "[GAZE] EyeGaze enabled | " +
                "enabled=" + eyePose.action.enabled +
                " | phase=" + eyePose.action.phase
            );
        }
        else
        {
            Debug.LogError(
                "[GAZE] Eye Pose reference is NULL!"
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
        if (
            eyePose == null ||
            logger == null ||
            fixationDetector == null
        )
        {
            return;
        }


        bool trialActive =
            logger.TrialActive;



        if (
            trialActive &&
            !previousTrialState
        )
        {
            fixationDetector.ResetDetector();
        }


        previousTrialState =
            trialActive;



        if (!trialActive)
        {
            return;
        }



        // ================================
        // READ EYE GAZE
        // ================================


        UnityEngine.InputSystem.XR.PoseState gazePose =
            eyePose.action.ReadValue<
                UnityEngine.InputSystem.XR.PoseState
            >();



        Vector3 gazeOrigin =
            gazePose.position;



        Vector3 gazeDirection =
            gazePose.rotation *
            Vector3.forward;



        if (
            gazeDirection.sqrMagnitude <
            0.0001f
        )
        {
            return;
        }



        gazeDirection.Normalize();



        bool isFixation =
            fixationDetector.IsFixating(
                gazeDirection
            );



        Ray ray =
            new Ray(
                gazeOrigin,
                gazeDirection
            );



        RaycastHit hit;



        // ================================
        // ONLY AOI OBJECTS
        // ================================


        if (
            Physics.Raycast(
                ray,
                out hit,
                maxDistance,
                aoiLayers,
                QueryTriggerInteraction.Collide
            )
        )
        {

            ObjectAOI aoi =
                hit.collider
                .GetComponentInParent<ObjectAOI>();



            string aoiID =
                aoi != null
                ? aoi.objectID
                : "UNKNOWN";



            logger.LogGaze(
                gazeOrigin,
                gazeDirection,
                hit.point,
                aoiID,
                isFixation
            );

        }

        else
        {

            Vector3 noHitPoint =
                gazeOrigin +
                gazeDirection *
                maxDistance;



            logger.LogGaze(
                gazeOrigin,
                gazeDirection,
                noHitPoint,
                "NONE",
                isFixation
            );

        }

    }
}