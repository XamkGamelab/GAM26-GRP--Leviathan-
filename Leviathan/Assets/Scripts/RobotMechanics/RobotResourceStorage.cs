using System.Collections.Generic;
using UnityEngine;

public class RobotResourceStorage : MonoBehaviour
{
    public static RobotResourceStorage Instance;

    private Dictionary<string, double> resources = new();

    private void Awake()
    {
        Instance = this;
    }

    public void Add(string type, double amount)
    {
        resources[type] = Get(type) + amount;
    }

    public double Get(string type)
    {
        return resources.TryGetValue(type, out double amount)
            ? amount
            : 0;
    }
}