using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class GrabChecker : MonoBehaviour
{
    private XRGrabInteractable grabInteractable;


    private void Awake()
    {
        grabInteractable =
            GetComponent<XRGrabInteractable>();

        if (grabInteractable == null)
        {
            Debug.LogError(
                "XRGrabInteractable missing on " +
                gameObject.name
            );
        }
    }


    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(
                OnGrab
            );
        }
    }


    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(
                OnGrab
            );
        }
    }

    private void OnGrab(
        SelectEnterEventArgs args
    )
    {
        GameManager manager =
        FindFirstObjectByType<GameManager>();


        if (manager == null)
        {
            Debug.LogError(
                "GameManager not found"
            );
            return;
        }


        TrackableObject trackable =
            GetComponent<TrackableObject>();


        if (trackable == null)
        {
            Debug.LogError(
                "TrackableObject missing on " +
                gameObject.name
            );
            return;
        }


        Debug.Log(
            "Grabbed: " +
            trackable.objectID
        );


        Debug.Log(
            "Target: " +
            manager.CurrentTargetID
        );


        if (
            trackable.objectID ==
            manager.CurrentTargetID
        )
        {
            Debug.Log(
                "CORRECT TARGET"
            );


            manager.TargetFound(
                gameObject
            );
        }
        else
        {
            Debug.Log(
                "WRONG OBJECT"
            );
        }
    }
}