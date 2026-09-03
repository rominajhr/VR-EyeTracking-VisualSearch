using UnityEngine;

public class ObjectAOI : MonoBehaviour
{
    public string objectID;

    private BoxCollider aoiCollider;


    public void SetupAOI(float padding)
    {
        if (padding <= 0f)
        {
            padding = 1f;
        }


        if (aoiCollider == null)
        {
            aoiCollider = gameObject.AddComponent<BoxCollider>();
            aoiCollider.isTrigger = true;
        }


        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();


        if (
            renderers == null ||
            renderers.Length == 0
        )
        {
            Debug.LogError(
                "No Renderer found for AOI: " +
                gameObject.name
            );

            return;
        }


        Bounds worldBounds =
            renderers[0].bounds;


        for (
            int i = 1;
            i < renderers.Length;
            i++
        )
        {
            if (
                renderers[i] != null
            )
            {
                worldBounds.Encapsulate(
                    renderers[i].bounds
                );
            }
        }


        Vector3 localCenter =
            transform.InverseTransformPoint(
                worldBounds.center
            );


        Vector3 localSize =
            transform.InverseTransformVector(
                worldBounds.size
            );


        localSize =
            new Vector3(
                Mathf.Abs(localSize.x),
                Mathf.Abs(localSize.y),
                Mathf.Abs(localSize.z)
            );


        aoiCollider.center =
            localCenter;


        aoiCollider.size =
            localSize * padding;


        //aoiCollider.isTrigger =
           // true;
    }
}