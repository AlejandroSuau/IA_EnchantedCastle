using UnityEngine;

[DisallowMultipleComponent]
public class FlockManager : MonoBehaviour
{
    [Header("Seguimiento del lider")]
    [SerializeField] private Transform leader;
    [SerializeField, Min(0f)] private float leaderFollowWeight = 0.45f;

    [Header("Enjambre")]
    [SerializeField, Range(1, 100)] private int agentCount = 8;
    [SerializeField] private FlockAgent agentPrefab;

    [Header("Zona de vuelo")]
    [SerializeField]
    private Vector3 flightHalfSize = new Vector3(3f, 0.3f, 4f);

    [Header("Movimiento")]
    [SerializeField, Min(0.1f)] private float maxSpeed = 1.3f;
    [SerializeField, Min(0.1f)] private float maxAcceleration = 4f;

    [Header("Vecindario")]
    [SerializeField, Min(0.1f)] private float neighborRadius = 1.8f;
    [SerializeField, Min(0.05f)] private float separationDistance = 1f;

    [Header("Peso de cada comportamiento")]
    [SerializeField, Min(0f)] private float separationWeight = 2.5f;
    [SerializeField, Min(0f)] private float alignmentWeight = 0.5f;
    [SerializeField, Min(0f)] private float cohesionWeight = 0.25f;
    [SerializeField, Min(0f)] private float centerWeight = 0.5f;
    [SerializeField, Min(0f)] private float wanderWeight = 0.35f;

    private FlockAgent[] agents;
    private Vector3[] desiredDirections;

    public Vector3 Center => transform.position;
    
    // Si hay un líder activo, el centro del enjambre se desplaza con él. Así también funciona la actividad 2
    private bool HasLeader => leader != null && leader.gameObject.activeInHierarchy;

    private Vector3 FlockCenter => HasLeader ? leader.position : Center;

    private void Start()
    {
        agents = new FlockAgent[agentCount];
        desiredDirections = new Vector3[agentCount];

        // Las abejas aparecen repartidas por la zona de vuelo y con distintas orientaciones
        for (int i = 0; i < agentCount; i++) {
            Vector3 offset = Vector3.Scale(Random.insideUnitSphere, flightHalfSize * 0.75f);
            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            FlockAgent agent = Instantiate(agentPrefab, Center + offset, rotation, transform);

            agent.name = $"Bee_{i + 1:00}";
            agent.Initialize(rotation * Vector3.forward * maxSpeed);

            agents[i] = agent;
        }
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;

        // Primero calculamos todas las direcciones sin mover ninguna abeja
        for (int i = 0; i < agents.Length; i++) {
            FlockAgent agent = agents[i];
            if (agent == null || !agent.isActiveAndEnabled)
                continue;

            desiredDirections[i] = CalculateDirection(agent);
        }

        // Así evitamos que el orden en el que se mueven afecte al comportamiento del grupo
        for (int i = 0; i < agents.Length; i++) {
            FlockAgent agent = agents[i];
            if (agent == null || !agent.isActiveAndEnabled)
                continue;

            agent.Move(
                desiredDirections[i],
                maxSpeed,
                maxAcceleration,
                FlockCenter,
                flightHalfSize,
                deltaTime,
                limitHorizontal: !HasLeader);
        }
    }

    private Vector3 CalculateDirection(FlockAgent agent)
    {
        Vector3 position = agent.transform.position;

        Vector3 separation = Vector3.zero;
        Vector3 alignment = Vector3.zero;
        Vector3 neighborCenter = Vector3.zero;
        Vector3 cohesion = Vector3.zero;

        int neighborCount = 0;
       
        // Usamos distancias al cuadrado para evitar calcular raíces innecesarias
        float neighborRadiusSquared = neighborRadius * neighborRadius;
        float separationSquared = separationDistance * separationDistance;

        // Solo tenemos en cuenta las abejas cercanas y activas
        foreach (FlockAgent other in agents) {
            if (other == null || other == agent || !other.isActiveAndEnabled)
                continue;

            Vector3 away = position - other.transform.position;
            float distanceSquared = away.sqrMagnitude;
            if (distanceSquared > neighborRadiusSquared)
                continue;

            neighborCount++;
            alignment += other.Velocity;
            neighborCenter += other.transform.position;

            if (distanceSquared < separationSquared) {
                separation += CalculateSeparation(away, Mathf.Sqrt(distanceSquared));
            }
        }

        // Buscamos seguir la dirección media de las vecinas y mantener el grupo unido
        if (neighborCount > 0) {
            alignment = (alignment / neighborCount).normalized;
            cohesion = (neighborCenter / neighborCount - position).normalized;
        }

        // Cuanto más se aleja una abeja del centro, mayor es la atracción hacia él
        Vector3 toCenter = FlockCenter - position;

        Vector3 centerDirection = new Vector3(
            toCenter.x / flightHalfSize.x,
            toCenter.y / flightHalfSize.y,
            toCenter.z / flightHalfSize.z);

        centerDirection *= 1f + 3f * centerDirection.sqrMagnitude;

        // También mantenemos cierta distancia con el líder para no amontonarnos sobre él
        if (HasLeader) {
            Vector3 awayFromLeader = position - leader.position;
            float distance = awayFromLeader.magnitude;

            if (distance < separationDistance) {
                separation += CalculateSeparation(awayFromLeader, distance);
            }
        }

        // Combinamos los comportamientos según su importancia para obtener la dirección final
        float attractionWeight = HasLeader ? leaderFollowWeight : centerWeight;

        return (
            Vector3.ClampMagnitude(separation, 1f) * separationWeight +
            alignment * alignmentWeight +
            cohesion * cohesionWeight +
            centerDirection * attractionWeight +
            agent.WanderDirection * wanderWeight);
    }

    private Vector3 CalculateSeparation(Vector3 away, float distance)
    {
        // Si dos abejas coinciden, elegimos una dirección aleatoria para separarlas
        Vector3 direction = distance > 0.0001f ? away / distance : Random.onUnitSphere;
        float proximity = 1f - distance / separationDistance;

        return direction * proximity;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(FlockCenter, flightHalfSize * 2f);
        Gizmos.DrawWireSphere(Center, 0.12f);
    }
}