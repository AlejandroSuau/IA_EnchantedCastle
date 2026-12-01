using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshObstacle))]
[DisallowMultipleComponent]
public class FlockAgent : MonoBehaviour
{
    [Header("NavMesh Obstacle")]
    [SerializeField, Min(0.01f)] private float obstacleRadius = 0.1f;
    [SerializeField, Min(0.01f)] private float obstacleHeight = 1.5f;

    [Header("Wander")]
    [SerializeField, Min(0.01f)] private float wanderSmoothTime = 0.6f;

    [Header("Orientacion")]
    [SerializeField, Min(0.01f)] private float turnSmoothTime = 0.2f;
    [SerializeField, Min(1f)] private float maxTurnSpeed = 180f;

    private Vector3 velocity;
    private Vector3 wanderTarget;
    private Vector3 wanderDirection;

    private float nextWanderChange;
    private float angularVelocity;

    public Vector3 Velocity => velocity;
    public Vector3 WanderDirection => wanderDirection;

    private void Awake()
    {
        NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();

        obstacle.shape = NavMeshObstacleShape.Capsule;
        obstacle.center = Vector3.zero;
        obstacle.radius = obstacleRadius;
        obstacle.height = obstacleHeight;
        obstacle.carving = false;
    }

    public void Initialize(Vector3 initialVelocity)
    {
        velocity = initialVelocity;
        angularVelocity = 0f;

        wanderDirection = new Vector3(initialVelocity.x, 0f, initialVelocity.z).normalized;

        if (wanderDirection.sqrMagnitude < 0.0001f)
            wanderDirection = Vector3.forward;

        PickWanderDirection();
    }

    public void Move(
        Vector3 desiredDirection,
        float maxSpeed,
        float acceleration,
        Vector3 center,
        Vector3 halfSize,
        float deltaTime,
        bool limitHorizontal = true)
    {
        if (Time.time >= nextWanderChange)
            PickWanderDirection();

        // Suavizamos los cambios de rumbo aleatorios para que no sean bruscos
        float blend = 1f - Mathf.Exp(-deltaTime / wanderSmoothTime);
        wanderDirection = Vector3.Lerp(wanderDirection, wanderTarget, blend);

        Vector3 targetVelocity = velocity;

        if (desiredDirection.sqrMagnitude > 0.0001f)
            targetVelocity = desiredDirection.normalized * maxSpeed;

        // Limitamos la velocidad vertical para que el vuelo sea principalmente horizontal
        float verticalSpeed = maxSpeed * 0.25f;
        targetVelocity.y = Mathf.Clamp(targetVelocity.y, -verticalSpeed, verticalSpeed);

        // Cambiamos la velocidad progresivamente para conseguir un movimiento más natural.
        velocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * deltaTime);
        velocity = Vector3.ClampMagnitude(velocity, maxSpeed);

        Vector3 nextPosition = transform.position + velocity * deltaTime;

        Vector3 minimum = center - halfSize;
        Vector3 maximum = center + halfSize;

        // Invertimos velocidad al alcanzar límites
        // (Se sigue manteniendo por que se comenzó primero por la activdad 2 sin líder)
        if (limitHorizontal) {
            if (nextPosition.x < minimum.x || nextPosition.x > maximum.x)
                velocity.x = -velocity.x;

            if (nextPosition.z < minimum.z || nextPosition.z > maximum.z)
                velocity.z = -velocity.z;

            nextPosition.x = Mathf.Clamp(nextPosition.x, minimum.x, maximum.x);
            nextPosition.z = Mathf.Clamp(nextPosition.z, minimum.z, maximum.z);
        }

        // Mantenemos altura siguiendo al líder
        if (nextPosition.y < minimum.y || nextPosition.y > maximum.y)
            velocity.y = -velocity.y;

        nextPosition.y = Mathf.Clamp(nextPosition.y, minimum.y, maximum.y);
        transform.position = nextPosition;

        // Giramos solo en horizontal para mantener el obstáculo vertical
        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);

        if (horizontalVelocity.sqrMagnitude > 0.01f) {
            float targetAngle = Quaternion.LookRotation(horizontalVelocity).eulerAngles.y;

            float angle = Mathf.SmoothDampAngle(
                transform.eulerAngles.y,
                targetAngle,
                ref angularVelocity,
                turnSmoothTime,
                maxTurnSpeed,
                deltaTime);

            transform.rotation = Quaternion.Euler(0f, angle, 0f);
        } else {
            angularVelocity = 0f;
        }
    }

    private void PickWanderDirection()
    {
        Vector3 forward = new Vector3(velocity.x, 0f, velocity.z);

        if (forward.sqrMagnitude < 0.01f) {
            forward = transform.forward;
            forward.y = 0f;
        }

        forward.Normalize();

        // Aplicamos pequeñas variaciones para naturalidad
        float angle = Random.Range(-30f, 30f);
        wanderTarget = Quaternion.Euler(0f, angle, 0f) * forward;
        wanderTarget.y = Random.Range(-0.15f, 0.15f);
        wanderTarget.Normalize();

        // Evitamos movimientos sincronizados
        nextWanderChange = Time.time + Random.Range(1.5f, 3f);
    }
}