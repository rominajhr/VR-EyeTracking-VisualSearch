using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class GameManager : MonoBehaviour
{
    public Transform xrOrigin;
    public Transform cameraOffset;

    private GameObject previousGrabbedTarget;

    [Header("Logging")]
    public EyeTrackingLogger logger;

    [Header("References")]
    public Transform targetHolder;
    public Transform tableArea;
    public Transform eyeCamera;

    [Header("Object Prefabs")]
    public List<GameObject> objectPrefabs;

    [Header("Trial Structure")]
    public int practiceTrials = 5;
    public int experimentalTrials = 40;
    public int totalBlocks = 2;
    public int trialsPerBlock = 20;

    [Header("Object Configuration")]
    public int totalObjectsPerTrial = 16;
    public int targetObjects = 1;
    public int relatedDistractors = 4;
    public int neutralDistractors = 11;

    [Header("Visual Search Parameters")]
    public float angularSeparation = 3.5f;
    public float aoiPadding = 1.5f;

    [Header("Timing")]
    public float nextTrialDelay = 2f;
    public float trialDuration = 15f;
    public float blockBreakDuration = 180f;

    [Header("VR Geometry")]
    public float tableSurfaceHeightOffset = 0f;

    private Plane tablePlane;

    [Header("Object Scaling")]
    public float objectScaleMultiplier = 0.5f;
    public float maxObjectHeight = 0.25f;
    public float maxObjectWidth = 0.25f;

    [Header("Spawn Settings")]
    public float tableMargin = 0.05f;
    public int maxSpawnAttempts = 500;

    private List<GameObject> spawnedObjects =
        new List<GameObject>();

    private GameObject currentPreview;

    private int currentTrial = 0;
    private int currentBlock = 1;

    private bool isPractice = true;

    private float calculatedObjectSpacing;
    private float eyeToTableDistance;

    private Coroutine trialTimerCoroutine;
    private Coroutine blockBreakCoroutine;

    private bool trialActive = false;
    private bool trialEnding = false;

    private bool experimentFinished = false;

    public GameObject CurrentTarget
    {
        get;
        private set;
    }

    public string CurrentTargetID
    {
        get;
        private set;
    }


    // =========================================================
    // INITIALIZATION
    // =========================================================

    private IEnumerator InitializeExperiment()
    {
        xrOrigin.SetPositionAndRotation(
            Vector3.zero,
            Quaternion.identity
        );

        cameraOffset.localPosition =
            Vector3.zero;

        cameraOffset.localRotation =
            Quaternion.identity;

        yield return null;
        yield return new WaitForSeconds(0.5f);

        CreateTablePlane();
        CalculateVRGeometry();

        StartPractice();
    }


    void Start()
    {
        if (xrOrigin == null)
        {
            Debug.LogError("XR Origin is not assigned");
            enabled = false;
            return;
        }

        if (eyeCamera == null)
        {
            Debug.LogError("Eye Camera is not assigned");
            enabled = false;
            return;
        }

        if (tableArea == null)
        {
            Debug.LogError("Table Area is not assigned");
            enabled = false;
            return;
        }

        if (targetHolder == null)
        {
            Debug.LogError("Target Holder is not assigned");
            enabled = false;
            return;
        }

        if (logger == null)
        {
            Debug.LogError("EyeTrackingLogger is not assigned");
            enabled = false;
            return;
        }

        if (
            objectPrefabs == null ||
            objectPrefabs.Count == 0
        )
        {
            Debug.LogError("Object Prefabs list is empty");
            enabled = false;
            return;
        }

        StartCoroutine(
            InitializeExperiment()
        );
    }


    // =========================================================
    // VR GEOMETRY
    // =========================================================

    private void CreateTablePlane()
    {
        BoxCollider tableCollider =
            tableArea.GetComponent<BoxCollider>();

        if (tableCollider == null)
        {
            Debug.LogError(
                "TableArea needs BoxCollider"
            );

            return;
        }

        float tableHeight =
            tableCollider.bounds.max.y +
            tableSurfaceHeightOffset;

        tablePlane =
            new Plane(
                Vector3.up,
                new Vector3(
                    tableCollider.bounds.center.x,
                    tableHeight,
                    tableCollider.bounds.center.z
                )
            );
    }


    private void CalculateVRGeometry()
    {
        eyeToTableDistance =
            CalculateEyeDistance();

        calculatedObjectSpacing =
            CalculateAngularDistance(
                eyeToTableDistance,
                angularSeparation
            );

        Debug.Log(
            "Eye position: " +
            eyeCamera.position +
            " | Eye-to-table distance: " +
            eyeToTableDistance +
            " | Angular separation: " +
            angularSeparation +
            " | Required spacing: " +
            calculatedObjectSpacing
        );
    }


    private float CalculateEyeDistance()
    {
        if (eyeCamera == null)
        {
            Debug.LogError(
                "Eye Camera is not assigned"
            );

            return 0f;
        }

        if (tableArea == null)
        {
            Debug.LogError(
                "Table Area is not assigned"
            );

            return 0f;
        }

        BoxCollider tableCollider =
            tableArea.GetComponent<BoxCollider>();

        if (tableCollider == null)
        {
            Debug.LogError(
                "TableArea needs BoxCollider"
            );

            return 0f;
        }

        float tableHeight =
            tableCollider.bounds.max.y +
            tableSurfaceHeightOffset;

        Vector3 eyePosition =
            eyeCamera.position;

        Vector3 projectedEyePosition =
            new Vector3(
                eyePosition.x,
                tableHeight,
                eyePosition.z
            );

        float distance =
            Vector3.Distance(
                eyePosition,
                projectedEyePosition
            );

        if (distance <= 0.001f)
        {
            Debug.LogWarning(
                "Eye-to-table distance is too small. " +
                "Eye position: " +
                eyePosition +
                " | Table height: " +
                tableHeight
            );

            return 0.001f;
        }

        return distance;
    }


    private float CalculateAngularDistance(
        float distance,
        float angle
    )
    {
        return
            2f *
            distance *
            Mathf.Tan(
                (angle * 0.5f) *
                Mathf.Deg2Rad
            );
    }


    // =========================================================
    // PRACTICE / EXPERIMENT
    // =========================================================

    private void StartPractice()
    {
        isPractice = true;
        currentTrial = 0;
        currentBlock = 0;
        experimentFinished = false;

        Debug.Log(
            "PRACTICE START"
        );

        StartTrial();
    }


    private void StartExperiment()
    {
        isPractice = false;
        currentTrial = 0;
        currentBlock = 1;
        experimentFinished = false;

        Debug.Log(
            "EXPERIMENT START"
        );

        StartTrial();
    }


    // =========================================================
    // TRIAL
    // =========================================================

    private void StartTrial()
    {
        if (experimentFinished)
            return;

        if (trialTimerCoroutine != null)
        {
            StopCoroutine(
                trialTimerCoroutine
            );

            trialTimerCoroutine = null;
        }

        ClearPreviousTrial();

        trialActive = false;
        trialEnding = false;

        currentTrial++;

        Debug.Log(
            "BLOCK: " +
            currentBlock +
            " TRIAL: " +
            currentTrial +
            " PRACTICE: " +
            isPractice
        );

        List<GameObject> selectedObjects =
            SelectTrialObjects();

        if (
            selectedObjects == null ||
            selectedObjects.Count != totalObjectsPerTrial
        )
        {
            Debug.LogError(
                "Trial object selection failed"
            );

            StartCoroutine(
                RetryTrialAfterError()
            );

            return;
        }

        ShuffleList(
            selectedObjects
        );

        bool spawnSuccessful =
            SpawnObjects(
                selectedObjects
            );

        if (!spawnSuccessful)
        {
            Debug.LogError(
                "Trial spawning failed. Trial will restart."
            );

            ClearSpawnedObjects();

            StartCoroutine(
                RetryTrialAfterError()
            );

            return;
        }

        CreateTargetPreview();

        logger.BeginTrial(
            currentTrial,
            currentBlock,
            CurrentTargetID,
            isPractice
        );

        trialActive = true;

        trialTimerCoroutine =
            StartCoroutine(
                TrialTimer()
            );
    }


    private IEnumerator RetryTrialAfterError()
    {
        yield return new WaitForSeconds(
            0.5f
        );

        currentTrial--;

        StartTrial();
    }


    // =========================================================
    // OBJECT SELECTION
    // =========================================================

    private List<GameObject> SelectTrialObjects()
    {
        List<GameObject> result =
            new List<GameObject>();

        List<GameObject> validTargets =
            GetValidTargets();

        if (validTargets.Count == 0)
        {
            Debug.LogError(
                "No valid target exists"
            );

            return null;
        }

        CurrentTarget =
            validTargets[
                Random.Range(
                    0,
                    validTargets.Count
                )
            ];

        ObjectFamily targetFamily =
            CurrentTarget.GetComponent<ObjectFamily>();

        if (targetFamily == null)
        {
            Debug.LogError(
                "Current target has no ObjectFamily component"
            );

            return null;
        }

        CurrentTargetID =
            CurrentTarget.name
            .Replace("(Clone)", "")
            .Trim();

        result.Add(
            CurrentTarget
        );

        List<GameObject> related =
            GetRelated(
                targetFamily.familyID,
                CurrentTarget
            );

        ShuffleList(
            related
        );

        if (
            related.Count <
            relatedDistractors
        )
        {
            Debug.LogError(
                "Related objects insufficient"
            );

            return null;
        }

        for (
            int i = 0;
            i < relatedDistractors;
            i++
        )
        {
            result.Add(
                related[i]
            );
        }

        List<GameObject> neutral =
            GetNeutral(
                targetFamily.familyID
            );

        ShuffleList(
            neutral
        );

        if (
            neutral.Count <
            neutralDistractors
        )
        {
            Debug.LogError(
                "Neutral objects insufficient"
            );

            return null;
        }

        for (
            int i = 0;
            i < neutralDistractors;
            i++
        )
        {
            result.Add(
                neutral[i]
            );
        }

        if (
            result.Count !=
            totalObjectsPerTrial
        )
        {
            Debug.LogError(
                "Selected object count does not match totalObjectsPerTrial. " +
                "Selected: " +
                result.Count +
                " | Expected: " +
                totalObjectsPerTrial
            );

            return null;
        }

        return result;
    }


    private List<GameObject> GetValidTargets()
    {
        List<GameObject> result =
            new List<GameObject>();

        foreach (
            GameObject obj
            in objectPrefabs
        )
        {
            if (obj == null)
                continue;

            ObjectFamily family =
                obj.GetComponent<ObjectFamily>();

            if (family == null)
                continue;

            int familyCount = 0;

            foreach (
                GameObject other
                in objectPrefabs
            )
            {
                if (other == null)
                    continue;

                ObjectFamily otherFamily =
                    other.GetComponent<ObjectFamily>();

                if (
                    otherFamily != null &&
                    otherFamily.familyID ==
                    family.familyID
                )
                {
                    familyCount++;
                }
            }

            if (
                familyCount >=
                relatedDistractors + 1
            )
            {
                result.Add(obj);
            }
        }

        return result;
    }


    private List<GameObject> GetRelated(
        string familyID,
        GameObject target
    )
    {
        List<GameObject> result =
            new List<GameObject>();

        foreach (
            GameObject obj
            in objectPrefabs
        )
        {
            if (
                obj == null ||
                obj == target
            )
            {
                continue;
            }

            ObjectFamily family =
                obj.GetComponent<ObjectFamily>();

            if (
                family != null &&
                family.familyID ==
                familyID
            )
            {
                result.Add(obj);
            }
        }

        return result;
    }


    private List<GameObject> GetNeutral(
        string familyID
    )
    {
        List<GameObject> result =
            new List<GameObject>();

        foreach (
            GameObject obj
            in objectPrefabs
        )
        {
            if (obj == null)
                continue;

            ObjectFamily family =
                obj.GetComponent<ObjectFamily>();

            if (
                family != null &&
                family.familyID !=
                familyID
            )
            {
                result.Add(obj);
            }
        }

        return result;
    }


    // =========================================================
    // TARGET PREVIEW
    // =========================================================

    private void CreateTargetPreview()
    {
        currentPreview =
            Instantiate(
                CurrentTarget,
                targetHolder.position,
                targetHolder.rotation,
                targetHolder
            );

        NormalizeObjectScale(
            currentPreview
        );

        XRGrabInteractable grab =
            currentPreview
            .GetComponent<XRGrabInteractable>();

        if (grab != null)
        {
            Destroy(
                grab
            );
        }

        Rigidbody rb =
            currentPreview
            .GetComponent<Rigidbody>();

        if (rb != null)
        {
            Destroy(
                rb
            );
        }

        Collider[] colliders =
            currentPreview
            .GetComponentsInChildren<Collider>();

        foreach (
            Collider col
            in colliders
        )
        {
            Destroy(
                col
            );
        }
    }


    // =========================================================
    // SPAWNING
    // =========================================================

    private bool SpawnObjects(
        List<GameObject> objects
    )
    {
        Bounds tableBounds =
            GetTableBounds();

        List<Bounds> usedBounds =
            new List<Bounds>();

        foreach (
            GameObject prefab
            in objects
        )
        {
            if (prefab == null)
            {
                Debug.LogError(
                    "Null prefab found in trial objects"
                );

                ClearSpawnedObjects();

                return false;
            }

            bool placed = false;

            for (
                int attempt = 0;
                attempt < maxSpawnAttempts;
                attempt++
            )
            {
                Quaternion rotation =
                    Quaternion.Euler(
                        0f,
                        Random.Range(
                            0f,
                            360f
                        ),
                        0f
                    );

                GameObject temp =
                    Instantiate(
                        prefab,
                        Vector3.zero,
                        rotation
                    );

                NormalizeObjectScale(
                    temp
                );

                Bounds rotatedBounds =
                    GetPrefabBounds(
                        temp
                    );

                Destroy(
                    temp
                );

                Vector3 position =
                    GenerateSpawnPosition(
                        tableBounds,
                        rotatedBounds
                    );

                if (
                    CheckPosition(
                        position,
                        usedBounds,
                        rotatedBounds
                    )
                )
                {
                    GameObject spawned =
                        Instantiate(
                            prefab,
                            position,
                            rotation
                        );

                    NormalizeObjectScale(
                        spawned
                    );

                    Physics.SyncTransforms();

                    spawned.transform.position =
                        new Vector3(
                            position.x,
                            tableBounds.max.y + 0.02f,
                            position.z
                        );

                    Rigidbody rb =
                        spawned.GetComponent<Rigidbody>();

                    if (rb != null)
                    {
                        rb.position =
                            spawned.transform.position;

                        rb.linearVelocity = Vector3.zero;

                        rb.angularVelocity =
                            Vector3.zero;
                    }

                    ObjectAOI aoi =
                        spawned.GetComponent<ObjectAOI>();

                    if (aoi == null)
                    {
                        aoi =
                            spawned.AddComponent<ObjectAOI>();
                    }

                    aoi.objectID =
                        prefab.name
                        .Replace(
                            "(Clone)",
                            ""
                        )
                        .Trim();

                    aoi.SetupAOI(
                        1f +
                        (
                            aoiPadding / 10f
                        )
                    );

                    TrackableObject trackable =
                        spawned.GetComponent<TrackableObject>();

                    if (trackable == null)
                    {
                        trackable =
                            spawned.AddComponent<TrackableObject>();
                    }

                    trackable.objectID =
                        prefab.name
                        .Replace(
                            "(Clone)",
                            ""
                        )
                        .Trim();

                    GrabChecker grabChecker =
                        spawned.GetComponent<GrabChecker>();

                    if (grabChecker == null)
                    {
                        grabChecker =
                            spawned.AddComponent<GrabChecker>();
                    }

                    spawnedObjects.Add(
                        spawned
                    );

                    usedBounds.Add(
                        GetPrefabBounds(
                            spawned
                        )
                    );

                    placed = true;

                    break;
                }
            }

            if (!placed)
            {
                Debug.LogWarning(
                    "Cannot place object: " +
                    prefab.name
                );

                ClearSpawnedObjects();

                return false;
            }
        }

        if (
            spawnedObjects.Count !=
            totalObjectsPerTrial
        )
        {
            Debug.LogError(
                "Wrong number of objects spawned. " +
                "Expected: " +
                totalObjectsPerTrial +
                " | Actual: " +
                spawnedObjects.Count
            );

            ClearSpawnedObjects();

            return false;
        }

        return true;
    }


    private Bounds GetTableBounds()
    {
        BoxCollider collider =
            tableArea.GetComponent<BoxCollider>();

        if (collider == null)
        {
            Debug.LogError(
                "TableArea needs BoxCollider"
            );

            return new Bounds();
        }

        return collider.bounds;
    }


    // =========================================================
    // OBJECT SCALE / BOUNDS
    // =========================================================

    private void NormalizeObjectScale(
        GameObject obj
    )
    {
        if (obj == null)
            return;

        obj.transform.localScale *=
            objectScaleMultiplier;

        Bounds bounds =
            GetPrefabBounds(
                obj
            );

        float height =
            bounds.size.y;

        float width =
            Mathf.Max(
                bounds.size.x,
                bounds.size.z
            );

        float scaleFactor = 1f;

        if (
            height >
            maxObjectHeight &&
            height > 0f
        )
        {
            scaleFactor =
                maxObjectHeight /
                height;
        }

        if (
            width >
            maxObjectWidth &&
            width > 0f
        )
        {
            scaleFactor =
                Mathf.Min(
                    scaleFactor,
                    maxObjectWidth /
                    width
                );
        }

        obj.transform.localScale *=
            scaleFactor;
    }


    private Bounds GetScaledPrefabBounds(
        GameObject prefab
    )
    {
        GameObject temp =
            Instantiate(
                prefab
            );

        NormalizeObjectScale(
            temp
        );

        Bounds bounds =
            GetPrefabBounds(
                temp
            );

        Destroy(
            temp
        );

        return bounds;
    }


    private Bounds GetPrefabBounds(
        GameObject prefab
    )
    {
        Renderer[] renderers =
            prefab.GetComponentsInChildren<Renderer>();

        Bounds bounds =
            new Bounds(
                prefab.transform.position,
                Vector3.zero
            );

        bool hasRenderer = false;

        foreach (
            Renderer r
            in renderers
        )
        {
            if (r == null)
                continue;

            if (!hasRenderer)
            {
                bounds = r.bounds;
                hasRenderer = true;
            }
            else
            {
                bounds.Encapsulate(r.bounds);
            }
        }

        return bounds;
    }


    private Vector3 GenerateSpawnPosition(
        Bounds tableBounds,
        Bounds objectBounds
    )
    {
        float xRange =
            Mathf.Max(
                0f,
                tableBounds.extents.x -
                objectBounds.extents.x -
                tableMargin
            );

        float zRange =
            Mathf.Max(
                0f,
                tableBounds.extents.z -
                objectBounds.extents.z -
                tableMargin
            );

        float x =
            Random.Range(
                -xRange,
                xRange
            );

        float z =
            Random.Range(
                -zRange,
                zRange
            );

        return new Vector3(
            tableBounds.center.x + x,
            tableBounds.max.y,
            tableBounds.center.z + z
        );
    }


    private bool CheckPosition(
        Vector3 position,
        List<Bounds> usedBounds,
        Bounds newBounds
    )
    {
        foreach (
            Bounds oldBounds
            in usedBounds
        )
        {
            float xDistance =
                Mathf.Abs(
                    position.x -
                    oldBounds.center.x
                );

            float zDistance =
                Mathf.Abs(
                    position.z -
                    oldBounds.center.z
                );

            float requiredX =
                (
                    newBounds.extents.x +
                    oldBounds.extents.x
                )
                +
                calculatedObjectSpacing;

            float requiredZ =
                (
                    newBounds.extents.z +
                    oldBounds.extents.z
                )
                +
                calculatedObjectSpacing;

            if (
                xDistance < requiredX &&
                zDistance < requiredZ
            )
            {
                return false;
            }
        }

        return true;
    }


    // =========================================================
    // TRIAL TIMER
    // =========================================================

    private IEnumerator TrialTimer()
    {
        yield return new WaitForSeconds(
            trialDuration
        );

        if (
            !trialActive ||
            trialEnding
        )
        {
            yield break;
        }

        Debug.Log(
            "TRIAL TIMEOUT"
        );

        EndTrial(
            "TIMEOUT"
        );
    }


    // =========================================================
    // UNIFIED TRIAL END
    // =========================================================

    private void EndTrial(
    string outcome,
    GameObject keepObject = null
)
    {
        if (
            !trialActive ||
            trialEnding
        )
        {
            return;
        }

        trialEnding = true;
        trialActive = false;

        logger.EndTrial(
            outcome
        );

        if (trialTimerCoroutine != null)
        {
            StopCoroutine(
                trialTimerCoroutine
            );

            trialTimerCoroutine = null;
        }

        // Remove all objects except the grabbed target.
        ClearSpawnedObjects(
            keepObject
        );

        ClearPreview();

        CurrentTarget = null;
        CurrentTargetID = null;

        StartCoroutine(
            ProceedAfterTrial()
        );
    }

    private IEnumerator ProceedAfterTrial()
    {
        yield return new WaitForSeconds(
            nextTrialDelay
        );

        if (previousGrabbedTarget != null)
        {
            Destroy(previousGrabbedTarget);
            previousGrabbedTarget = null;
        }

        // -------------------------
        // PRACTICE
        // -------------------------

        if (isPractice)
        {
            if (
                currentTrial >=
                practiceTrials
            )
            {
                Debug.Log(
                    "PRACTICE FINISHED"
                );

                StartExperiment();
            }
            else
            {
                StartTrial();
            }

            yield break;
        }


        // -------------------------
        // EXPERIMENT
        // -------------------------

        if (
            currentTrial >=
            trialsPerBlock
        )
        {
            if (
                currentBlock <
                totalBlocks
            )
            {
                Debug.Log(
                    "BLOCK " +
                    currentBlock +
                    " FINISHED"
                );

                blockBreakCoroutine =
                    StartCoroutine(
                        BlockBreak()
                    );
            }
            else
            {
                FinishExperiment();
            }

            yield break;
        }


        StartTrial();
    }


    // =========================================================
    // BLOCK BREAK
    // =========================================================

    private IEnumerator BlockBreak()
    {
        Debug.Log(
            "BLOCK BREAK"
        );

        yield return new WaitForSeconds(
            blockBreakDuration
        );

        blockBreakCoroutine = null;

        currentBlock++;
        currentTrial = 0;

        Debug.Log(
            "STARTING BLOCK " +
            currentBlock
        );

        StartTrial();
    }


    // =========================================================
    // TARGET FOUND
    // =========================================================

    public void TargetFound(
    GameObject grabbedTarget
)
    {
        if (
            !trialActive ||
            trialEnding
        )
        {
            return;
        }

        Debug.Log(
            "TARGET FOUND: " +
            (
                grabbedTarget != null
                    ? grabbedTarget.name
                    : "NULL"
            )
        );

        previousGrabbedTarget = grabbedTarget;

        EndTrial(
            "SUCCESS",
            grabbedTarget
        );
    }


    // =========================================================
    // EXPERIMENT FINISH
    // =========================================================

    private void FinishExperiment()
    {
        if (experimentFinished)
            return;

        experimentFinished = true;

        trialActive = false;
        trialEnding = true;

        if (trialTimerCoroutine != null)
        {
            StopCoroutine(
                trialTimerCoroutine
            );

            trialTimerCoroutine = null;
        }

        if (blockBreakCoroutine != null)
        {
            StopCoroutine(
                blockBreakCoroutine
            );

            blockBreakCoroutine = null;
        }

        Debug.Log(
            "================================"
        );

        Debug.Log(
            "EXPERIMENT FINISHED"
        );

        Debug.Log(
            "Total experimental trials: " +
            (
                totalBlocks *
                trialsPerBlock
            )
        );

        Debug.Log(
            "================================"
        );

        StartCoroutine(
            QuitAfterDelay(1f)
        );
    }

    // =========================================================
    // CLEANUP
    // =========================================================

    private void ClearPreviousTrial()
    {
        ClearSpawnedObjects();

        ClearPreview();

        CurrentTarget = null;
        CurrentTargetID = null;
    }


    private void ClearSpawnedObjects(
        GameObject keep = null
    )
    {
        foreach (
            GameObject obj
            in spawnedObjects
        )
        {
            if (
                obj != null &&
                obj != keep
            )
            {
                Destroy(
                    obj
                );
            }
        }

        spawnedObjects.Clear();
    }


    private void ClearPreview()
    {
        if (
            currentPreview != null
        )
        {
            Destroy(
                currentPreview
            );

            currentPreview = null;
        }

        if (
            targetHolder != null
        )
        {
            for (
                int i =
                    targetHolder.childCount - 1;
                i >= 0;
                i--
            )
            {
                GameObject child =
                    targetHolder
                    .GetChild(i)
                    .gameObject;

                if (child != null)
                {
                    Destroy(
                        child
                    );
                }
            }
        }
    }


    // =========================================================
    // UTILITY
    // =========================================================

    private void ShuffleList<T>(
        List<T> list
    )
    {
        if (list == null)
            return;

        for (
            int i =
                list.Count - 1;
            i > 0;
            i--
        )
        {
            int index =
                Random.Range(
                    0,
                    i + 1
                );

            T temp =
                list[i];

            list[i] =
                list[index];

            list[index] =
                temp;
        }
    }



    private IEnumerator QuitAfterDelay(
    float delay
    )
    {
        yield return new WaitForSeconds(
            delay
        );

        Debug.Log(
            "QUITTING APPLICATION"
        );

        Application.Quit();

#if UNITY_EDITOR
    UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}