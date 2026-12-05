using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class EyeTrackingLogger : MonoBehaviour
{
    [Header("File Settings")]
    public string filePrefix = "EyeTracking";

    private string samplesFilePath;
    private string trialsFilePath;
    private string diagnosticsFilePath;

    private StreamWriter samplesWriter;
    private StreamWriter trialsWriter;
    private StreamWriter diagnosticsWriter;

    private string sessionID;

    private string currentTarget = "";

    private int trialID = 0;
    private int blockID = 0;

    private bool isPractice = false;

    private string currentLayoutSet = "";
    private int wrongGrabCount;
    private int currentRandomSeed = 0;

    private double trialStartTime = 0.0;

    private bool trialActive = false;

    private int currentTrialSampleCount = 0;
    private int currentValidGazeSampleCount = 0;
    private int currentTargetSampleCount = 0;

    private double firstTargetHitTime = -1.0;

    private bool filesClosed = false;


    public bool TrialActive
    {
        get
        {
            return trialActive;
        }
    }


    private void LogSessionPaths()
    {
        Debug.Log(
            "[LOGGER] Session started: " + sessionID
        );

        Debug.Log(
            "[LOGGER] Samples file: " + samplesFilePath
        );

        Debug.Log(
            "[LOGGER] Trials file: " + trialsFilePath
        );

        Debug.Log(
            "[LOGGER] Diagnostics file: " + diagnosticsFilePath
        );
    }


    private void CreateSessionFiles()
    {
        string timestamp =
            DateTime.Now.ToString(
                "yyyyMMdd_HHmmss"
            );

        sessionID = timestamp;
        int suffix = 0;
        while (true)
        {
            samplesFilePath = Path.Combine(Application.persistentDataPath, filePrefix + "_" + sessionID + ".csv");
            trialsFilePath = Path.Combine(Application.persistentDataPath, "Trials_" + sessionID + ".csv");
            diagnosticsFilePath = Path.Combine(Application.persistentDataPath, "RunDiagnostics_" + sessionID + ".csv");
            if (!File.Exists(samplesFilePath) && !File.Exists(trialsFilePath) && !File.Exists(diagnosticsFilePath))
                break;
            sessionID = timestamp + "_" + (++suffix).ToString(CultureInfo.InvariantCulture);
        }

        // UTF-8 without BOM
        UTF8Encoding utf8 =
            new UTF8Encoding(false);


        samplesWriter =
            new StreamWriter(
                new FileStream(samplesFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
                utf8
            );


        trialsWriter =
            new StreamWriter(
                new FileStream(trialsFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
                utf8
            );

        diagnosticsWriter =
            new StreamWriter(
                new FileStream(diagnosticsFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read),
                utf8
            );


        // ========================================
        // RAW GAZE SAMPLES
        // ========================================

        samplesWriter.WriteLine(
            "Time,TrialTime,Trial,Block,Practice," +
            "GazeOriginX,GazeOriginY,GazeOriginZ," +
            "GazeDirectionX,GazeDirectionY,GazeDirectionZ," +
            "HitX,HitY,HitZ," +
            "AOI,Target,IsTarget,IsFixation," +
            "LayoutSet,RandomSeed,GazeRayUsable,PoseTracked,TrackingState," +
            "ViveApiAvailable,ViveLeftGazeValid,ViveRightGazeValid,ViveAnyEyeValid"
        );

        samplesWriter.Flush();


        // ========================================
        // TRIAL SUMMARY
        // ========================================

        trialsWriter.WriteLine(
            "Trial,Block,Practice,Target," +
            "Outcome,RT,SampleCount," +
            "ValidGazeSampleCount,TargetSampleCount,FirstTargetHitTime," +
            "LayoutSet,RandomSeed,WrongGrabCount"
        );

        trialsWriter.Flush();

        diagnosticsWriter.WriteLine(
            "Time,Trial,Block,Practice,LayoutSet,RandomSeed,Event,Details"
        );
        diagnosticsWriter.Flush();
    }


    public void PrepareSession()
    {
        if (samplesWriter != null && trialsWriter != null && diagnosticsWriter != null)
            return;

        try
        {
            CreateSessionFiles();
            LogSessionPaths();
        }
        catch (Exception exception)
        {
            samplesWriter?.Dispose();
            trialsWriter?.Dispose();
            diagnosticsWriter?.Dispose();
            samplesWriter = null;
            trialsWriter = null;
            diagnosticsWriter = null;

            Debug.LogError(
                "[LOGGER] Could not create session files under " +
                Application.persistentDataPath + ": " + exception
            );
            throw;
        }
    }


    public void LogRunEvent(
        string eventName,
        int trial,
        int block,
        bool practice,
        string layoutSet,
        int randomSeed,
        string details
    )
    {
        if (diagnosticsWriter == null)
            PrepareSession();

        CultureInfo culture = CultureInfo.InvariantCulture;
        diagnosticsWriter.WriteLine(
            Time.realtimeSinceStartupAsDouble.ToString("F6", culture) + "," +
            trial + "," +
            block + "," +
            practice + "," +
            EscapeCsv(layoutSet) + "," +
            randomSeed + "," +
            EscapeCsv(eventName) + "," +
            EscapeCsv(details)
        );
        diagnosticsWriter.Flush();
    }


    public void BeginTrial(
        int trial,
        int block,
        string target,
        bool practice,
        string layoutSet,
        int randomSeed
    )
    {
        if (samplesWriter == null || trialsWriter == null || diagnosticsWriter == null)
            PrepareSession();

        if (trialActive)
        {
            EndTrial(
                "FORCED_END"
            );
        }


        trialID =
            trial;

        blockID =
            block;

        currentTarget =
            NormalizeID(
                target
            );

        isPractice =
            practice;

        currentLayoutSet = layoutSet;
        currentRandomSeed = randomSeed;
        wrongGrabCount = 0;


        trialStartTime =
            Time.realtimeSinceStartupAsDouble;


        currentTrialSampleCount =
            0;

        currentValidGazeSampleCount =
            0;

        currentTargetSampleCount =
            0;

        firstTargetHitTime =
            -1.0;


        trialActive =
            true;


        Debug.Log(
            "[LOGGER] TRIAL START | " +
            "Trial=" + trialID +
            " | Block=" + blockID +
            " | Practice=" + isPractice +
            " | Target=" + currentTarget
        );
    }


    public void RecordWrongGrab()
    {
        if (trialActive)
            wrongGrabCount++;
    }

    public void EndTrial(
        string reason
    )
    {
        if (!trialActive)
        {
            return;
        }


        double endTime =
            Time.realtimeSinceStartupAsDouble;


        double trialTime =
            endTime -
            trialStartTime;


        if (trialsWriter != null)
        {
            CultureInfo culture =
                CultureInfo.InvariantCulture;


            string firstTargetString =
                firstTargetHitTime >= 0.0
                ?
                firstTargetHitTime.ToString(
                    "F6",
                    culture
                )
                :
                "";


            string line =
                trialID
                + "," +

                blockID
                + "," +

                isPractice
                + "," +

                EscapeCsv(
                    currentTarget
                )
                + "," +

                EscapeCsv(
                    reason
                )
                + "," +

                trialTime.ToString(
                    "F6",
                    culture
                )
                + "," +

                currentTrialSampleCount
                + "," +

                currentValidGazeSampleCount
                + "," +

                currentTargetSampleCount
                + "," +

                firstTargetString
                + "," +
                EscapeCsv(currentLayoutSet)
                + "," +
                currentRandomSeed + "," + wrongGrabCount;


            trialsWriter.WriteLine(
                line
            );

            trialsWriter.Flush();
        }


        Debug.Log(
            "[LOGGER] TRIAL END | " +
            "Trial=" + trialID +
            " | Outcome=" + reason +
            " | RT=" +
            trialTime.ToString(
                "F3",
                CultureInfo.InvariantCulture
            ) +
            "s" +
            " | Samples=" +
            currentTrialSampleCount +
            " | ValidGazeSamples=" +
            currentValidGazeSampleCount +
            " | TargetSamples=" +
            currentTargetSampleCount +
            " | FirstTargetHit=" +
            firstTargetHitTime.ToString(
                "F3",
                CultureInfo.InvariantCulture
            )
        );


        trialActive =
            false;
    }


    public void LogInvalidGaze(
        bool poseTracked,
        int trackingState,
        bool viveApiAvailable,
        bool leftEyeValid,
        bool rightEyeValid
    )
    {
        WriteGaze(
            Vector3.zero,
            Vector3.zero,
            Vector3.zero,
            "INVALID",
            false,
            false,
            poseTracked,
            trackingState,
            viveApiAvailable,
            leftEyeValid,
            rightEyeValid
        );
    }


    public void LogGaze(
        Vector3 gazeOrigin,
        Vector3 gazeDirection,
        Vector3 hitPoint,
        string aoi,
        bool isFixation,
        bool poseTracked,
        int trackingState,
        bool viveApiAvailable,
        bool leftEyeValid,
        bool rightEyeValid
    )
    {
        WriteGaze(
            gazeOrigin,
            gazeDirection,
            hitPoint,
            aoi,
            isFixation,
            true,
            poseTracked,
            trackingState,
            viveApiAvailable,
            leftEyeValid,
            rightEyeValid
        );
    }


    private void WriteGaze(
        Vector3 gazeOrigin,
        Vector3 gazeDirection,
        Vector3 hitPoint,
        string aoi,
        bool isFixation,
        bool gazeRayUsable,
        bool poseTracked,
        int trackingState,
        bool viveApiAvailable,
        bool leftEyeValid,
        bool rightEyeValid
    )
    {
        if (
            !trialActive ||
            samplesWriter == null
        )
        {
            return;
        }


        double absoluteTime =
            Time.realtimeSinceStartupAsDouble;


        double trialTime =
            absoluteTime -
            trialStartTime;


        aoi =
            NormalizeID(
                aoi
            );


        if (
            string.IsNullOrWhiteSpace(aoi)
        )
        {
            aoi =
                "NONE";
        }


        string normalizedTarget =
            NormalizeID(
                currentTarget
            );


        bool viveAnyEyeValid = leftEyeValid || rightEyeValid;
        bool trustedGaze = gazeRayUsable && viveApiAvailable && viveAnyEyeValid;

        bool isTarget =
            trustedGaze && aoi != "CUE" && aoi != "NONE" &&
            aoi != "BACKGROUND" &&
            aoi == normalizedTarget;


        // ========================================
        // TARGET METRICS
        // ========================================

        if (isTarget)
        {
            currentTargetSampleCount++;


            if (firstTargetHitTime < 0.0)
            {
                firstTargetHitTime =
                    trialTime;
            }
        }

        if (trustedGaze)
        {
            currentValidGazeSampleCount++;
        }


        CultureInfo culture =
            CultureInfo.InvariantCulture;


        string Coordinate(float value) => gazeRayUsable ? value.ToString("F6", culture) : "";

        string line =
            absoluteTime.ToString(
                "F6",
                culture
            )
            + "," +

            trialTime.ToString(
                "F6",
                culture
            )
            + "," +

            trialID
            + "," +

            blockID
            + "," +

            isPractice
            + "," +


            Coordinate(gazeOrigin.x)
            + "," +

            Coordinate(gazeOrigin.y)
            + "," +

            Coordinate(gazeOrigin.z)
            + "," +


            Coordinate(gazeDirection.x)
            + "," +

            Coordinate(gazeDirection.y)
            + "," +

            Coordinate(gazeDirection.z)
            + "," +


            Coordinate(hitPoint.x)
            + "," +

            Coordinate(hitPoint.y)
            + "," +

            Coordinate(hitPoint.z)
            + "," +


            EscapeCsv(
                aoi
            )
            + "," +

            EscapeCsv(
                normalizedTarget
            )
            + "," +

            isTarget
            + "," +

            isFixation
            + "," +
            EscapeCsv(currentLayoutSet)
            + "," +
            currentRandomSeed + "," +
            (gazeRayUsable ? "1" : "0") + "," +
            (poseTracked ? "1" : "0") + "," +
            trackingState + "," +
            (viveApiAvailable ? "1" : "0") + "," +
            (leftEyeValid ? "1" : "0") + "," +
            (rightEyeValid ? "1" : "0") + "," +
            (viveAnyEyeValid ? "1" : "0");


        samplesWriter.WriteLine(
            line
        );


        currentTrialSampleCount++;


        if (
            currentTrialSampleCount % 30 == 0
        )
        {
            samplesWriter.Flush();
        }
    }


    private string NormalizeID(
        string value
    )
    {
        if (
            string.IsNullOrWhiteSpace(value)
        )
        {
            return "";
        }


        return value
            .Replace(
                "(Clone)",
                ""
            )
            .Trim();
    }


    private string EscapeCsv(
        string value
    )
    {
        if (
            string.IsNullOrEmpty(value)
        )
        {
            return "";
        }


        if (
            value.Contains(",") ||
            value.Contains("\"") ||
            value.Contains("\n") ||
            value.Contains("\r")
        )
        {
            value =
                value.Replace(
                    "\"",
                    "\"\""
                );


            return
                "\"" +
                value +
                "\"";
        }


        return value;
    }


    private void OnApplicationQuit()
    {
        CloseFiles();
    }


    private void OnDestroy()
    {
        CloseFiles();
    }


    private void CloseFiles()
    {
        if (filesClosed)
        {
            return;
        }


        filesClosed =
            true;


        // If Unity/application closes while a trial
        // is still running, preserve that trial.

        if (trialActive)
        {
            EndTrial(
                "ABORTED"
            );
        }


        if (samplesWriter != null)
        {
            samplesWriter.Flush();
            samplesWriter.Close();
            samplesWriter = null;
        }


        if (trialsWriter != null)
        {
            trialsWriter.Flush();
            trialsWriter.Close();
            trialsWriter = null;
        }

        if (diagnosticsWriter != null)
        {
            diagnosticsWriter.Flush();
            diagnosticsWriter.Close();
            diagnosticsWriter = null;
        }


        Debug.Log(
            "[LOGGER] Session files closed."
        );
    }
}
