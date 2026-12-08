using System.Collections;
using UnityEngine;

public class ParasiteClickable : MonoBehaviour
{
    [SerializeField] private ResourceManager resourceManager;
    [SerializeField] private Transform spawnCenter;
    [SerializeField] private float spawnRadius = 8f;
    [SerializeField] private float surfaceHeight = 0.4f;
    [SerializeField] private float respawnDelay = 3f;
    [SerializeField] private Renderer spawnSurface;

    private Renderer parasiteRenderer;
    private Collider parasiteCollider;
    private bool isAvailable = true;

    public bool IsAvailable => isAvailable;

    private void Awake()
    {
        parasiteRenderer = GetComponent<Renderer>();
        parasiteCollider = GetComponent<Collider>();
    }

    private void Start()
    {
        MoveToRandomPosition();
    }

    private void OnMouseDown()
    {
        TryCollect();
    }

    public bool TryCollect(bool automatic = false)
    {
        if (!isAvailable || resourceManager == null)
        {
            return false;
        }

        isAvailable = false;
        resourceManager.CollectBiomass(automatic);
        StartCoroutine(HideAndRespawn());
        return true;
    }

    private IEnumerator HideAndRespawn()
    {
        parasiteRenderer.enabled = false;
        parasiteCollider.enabled = false;

        yield return new WaitForSeconds(respawnDelay);

        MoveToRandomPosition();

        parasiteRenderer.enabled = true;
        parasiteCollider.enabled = true;
        isAvailable = true;
    }

    private void MoveToRandomPosition()
    {
        if (spawnCenter == null)
        {
            Debug.LogWarning(
                "Assign the dome center as Spawn Center.",
                this
            );
            return;
        }

        Vector2 offset =
            Random.insideUnitCircle * Mathf.Max(0f, spawnRadius);

        float height = spawnSurface != null
            ? spawnSurface.bounds.max.y + surfaceHeight
            : spawnCenter.position.y + surfaceHeight;

        transform.position = new Vector3(
            spawnCenter.position.x + offset.x,
            height,
            spawnCenter.position.z + offset.y
        );
    }
}