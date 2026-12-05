using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Keyboard = UnityEngine.InputSystem.Keyboard;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class GameManager : MonoBehaviour
{
    private enum LayoutSet { A, B, C }
    private LayoutSet selectedLayout = LayoutSet.A;

    [Header("Run Reproducibility")]
    [Tooltip("Seed for A. B and C use the next two seeds.")]
    public int fixedSeed = 20261122;
    public bool useFixedEyeToTableDistance = true;
    public float fixedEyeToTableDistance = 0.65f;

    private System.Random trialRandom;
    private int activeSeed;
    private bool runSetupMenuActive;
    private GameObject runSetupMenu;
    private Text[] layoutOptionTexts = new Text[3];
    private Text[] layoutOptionSeedTexts = new Text[3];
    private Image[] layoutOptionBackgrounds = new Image[3];
    private Text selectedLayoutStatus;
    private static Sprite menuSolidSprite;
    private bool previousLeftPrimary;
    private bool previousRightPrimary;
    private bool previousLeftTrigger;
    private bool previousRightTrigger;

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
    private string lastSelectionFailureReason = "";
    private string lastSpawnFailureReason = "";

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

        ShowRunSetupMenu();
    }


    private void ShowRunSetupMenu()
    {
        runSetupMenuActive = true;
        Camera menuCamera = eyeCamera != null ? eyeCamera.GetComponent<Camera>() : null;
        if (menuCamera == null)
            menuCamera = Camera.main;

        if (menuCamera == null)
        {
            Debug.LogError("Run setup menu needs a camera. Assign Main Camera to Eye Camera.");
            runSetupMenuActive = false;
            return;
        }

        // A camera-space UGUI canvas stays centered in the headset view and avoids
        // the depth/scale problems of the previous TextMesh and cube-based board.
        runSetupMenu = new GameObject(
            "Run Setup Menu",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        Canvas canvas = runSetupMenu.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = menuCamera;
        canvas.planeDistance = Mathf.Max(menuCamera.nearClipPlane + 0.1f, 0.4f);
        canvas.sortingOrder = 100;

        CanvasScaler scaler = runSetupMenu.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform panel = CreateMenuImage(
            runSetupMenu.transform,
            "Run Setup Panel",
            new Vector2(0f, 0f),
            new Vector2(820f, 550f),
            new Color(0.025f, 0.04f, 0.065f, 0.96f)
        );
        panel.localScale = new Vector3(0.94f, 0.94f, 1f);

        CreateMenuText(
            panel,
            "Run Setup Title",
            "CHOOSE TRIAL SET",
            new Vector2(0f, 205f),
            new Vector2(720f, 76f),
            48,
            FontStyle.Bold,
            Color.white
        );

        for (int i = 0; i < layoutOptionTexts.Length; i++)
        {
            float x = (i - 1) * 215f;
            layoutOptionBackgrounds[i] = CreateMenuImage(
                panel,
                "Layout " + (char)('A' + i) + " Card",
                new Vector2(x, 45f),
                new Vector2(180f, 155f),
                new Color(0.11f, 0.16f, 0.22f, 1f)
            ).GetComponent<Image>();

            layoutOptionTexts[i] = CreateMenuText(
                panel,
                "Layout " + (char)('A' + i) + " Label",
                ((char)('A' + i)).ToString(),
                new Vector2(x, 68f),
                new Vector2(160f, 76f),
                58,
                FontStyle.Bold,
                Color.white
            );

            layoutOptionSeedTexts[i] = CreateMenuText(
                panel,
                "Layout " + (char)('A' + i) + " Seed",
                "Seed " + GetSeedForLayout(i),
                new Vector2(x, 13f),
                new Vector2(170f, 42f),
                20,
                FontStyle.Normal,
                new Color(0.78f, 0.86f, 0.93f, 1f)
            );
        }

        selectedLayoutStatus = CreateMenuText(
            panel,
            "Selected Layout Status",
            "",
            new Vector2(0f, -85f),
            new Vector2(720f, 52f),
            28,
            FontStyle.Bold,
            new Color(0.5f, 0.85f, 1f, 1f)
        );

        CreateMenuText(
            panel,
            "Run Setup PC Instructions",
            "PC: Left / Right arrows choose  |  Enter starts",
            new Vector2(0f, -168f),
            new Vector2(760f, 42f),
            22,
            FontStyle.Normal,
            new Color(0.88f, 0.91f, 0.95f, 1f)
        );

        CreateMenuText(
            panel,
            "Run Setup VR Instructions",
            "VR: primary button cycles A / B / C  |  trigger starts",
            new Vector2(0f, -210f),
            new Vector2(760f, 42f),
            20,
            FontStyle.Normal,
            new Color(0.78f, 0.84f, 0.9f, 1f)
        );

        RefreshRunSetupText();
    }


    private RectTransform CreateMenuImage(
        Transform parent,
        string objectName,
        Vector2 position,
        Vector2 size,
        Color color
    )
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        imageObject.transform.SetParent(parent, false);

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = GetMenuSolidSprite();
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }


    private static Sprite GetMenuSolidSprite()
    {
        if (menuSolidSprite != null)
            return menuSolidSprite;

        Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        texture.name = "RunSetupMenuSolidTexture";
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        menuSolidSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            100f
        );
        menuSolidSprite.name = "RunSetupMenuSolidSprite";
        return menuSolidSprite;
    }


    private Text CreateMenuText(
        Transform parent,
        string objectName,
        string value,
        Vector2 position,
        Vector2 size,
        int fontSize,
        FontStyle fontStyle,
        Color color
    )
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text)
        );
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }


    private void Update()
    {
        if (!runSetupMenuActive)
            return;

        UnityEngine.XR.InputDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        UnityEngine.XR.InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool leftPrimary = ReadButton(left, CommonUsages.primaryButton);
        bool rightPrimary = ReadButton(right, CommonUsages.primaryButton);
        bool leftTrigger = ReadButton(left, CommonUsages.triggerButton);
        bool rightTrigger = ReadButton(right, CommonUsages.triggerButton);

        Keyboard keyboard = Keyboard.current;
        bool keyboardNext = keyboard != null && keyboard.rightArrowKey.wasPressedThisFrame;
        bool keyboardPrevious = keyboard != null && keyboard.leftArrowKey.wasPressedThisFrame;
        bool keyboardStart = keyboard != null &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);

        bool controllerNext = (leftPrimary && !previousLeftPrimary) ||
                              (rightPrimary && !previousRightPrimary);
        if (controllerNext || keyboardNext || keyboardPrevious)
        {
            int step = keyboardPrevious ? 2 : 1;
            selectedLayout = (LayoutSet)(((int)selectedLayout + step) % 3);
            RefreshRunSetupText();
        }

        previousLeftPrimary = leftPrimary;
        previousRightPrimary = rightPrimary;

        bool startPressed =
            (leftTrigger && !previousLeftTrigger) ||
            (rightTrigger && !previousRightTrigger);
        previousLeftTrigger = leftTrigger;
        previousRightTrigger = rightTrigger;

        if (startPressed || keyboardStart)
            StartConfiguredRun();
    }


    private bool ReadButton(UnityEngine.XR.InputDevice device, InputFeatureUsage<bool> button)
    {
        return device.isValid && device.TryGetFeatureValue(button, out bool pressed) && pressed;
    }


    private void RefreshRunSetupText()
    {
        if (runSetupMenu == null || selectedLayoutStatus == null)
            return;

        int selectedIndex = (int)selectedLayout;
        for (int i = 0; i < layoutOptionTexts.Length; i++)
        {
            bool isSelected = i == selectedIndex;
            layoutOptionBackgrounds[i].color = isSelected
                ? new Color(0.02f, 0.42f, 0.58f, 1f)
                : new Color(0.11f, 0.16f, 0.22f, 1f);
            layoutOptionTexts[i].color = isSelected
                ? Color.white
                : new Color(0.78f, 0.84f, 0.9f, 1f);
            layoutOptionSeedTexts[i].color = isSelected
                ? Color.white
                : new Color(0.72f, 0.79f, 0.86f, 1f);
        }

        selectedLayoutStatus.text = "Selected: " + selectedLayout +
            "   |   Seed " + GetSeedForLayout(selectedIndex);
    }

    private int GetSeedForLayout(int layoutIndex)
    {
        return Mathf.Clamp(fixedSeed, 0, int.MaxValue - 3) + layoutIndex;
    }

    private void StartConfiguredRun()
    {
        activeSeed = GetSeedForLayout((int)selectedLayout);
        trialRandom = new System.Random(activeSeed);
        Debug.Log("RUN SETTINGS | Layout=" + selectedLayout + " | Seed=" + activeSeed);

        try
        {
            logger.PrepareSession();
            logger.LogRunEvent(
                "RUN_SELECTED",
                0,
                0,
                true,
                selectedLayout.ToString(),
                activeSeed,
                "Run setup accepted"
            );
        }
        catch (Exception exception)
        {
            if (selectedLayoutStatus != null)
                selectedLayoutStatus.text = "CSV creation failed; see Unity Console";
            Debug.LogError("Could not start run because session files could not be created: " + exception);
            return;
        }

        runSetupMenuActive = false;
        Destroy(runSetupMenu);
        StartCoroutine(InitializeExperiment());
    }

    private float NextRandomFloat(float minInclusive, float maxInclusive)
    {
        return (float)(minInclusive + trialRandom.NextDouble() *
            (maxInclusive - minInclusive));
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
        eyeToTableDistance = useFixedEyeToTableDistance
            ? Mathf.Max(0.001f, fixedEyeToTableDistance)
            : CalculateEyeDistance();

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

        logger.LogRunEvent(
            "TRIAL_SETUP_BEGIN",
            currentTrial,
            currentBlock,
            isPractice,
            selectedLayout.ToString(),
            activeSeed,
            "Selecting objects and placing them on the table"
        );

        List<GameObject> selectedObjects =
            SelectTrialObjects();

        if (
            selectedObjects == null ||
            selectedObjects.Count != totalObjectsPerTrial
        )
        {
            logger.LogRunEvent(
                "TRIAL_SETUP_RETRY",
                currentTrial,
                currentBlock,
                isPractice,
                selectedLayout.ToString(),
                activeSeed,
                string.IsNullOrEmpty(lastSelectionFailureReason)
                    ? "Object selection returned no valid trial"
                    : lastSelectionFailureReason
            );

            Debug.LogError(
                "Trial object selection failed"
            );

            StartCoroutine(
                RetryTrialAfterError()
            );

            return;
        }

        logger.LogRunEvent(
            "TARGET_SELECTED",
            currentTrial,
            currentBlock,
            isPractice,
            selectedLayout.ToString(),
            activeSeed,
            "Target=" + CurrentTargetID + "; Objects=" + selectedObjects.Count
        );

        ShuffleList(
            selectedObjects
        );

        bool spawnSuccessful =
            SpawnObjects(
                selectedObjects
            );

        if (!spawnSuccessful)
        {
            logger.LogRunEvent(
                "TRIAL_SETUP_RETRY",
                currentTrial,
                currentBlock,
                isPractice,
                selectedLayout.ToString(),
                activeSeed,
                string.IsNullOrEmpty(lastSpawnFailureReason)
                    ? "SpawnObjects returned false"
                    : lastSpawnFailureReason
            );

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
            isPractice,
            selectedLayout.ToString(),
            activeSeed
        );

        trialActive = true;

        logger.LogRunEvent(
            "TRIAL_STARTED",
            currentTrial,
            currentBlock,
            isPractice,
            selectedLayout.ToString(),
            activeSeed,
            "Target=" + CurrentTargetID + "; Spawned=" + spawnedObjects.Count
        );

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
        lastSelectionFailureReason = "";
        List<GameObject> result =
            new List<GameObject>();

        List<GameObject> validTargets =
            GetValidTargets();

        if (validTargets.Count == 0)
        {
            lastSelectionFailureReason =
                "No target has enough same-family and neutral distractors for the configured trial.";
            Debug.LogError(
                "No valid target exists"
            );

            return null;
        }

        CurrentTarget =
            validTargets[
                trialRandom.Next(
                    0,
                    validTargets.Count
                )
            ];

        ObjectFamily targetFamily =
            CurrentTarget.GetComponent<ObjectFamily>();

        if (targetFamily == null)
        {
            lastSelectionFailureReason = "Selected target has no ObjectFamily component.";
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
            lastSelectionFailureReason =
                "Related distractors insufficient for family " + targetFamily.familyID +
                ": available=" + related.Count + ", required=" + relatedDistractors;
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
            lastSelectionFailureReason =
                "Neutral distractors insufficient for family " + targetFamily.familyID +
                ": available=" + neutral.Count + ", required=" + neutralDistractors;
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
            lastSelectionFailureReason =
                "Selected " + result.Count + " objects; expected " + totalObjectsPerTrial + ".";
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
            int neutralCount = 0;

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
                else if (otherFamily != null)
                {
                    neutralCount++;
                }
            }

            if (
                familyCount >=
                    relatedDistractors + 1 &&
                neutralCount >= neutralDistractors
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

        ObjectAOI cue = currentPreview.GetComponent<ObjectAOI>();
        if (cue == null)
            cue = currentPreview.AddComponent<ObjectAOI>();

        cue.SetupAOI(1f + aoiPadding / 10f);
        cue.objectID = "CUE";
        BoxCollider cueCollider = cue.transform.Find("AOI_Collider").GetComponent<BoxCollider>();
        if (cueCollider != null)
        {
            // The target preview can be a very small mesh (for example, a fork).
            // Give only the preview cue a minimum 12 cm world-space AOI.
            Vector3 cueScale = cueCollider.transform.lossyScale;
            const float minimumCueAoiWorldSize = 0.12f;
            Vector3 minimumCueAoiLocalSize = new Vector3(
                minimumCueAoiWorldSize / Mathf.Max(Mathf.Abs(cueScale.x), 0.0001f),
                minimumCueAoiWorldSize / Mathf.Max(Mathf.Abs(cueScale.y), 0.0001f),
                minimumCueAoiWorldSize / Mathf.Max(Mathf.Abs(cueScale.z), 0.0001f)
            );
            cueCollider.size = Vector3.Max(cueCollider.size, minimumCueAoiLocalSize);
        }
        foreach (Collider col in currentPreview.GetComponentsInChildren<Collider>(true))
        {
            if (col == cueCollider)
                continue;

            col.enabled = false;
            Destroy(col);
        }
    }


    // =========================================================
    // SPAWNING
    // =========================================================

    private bool SpawnObjects(
        List<GameObject> objects
    )
    {
        lastSpawnFailureReason = "";

        if (tableArea == null || tableArea.GetComponent<BoxCollider>() == null)
        {
            lastSpawnFailureReason = "TableArea is missing its BoxCollider.";
            return false;
        }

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
                lastSpawnFailureReason = "Null prefab found in selected trial objects.";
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
                        NextRandomFloat(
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

                    if (trackable.objectID != CurrentTargetID)
                    {
                        XRGrabInteractable grab = spawned.GetComponentInChildren<XRGrabInteractable>(true);
                        if (grab != null)
                            grab.firstSelectEntered.AddListener(_ => logger.RecordWrongGrab());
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
                lastSpawnFailureReason =
                    "Cannot place object " + prefab.name +
                    " after " + maxSpawnAttempts + " attempts.";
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
            lastSpawnFailureReason =
                "Spawned " + spawnedObjects.Count + " objects; expected " + totalObjectsPerTrial + ".";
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
            NextRandomFloat(
                -xRange,
                xRange
            );

        float z =
            NextRandomFloat(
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
                trialRandom.Next(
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
