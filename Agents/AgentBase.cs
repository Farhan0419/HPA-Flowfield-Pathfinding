using UnityEngine;

public class AgentBase : MonoBehaviour
{
    protected GameObject target;

    [Header("Movement")]
    [SerializeField] protected float movementSpeed = 5f;

    protected float pathfindingTimer = 0.0f;
    protected float pathfindingInterval = 0.2f;
    protected virtual void Start()
    {
        pathfindingTimer = 0.0f;
    }

    public virtual void ActivateAgent(GameObject inTarget)
    {
        target = inTarget;
    }

    protected virtual void Update()
    {
    }

    public void Kill()
    {
        Destroy(gameObject);
    }
}