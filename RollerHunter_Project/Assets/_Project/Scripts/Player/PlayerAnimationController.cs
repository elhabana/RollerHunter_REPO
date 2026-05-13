using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    private static readonly int SkatePlaybackSpeedId = Animator.StringToHash("SkatePlaybackSpeed");

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Animator animator;

    [Header("States")]
    [SerializeField] private string idleStateName = "rig|Idle_Niko";
    [SerializeField] private string skateStateName = "rig|Roller_Niko";
    [SerializeField] private string jumpStateName = "rig|Jumpr_Niko";
    [SerializeField] private string landStateName = "rig|Jumpr_Niko_001";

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

        CrossFadeTo(isSkating ? skateStateName : idleStateName, groundedCrossFadeDuration);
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
        if (animator == null)
            return;

        animator.SetFloat(SkatePlaybackSpeedId, playbackSpeed);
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
