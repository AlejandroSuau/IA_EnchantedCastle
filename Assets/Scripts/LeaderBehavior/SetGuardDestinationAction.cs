using Unity.Behavior;
using UnityEngine;

[System.Serializable, Unity.Properties.GeneratePropertyBag]
[NodeDescription(
    name: "Set Guard Destination",
    story: "[Leader] moves towards [Target]",
    category: "Action/PEC2",
    id: "fc4d91b61e714d38ad21758b9b221102")]
public partial class SetGuardDestinationAction : Unity.Behavior.Action
{
    [SerializeReference]
    public BlackboardVariable<GameObject> Leader = new BlackboardVariable<GameObject>();

    [SerializeReference]
    public BlackboardVariable<GameObject> Target = new BlackboardVariable<GameObject>();

    protected override Status OnStart()
    {
        if (Target.Value == null || !Target.Value.activeInHierarchy)
            return Status.Failure;

        BeeLeaderBody body = Leader.Value.GetComponent<BeeLeaderBody>();

        if (!body.isActiveAndEnabled)
            return Status.Failure;

        // Dejamos un poco de distancia al guardia
        body.SetDestination(Target.Value.transform.position, 0.9f, true);

        return Status.Success;
    }
}