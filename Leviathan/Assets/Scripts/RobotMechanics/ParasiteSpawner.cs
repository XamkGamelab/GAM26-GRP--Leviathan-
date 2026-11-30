using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParasiteSpawner : MonoBehaviour
{
    public static ParasiteSpawner Instance;

    [SerializeField] private GameObject parasitePrefab;
    [SerializeField] private float spawnRadius = 20f;
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int maxParasites = 30;

    private List<GameObject> parasites = new();
    private HashSet<GameObject> reserved = new();

    private void Awake()
    {
        Instance = this;
    }

    private IEnumerator Start()
    {
        while (true)
        {
            parasites.RemoveAll(p => p == null);
            reserved.RemoveWhere(p => p == null);

            if (parasites.Count < maxParasites)
            {
                Vector2 random = Random.insideUnitCircle
                    * spawnRadius;

                Vector3 position = transform.position
                    + new Vector3(random.x, 0, random.y);

                GameObject parasite = Instantiate(
                    parasitePrefab,
                    position,
                    Quaternion.identity
                );

                parasites.Add(parasite);
            }

            yield return new WaitForSeconds(spawnInterval);
        }
    }

    public GameObject GetTarget(Vector3 position)
    {
        GameObject nearest = null;
        float minDistance = float.MaxValue;

        foreach (GameObject parasite in parasites)
        {
            if (parasite == null || reserved.Contains(parasite))
                continue;

            float distance = (parasite.transform.position
                - position).sqrMagnitude;

            if (distance < minDistance)
            {
                minDistance = distance;
                nearest = parasite;
            }
        }

        if (nearest != null)
            reserved.Add(nearest);

        return nearest;
    }

    public void ReleaseTarget(GameObject target)
    {
        reserved.Remove(target);
    }

    public void KillTarget(GameObject target)
    {
        parasites.Remove(target);
        reserved.Remove(target);

        Destroy(target);
    }
}