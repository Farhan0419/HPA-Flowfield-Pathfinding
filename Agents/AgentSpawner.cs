using System.Collections.Generic;
using UnityEngine;

public class AgentSpawner : MonoBehaviour
{
    [SerializeField] private GameObject agentPrefab;
    private GameObject target;

    private List<Transform> spawnPoint = new List<Transform> { };
    private List<AgentBase> agents = new List<AgentBase> { };

    private void Start()
    {
        foreach (Transform obj in transform)
        {
            spawnPoint.Add(obj);
        }
    }

    public void SpawnAgents(int spawnAmount, GameObject inTarget)
    {
        target = inTarget;

        for (int i = 0; i < spawnAmount; i++)
        {
            GameObject agent = Instantiate(agentPrefab, spawnPoint[Random.Range(0, spawnPoint.Count)].position, Quaternion.identity);
            AgentBase agentBase = agent.GetComponent<AgentBase>();

            if (agentBase != null)
            {
                agents.Add(agentBase);
                agentBase.ActivateAgent(target);
            }
            else
            {
                Destroy(agent);
            }
        }
    }

    public void KillAllAgents()
    {
        foreach (AgentBase agent in agents)
        {
            agent.Kill();
        }
    }
}
