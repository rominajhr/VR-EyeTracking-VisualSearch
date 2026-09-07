using UnityEngine;

public class ObjectAOI : MonoBehaviour
{
    [Header("AOI Settings")]
    public string objectID;

    private BoxCollider aoiCollider;


    private void Awake()
    {
        SetupAOI(1.2f);
    }


    private void OnValidate()
    {
        objectID =
        gameObject.name.Replace("(Clone)", "");
    }



    public void SetupAOI(float padding)
    {

        objectID =
            gameObject.name.Replace("(Clone)", "");

        Transform aoiTransform =
            transform.Find("AOI_Collider");


        if (aoiTransform == null)
        {
            GameObject aoiObject =
                new GameObject("AOI_Collider");


            aoiObject.transform.SetParent(transform);
            aoiObject.transform.localPosition = Vector3.zero;
            aoiObject.transform.localRotation = Quaternion.identity;
            aoiObject.transform.localScale = Vector3.one;

            aoiCollider =
                 aoiObject.AddComponent<BoxCollider>();


            int aoiLayer =
                LayerMask.NameToLayer("AOI");

            if (aoiLayer != -1)
            {
                aoiObject.layer = aoiLayer;
            }


        }
        else
        {
            aoiCollider =
                aoiTransform.GetComponent<BoxCollider>();

            int aoiLayer =
                LayerMask.NameToLayer("AOI");

            if (aoiLayer != -1)
            {
                aoiTransform.gameObject.layer = aoiLayer;
            }
        }

        aoiCollider.isTrigger = true;

        Renderer[] renderers =
            GetComponentsInChildren<Renderer>(false);

        if (renderers.Length == 0)
            return;


        Bounds bounds =
            renderers[0].bounds;


        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(
                renderers[i].bounds
            );
        }


        Vector3 center =
            transform.InverseTransformPoint(
                bounds.center
            );


        Vector3 size =
            transform.InverseTransformVector(
                bounds.size
            );


        size =
            new Vector3(
                Mathf.Abs(size.x),
                Mathf.Abs(size.y),
                Mathf.Abs(size.z)
            );


        aoiCollider.center = center;

        aoiCollider.size =
            size * padding;
    }
}