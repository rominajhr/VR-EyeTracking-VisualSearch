using UnityEngine;

public class IVTFixationDetector : MonoBehaviour
{
    [Header("I-VT Parameters")]

    [Tooltip("Angular velocity threshold in degrees per second")]
    public float velocityThreshold = 30f;


    private Vector3 previousDirection;

    private float previousTime;

    private bool hasPrevious = false;


    public bool IsFixating(
        Vector3 currentDirection
    )
    {
        if (
            currentDirection.sqrMagnitude <
            Mathf.Epsilon
        )
        {
            return false;
        }


        currentDirection.Normalize();


        if (!hasPrevious)
        {
            previousDirection =
                currentDirection;

            previousTime =
                Time.time;

            hasPrevious =
                true;

            return false;
        }


        float currentTime =
            Time.time;


        float deltaTime =
            currentTime -
            previousTime;


        if (
            deltaTime <= 0f
        )
        {
            return false;
        }


        float angle =
            Vector3.Angle(
                previousDirection,
                currentDirection
            );


        float angularVelocity =
            angle /
            deltaTime;


        previousDirection =
            currentDirection;


        previousTime =
            currentTime;


        return
            angularVelocity <
            velocityThreshold;
    }


    public void ResetDetector()
    {
        hasPrevious =
            false;


        previousDirection =
            Vector3.zero;


        previousTime =
            0f;
    }
}