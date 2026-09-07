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

    private StreamWriter samplesWriter;
    private StreamWriter trialsWriter;

    private string sessionID;

    private string currentTarget = "";

    private int trialID = 0;
    private int blockID = 0;

    private bool isPractice = false;

    private double trialStartTime = 0.0;

    private bool trialActive = false;

    private int currentTrialSampleCount = 0;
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


    private void Awake()
    {
        CreateSessionFiles();
    }


    private void Start()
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
    }


    private void CreateSessionFiles()
    {
        string timestamp =
            DateTime.Now.ToString(
                "yyyyMMdd_HHmmss"
            );

        sessionID =
            timestamp;


        string samplesFileName =
            filePrefix +
            "_" +
            sessionID +
            ".csv";


        string trialsFileName =
            "Trials_" +
            sessionID +
            ".csv";


        samplesFilePath =
            Path.Combine(
                Application.persistentDataPath,
                samplesFileName
            );


        trialsFilePath =
            Path.Combine(
                Application.persistentDataPath,
                trialsFileName
            );


        // UTF-8 without BOM
        UTF8Encoding utf8 =
            new UTF8Encoding(false);


        samplesWriter =
            new StreamWriter(
                samplesFilePath,
                false,
                utf8
            );


        trialsWriter =
            new StreamWriter(
                trialsFilePath,
                false,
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
            "AOI,Target,IsTarget,IsFixation"
        );

        samplesWriter.Flush();


        // ========================================
        // TRIAL SUMMARY
        // ========================================

        trialsWriter.WriteLine(
            "Trial,Block,Practice,Target," +
            "Outcome,RT,SampleCount," +
            "TargetSampleCount,FirstTargetHitTime"
        );

        trialsWriter.Flush();
    }


    public void BeginTrial(
        int trial,
        int block,
        string target,
        bool practice
    )
    {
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


        trialStartTime =
            Time.realtimeSinceStartupAsDouble;


        currentTrialSampleCount =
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

                currentTargetSampleCount
                + "," +

                firstTargetString;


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


    public void LogGaze(
        Vector3 gazeOrigin,
        Vector3 gazeDirection,
        Vector3 hitPoint,
        string aoi,
        bool isFixation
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


        bool isTarget =
            aoi != "NONE" &&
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


        CultureInfo culture =
            CultureInfo.InvariantCulture;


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


            gazeOrigin.x.ToString(
                "F6",
                culture
            )
            + "," +

            gazeOrigin.y.ToString(
                "F6",
                culture
            )
            + "," +

            gazeOrigin.z.ToString(
                "F6",
                culture
            )
            + "," +


            gazeDirection.x.ToString(
                "F6",
                culture
            )
            + "," +

            gazeDirection.y.ToString(
                "F6",
                culture
            )
            + "," +

            gazeDirection.z.ToString(
                "F6",
                culture
            )
            + "," +


            hitPoint.x.ToString(
                "F6",
                culture
            )
            + "," +

            hitPoint.y.ToString(
                "F6",
                culture
            )
            + "," +

            hitPoint.z.ToString(
                "F6",
                culture
            )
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

            isFixation;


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


        Debug.Log(
            "[LOGGER] Session files closed."
        );
    }
}