using UnityEngine;

[DisallowMultipleComponent]
public class BeeLeaderBody : MonoBehaviour
{
    [Header("Referencias")]
    public Transform Hive;
    public Transform[] Guards = new Transform[0];

    [SerializeField] private Animator animator;

    [Header("Deteccion respecto a la colmena")]
    [Min(0.1f)] public float DetectionRadius = 5f;
    [Min(0.1f)] public float ReleaseRadius = 8f;

    [Header("Movimiento")]
    [SerializeField, Min(0.1f)] private float moveSpeed = 1.2f;
    [SerializeField, Min(0.1f)] private float acceleration = 4f;
    [SerializeField, Min(1f)] private float turnSpeed = 180f;

    private Vector3 destination;
    private Vector3 velocity;
    private float stoppingDistance;

    private static readonly int ChasingHash = Animator.StringToHash("Chasing");

    private void Awake()
    {
        destination = transform.position;
    }

    public void SetDestination(Vector3 point, float stopDistance, bool chasing)
    {
        // Mantenemos altura a la de la colmena
        point.y = Hive.position.y;

        destination = point;
        stoppingDistance = stopDistance;
        animator.SetBool(ChasingHash, chasing);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;

        Vector3 toDestination = destination - transform.position;
        toDestination.y = 0f;

        float remainingDistance = Mathf.Max(0f, toDestination.magnitude - stoppingDistance);

        // Reducimos la velocidad al acercarnos al destino
        float desiredSpeed = Mathf.Min(moveSpeed, remainingDistance * 2f);
        Vector3 desiredVelocity = toDestination.normalized * desiredSpeed;

        velocity = Vector3.MoveTowards(velocity, desiredVelocity, acceleration * deltaTime);

        Vector3 movement = velocity * deltaTime;

        // Evitamos sobrepasar punto de parada
        if (movement.sqrMagnitude > remainingDistance * remainingDistance) {
            movement = movement.normalized * remainingDistance;
            velocity = movement / deltaTime;
        }

        Vector3 nextPosition = transform.position + movement;
        nextPosition.y = Hive.position.y;
        transform.position = nextPosition;

        // Giramos progresivamente
        if (velocity.sqrMagnitude > 0.0001f) {
            Quaternion targetRotation = Quaternion.LookRotation(velocity, Vector3.up);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, targetRotation, turnSpeed * deltaTime);
        }
    }

    private void OnDisable()
    {
        velocity = Vector3.zero;
    }
}