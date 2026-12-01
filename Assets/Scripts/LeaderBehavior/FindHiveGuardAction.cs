using Unity.Behavior;
using UnityEngine;

[System.Serializable, Unity.Properties.GeneratePropertyBag]
[NodeDescription(
    name: "Find Hive Guard",
    story: "[Leader] finds [Target] near its hive",
    category: "Action/PEC2",
    id: "fc4d91b61e714d38ad21758b9b221101")]
public partial class FindHiveGuardAction : Unity.Behavior.Action
{
    [SerializeReference]
    public BlackboardVariable<GameObject> Leader = new BlackboardVariable<GameObject>();

    [SerializeReference]
    public BlackboardVariable<GameObject> Target = new BlackboardVariable<GameObject>();

    protected override Status OnStart()
    {
        BeeLeaderBody body = Leader.Value.GetComponent<BeeLeaderBody>();

        GameObject previousTarget = Target.Value;
        Target.Value = null;

        if (!body.isActiveAndEnabled)
            return Status.Failure;

        float closestSquared = body.DetectionRadius * body.DetectionRadius;
        float releaseSquared = body.ReleaseRadius * body.ReleaseRadius;
        GameObject closestGuard = null;

        foreach (Transform guard in body.Guards) {
            if (guard == null || !guard.gameObject.activeInHierarchy)
                continue;

            // Medimos la distancia respecto a la colmena
            Vector3 difference = guard.position - body.Hive.position;
            difference.y = 0f;

            float distanceSquared = difference.sqrMagnitude;

            // Mantenemos el objetivo hasta que salga del radio de perseguir
            if (guard.gameObject == previousTarget && distanceSquared <= releaseSquared) {
                Target.Value = previousTarget;
                return Status.Success;
            }

            // Buscamos al guardia más cercano
            if (distanceSquared <= closestSquared) {
                closestSquared = distanceSquared;
                closestGuard = guard.gameObject;
            }
        }

        Target.Value = closestGuard;

        return closestGuard != null ? Status.Success : Status.Failure;
    }
}