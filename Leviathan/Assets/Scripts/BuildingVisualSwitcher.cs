using UnityEngine;

public class BuildingVisualSwitcher : MonoBehaviour
{
    [System.Serializable]
    public class VisualStage
    {
        [Min(1)] public int unlockLevel = 2;
        public GameObject[] parts;

      
        public bool hidePreviousStage = false;
    }

    [SerializeField] private VisualStage[] stages;

    private int currentLevel = 1;

    private void Awake()
    {
        ApplyLevel(currentLevel);
    }

    public void ApplyLevel(int level)
    {
        currentLevel = Mathf.Max(1, level);

        if (stages == null) return;


        foreach (var stage in stages)
        {
            if (stage?.parts == null) continue;
            foreach (var part in stage.parts)
                if (part != null) part.SetActive(false);
        }

        int highestActiveIndex = -1;

        for (int i = 0; i < stages.Length; i++)
        {
            var stage = stages[i];
            if (stage?.parts == null) continue;

            if (currentLevel >= stage.unlockLevel)
            {
                foreach (var part in stage.parts)
                    if (part != null) part.SetActive(true);

                highestActiveIndex = i;
            }
        }

        if (highestActiveIndex >= 0 && stages[highestActiveIndex].hidePreviousStage)
        {
            for (int i = 0; i < highestActiveIndex; i++)
            {
                var stage = stages[i];
                if (stage?.parts == null) continue;
                foreach (var part in stage.parts)
                    if (part != null) part.SetActive(false);
            }
        }
    }

    public int CurrentLevel => currentLevel;
}