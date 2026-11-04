using UnityEngine;
using VS = Unity.VisualScripting;

[RequireComponent(typeof(FormationFollower))]
[DisallowMultipleComponent]
public class FollowerReaction : MonoBehaviour
{
    [SerializeField]
    private VS.StateMachine leaderStateMachine;

    private Animator animator;
    private VS.FlowState alertState;
    private VS.FlowState fleeState;

    private int currentAnimationHash;

    private static readonly int LocomotionHash = Animator.StringToHash("Base Layer.Locomotion");
    private static readonly int AlertHash =Animator.StringToHash("Base Layer.Alert");
    private static readonly int FleeHash = Animator.StringToHash("Base Layer.Flee");

    public bool IsAlert => IsStateActive(alertState);

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();

        // Set up the original graph states.
        foreach (var state in leaderStateMachine.graph.states) {
            if (state is VS.FlowState flowState && flowState.nest.graph != null) {
                string stateTitle = flowState.nest.graph.title;
                if (stateTitle == "Alert") {
                    alertState = flowState;
                } else if (stateTitle == "Flee") {
                    fleeState = flowState;
                }
            }
        }
    }

    private bool IsStateActive(VS.FlowState state)
    {
        return state.IsListening(leaderStateMachine.GetReference());
    }

    private void LateUpdate()
    {
        // Update the follower's animation based on the leader's state.
        int desiredAnimation = LocomotionHash;
        if (IsAlert) {
            desiredAnimation = AlertHash;
        } else if (IsStateActive(fleeState)) {
            desiredAnimation = FleeHash;
        }

        if (desiredAnimation == currentAnimationHash)
            return;

        currentAnimationHash = desiredAnimation;
        animator.CrossFadeInFixedTime(desiredAnimation, 0.1f, 0, 0f);
    }
}