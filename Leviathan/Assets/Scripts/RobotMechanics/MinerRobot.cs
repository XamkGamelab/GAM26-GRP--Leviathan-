using System.Collections;
using System.Resources;
using UnityEngine;

public class MinerRobot : MonoBehaviour
{
    [SerializeField] private Transform basePoint;
    [SerializeField] private MiningStation mine;
    [SerializeField] private GameObject visual;

    [SerializeField] private float speed = 3f;
    [SerializeField] private float energy = 100f;
    [SerializeField] private float energyCost = 5f;
    [SerializeField] private float miningRate = 2f;
    [SerializeField] private float rechargeTime = 5f;

    private IEnumerator Start()
    {
        while (true)
        {
            
            yield return MoveTo(mine.transform.position);

          
            visual.SetActive(false);

           
            float miningTime = energy / energyCost;

            yield return new WaitForSeconds(miningTime);

            float resources = miningTime * miningRate;

   
            visual.SetActive(true);

           
            yield return MoveTo(basePoint.position);

          
            ResourceManager.Instance.Add(
                mine.resourceType, resources);

           
            yield return new WaitForSeconds(rechargeTime);
        }
    }

    private IEnumerator MoveTo(Vector3 destination)
    {
        destination.y = transform.position.y;

        while (Vector3.Distance(transform.position, destination) > 0.05f)
        {
            transform.LookAt(destination);

            transform.Translate(
                Vector3.forward * Mathf.Min(
                    speed * Time.deltaTime,
                    Vector3.Distance(transform.position, destination)
                ),
                Space.Self
            );

            yield return null;
        }
    }
}