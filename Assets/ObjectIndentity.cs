using UnityEngine;

public class ObjectIdentity : MonoBehaviour
{
    public string ObjectID { get; private set; }

    private void Awake()
    {
        ObjectID = gameObject.name.Replace("(Clone)", "").Trim();
    }
}