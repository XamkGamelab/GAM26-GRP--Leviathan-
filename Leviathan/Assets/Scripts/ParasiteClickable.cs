using System.Collections;
using UnityEngine;

public class ParasiteClickable : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private Transform spawnCenter;
    [SerializeField, Min(0f)] private float spawnRadius = 8f;
    [SerializeField] private float surfaceHeight = 0.4f;
    [SerializeField, Min(0f)] private float respawnDelay = 3f;
    [SerializeField] private Renderer spawnSurface;

    [Header("Spawn Obstacles")]
    [SerializeField] private Collider[] spawnObstacles;
    [SerializeField, Min(0f)] private float obstaclePadding = 0.5f;
    [SerializeField, Min(1)] private int spawnAttempts = 50;

    private Renderer parasiteRenderer;
    private Collider parasiteCollider;
    private bool isAvailable;

    public bool IsAvailable => isAvailable;

    private void Awake()
    {
        parasiteRenderer = GetComponent<Renderer>();
        parasiteCollider = GetComponent<Collider>();

        SetAvailable(false);
    }

    private void Start()
    {
        if (spawnCenter == null)
        {
            Debug.LogError(
                "Assign Spawn Center on ParasiteClickable.",
                this
            );
            return;
        }

        if (parasiteRenderer == null || parasiteCollider == null)
        {
            Debug.LogError(
                "Parasite requires a Renderer and Collider.",
                this
            );
            return;
        }

        StartCoroutine(SpawnWhenFree(0f));
    }

    private void OnMouseDown()
    {
        if (Time.timeScale <= 0f)
        {
            return;
        }

        TryCollect();
    }

    public bool TryCollect(bool automatic = false)
    {
        if (!isAvailable ||
            resourceManager == null ||
            Time.timeScale <= 0f)
        {
            return false;
        }

        SetAvailable(false);

        resourceManager.CollectBiomass(automatic);

        StartCoroutine(
            SpawnWhenFree(Mathf.Max(0f, respawnDelay))
        );

        return true;
    }

    private IEnumerator SpawnWhenFree(float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        // If no free position is found, stay hidden and retry.
        while (!TryMoveToRandomPosition())
        {
            yield return new WaitForSeconds(0.5f);
        }

        SetAvailable(true);
    }

    private void SetAvailable(bool available)
    {
        isAvailable = available;

        if (parasiteRenderer != null)
        {
            parasiteRenderer.enabled = available;
        }

        if (parasiteCollider != null)
        {
            parasiteCollider.enabled = available;
        }
    }

    private bool TryMoveToRandomPosition()
    {
        if (spawnCenter == null)
        {
            return false;
        }

        float height = spawnSurface != null
            ? spawnSurface.bounds.max.y + surfaceHeight
            : spawnCenter.position.y + surfaceHeight;

        int attempts = Mathf.Max(1, spawnAttempts);

        for (int i = 0; i < attempts; i++)
        {
            Vector2 offset =
                Random.insideUnitCircle *
                Mathf.Max(0f, spawnRadius);

            Vector3 candidate = new Vector3(
                spawnCenter.position.x + offset.x,
                height,
                spawnCenter.position.z + offset.y
            );

            if (IsBlocked(candidate))
            {
                continue;
            }

            transform.position = candidate;
            return true;
        }

        return false;
    }

    private bool IsBlocked(Vector3 position)
    {
        if (spawnObstacles == null)
        {
            return false;
        }

        float padding = Mathf.Max(0f, obstaclePadding);

        foreach (Collider obstacle in spawnObstacles)
        {
            if (obstacle == null ||
                obstacle == parasiteCollider ||
                !obstacle.enabled ||
                !obstacle.gameObject.activeInHierarchy)
            {
                continue;
            }

            Bounds bounds = obstacle.bounds;

            // Check the obstacle footprint from above.
            // Height is intentionally ignored.
            bool insideX =
                position.x >= bounds.min.x - padding &&
                position.x <= bounds.max.x + padding;

            bool insideZ =
                position.z >= bounds.min.z - padding &&
                position.z <= bounds.max.z + padding;

            if (insideX && insideZ)
            {
                return true;
            }
        }

        return false;
    }
}