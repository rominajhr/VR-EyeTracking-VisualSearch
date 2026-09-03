using System.Globalization;
using System.IO;
using UnityEngine;

public class EyeTrackingLogger : MonoBehaviour
{
    [Header("File Settings")]
    public string fileName = "EyeTrackingData.csv";


    private string filePath;

    private string currentTarget = "";

    private int trialID = 0;
    private int blockID = 0;

    private bool isPractice = false;

    private float trialStartTime = 0f;

    private bool trialActive = false;

    private StreamWriter writer;


    public bool TrialActive
    {
        get
        {
            return trialActive;
        }
    }


    void Awake()
    {
        filePath =
            Path.Combine(
                Application.persistentDataPath,
                fileName
            );
    }


    void Start()
    {
        bool fileExists =
            File.Exists(
                filePath
            );

        if (writer != null)
        {
            writer.Close();
            writer = null;
        }

        writer =
            new StreamWriter(
                filePath,
                true
            );


        if (!fileExists)
        {
            writer.WriteLine(
                "Time,TrialTime,Trial,Block,Practice," +
                "GazeOriginX,GazeOriginY,GazeOriginZ," +
                "GazeDirectionX,GazeDirectionY,GazeDirectionZ," +
                "HitX,HitY,HitZ," +
                "AOI,Target,IsTarget,IsFixation"
            );

            writer.Flush();
        }


        Debug.Log(
            "Eye tracking data path: " +
            filePath
        );
    }


    public void BeginTrial(
        int trial,
        int block,
        string target,
        bool practice
    )
    {
        if (
            trialActive
        )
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
            target;

        isPractice =
            practice;

        trialStartTime =
            Time.time;

        trialActive =
            true;


        WriteTrialEvent(
            "TRIAL_START"
        );
    }


    public void EndTrial(
        string reason
    )
    {
        if (
            !trialActive
        )
        {
            return;
        }


        WriteTrialEvent(
            reason
        );


        trialActive =
            false;


        if (
            writer != null
        )
        {
            writer.Flush();
        }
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
            writer == null
        )
        {
            return;
        }


        float absoluteTime =
            Time.time;


        float trialTime =
            absoluteTime -
            trialStartTime;


        bool isTarget =
            !string.IsNullOrEmpty(
                aoi
            )
            &&
            aoi != "NONE"
            &&
            aoi ==
            currentTarget;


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
                currentTarget
            )
            + "," +

            isTarget
            + "," +

            isFixation;


        writer.WriteLine(
            line
        );

        writer.Flush();
    }


    private void WriteTrialEvent(
        string reason
    )
    {
        if (
            writer == null
        )
        {
            return;
        }


        CultureInfo culture =
            CultureInfo.InvariantCulture;


        float absoluteTime =
            Time.time;


        float trialTime =
            trialActive
            ? absoluteTime -
              trialStartTime
            : 0f;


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


            "0,0,0," +
            "0,0,0," +
            "0,0,0," +


            EscapeCsv(
                reason
            )
            + "," +

            EscapeCsv(
                currentTarget
            )
            + "," +


            "False,False";


        writer.WriteLine(
            line
        );


        writer.Flush();
    }


    private string EscapeCsv(
        string value
    )
    {
        if (
            string.IsNullOrEmpty(
                value
            )
        )
        {
            return "";
        }


        if (
            value.Contains(",") ||
            value.Contains("\"") ||
            value.Contains("\n")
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


    void OnApplicationQuit()
    {
        CloseFile();
    }


    void OnDestroy()
    {
        CloseFile();
    }


    private void CloseFile()
    {
        if (
            writer != null
        )
        {
            writer.Flush();

            writer.Close();

            writer =
                null;
        }
    }
}