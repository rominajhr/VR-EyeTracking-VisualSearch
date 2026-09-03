using UnityEngine;

public class GazeRaycaster : MonoBehaviour
{
    [Header("References")]

    public IVTFixationDetector fixationDetector;

    public Transform eyeCamera;

    public EyeTrackingLogger logger;


    [Header("Raycast Settings")]

    public float maxDistance = 10f;

    public LayerMask gazeLayers = ~0;


    private bool previousTrialState = false;


    void Update()
    {
        if (
            eyeCamera == null ||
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


        Vector3 gazeOrigin =
            eyeCamera.position;


        Vector3 gazeDirection =
            eyeCamera.forward.normalized;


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


        if (
            Physics.Raycast(
                ray,
                out hit,
                maxDistance,
                gazeLayers,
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
                : "NONE";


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
                (
                    gazeDirection *
                    maxDistance
                );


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