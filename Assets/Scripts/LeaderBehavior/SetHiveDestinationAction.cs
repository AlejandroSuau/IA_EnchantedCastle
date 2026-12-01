using Unity.Behavior;
using UnityEngine;

[System.Serializable, Unity.Properties.GeneratePropertyBag]
[NodeDescription(
    name: "Set Hive Destination",
    story: "[Leader] returns to its hive",
    category: "Action/PEC2",
    id: "fc4d91b61e714d38ad21758b9b221103")]
public partial class SetHiveDestinationAction : Unity.Behavior.Action
{
    [SerializeReference]
    public BlackboardVariable<GameObject> Leader = new BlackboardVariable<GameObject>();

    protected override Status OnStart()
    {
        BeeLeaderBody body = Leader.Value.GetComponent<BeeLeaderBody>();

        if (!body.isActiveAndEnabled)
            return Status.Failure;

        // Volvemos lo más cerca a la colmena
        body.SetDestination(body.Hive.position, 0.1f, false);

        return Status.Success;
    }
}