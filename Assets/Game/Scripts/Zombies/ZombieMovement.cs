using Spine.Unity;
using Spine;
using UnityEngine;

[RequireComponent(typeof(SkeletonAnimation))]
public class ZombieMovement : MonoBehaviour
{
    [Header("Event - Lose Trigger")]
    [SerializeField] private ZombieReachedEvent onReachedEnd;

    [SerializeField] private float baseSpeedMultiplier = 3f;

    private SkeletonAnimation skeletonAnim;
    private ZombieBase zombie;
    private bool canMove = true;
    private float speedMultiplier = 1f;
    private Vector3 targetPosition;
    private bool isMoving = false;
    private bool reachedEndFired = false;

    private void Awake()
    {
        skeletonAnim = GetComponent<SkeletonAnimation>();
        zombie = GetComponent<ZombieBase>();
    }

    private void OnEnable()
    {
        skeletonAnim.AnimationState.Event += OnSpineEvent;
        reachedEndFired = false;    
    }

    private void OnDisable()
    {
        skeletonAnim.AnimationState.Event -= OnSpineEvent;
    }

    private void Update()
    {
        if (!isMoving) return;
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime);

        if (Vector3.Distance(transform.position, targetPosition) < 0.001f)
            isMoving = false;

        CheckLoseThreshold();
    }

    private void CheckLoseThreshold()
    {
        if (reachedEndFired) return;
        if (transform.position.x > GridManager.Instance.LoseThresholdX) return;

        reachedEndFired = true;
        onReachedEnd?.Raise();
    }

    private void OnSpineEvent(TrackEntry trackEntry, Spine.Event e)
    {
        if (e.Data.Name != AnimEvents.EVENT_MOVE) return;
        if (!canMove) return;
        GetComponent<ZombieVisualHandler>().OnStep();

        float dataSpeed = zombie.Data != null && zombie.Data.baseSpeedMultiplier > 0
            ? zombie.Data.baseSpeedMultiplier : 1f;
        if (zombie.Data != null && zombie.CurrentHP <= zombie.Data.maxHP / 2)
            dataSpeed *= Mathf.Max(1f, zombie.Data.rageSpeedMultiplier);
        float stepDistance = e.Float * baseSpeedMultiplier * dataSpeed * speedMultiplier;
        targetPosition = transform.position + Vector3.left * stepDistance;
        isMoving = true;
    }

    public void AllowMove()
    {
        canMove = true;
    }

    public void DisallowMove()
    {
        canMove = false;
        isMoving = false;
        targetPosition = transform.position;
    }

    public void OnStun()
    {
        DisallowMove();
        speedMultiplier = 0f;
        SetAnimationSpeed(speedMultiplier);
    }

    public void OnSlow(float multiplier)
    {
        canMove = true;
        speedMultiplier = multiplier;
        SetAnimationSpeed(speedMultiplier);
    }

    public void ResetSpeed()
    {
        canMove = true;
        speedMultiplier = 1f;
        SetAnimationSpeed(speedMultiplier);
    }

    private void SetAnimationSpeed(float speed)
    {
        var current = skeletonAnim.AnimationState.GetCurrent(0);
        if (current != null) current.TimeScale = speed;
    }

    public void ResetAll() => ResetSpeed();
}
