using System.Collections;
using UnityEngine;

public class HunterRobot : MonoBehaviour
{
    [SerializeField] private Transform basePoint;

    [SerializeField] private float speed = 6f;
    [SerializeField] private float flightHeight = 3f;
    [SerializeField] private int killCapacity = 5;
    [SerializeField] private float attackTime = 1f;
    [SerializeField] private float rechargeTime = 3f;

    private GameObject target;

    private IEnumerator Start()
    {
        while (true)
        {
            int kills = 0;

            while (kills < killCapacity)
            {
                
                target = ParasiteSpawner.Instance.GetTarget(
                    transform.position
                );

                if (target == null)
                {
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                // Летим к паразиту
                yield return ChaseTarget();

                if (target == null)
                    continue;

                // Атакуем
                yield return new WaitForSeconds(attackTime);

                if (target == null)
                    continue;

                ParasiteSpawner.Instance.KillTarget(target);

                target = null;
                kills++;
            }

            
            yield return MoveTo(basePoint.position);

            
            ResourceManager.Instance.Add("Biomass", kills);

            
            yield return new WaitForSeconds(rechargeTime);
        }
    }

    private IEnumerator ChaseTarget()
    {
        while (target != null)
        {
            Vector3 destination = target.transform.position
                + Vector3.up * flightHeight;

            Vector3 direction = destination - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f)
                transform.forward = direction.normalized;

            transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                speed * Time.deltaTime
            );

            if (Vector3.Distance(transform.position, destination) < 0.05f)
                yield break;

            yield return null;
        }
    }

    private IEnumerator MoveTo(Vector3 destination)
    {
        while (Vector3.Distance(transform.position, destination) > 0.05f)
        {
            Vector3 direction = destination - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f)
                transform.forward = direction.normalized;

            transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                speed * Time.deltaTime
            );

            yield return null;
        }
    }

    private void OnDestroy()
    {
        if (ParasiteSpawner.Instance != null)
            ParasiteSpawner.Instance.ReleaseTarget(target);
    }
}