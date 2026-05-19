using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    private static readonly int SkatePlaybackSpeedId = Animator.StringToHash("SkatePlaybackSpeed");

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Animator animator;
    [SerializeField] private WeaponShooter weaponShooter;

    [Header("States")]
    [SerializeField] private string idleStateName = "rig|Idle_Niko_001";
    [SerializeField] private string skateStateName = "rig|Roller_Niko";
    [SerializeField] private string jumpStateName = "rig|Jumpr_Niko";
    [SerializeField] private string landStateName = "rig|Jumpr_Niko_001";

    [Header("Aiming States")]
    [SerializeField] private string idleAimingStateName = "rig|Idle_Aiming";
    [SerializeField] private string forwardAimingStateName = "rig|MoveForeward_Aim";
    [SerializeField] private string backwardAimingStateName = "rig|MoveBackward_Aim";
    [SerializeField] private string slideAimingStateName = "rig|MoveSlide_Aim";
    [SerializeField] private float aimingIdleSpeedThreshold = 0.25f;
    [SerializeField] private float aimingForwardDotThreshold = 0.35f;

    [Header("Skate Playback")]
    [SerializeField] private float skateStartSpeedThreshold = 0.5f;
    [SerializeField] private float skateStopSpeedThreshold = 0.25f;
    [SerializeField] private float speedForMaxSkatePlayback = 20f;
    [SerializeField] private float minSkatePlaybackSpeed = 0.55f;
    [SerializeField] private float maxSkatePlaybackSpeed = 1.15f;
    [SerializeField] private float skatePlaybackAcceleration = 4f;

    [Header("Transitions")]
    [SerializeField] private float groundedCrossFadeDuration = 0.1f;
    [SerializeField] private float jumpCrossFadeDuration = 0.03f;
    [SerializeField] private float landCrossFadeDuration = 0.04f;
    [SerializeField] private float landingLockTime = 0.25f;

    private float currentSkatePlaybackSpeed = 1f;
    private float landingLockEndTime;
    private bool isSkating;
    private bool isJumpSequenceActive;
    private bool hasSkatePlaybackSpeedParameter;
    private int currentStateHash;

    private void Awake()
    {
        if (playerMovement == null)
        {
            playerMovement = GetComponent<PlayerMovement>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (weaponShooter == null)
        {
            weaponShooter = GetComponentInChildren<WeaponShooter>(true);
        }

        hasSkatePlaybackSpeedParameter = HasFloatParameter(animator, SkatePlaybackSpeedId);
        currentStateHash = Animator.StringToHash(idleStateName);
        SetSkatePlaybackSpeed(minSkatePlaybackSpeed);
    }

    private void OnEnable()
    {
        if (playerMovement == null)
            return;

        playerMovement.Jumped += HandleJumped;
        playerMovement.Landed += HandleLanded;
    }

    private void OnDisable()
    {
        if (playerMovement == null)
            return;

        playerMovement.Jumped -= HandleJumped;
        playerMovement.Landed -= HandleLanded;
    }

    private void Update()
    {
        if (playerMovement == null || animator == null)
            return;

        UpdateSkatePlaybackSpeed();

        if (isJumpSequenceActive || !playerMovement.IsGrounded || Time.time < landingLockEndTime)
            return;

        UpdateGroundedState();
    }

    private void HandleJumped()
    {
        isSkating = false;
        isJumpSequenceActive = true;
        landingLockEndTime = 0f;
        CrossFadeTo(jumpStateName, jumpCrossFadeDuration);
    }

    private void HandleLanded()
    {
        isSkating = false;
        isJumpSequenceActive = false;
        landingLockEndTime = Time.time + landingLockTime;
        CrossFadeTo(landStateName, landCrossFadeDuration);
    }

    private void UpdateGroundedState()
    {
        float planarSpeed = playerMovement.CurrentPlanarSpeed;

        if (isSkating)
        {
            isSkating = planarSpeed > skateStopSpeedThreshold;
        }
        else
        {
            isSkating = planarSpeed >= skateStartSpeedThreshold;
        }

        CrossFadeTo(ResolveGroundedState(planarSpeed), groundedCrossFadeDuration);
    }

    private string ResolveGroundedState(float planarSpeed)
    {
        if (weaponShooter != null && weaponShooter.IsAiming)
        {
            return ResolveAimingState(planarSpeed);
        }

        return isSkating ? skateStateName : idleStateName;
    }

    private string ResolveAimingState(float planarSpeed)
    {
        if (planarSpeed < aimingIdleSpeedThreshold)
            return idleAimingStateName;

        Vector3 planarVelocity = playerMovement.CurrentPlanarVelocity;
        Vector3 planarForward = transform.forward;
        planarForward.y = 0f;

        if (planarVelocity.sqrMagnitude < 0.0001f || planarForward.sqrMagnitude < 0.0001f)
            return idleAimingStateName;

        float forwardDot = Vector3.Dot(planarVelocity.normalized, planarForward.normalized);

        if (forwardDot > aimingForwardDotThreshold)
            return forwardAimingStateName;

        if (forwardDot < -aimingForwardDotThreshold)
            return backwardAimingStateName;

        return slideAimingStateName;
    }

    private void UpdateSkatePlaybackSpeed()
    {
        float speedRatio = speedForMaxSkatePlayback > 0.01f
            ? Mathf.Clamp01(playerMovement.CurrentPlanarSpeed / speedForMaxSkatePlayback)
            : 1f;
        float targetSpeed = Mathf.Lerp(minSkatePlaybackSpeed, maxSkatePlaybackSpeed, speedRatio);

        currentSkatePlaybackSpeed = Mathf.MoveTowards(
            currentSkatePlaybackSpeed,
            targetSpeed,
            skatePlaybackAcceleration * Time.deltaTime
        );

        SetSkatePlaybackSpeed(currentSkatePlaybackSpeed);
    }

    private void SetSkatePlaybackSpeed(float playbackSpeed)
    {
        if (animator == null || !hasSkatePlaybackSpeedParameter)
            return;

        animator.SetFloat(SkatePlaybackSpeedId, playbackSpeed);
    }

    private static bool HasFloatParameter(Animator targetAnimator, int parameterHash)
    {
        if (targetAnimator == null)
            return false;

        foreach (AnimatorControllerParameter parameter in targetAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Float && parameter.nameHash == parameterHash)
                return true;
        }

        return false;
    }

    private void CrossFadeTo(string stateName, float duration)
    {
        int stateHash = Animator.StringToHash(stateName);

        if (currentStateHash == stateHash)
            return;

        currentStateHash = stateHash;
        animator.CrossFadeInFixedTime(stateHash, duration);
    }
}
