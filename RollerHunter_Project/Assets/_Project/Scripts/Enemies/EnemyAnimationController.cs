using UnityEngine;
using UnityEngine.AI;

public class EnemyAnimationController : MonoBehaviour, IPooledObjectLifecycle
{
    [Header("References")]
    [SerializeField] private Animator animator;
    [SerializeField] private NavMeshAgent agent;
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("States")]
    [SerializeField] private string idleStateName = "idle";
    [SerializeField] private string walkStateName = "walk";
    [SerializeField] private string runStateName = "run";
    [SerializeField] private string attackStateName = "punch";
    [SerializeField] private string deathStateName = "Dead";
    [SerializeField] private string flexStateName = "Flexing";

    [Header("Movement")]
    [SerializeField] private float walkStartSpeedThreshold = 0.25f;
    [SerializeField] private float walkStopSpeedThreshold = 0.1f;
    [SerializeField] private float runStartSpeedThreshold = 4.5f;
    [SerializeField] private float runStopSpeedThreshold = 3.5f;

    [Header("Transitions")]
    [SerializeField] private float movementCrossFadeDuration = 0.12f;
    [SerializeField] private float attackCrossFadeDuration = 0.04f;
    [SerializeField] private float deathCrossFadeDuration = 0.08f;
    [SerializeField] private float flexCrossFadeDuration = 0.12f;

    [Header("Locks")]
    [SerializeField] private float attackLockDuration = 2.7f;

    private float attackLockEndTime;
    private float resolvedAttackLockDuration;
    private bool isMoving;
    private bool isRunning;
    private bool isDead;
    private bool isFlexing;
    private int currentStateHash;
    private Vector3 lastPlanarPosition;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        if (agent == null)
        {
            agent = GetComponent<NavMeshAgent>();
        }

        if (enemyHealth == null)
        {
            enemyHealth = GetComponent<EnemyHealth>();
        }

        lastPlanarPosition = FlattenPosition(transform.position);
        currentStateHash = Animator.StringToHash(idleStateName);
        resolvedAttackLockDuration = ResolveClipDuration(attackStateName, attackLockDuration);
        CrossFadeTo(idleStateName, 0f, true);
    }

    private void OnEnable()
    {
        if (enemyHealth == null)
            return;

        enemyHealth.OnEnemyDied += HandleEnemyDied;
    }

    private void OnDisable()
    {
        if (enemyHealth == null)
            return;

        enemyHealth.OnEnemyDied -= HandleEnemyDied;
    }

    public void OnSpawnedFromPool()
    {
        ResetRuntimeState(true);
    }

    public void OnReleasedToPool()
    {
        ResetRuntimeState(false);
    }

    private void Update()
    {
        if (animator == null || isDead || isFlexing || Time.time < attackLockEndTime)
            return;

        UpdateMovementState();
    }

    public float AttackLockDuration => resolvedAttackLockDuration > 0f ? resolvedAttackLockDuration : attackLockDuration;
    public bool IsAttackLocked => Time.time < attackLockEndTime;

    public bool PlayAttack()
    {
        if (animator == null || isDead || isFlexing)
            return false;

        if (IsAttackLocked)
            return false;

        attackLockEndTime = Time.time + AttackLockDuration;
        CrossFadeTo(attackStateName, attackCrossFadeDuration, true);
        return true;
    }

    private float ResolveClipDuration(string clipName, float fallbackDuration)
    {
        if (animator == null || animator.runtimeAnimatorController == null || string.IsNullOrWhiteSpace(clipName))
            return fallbackDuration;

        AnimationClip[] clips = animator.runtimeAnimatorController.animationClips;

        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];

            if (clip != null && clip.name.Equals(clipName, System.StringComparison.OrdinalIgnoreCase))
                return Mathf.Max(0.01f, clip.length);
        }

        return fallbackDuration;
    }

    public void PlayFlex()
    {
        if (animator == null || isDead)
            return;

        isFlexing = true;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
        }

        CrossFadeTo(flexStateName, flexCrossFadeDuration, true);
    }

    private void HandleEnemyDied(EnemyHealth deadEnemy)
    {
        if (deadEnemy != enemyHealth || animator == null)
            return;

        isDead = true;
        isFlexing = false;
        CrossFadeTo(deathStateName, deathCrossFadeDuration, true);
    }

    private void UpdateMovementState()
    {
        float planarSpeed = GetPlanarSpeed();

        if (isMoving)
        {
            isMoving = planarSpeed > walkStopSpeedThreshold;
        }
        else
        {
            isMoving = planarSpeed >= walkStartSpeedThreshold;
        }

        if (isRunning)
        {
            isRunning = planarSpeed > runStopSpeedThreshold;
        }
        else
        {
            isRunning = planarSpeed >= runStartSpeedThreshold;
        }

        string nextState = !isMoving ? idleStateName : isRunning ? runStateName : walkStateName;
        CrossFadeTo(nextState, movementCrossFadeDuration, false);
    }

    private float GetPlanarSpeed()
    {
        Vector3 currentPlanarPosition = FlattenPosition(transform.position);
        float displacementSpeed = 0f;

        if (Time.deltaTime > 0f)
        {
            displacementSpeed = Vector3.Distance(currentPlanarPosition, lastPlanarPosition) / Time.deltaTime;
        }

        lastPlanarPosition = currentPlanarPosition;

        if (agent == null)
            return displacementSpeed;

        Vector3 velocity = agent.velocity;
        velocity.y = 0f;
        return Mathf.Max(velocity.magnitude, displacementSpeed);
    }

    private Vector3 FlattenPosition(Vector3 position)
    {
        position.y = 0f;
        return position;
    }

    private void CrossFadeTo(string stateName, float duration, bool force)
    {
        if (string.IsNullOrWhiteSpace(stateName))
            return;

        int stateHash = Animator.StringToHash(stateName);

        if (!force && currentStateHash == stateHash)
            return;

        currentStateHash = stateHash;
        animator.CrossFadeInFixedTime(stateHash, duration);
    }

    private void ResetRuntimeState(bool resetAnimator)
    {
        attackLockEndTime = 0f;
        isMoving = false;
        isRunning = false;
        isDead = false;
        isFlexing = false;
        lastPlanarPosition = FlattenPosition(transform.position);
        currentStateHash = Animator.StringToHash(idleStateName);

        if (!resetAnimator || animator == null || animator.runtimeAnimatorController == null)
            return;

        animator.Rebind();
        animator.Update(0f);
        CrossFadeTo(idleStateName, 0f, true);
    }
}
