using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResourceManager : MonoBehaviour
{
    [Header("Resources")]
    [SerializeField] private TMP_Text biomassText;
    [SerializeField] private TMP_Text oreText;
    [SerializeField] private TMP_Text energyText;

    [Header("Air Dome")]
    [SerializeField] private TMP_Text airDomeQuestProgressText;
    [SerializeField, Min(1)] private int airDomeCost = 10;
    [SerializeField] private GameObject airDome;
    [SerializeField] private Button airDomeGoButton;

    [Header("Biomass Implant")]
    [SerializeField] private Button biomassUpgradeButton;
    [SerializeField] private TMP_Text biomassUpgradeButtonText;

    [Header("Biomass Collector")]
    [SerializeField] private Button biomassCollectorButton;
    [SerializeField] private TMP_Text biomassCollectorButtonText;
    [SerializeField] private GameObject biomassCollectorPrefab;
    [SerializeField] private Transform biomassCollectorSpawnPoint;



    [Header("Workshop")]
    [SerializeField] private TMP_Text workshopQuestProgressText;
    [SerializeField] private Button workshopGoButton;
    [SerializeField, Min(1)] private int workshopOreCost = 5;
    [SerializeField, Min(1)] private int workshopEnergyCost = 5;
    [SerializeField, Min(1)] private int energyPerSecond = 1;

    [Header("Robotic Mining")]
    [SerializeField] private TMP_Text miningQuestProgressText;
    [SerializeField] private Button miningGoButton;
    [SerializeField, Min(0)] private int miningOreCost = 5;
    [SerializeField, Min(0)] private int miningEnergyCost = 5;
    [SerializeField, Min(1)] private int orePerSecond = 2;
    [SerializeField] private GameObject miningRobot;
    [SerializeField] private TMP_Text miningUpgradeProgressText;
    [SerializeField] private Button miningUpgradeGoButton;

    [Header("Mining Shaft")]
    [SerializeField] private GameObject miningShaft;
    [SerializeField] private BuildingVisualSwitcher miningShaftComponent;

    [Header("Building Visuals")]
    [SerializeField] private BuildingVisualSwitcher energyGeneratorVisual;
    [SerializeField] private BuildingVisualSwitcher miningShaftVisual;

    [Header("Mining Hauler")]
    [SerializeField] private Transform miningRobotBasePoint;      
    [SerializeField] private Transform miningShaftRoot;           

    [Header("Workshop Quest Guidance")]
    [SerializeField] private QuestMarker questMarker;
    [SerializeField] private Transform oreGuidanceTarget;
    [SerializeField] private Transform energyGuidanceTarget;

    [Header("Biomass Collector Upgrades")]
    [SerializeField] private Button collectorUpgradeButton;
    [SerializeField] private TMP_Text collectorUpgradeButtonText;

    [Header("Energy Upgrades")]
    [SerializeField] private Button energyUpgradeButton;
    [SerializeField] private TMP_Text energyUpgradeProgressText;

    private const int BiomassUpgradeCost = 5;
    private const int BiomassCollectorCost = 10;
    private const int MaxCollectorLevel = 3;
    private const int MaxEnergyLevel = 3;
    private const int MaxMiningLevel = 100;

    private const string SaveExistsKey = "Leviathan_SaveExists";
    private const string BiomassKey = "Leviathan_Biomass";
    private const string OreKey = "Leviathan_Ore";
    private const string EnergyKey = "Leviathan_Energy";
    private const string UpgradeKey = "Leviathan_BiomassUpgrade";
    private const string CollectorKey = "Leviathan_BiomassCollector";
    private const string BiomassTimerKey = "Leviathan_BiomassTimer";
    private const string AirDomeBuiltKey = "Leviathan_AirDomeBuilt";
    private const string WorkshopRepairedKey = "Leviathan_WorkshopRepaired";
    private const string EnergyProductionTimerKey =
        "Leviathan_EnergyProductionTimer";
    private const string MiningStartedKey = "Leviathan_MiningStarted";
    private const string OreProductionTimerKey =
        "Leviathan_OreProductionTimer";
    private const string MiningLevelKey = "Leviathan_MiningLevel";
    private const string CollectorLevelKey = "Leviathan_CollectorLevel";
    private const string EnergyLevelKey = "Leviathan_EnergyLevel";

    private int biomass;
    private int ore;
    private int energy;

    private int biomassPerClick = 1;
    private int miningLevel = 1;
    private int collectorLevel = 1;
    private int energyLevel = 1;

    private bool biomassUpgradePurchased;
    private bool biomassCollectorBuilt;
    private bool airDomeBuilt;
    private bool workshopRepaired;
    private bool miningStarted;

    private float oreProductionTimer;
    private float energyProductionTimer;
    private float guidanceTimer;

    private float miningUpgradeFeedbackUntil;

    private GameObject biomassCollectorInstance;

    private enum GuidedQuest
    {
        None,
        AirDome,
        Workshop,
        Mining,
        MiningUpgrade
    }

    private GuidedQuest selectedQuest;

    private int CollectorUpgradeCost =>
        collectorLevel == 1 ? 20 : 40;

    private int EnergyUpgradeCost =>
        energyLevel == 1 ? 20 : 40;

    private int EnergyProduction =>
        energyPerSecond + energyLevel - 1;

    private int MiningProduction =>
        orePerSecond + miningLevel - 1;

    private int MiningUpgradeCost
    {
        get
        {
            float multiplier = ExperimentManager.Instance != null
                ? ExperimentManager.Instance.MiningCostMultiplier
                : 1.25f;

            return Mathf.CeilToInt(
                20f * Mathf.Pow(multiplier, miningLevel - 1)
            );
        }
    }

    private void Start()
    {
        if (miningRobot != null)
        {
            miningRobot.SetActive(false);
        }

        if (PlayerPrefs.GetInt(SaveExistsKey, 0) == 1)
        {
            LoadGame();
        }
        else
        {
            if (airDome != null)
            {
                airDome.SetActive(false);
            }

            UpdateUI();
        }
    }

    private void Update()
    {
        if (workshopRepaired)
        {
            energyProductionTimer += Time.deltaTime;

            int elapsedSeconds =
                Mathf.FloorToInt(energyProductionTimer);

            if (elapsedSeconds > 0)
            {
                energyProductionTimer -= elapsedSeconds;

                AddEnergy(
                    elapsedSeconds * EnergyProduction,
                    "workshop_production"
                );
            }
        }

        if (miningStarted)
        {
            oreProductionTimer += Time.deltaTime;

            int elapsedSeconds =
                Mathf.FloorToInt(oreProductionTimer);

            if (elapsedSeconds > 0)
            {
                oreProductionTimer -= elapsedSeconds;

                AddOre(
                    elapsedSeconds * MiningProduction,
                    "robotic_mining"
                );
            }
        }

        guidanceTimer += Time.unscaledDeltaTime;

        if (guidanceTimer >= 0.3f)
        {
            guidanceTimer = 0f;

            if (selectedQuest != GuidedQuest.None)
            {
                UpdateQuestGuidance();
            }
        }

        if (miningUpgradeFeedbackUntil > 0f &&
            Time.unscaledTime >= miningUpgradeFeedbackUntil)
                {
                    miningUpgradeFeedbackUntil = 0f;
                    UpdateUI();
                }
    }

    public void CollectBiomass(bool automatic = false)
    {
        biomass += biomassPerClick;

        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.TrackCurrencyEarned(
                "biomass",
                biomassPerClick,
                automatic ? "biomass_collector" : "active_clicking"
            );
        }

        UpdateUI();
    }

    public void AddOre(int amount, string source = "active_clicking")
    {
        if (amount <= 0)
        {
            return;
        }

        ore += amount;

        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.TrackCurrencyEarned(
                "ore",
                amount,
                source
            );
        }

        UpdateUI();
    }

    public void AddEnergy(int amount, string source = "active_clicking")
    {
        if (amount <= 0)
        {
            return;
        }

        energy += amount;

        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.TrackCurrencyEarned(
                "energy",
                amount,
                source
            );
        }

        UpdateUI();
    }

    public void SalvageOre()
    {
        if (!airDomeBuilt)
        {
            return;
        }

        AddOre(1);
    }

    public void RecoverEnergy()
    {
        if (!airDomeBuilt)
        {
            return;
        }

        AddEnergy(1);
    }

    public void BuyBiomassUpgrade()
    {
        if (biomassUpgradePurchased || biomass < BiomassUpgradeCost)
        {
            return;
        }

        AnalyticsManager analytics = AnalyticsManager.Instance;

        if (analytics != null)
        {
            analytics.FlushEarnings();
        }

        biomass -= BiomassUpgradeCost;
        biomassPerClick = 2;
        biomassUpgradePurchased = true;

        if (analytics != null)
        {
            analytics.RecordEvent(
                eventName: "upgrade_purchased",
                upgradeId: "biomass_implant",
                currencyType: "biomass",
                cost: BiomassUpgradeCost,
                level: 1,
                productionAfter: biomassPerClick,
                sourceId: "biomass_collection",
                oldLevel: 0,
                newLevel: 1
            );
        }

        UpdateUI();
    }

    public void BuildBiomassCollector()
    {
        if (biomassCollectorBuilt || biomass < BiomassCollectorCost)
        {
            return;
        }

        if (biomassCollectorPrefab == null ||
            biomassCollectorSpawnPoint == null)
        {
            Debug.LogError(
                "Assign the biomass collector prefab and spawn point.",
                this
            );
            return;
        }

        if (biomassCollectorPrefab.GetComponent<BiomassCollectorRobot>()
            == null)
        {
            Debug.LogError(
                "Biomass collector prefab requires BiomassCollectorRobot.",
                this
            );
            return;
        }

        AnalyticsManager analytics = AnalyticsManager.Instance;

        if (analytics != null)
        {
            analytics.FlushEarnings();
        }

        biomass -= BiomassCollectorCost;
        biomassCollectorBuilt = true;
        SpawnBiomassCollector();

        if (analytics != null)
        {
            analytics.RecordEvent(
                eventName: "upgrade_purchased",
                upgradeId: "biomass_collector_unlock",
                currencyType: "biomass",
                cost: BiomassCollectorCost,
                level: 1,
                sourceId: "biomass_collector",
                oldLevel: 0,
                newLevel: 1
            );
        }

        UpdateUI();
    }

    private void SpawnBiomassCollector()
    {
        if (biomassCollectorPrefab == null ||
            biomassCollectorSpawnPoint == null)
        {
            Debug.LogError(
                "Biomass collector prefab or spawn point is missing.",
                this
            );
            return;
        }

        biomassCollectorInstance = Instantiate(
            biomassCollectorPrefab,
            biomassCollectorSpawnPoint.position,
            biomassCollectorSpawnPoint.rotation
        );

        BiomassCollectorRobot collector =
            biomassCollectorInstance.GetComponent<BiomassCollectorRobot>();

        if (collector != null)
        {
            collector.ApplyLevel(collectorLevel);
        }
        else
        {
            Debug.LogError(
                "Biomass collector prefab requires BiomassCollectorRobot.",
                biomassCollectorInstance
            );
        }
    }

    public void UpgradeBiomassCollector()
    {
        if (!biomassCollectorBuilt ||
            collectorLevel >= MaxCollectorLevel ||
            biomassCollectorInstance == null)
        {
            return;
        }

        BiomassCollectorRobot collector =
            biomassCollectorInstance.GetComponent<BiomassCollectorRobot>();

        if (collector == null)
        {
            Debug.LogError(
                "BiomassCollectorRobot component is missing.",
                this
            );
            return;
        }

        int cost = CollectorUpgradeCost;

        if (biomass < cost)
        {
            return;
        }

        AnalyticsManager analytics = AnalyticsManager.Instance;

        if (analytics != null)
        {
            analytics.FlushEarnings();
        }

        int previousLevel = collectorLevel;

        biomass -= cost;
        collectorLevel++;

        collector.ApplyLevel(collectorLevel);

        if (analytics != null)
        {
            analytics.RecordEvent(
                eventName: "upgrade_purchased",
                upgradeId: "biomass_collector_capacity",
                currencyType: "biomass",
                cost: cost,
                level: collectorLevel,
                sourceId: "biomass_collector",
                oldLevel: previousLevel,
                newLevel: collectorLevel
            );
        }

        UpdateUI();
    }

    public void BuildAirDome()
    {
        if (airDomeBuilt)
        {
            return;
        }

        if (airDome == null)
        {
            Debug.LogError(
                "Assign AirDome_Blockout in ResourceManager.",
                this
            );
            return;
        }

        int missingBiomass = Mathf.Max(0, airDomeCost - biomass);
        bool canBuild = missingBiomass == 0;

        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.FlushEarnings();

            AnalyticsManager.Instance.RecordEvent(
                eventName: "dome_build_attempted",
                milestoneId: "breathable_dome",
                currencyType: "biomass",
                cost: airDomeCost,
                balance: biomass,
                outcome: canBuild
                    ? "accepted"
                    : "insufficient_resources",
                missingBiomass: missingBiomass
            );
        }

        if (!canBuild)
        {
            if (airDomeQuestProgressText != null)
            {
                airDomeQuestProgressText.text =
                    $"Need {missingBiomass} more Biomass";
            }

            return;
        }

        biomass -= airDomeCost;
        airDomeBuilt = true;
        airDome.SetActive(true);

        RecordMilestone("breathable_dome");
        UpdateUI();
    }

    public void RepairWorkshop()
    {
        if (!airDomeBuilt || workshopRepaired)
        {
            return;
        }

        if (ore < workshopOreCost || energy < workshopEnergyCost)
        {
            return;
        }

        ore -= workshopOreCost;
        energy -= workshopEnergyCost;

        workshopRepaired = true;
        energyProductionTimer = 0f;

        RecordMilestone("workshop_repaired");
        UpdateUI();
    }

    public void StartRoboticMining()
    {
        if (!workshopRepaired || miningStarted)
        {
            return;
        }

        if (ore < miningOreCost || energy < miningEnergyCost)
        {
            return;
        }

        ore -= miningOreCost;
        energy -= miningEnergyCost;

        miningStarted = true;
        oreProductionTimer = 0f;

        RecordMilestone("robotic_mining_started");

        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.RecordEvent(
                eventName: "mining_activated",
                source: "robotic_mining",
                level: miningLevel,
                productionAfter: MiningProduction,
                sourceId: "robotic_mining"
            );
        }

        if (miningShaft != null)
        {
            miningShaft.SetActive(true);

            if (miningShaftComponent != null)
            {
                miningShaftComponent.ApplyLevel(1);
            }
        }

        if (miningRobot != null)
        {
            MiningRobotHauler hauler = miningRobot.GetComponent<MiningRobotHauler>();

            if (hauler != null)
            {
                hauler.ConfigureRoute(miningRobotBasePoint, miningShaft.transform);
                hauler.ApplyLevel(1);
                hauler.RefreshShaftPoint();
            }

            miningRobot.SetActive(true);
        }

        UpdateUI();
    }

    public void UpgradeMining()
    {
        if (!miningStarted || miningLevel >= MaxMiningLevel)
        {
            return;
        }

        int cost = MiningUpgradeCost;

        if (ore < cost)
        {
            return;
        }

        AnalyticsManager analytics = AnalyticsManager.Instance;

        if (analytics != null)
        {
            analytics.FlushEarnings();
        }

        int previousLevel = miningLevel;

        ore -= cost;
        miningLevel++;

        if (miningShaftComponent != null) 
        {
            miningShaftComponent.ApplyLevel(miningLevel);
        }

        if (miningRobot != null)
        {
            MiningRobotHauler hauler = miningRobot.GetComponent<MiningRobotHauler>();
            if (hauler != null)
            {
                hauler.ApplyLevel(miningLevel);
                hauler.RefreshShaftPoint(); 
            }
        }

        if (miningShaftVisual != null)
        {
            miningShaftVisual.ApplyLevel(miningLevel);
        }

        if (analytics != null)
        {
            analytics.RecordEvent(
                eventName: "upgrade_purchased",
                upgradeId: "ore_production",
                currencyType: "ore",
                cost: cost,
                level: miningLevel,
                productionAfter: MiningProduction,
                sourceId: "robotic_mining",
                oldLevel: previousLevel,
                newLevel: miningLevel
            );
        }

        UpdateUI();
    }

    public void RecordBlockedMiningUpgrade()
    {
        if (!miningStarted || miningLevel >= MaxMiningLevel)
        {
            return;
        }

        int cost = MiningUpgradeCost;
        int missingOre = cost - ore;

        if (missingOre <= 0)
        {
            return;
        }

        miningUpgradeFeedbackUntil = Time.unscaledTime + 2f;

        if (miningUpgradeProgressText != null)
        {
            miningUpgradeProgressText.text =
                $"Need {missingOre} more Ore\nCost: {cost} Ore";
        }

        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.RecordEvent(
                eventName: "mining_upgrade_blocked",
                upgradeId: "ore_production",
                currencyType: "ore",
                cost: cost,
                level: miningLevel,
                reason: "insufficient_ore",
                balance: ore
            );
        }
    }

    public void UpgradeEnergy()
    {
        if (!workshopRepaired || energyLevel >= MaxEnergyLevel)
        {
            return;
        }

        int cost = EnergyUpgradeCost;

        if (ore < cost)
        {
            return;
        }

        AnalyticsManager analytics = AnalyticsManager.Instance;

        if (analytics != null)
        {
            analytics.FlushEarnings();
        }

        int previousLevel = energyLevel;

        ore -= cost;
        energyLevel++;

        if (energyGeneratorVisual != null)
        {
            energyGeneratorVisual.ApplyLevel(energyLevel);
        }

        if (analytics != null)
        {
            analytics.RecordEvent(
                eventName: "upgrade_purchased",
                upgradeId: "energy_production",
                currencyType: "ore",
                cost: cost,
                level: energyLevel,
                productionAfter: EnergyProduction,
                sourceId: "workshop_production",
                oldLevel: previousLevel,
                newLevel: energyLevel
            );
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (biomassText != null)
        {
            biomassText.text = $"Biomass: {biomass}";
        }

        if (oreText != null)
        {
            oreText.text = $"Ore: {ore}";
        }

        if (energyText != null)
        {
            energyText.text = $"Energy: {energy}";
        }

        if (airDomeQuestProgressText != null)
        {
            airDomeQuestProgressText.text = airDomeBuilt
                ? "Completed"
                : $"Biomass: {biomass} / {airDomeCost}";
        }

        // Keep this clickable to record failed dome attempts.
        if (airDomeGoButton != null)
        {
            airDomeGoButton.interactable = !airDomeBuilt;
        }

        if (workshopQuestProgressText != null)
        {
            if (workshopRepaired)
            {
                workshopQuestProgressText.text = "Completed";
            }
            else if (!airDomeBuilt)
            {
                workshopQuestProgressText.text =
                    "Locked — build the Air Dome first";
            }
            else
            {
                workshopQuestProgressText.text =
                    $"Ore: {ore} / {workshopOreCost}\n" +
                    $"Energy: {energy} / {workshopEnergyCost}";
            }
        }

        if (workshopGoButton != null)
        {
            workshopGoButton.interactable =
                airDomeBuilt &&
                !workshopRepaired &&
                ore >= workshopOreCost &&
                energy >= workshopEnergyCost;
        }

        if (miningQuestProgressText != null)
        {
            if (miningStarted)
            {
                miningQuestProgressText.text = "Completed";
            }
            else if (!workshopRepaired)
            {
                miningQuestProgressText.text =
                    "Repair the workshop first";
            }
            else
            {
                miningQuestProgressText.text =
                    $"Ore: {ore} / {miningOreCost}\n" +
                    $"Energy: {energy} / {miningEnergyCost}";
            }
        }

        if (miningGoButton != null)
        {
            miningGoButton.interactable =
                workshopRepaired &&
                !miningStarted &&
                ore >= miningOreCost &&
                energy >= miningEnergyCost;
        }

        if (miningUpgradeProgressText != null &&
            Time.unscaledTime >= miningUpgradeFeedbackUntil)
        {
            if (!miningStarted)
            {
                miningUpgradeProgressText.text =
                    "Start robotic mining first";
            }
            else if (miningLevel >= MaxMiningLevel)
            {
                miningUpgradeProgressText.text =
                    $"Level {miningLevel} | {MiningProduction} Ore/s\n" +
                    "Max level";
            }
            else
            {
                miningUpgradeProgressText.text =
                    $"Level {miningLevel} | {MiningProduction} → " +
                    $"{MiningProduction + 1} Ore/s\n" +
                    $"Cost: {MiningUpgradeCost} Ore";
            }
        }

        if (miningUpgradeGoButton != null)
        {
            miningUpgradeGoButton.interactable =
                miningStarted &&
                miningLevel < MaxMiningLevel &&
                ore >= MiningUpgradeCost;
        }

        UpdateUpgradeButton();
        UpdateBiomassCollectorButton();
        UpdateCollectorUpgradeButton();
        UpdateEnergyUpgradeUI();
        UpdateQuestGuidance();
    }

    private void UpdateUpgradeButton()
    {
        if (biomassUpgradeButton != null)
        {
            biomassUpgradeButton.interactable =
                !biomassUpgradePurchased &&
                biomass >= BiomassUpgradeCost;
        }

        if (biomassUpgradeButtonText != null)
        {
            biomassUpgradeButtonText.text = biomassUpgradePurchased
                ? "Purchased | 2 Biomass/collect"
                : "1 → 2 Biomass/collect\nCost: 5 Biomass";
        }
    }

    private void UpdateBiomassCollectorButton()
    {
        if (biomassCollectorButton != null)
        {
            biomassCollectorButton.interactable =
                !biomassCollectorBuilt &&
                biomass >= BiomassCollectorCost;
        }

        if (biomassCollectorButtonText != null)
        {
            biomassCollectorButtonText.text = biomassCollectorBuilt
                ? "Collector Purchased"
                : $"Biomass: {biomass} / {BiomassCollectorCost}";
        }
    }

    private void UpdateCollectorUpgradeButton()
    {
        if (collectorUpgradeButton != null)
        {
            collectorUpgradeButton.interactable =
                biomassCollectorBuilt &&
                collectorLevel < MaxCollectorLevel &&
                biomass >= CollectorUpgradeCost;
        }
    }

    private void UpdateEnergyUpgradeUI()
    {
        if (energyUpgradeButton != null)
        {
            energyUpgradeButton.interactable =
                workshopRepaired &&
                energyLevel < MaxEnergyLevel &&
                ore >= EnergyUpgradeCost;
        }
    }

    public void SelectAirDomeQuest()
    {
        selectedQuest = GuidedQuest.AirDome;
        UpdateQuestGuidance();
    }

    public void SelectWorkshopQuest()
    {
        selectedQuest = GuidedQuest.Workshop;
        UpdateQuestGuidance();
    }

    public void SelectMiningQuest()
    {
        selectedQuest = GuidedQuest.Mining;
        UpdateQuestGuidance();
    }

    public void SelectMiningUpgradeQuest()
    {
        selectedQuest = GuidedQuest.MiningUpgrade;
        UpdateQuestGuidance();
    }

    public void ClearQuestGuidance()
    {
        selectedQuest = GuidedQuest.None;

        if (questMarker != null)
        {
            questMarker.Hide();
        }
    }

    private void UpdateQuestGuidance()
    {
        if (questMarker == null)
        {
            return;
        }

        switch (selectedQuest)
        {
            case GuidedQuest.AirDome:
                if (!airDomeBuilt && biomass < airDomeCost)
                {
                    ShowParasiteGuidance();
                }
                else
                {
                    questMarker.Hide();
                }
                break;

            case GuidedQuest.Workshop:
                if (airDomeBuilt && !workshopRepaired)
                {
                    ShowResourceGuidance(
                        workshopOreCost,
                        workshopEnergyCost
                    );
                }
                else
                {
                    questMarker.Hide();
                }
                break;

            case GuidedQuest.Mining:
                if (workshopRepaired && !miningStarted)
                {
                    ShowResourceGuidance(
                        miningOreCost,
                        miningEnergyCost
                    );
                }
                else
                {
                    questMarker.Hide();
                }
                break;

            case GuidedQuest.MiningUpgrade:
                if (miningStarted &&
                    miningLevel < MaxMiningLevel &&
                    ore < MiningUpgradeCost)
                {
                    questMarker.Show(oreGuidanceTarget);
                }
                else
                {
                    questMarker.Hide();
                }
                break;

            default:
                questMarker.Hide();
                break;
        }
    }

    private void ShowResourceGuidance(
        int requiredOre,
        int requiredEnergy)
    {
        if (ore < requiredOre)
        {
            questMarker.Show(oreGuidanceTarget);
        }
        else if (energy < requiredEnergy)
        {
            questMarker.Show(energyGuidanceTarget);
        }
        else
        {
            questMarker.Hide();
        }
    }

    private void ShowParasiteGuidance()
    {
        Camera camera = Camera.main;

        if (camera == null)
        {
            questMarker.Hide();
            return;
        }

        ParasiteClickable[] parasites =
            FindObjectsByType<ParasiteClickable>(
                FindObjectsSortMode.None
            );

        ParasiteClickable nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (ParasiteClickable parasite in parasites)
        {
            if (!parasite.IsAvailable)
            {
                continue;
            }

            Vector3 position = parasite.transform.position;
            Vector3 viewport = camera.WorldToViewportPoint(position);

            if (viewport.z <= 0f ||
                viewport.x < 0.05f || viewport.x > 0.95f ||
                viewport.y < 0.05f || viewport.y > 0.95f)
            {
                continue;
            }

            float distance =
                (position - camera.transform.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = parasite;
            }
        }

        if (nearest != null)
        {
            questMarker.Show(nearest.transform);
        }
        else
        {
            questMarker.Hide();
        }
    }

    private void RecordMilestone(string milestoneId)
    {
        if (AnalyticsManager.Instance != null)
        {
            AnalyticsManager.Instance.RecordEvent(
                eventName: "milestone_completed",
                milestoneId: milestoneId
            );
        }
    }

    public void SaveGame()
    {
        PlayerPrefs.SetInt(SaveExistsKey, 1);
        PlayerPrefs.SetInt(BiomassKey, biomass);
        PlayerPrefs.SetInt(OreKey, ore);
        PlayerPrefs.SetInt(EnergyKey, energy);
        PlayerPrefs.SetInt(
            UpgradeKey,
            biomassUpgradePurchased ? 1 : 0
        );
        PlayerPrefs.SetInt(
            CollectorKey,
            biomassCollectorBuilt ? 1 : 0
        );
        PlayerPrefs.SetInt(
            AirDomeBuiltKey,
            airDomeBuilt ? 1 : 0
        );
        PlayerPrefs.SetInt(
            WorkshopRepairedKey,
            workshopRepaired ? 1 : 0
        );
        PlayerPrefs.SetFloat(
            EnergyProductionTimerKey,
            energyProductionTimer
        );
        PlayerPrefs.SetInt(
            MiningStartedKey,
            miningStarted ? 1 : 0
        );
        PlayerPrefs.SetFloat(
            OreProductionTimerKey,
            oreProductionTimer
        );
        PlayerPrefs.SetInt(MiningLevelKey, miningLevel);
        PlayerPrefs.SetInt(CollectorLevelKey, collectorLevel);
        PlayerPrefs.SetInt(EnergyLevelKey, energyLevel);
        PlayerPrefs.Save();

        Debug.Log("Game saved.", this);
    }

    public void LoadGame()
    {
        if (PlayerPrefs.GetInt(SaveExistsKey, 0) == 0)
        {
            return;
        }

        biomass = PlayerPrefs.GetInt(BiomassKey, 0);
        ore = PlayerPrefs.GetInt(OreKey, 0);
        energy = PlayerPrefs.GetInt(EnergyKey, 0);

        biomassUpgradePurchased =
            PlayerPrefs.GetInt(UpgradeKey, 0) == 1;

        biomassPerClick = biomassUpgradePurchased ? 2 : 1;

        biomassCollectorBuilt =
            PlayerPrefs.GetInt(CollectorKey, 0) == 1;

        collectorLevel = Mathf.Clamp(
            PlayerPrefs.GetInt(CollectorLevelKey, 1),
            1,
            MaxCollectorLevel
        );

        energyLevel = Mathf.Clamp(
            PlayerPrefs.GetInt(EnergyLevelKey, 1),
            1,
            MaxEnergyLevel
        );

        miningLevel = Mathf.Clamp(
            PlayerPrefs.GetInt(MiningLevelKey, 1),
            1,
            MaxMiningLevel
        );

        airDomeBuilt =
            PlayerPrefs.GetInt(AirDomeBuiltKey, 0) == 1;

        workshopRepaired =
            PlayerPrefs.GetInt(WorkshopRepairedKey, 0) == 1;

        miningStarted =
            PlayerPrefs.GetInt(MiningStartedKey, 0) == 1;

        energyProductionTimer =
            PlayerPrefs.GetFloat(EnergyProductionTimerKey, 0f);

        oreProductionTimer =
            PlayerPrefs.GetFloat(OreProductionTimerKey, 0f);

        if (airDome != null)
        {
            airDome.SetActive(airDomeBuilt);
        }

        if (miningRobot != null)
        {
            miningRobot.SetActive(miningStarted);
        }

        if (biomassCollectorInstance != null)
        {
            biomassCollectorInstance.SetActive(false);
            Destroy(biomassCollectorInstance);
            biomassCollectorInstance = null;
        }

        if (biomassCollectorBuilt)
        {
            SpawnBiomassCollector();
        }

        UpdateUI();

        Debug.Log("Game loaded.", this);

        if (energyGeneratorVisual != null)
        {
            energyGeneratorVisual.ApplyLevel(energyLevel);
        }

        if (miningShaftVisual != null)
        {
            miningShaftVisual.ApplyLevel(miningLevel);
        }

        if (miningShaft != null)
        {
            miningShaft.SetActive(miningStarted);
            if (miningShaftComponent != null)
                miningShaftComponent.ApplyLevel(miningLevel);
        }

        if (miningRobot != null)
        {
            miningRobot.SetActive(miningStarted);

            if (miningStarted)
            {
                MiningRobotHauler hauler = miningRobot.GetComponent<MiningRobotHauler>();
                if (hauler != null)
                {
                    hauler.ApplyLevel(miningLevel);
                    hauler.RefreshShaftPoint();
                }
            }
        }

    }



#if UNITY_EDITOR
    [ContextMenu("Debug/Reset gameplay progress")]
    private void ResetGameplayProgress()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning(
                "Stop Play Mode before resetting gameplay progress.",
                this
            );
            return;
        }

        string[] keys =
        {
            SaveExistsKey,
            BiomassKey,
            OreKey,
            EnergyKey,
            UpgradeKey,
            CollectorKey,
            BiomassTimerKey,
            AirDomeBuiltKey,
            WorkshopRepairedKey,
            EnergyProductionTimerKey,
            MiningStartedKey,
            OreProductionTimerKey,
            MiningLevelKey,
            CollectorLevelKey,
            EnergyLevelKey
        };

        foreach (string key in keys)
        {
            PlayerPrefs.DeleteKey(key);
        }

        PlayerPrefs.Save();

        Debug.Log(
            "Gameplay progress reset. Player ID, experiment group " +
            "and analytics logs preserved. Start Play Mode.",
            this
        );
    }
#endif
}