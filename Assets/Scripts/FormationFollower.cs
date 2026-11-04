using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public class FormationFollower : MonoBehaviour
{
    [Header("Formacion")]
    [SerializeField] private NavMeshAgent leader;
    [SerializeField] private Vector3 localOffset = new Vector3(-1.2f, 0f, -1.8f);

    [Header("Seguimiento")]
    [SerializeField, Min(0.5f)] private float maxSpeed = 3.5f;
    [SerializeField, Min(0f)] private float catchUpGain = 2f;
    [SerializeField, Min(0.05f)] private float repathInterval = 0.15f;
    [SerializeField, Min(0.1f)] private float sampleRadius = 2f;

    private NavMeshAgent agent;
    private Animator animator;
    private FollowerReaction reaction;
    private NavMeshPath calculatedPath;
    private float nextPathUpdate;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        reaction = GetComponent<FollowerReaction>();
        calculatedPath = new NavMeshPath();
    }

    private void Update()
    {
        // On scared, stop without recovering the formation.
        if (reaction.IsAlert)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.updateRotation = false;

            animator.SetFloat(SpeedHash, 0f);

            // Look at same direction as leader
            Vector3 direction = leader.transform.forward;
            direction.y = 0f;
            
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(direction),
                agent.angularSpeed * Time.deltaTime);
        
            return;
        }

        // Recover regular following
        agent.isStopped = false;
        agent.updateRotation = true;

        // Recalculate path (on intervals, preventing each frame)
        if (Time.time >= nextPathUpdate)
        {
            nextPathUpdate = Time.time + repathInterval;
            RefreshPath();
        }


        // Increase speed when the follower is lagging behind
        if (agent.hasPath && !agent.pathPending)
        {
            float distanceToRecover = Mathf.Max(0f, agent.remainingDistance - agent.stoppingDistance);
            float requestedSpeed = leader.velocity.magnitude + distanceToRecover * catchUpGain;
            agent.speed = Mathf.Clamp(requestedSpeed, 0.5f, maxSpeed);
        }

        UpdateAnimation();
    }

    private void RefreshPath()
    {
        // Convertir la plaza de la formacion a coordenadas del mundo.
        Vector3 idealPosition = leader.transform.TransformPoint(localOffset);

        NavMeshQueryFilter filter = new NavMeshQueryFilter {
            agentTypeID = agent.agentTypeID,
            areaMask = agent.areaMask
        };

        // Seek a nearby position on the navigable surface.
        if (!NavMesh.SamplePosition(idealPosition, out NavMeshHit hit, sampleRadius, filter))
        {
            agent.ResetPath();
            return;
        }

        // Keep the path if the destination has barely changed.
        if (agent.hasPath &&
            !agent.isPathStale &&
            agent.pathStatus == NavMeshPathStatus.PathComplete &&
            (agent.destination - hit.position).sqrMagnitude < 0.01f)
        {
            return;
        }

        // Stay on the safe side and calculate a path to the destination.
        if (!agent.CalculatePath(hit.position, calculatedPath) ||
            calculatedPath.status != NavMeshPathStatus.PathComplete)
        {
            agent.ResetPath();
            return;
        }

        agent.SetPath(calculatedPath);
    }

    private void UpdateAnimation()
    {
        // Animate the follower based on the agent's velocity.
        animator.SetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    private void OnDisable()
    {
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) { return; }

        agent.updateRotation = true;
        agent.isStopped = false;
        agent.ResetPath();
    }

    private void OnDrawGizmosSelected()
    {
        if (leader == null) { return; }

        Vector3 idealPosition = leader.transform.TransformPoint(localOffset);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(idealPosition, 0.18f);
        Gizmos.DrawLine(transform.position, idealPosition);
    }
}