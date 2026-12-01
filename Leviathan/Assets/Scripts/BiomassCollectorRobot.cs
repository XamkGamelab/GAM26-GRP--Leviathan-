using System.Collections;
using UnityEngine;

public class BiomassCollectorRobot : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 6f;
    [SerializeField, Min(0.05f)] private float collectionDistance = 0.8f;
    [SerializeField, Min(0.05f)] private float targetSearchInterval = 0.3f;
    [SerializeField, Min(0f)] private float flightHeight = 3f;

    [Header("Work cycle")]
    [SerializeField, Min(1)] private int killCapacity = 5;
    [SerializeField, Min(0f)] private float attackTime = 1f;
    [SerializeField, Min(0f)] private float rechargeTime = 3f;

    [Header("Upgrade visuals")]
    [SerializeField] private GameObject[] level2Parts;
    [SerializeField] private GameObject[] level3Parts;

    private ParasiteClickable target;
    private Vector3 basePosition;
    private Coroutine workRoutine;
    private int currentLevel = 1;

    private void Awake()
    {
        basePosition = transform.position;
        ApplyLevel(currentLevel);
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

        target = null;
    }

    public void ApplyLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 1, 3);

        SetPartsActive(level2Parts, currentLevel >= 2);
        SetPartsActive(level3Parts, currentLevel >= 3);

        killCapacity = 5 + (currentLevel - 1) * 5;
    }

    private void SetPartsActive(GameObject[] parts, bool active)
    {
        if (parts == null)
        {
            return;
        }

        foreach (GameObject part in parts)
        {
            if (part != null)
            {
                part.SetActive(active);
            }
        }
    }

    private IEnumerator Work()
    {
        while (true)
        {
            int collected = 0;

            while (collected < killCapacity)
            {
                target = FindNearestParasite();

                if (target == null)
                {
                    yield return new WaitForSeconds(
                        Mathf.Max(0.05f, targetSearchInterval)
                    );
                    continue;
                }

                while (target != null && target.IsAvailable)
                {
                    Vector3 destination =
                        target.transform.position +
                        Vector3.up * flightHeight;

                    if (Vector3.Distance(
                        transform.position,
                        destination
                    ) <= collectionDistance)
                    {
                        break;
                    }

                    MoveTowards(destination);
                    yield return null;
                }

                if (target == null || !target.IsAvailable)
                {
                    target = null;
                    continue;
                }

                Vector3 attackPosition = target.transform.position;

                yield return new WaitForSeconds(
                    Mathf.Max(0f, attackTime)
                );

                // The player may have collected the target
                // and caused it to respawn elsewhere.
                if (target != null &&
                    target.IsAvailable &&
                    (target.transform.position - attackPosition)
                        .sqrMagnitude < 0.0001f)
                {
                    Vector3 destination =
                        target.transform.position +
                        Vector3.up * flightHeight;

                    if (Vector3.Distance(
                        transform.position,
                        destination
                    ) <= collectionDistance &&
                        target.TryCollect(true))
                    {
                        collected++;
                    }
                }

                target = null;
            }

            while (Vector3.Distance(
                transform.position,
                basePosition
            ) > 0.05f)
            {
                MoveTowards(basePosition);
                yield return null;
            }

            transform.position = basePosition;

            yield return new WaitForSeconds(
                Mathf.Max(0f, rechargeTime)
            );
        }
    }

    private void MoveTowards(Vector3 destination)
    {
        Vector3 direction = destination - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.forward = direction.normalized;
        }

        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            Mathf.Max(0.1f, moveSpeed) * Time.deltaTime
        );
    }

    private ParasiteClickable FindNearestParasite()
    {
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

            float distance = (
                parasite.transform.position - transform.position
            ).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = parasite;
            }
        }

        return nearest;
    }
}