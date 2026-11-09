using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Writes a CSV of every frame of a coaching session (raw angles, change from neutral,
/// what the rules decided, and what the user was shown) for evaluating Round 2.
/// Files go to Application.persistentDataPath, the same folder as your Phase 1 CSVs.
///   {ID}_Coach_{timestamp}.csv        one row per frame, plus event rows
///   {ID}_Calibration_{timestamp}.csv  the saved neutral postures
/// Numbers are always written with a "." decimal point, whatever the computer's language.
/// </summary>
public class CoachLogger
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    StreamWriter writer;
    string participantId;
    string calibrationPath;
    float flushTimer;
    readonly StringBuilder sb = new StringBuilder(512);

    public string SessionFilePath { get; private set; }

    public void Open(string pid)
    {
        Close();
        participantId = pid;
        string stamp = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        SessionFilePath = Path.Combine(Application.persistentDataPath, $"{pid}_Coach_{stamp}.csv");
        calibrationPath = Path.Combine(Application.persistentDataPath, $"{pid}_Calibration_{stamp}.csv");

        writer = new StreamWriter(SessionFilePath, false, Encoding.UTF8);
        sb.Clear();
        sb.Append("SessionTime,ParticipantID,Mode");
        foreach (var name in PostureMetrics.Names) sb.Append(',').Append(name);
        foreach (var name in PostureMetrics.Names) sb.Append(",d").Append(name);   // d = change from neutral
        sb.Append(",RuleProblem,RuleSide,RuleSeverity,Light,ShownProblem,ShownSide,BadSeconds,AlertFired,Event");
        writer.WriteLine(sb.ToString());
        Debug.Log($"Posture Coach logging to: {SessionFilePath}");
    }

    public void LogFrame(float time, PostureMode mode, PostureMetrics raw, PostureMetrics delta,
                         RuleResult r, AlertManager a, float deltaTime)
    {
        if (writer == null) return;
        sb.Clear();
        sb.Append(time.ToString("F3", Inv)).Append(',').Append(participantId).Append(',').Append(mode);
        foreach (float v in raw.ToArray()) sb.Append(',').Append(F(v));
        foreach (float v in delta.ToArray()) sb.Append(',').Append(F(v));
        sb.Append(',').Append(r.problem).Append(',').Append(r.side)
          .Append(',').Append(r.severity.ToString("F2", Inv))
          .Append(',').Append(a.Light).Append(',').Append(a.ShownProblem).Append(',').Append(a.ShownSide)
          .Append(',').Append(a.BadTime.ToString("F2", Inv))
          .Append(',').Append(a.AlertFiredThisFrame ? 1 : 0).Append(',');
        writer.WriteLine(sb.ToString());

        // Save to disk every 2 seconds so little is lost if Unity crashes
        flushTimer += deltaTime;
        if (flushTimer >= 2f) { writer.Flush(); flushTimer = 0f; }
    }

    public void LogEvent(float time, string evt)
    {
        if (writer == null) return;
        int emptyCols = 2 * PostureMetrics.Names.Length + 1 + 8;   // mode + metrics + rule/alert columns
        sb.Clear();
        sb.Append(time.ToString("F3", Inv)).Append(',').Append(participantId);
        for (int i = 0; i < emptyCols; i++) sb.Append(',');
        sb.Append(',').Append(evt.Replace(",", ";"));
        writer.WriteLine(sb.ToString());
        writer.Flush();
    }

    public void SaveCalibration(PostureMode mode, PostureMetrics neutral)
    {
        bool newFile = !File.Exists(calibrationPath);
        sb.Clear();
        if (newFile)
        {
            sb.Append("Timestamp,ParticipantID,Mode");
            foreach (var name in PostureMetrics.Names) sb.Append(',').Append(name);
            sb.AppendLine();
        }
        sb.Append(System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(',').Append(participantId).Append(',').Append(mode);
        foreach (float v in neutral.ToArray()) sb.Append(',').Append(F(v));
        sb.AppendLine();
        File.AppendAllText(calibrationPath, sb.ToString());
    }

    public void Close()
    {
        if (writer == null) return;
        writer.Flush();
        writer.Close();
        writer = null;
    }

    static string F(float v)
    {
        return float.IsNaN(v) ? "NaN" : v.ToString("F3", Inv);
    }
}
