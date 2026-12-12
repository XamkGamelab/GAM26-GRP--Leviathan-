using System.Collections;
using UnityEngine;


public class MiningRobotHauler : MonoBehaviour
{
    [Header("Route")]
    [SerializeField] private Transform basePoint;

    [Tooltip("Mines")]
    [SerializeField] private Transform shaftRoot;

    [Tooltip("MineStopPoint")]
    [SerializeField] private string shaftStopPointName = "RobotStopPoint";

    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 5f;
    [SerializeField, Min(0.1f)] private float arriveDistance = 0.2f;
    [SerializeField, Min(0f)] private float turnSpeed = 8f;

    [Header("Work")]
    [SerializeField, Min(0f)] private float miningTime = 3f;
    [SerializeField, Min(0f)] private float unloadTime = 1.5f;

    [Header("Cargo")]
    
    [SerializeField] private string cargoVisualName = "CargoVisual";

    [Header("Flight")]
    [SerializeField, Min(0f)] private float flightHeight = 0f;

    [Header("Robot Visual Levels")]
   
    [SerializeField] private GameObject[] robotLevelModels;


    [SerializeField] private int[] robotLevelUnlockLevels;

    private Coroutine workRoutine;
    private int currentLevel = 1;
    private Transform cachedShaftPoint;


    private GameObject activeCargoVisual;

    private void Awake()
    {
        ApplyLevel(currentLevel);
        RefreshShaftPoint();
        SetCargoVisible(false);
    }

    private void OnEnable()
    {
        workRoutine = StartCoroutine(Work());
    }

    private void OnDisable()
    {
        if (workRoutine != null)
        {
            StopCoroutine(workRoutine);
            workRoutine = null;
        }
    }



    public void ConfigureRoute(Transform newBasePoint, Transform newShaftRoot)
    {
        if (newBasePoint != null) basePoint = newBasePoint;
        if (newShaftRoot != null) shaftRoot = newShaftRoot;
        RefreshShaftPoint();
    }

    public void RefreshShaftPoint()
    {
        cachedShaftPoint = FindActiveStopPoint();
    }


    public void ApplyLevel(int level)
    {
        currentLevel = Mathf.Max(1, level);

        if (robotLevelModels == null || robotLevelModels.Length == 0)
            return;


        foreach (GameObject model in robotLevelModels)
            if (model != null) model.SetActive(false);


        int chosenIndex = -1;

        for (int i = 0; i < robotLevelModels.Length; i++)
        {
            int unlock = (robotLevelUnlockLevels != null &&
                          i < robotLevelUnlockLevels.Length)
                ? robotLevelUnlockLevels[i]
                : (i + 1);

            if (currentLevel >= unlock)
                chosenIndex = i;
        }

        if (chosenIndex < 0 || robotLevelModels[chosenIndex] == null)
            return;


        GameObject activeModel = robotLevelModels[chosenIndex];
        activeModel.SetActive(true);


        activeCargoVisual = FindChildByName(activeModel.transform, cargoVisualName);

        if (activeCargoVisual != null)
            activeCargoVisual.SetActive(false); 
    }



    private IEnumerator Work()
    {
        while (true)
        {
            RefreshShaftPoint();

            if (cachedShaftPoint == null)
            {
                yield return new WaitForSeconds(0.5f);
                continue;
            }

    
            SetCargoVisible(false);
            yield return MoveTo(cachedShaftPoint.position);

      
            yield return new WaitForSeconds(miningTime);

    
            SetCargoVisible(true);
            yield return MoveTo(basePoint.position);

      
            yield return new WaitForSeconds(unloadTime);
        }
    }

    private IEnumerator MoveTo(Vector3 destination)
    {
        Vector3 target = destination + Vector3.up * flightHeight;

        while (Vector3.Distance(transform.position, target) > arriveDistance)
        {
            Vector3 direction = target - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, look,
                    1f - Mathf.Exp(-turnSpeed * Time.deltaTime)
                );
            }

            transform.position = Vector3.MoveTowards(
                transform.position, target,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }

        transform.position = target;
    }


    private void SetCargoVisible(bool visible)
    {
        if (activeCargoVisual != null)
        {
            activeCargoVisual.SetActive(visible);
        }
    }

   
    private Transform FindActiveStopPoint()
    {
        if (shaftRoot == null)
        {
            Debug.LogError("[MiningRobot] shaftRoot = NULL", this);
            return null;
        }

        Transform[] all = shaftRoot.GetComponentsInChildren<Transform>(true);

        Debug.Log($"[MiningRobot]  '{shaftStopPointName}'  {all.Length} {shaftRoot.name}", this);

        foreach (Transform t in all)
        {
            if (t == shaftRoot) continue;
            if (t.name != shaftStopPointName) continue;

            Debug.Log($"[MiningRobot]  '{t.name}', parent: {t.parent.name}, activeInHierarchy: {t.gameObject.activeInHierarchy}, activeSelf: {t.gameObject.activeSelf}", this);

            if (!t.gameObject.activeInHierarchy) continue;

            Debug.Log($"[MiningRobot] {t.parent.name}", this);
            return t;
        }

        Debug.LogWarning("[MiningRobot] fallback = shaftRoot", this);
        return shaftRoot;
    }

 
    private GameObject FindChildByName(Transform parent, string name)
    {
        if (parent == null) return null;

        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child == parent) continue;
            if (child.name == name) return child.gameObject;
        }

        return null;
    }
}