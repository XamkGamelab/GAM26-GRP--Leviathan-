using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class AnalyticsManager : MonoBehaviour
{
    public static AnalyticsManager Instance { get; private set; }

    private const float EarningsInterval = 10f;

    private ExperimentManager experiment;
    private string sessionId;
    private string filePath;

    private bool initialized;
    private bool sessionEnded;
    private double sessionStartedAt;
    private double earningsIntervalStartedAt;
    public string outcome;
    public int missing_biomass;

    private readonly Dictionary<string, int> pendingEarnings =
        new Dictionary<string, int>();

    [Serializable]
    private class AnalyticsEvent
    {
        public string event_name;
        public string player_id;
        public string session_id;
        public string timestamp;
        public string experiment_id;
        public string experiment_group;

        public string upgrade_id;
        public string currency_type;
        public int cost;
        public int level;
        public int production_after;

        public string milestone_id;

        public string source;
        public int amount;
        public float interval_seconds;

        public float session_duration_seconds;

        public string reason;
        public int balance;

        public string outcome;
        public int missing_biomass;

        public string source_id;
        public int old_level;
        public int new_level;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        experiment = ExperimentManager.Instance;

        if (experiment == null)
        {
            Debug.LogError(
                "Analytics requires ExperimentManager.",
                this
            );
            return;
        }

        sessionId = Guid.NewGuid().ToString("N");
        sessionStartedAt = Time.realtimeSinceStartupAsDouble;
        earningsIntervalStartedAt = sessionStartedAt;

        filePath = Path.Combine(
            Application.persistentDataPath,
            "analytics.jsonl"
        );

        initialized = true;

        if (experiment.IsNewPlayer)
        {
            RecordEvent("player_created");
        }

        if (experiment.IsNewAssignment)
        {
            RecordEvent("experiment_started");
        }

        RecordEvent("session_started");

        Debug.Log($"Analytics file: {filePath}", this);
    }

    public void RecordEvent(
        string eventName,
        string upgradeId = "",
        string currencyType = "",
        int cost = 0,
        int level = 0,
        int productionAfter = 0,
        string milestoneId = "",
        string source = "",
        int amount = 0,
        float intervalSeconds = 0f,
        float sessionDurationSeconds = 0f,
        string reason = "",
        int balance = 0,
        string outcome = "",
        int missingBiomass = 0,
        string sourceId = "",
        int oldLevel = 0,
        int newLevel = 0)

    {
        if (!initialized)
        {
            return;
        }

        AnalyticsEvent entry = new AnalyticsEvent
        {
            event_name = eventName,
            player_id = experiment.PlayerId,
            session_id = sessionId,
            timestamp = DateTime.UtcNow.ToString("o"),
            experiment_id = ExperimentManager.ExperimentId,
            experiment_group = experiment.Group,

            upgrade_id = upgradeId,
            currency_type = currencyType,
            cost = cost,
            level = level,
            production_after = productionAfter,

            milestone_id = milestoneId,

            source = source,
            amount = amount,
            interval_seconds = intervalSeconds,

            session_duration_seconds = sessionDurationSeconds,

            reason = reason,
            balance = balance,
            outcome = outcome,
            missing_biomass = missingBiomass,
            source_id = sourceId,
            old_level = oldLevel,
            new_level = newLevel
        };

        string json = JsonUtility.ToJson(entry);

        try
        {
            File.AppendAllText(
                filePath,
                json + Environment.NewLine
            );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Could not write analytics: {exception.Message}",
                this
            );
        }
    }

    public void TrackCurrencyEarned(
        string currencyType,
        int amount,
        string source)
    {
        if (!initialized || sessionEnded || amount <= 0)
        {
            return;
        }

        string key = currencyType + "|" + source;

        if (!pendingEarnings.ContainsKey(key))
        {
            pendingEarnings[key] = 0;
        }

        pendingEarnings[key] += amount;
    }

    private void Update()
    {
        if (!initialized || sessionEnded)
        {
            return;
        }

        double elapsed =
            Time.realtimeSinceStartupAsDouble -
            earningsIntervalStartedAt;

        if (elapsed >= EarningsInterval)
        {
            FlushEarnings();
        }
    }

    public void FlushEarnings()
    {
        if (!initialized)
        {
            return;
        }

        double now = Time.realtimeSinceStartupAsDouble;

        float intervalSeconds = (float)(
            now - earningsIntervalStartedAt
        );

        foreach (KeyValuePair<string, int> entry in pendingEarnings)
        {
            string[] parts = entry.Key.Split('|');

            RecordEvent(
                eventName: "currency_earned",
                currencyType: parts[0],
                source: parts[1],
                amount: entry.Value,
                intervalSeconds: intervalSeconds,
                sourceId: parts[1]
            );
        }

        pendingEarnings.Clear();
        earningsIntervalStartedAt = now;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && !sessionEnded)
        {
            FlushEarnings();
        }
    }

    private void OnApplicationQuit()
    {
        if (!initialized || sessionEnded)
        {
            return;
        }

        sessionEnded = true;

        FlushEarnings();

        RecordEvent(
            eventName: "session_ended",
            sessionDurationSeconds: (float)(
                Time.realtimeSinceStartupAsDouble -
                sessionStartedAt
            )
        );
    }

    [ContextMenu("Debug/Print recorded events")]
    private void PrintRecordedEvents()
    {
        if (!initialized || !File.Exists(filePath))
        {
            Debug.Log(
                "No analytics file available yet.",
                this
            );
            return;
        }

        try
        {
            Debug.Log(File.ReadAllText(filePath), this);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Could not read analytics: {exception.Message}",
                this
            );
        }
    }

    [ContextMenu("Debug/Print analytics file path")]
    private void PrintFilePath()
    {
        Debug.Log(
            Path.Combine(
                Application.persistentDataPath,
                "analytics.jsonl"
            ),
            this
        );
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}