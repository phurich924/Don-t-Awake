using System.Collections.Generic;
using UnityEngine;

public class AnomalyPathFinding : MonoBehaviour
{
    [Header("Patrol Settings (1 -> N -> 1)")]
    public Transform[] waypoints;
    public float patrolSpeed = 2.5f;
    public float waitAtPointTime = 1.5f;

    [Header("Chase & Obstacle Check")]
    public float chaseSpeed = 4.2f;
    public float detectionRange = 9.0f;
    public float catchRange = 1.4f;
    public float turnSpeed = 9f;
    public float obstacleCheckDistance = 1.5f;
    public float obstacleCheckRadius = 0.25f;

    [Header("Door Interaction")]
    public float doorDetectRange = 2.2f;
    public float doorOpenWaitTime = 0.65f;
    public float doorCloseDistance = 1.35f;

    [Header("Jumpscare")]
    public JumpscareController jumpscareController;

    [Header("3D Spatial Footstep Audio")]
    public AudioClip footstepClip;
    public float maxHearingDistance = 18f;
    public float patrolStepPitch = 0.95f;
    public float chaseStepPitch = 1.35f;

    [Header("Layers")]
    public LayerMask wallLayers;
    public LayerMask doorLayers;

    private Transform playerTransform;
    private PlayerController playerController;
    private ClosetHiding[] allClosets;
    private AudioSource footstepSource;
    private Vector3 lastFramePosition;

    private int currentWaypointIndex = 0;
    private int patrolDirection = 1;
    private float waitTimer = 0f;
    private bool hasCaughtPlayer = false;

    private Stack<Vector3> breadcrumbTrail = new Stack<Vector3>();
    private float breadcrumbTimer = 0f;

    private Vector3 lockedAvoidDir = Vector3.zero;
    private float avoidLockTimer = 0f;

    private class TrackedDoor
    {
        public DoorController door;
        public float openTimer;
    }

    private float doorWaitTimer = 0f;
    private List<TrackedDoor> trackedDoors = new List<TrackedDoor>();

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");

        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
        else
        {
            PlayerController pc = FindFirstObjectByType<PlayerController>();

            if (pc != null)
                playerTransform = pc.transform;
        }

        if (playerTransform != null)
        {
            playerController = playerTransform.GetComponent<PlayerController>();
        }

        allClosets = FindObjectsByType<ClosetHiding>(
            FindObjectsSortMode.None
        );

        lastFramePosition = transform.position;

        Setup3DFootstepAudio();
    }

    void Setup3DFootstepAudio()
    {
        footstepSource = GetComponent<AudioSource>();

        if (footstepSource == null)
            footstepSource = gameObject.AddComponent<AudioSource>();

        footstepSource.clip = footstepClip;
        footstepSource.loop = true;
        footstepSource.playOnAwake = false;
        footstepSource.spatialBlend = 1.0f;
        footstepSource.rolloffMode = AudioRolloffMode.Linear;
        footstepSource.minDistance = 1.5f;
        footstepSource.maxDistance = maxHearingDistance;
        footstepSource.dopplerLevel = 0f;
    }

    void Update()
    {
        if (hasCaughtPlayer || playerTransform == null)
        {
            if (footstepSource != null && footstepSource.isPlaying)
                footstepSource.Stop();

            return;
        }

        if (doorWaitTimer > 0f)
        {
            doorWaitTimer -= Time.deltaTime;
            UpdateFootstepAudio(false, false);
            return;
        }

        bool playerHidden = IsPlayerInAnyCloset();

        float distToPlayer = Vector3.Distance(
            transform.position,
            playerTransform.position
        );

        bool isChasing = !playerHidden &&
                         distToPlayer <= detectionRange &&
                         CanSeePlayer();

        if (isChasing)
        {
            // ตรวจระยะก่อนเคลื่อนที่
            if (distToPlayer <= catchRange)
            {
                CatchPlayer();
                return;
            }

            MoveTowardWithObstacleCheck(
                playerTransform.position,
                chaseSpeed
            );

            RecordBreadcrumb();

            // ตรวจระยะอีกครั้งหลังเคลื่อนที่
            float newDistance = Vector3.Distance(
                transform.position,
                playerTransform.position
            );

            if (newDistance <= catchRange)
            {
                CatchPlayer();
                return;
            }
        }
        else if (breadcrumbTrail.Count > 0)
        {
            ReturnAlongBreadcrumbs();
        }
        else
        {
            Patrol();
        }

        UpdateAndCloseExitedDoors(isChasing);

        float movedDistance = Vector3.Distance(
            transform.position,
            lastFramePosition
        );

        bool isMoving = movedDistance > 0.001f;

        lastFramePosition = transform.position;

        UpdateFootstepAudio(isMoving, isChasing);
    }

    void UpdateFootstepAudio(bool isMoving, bool isChasing)
    {
        if (footstepSource == null || footstepClip == null)
            return;

        if (isMoving)
        {
            footstepSource.pitch = Mathf.Lerp(
                footstepSource.pitch,
                isChasing ? chaseStepPitch : patrolStepPitch,
                Time.deltaTime * 8f
            );

            footstepSource.volume = isChasing ? 1.0f : 0.75f;

            if (!footstepSource.isPlaying)
                footstepSource.Play();
        }
        else
        {
            if (footstepSource.isPlaying)
                footstepSource.Pause();
        }
    }

    bool CanSeePlayer()
    {
        Vector3 eyePos = transform.position + Vector3.up * 1.2f;
        Vector3 targetPos = playerTransform.position + Vector3.up * 1.0f;

        Vector3 dir = targetPos - eyePos;

        LayerMask sightBlockers = wallLayers | doorLayers;

        if (Physics.Raycast(
            eyePos,
            dir.normalized,
            out RaycastHit hit,
            dir.magnitude,
            sightBlockers,
            QueryTriggerInteraction.Ignore))
        {
            if (((1 << hit.collider.gameObject.layer) & doorLayers) != 0)
            {
                DoorController door =
                    hit.collider.GetComponentInParent<DoorController>();

                if (door != null)
                    return door.isOpen;

                return !hit.collider.enabled;
            }

            if (((1 << hit.collider.gameObject.layer) & wallLayers) != 0)
                return false;
        }

        return true;
    }

    void TryOpenDoorInFront(Vector3 origin, Vector3 dir)
    {
        if (Physics.SphereCast(
            origin, 0.55f, dir,
            out RaycastHit hit,
            doorDetectRange,
            doorLayers,
            QueryTriggerInteraction.Ignore) ||

            Physics.SphereCast(
                origin, 0.55f, transform.forward,
                out hit,
                doorDetectRange,
                doorLayers,
                QueryTriggerInteraction.Ignore))
        {
            DoorController door =
                hit.collider.GetComponentInParent<DoorController>();

            if (door != null && !door.isOpen)
            {
                door.isOpen = true;
                doorWaitTimer = doorOpenWaitTime;
                avoidLockTimer = 0f;

                if (!trackedDoors.Exists(t => t.door == door))
                {
                    trackedDoors.Add(new TrackedDoor
                    {
                        door = door,
                        openTimer = 0f
                    });
                }
            }
        }
    }

    void UpdateAndCloseExitedDoors(bool isChasing)
    {
        if (trackedDoors.Count == 0)
            return;

        for (int i = trackedDoors.Count - 1; i >= 0; i--)
        {
            TrackedDoor tracked = trackedDoors[i];

            if (tracked.door == null)
            {
                trackedDoors.RemoveAt(i);
                continue;
            }

            tracked.openTimer += Time.deltaTime;

            Vector3 hingePos = tracked.door.transform.position;

            float flatDist = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(hingePos.x, hingePos.z)
            );

            if (tracked.openTimer > 2.2f &&
                !isChasing &&
                flatDist >= doorCloseDistance)
            {
                tracked.door.isOpen = false;
                trackedDoors.RemoveAt(i);
            }
        }
    }

    bool IsBlockedByWallOrClosedDoor(
        Vector3 origin,
        Vector3 dir,
        float distance)
    {
        LayerMask checkMask = wallLayers | doorLayers;

        if (Physics.SphereCast(
            origin,
            obstacleCheckRadius,
            dir,
            out RaycastHit hit,
            distance,
            checkMask,
            QueryTriggerInteraction.Ignore))
        {
            if (((1 << hit.collider.gameObject.layer) & doorLayers) != 0)
            {
                DoorController door =
                    hit.collider.GetComponentInParent<DoorController>();

                if (door != null)
                    return !door.isOpen;

                return hit.collider.enabled;
            }

            return true;
        }

        return false;
    }

    void MoveTowardWithObstacleCheck(Vector3 targetPos, float speed)
    {
        Vector3 toTarget = new Vector3(
            targetPos.x - transform.position.x,
            0f,
            targetPos.z - transform.position.z
        );

        if (toTarget.sqrMagnitude <= 0.001f)
            return;

        Vector3 desiredDir = toTarget.normalized;

        Vector3 castOrigin = transform.position + Vector3.up * 0.9f;

        TryOpenDoorInFront(castOrigin, desiredDir);

        if (doorWaitTimer > 0f)
            return;

        Vector3 moveDir = GetBestMoveDirection(desiredDir);

        Quaternion targetRot = Quaternion.LookRotation(moveDir);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            Time.deltaTime * turnSpeed
        );

        Vector3 step = moveDir * speed * Time.deltaTime;

        if (!IsBlockedByWallOrClosedDoor(
            castOrigin,
            moveDir,
            step.magnitude + 0.08f))
        {
            transform.position += step;
        }
        else
        {
            avoidLockTimer = 0f;
        }
    }

    Vector3 GetBestMoveDirection(Vector3 desiredDir)
    {
        Vector3 origin = transform.position + Vector3.up * 0.9f;

        if (!IsBlockedByWallOrClosedDoor(
            origin, desiredDir, obstacleCheckDistance))
        {
            avoidLockTimer = 0f;
            return desiredDir;
        }

        if (avoidLockTimer > 0f && lockedAvoidDir != Vector3.zero)
        {
            avoidLockTimer -= Time.deltaTime;

            if (!IsBlockedByWallOrClosedDoor(
                origin,
                lockedAvoidDir,
                obstacleCheckDistance * 0.85f))
            {
                return lockedAvoidDir;
            }
        }

        Vector3 bestDir = desiredDir;
        float bestScore = float.NegativeInfinity;

        for (int angle = -160; angle <= 180; angle += 20)
        {
            Vector3 candidate = (
                Quaternion.Euler(0f, angle, 0f) * desiredDir
            ).normalized;

            if (!IsBlockedByWallOrClosedDoor(
                origin, candidate, obstacleCheckDistance))
            {
                float alignScore = Vector3.Dot(candidate, desiredDir);
                float forwardBias = Vector3.Dot(
                    candidate, transform.forward
                ) * 0.2f;

                float totalScore = alignScore + forwardBias;

                if (totalScore > bestScore)
                {
                    bestScore = totalScore;
                    bestDir = candidate;
                }
            }
        }

        if (bestScore > float.NegativeInfinity)
        {
            lockedAvoidDir = bestDir;
            avoidLockTimer = 0.45f;
            return bestDir;
        }

        return -desiredDir;
    }

    void RecordBreadcrumb()
    {
        breadcrumbTimer += Time.deltaTime;

        if (breadcrumbTimer >= 0.6f)
        {
            breadcrumbTimer = 0f;

            if (breadcrumbTrail.Count == 0 ||
                Vector3.Distance(
                    breadcrumbTrail.Peek(),
                    transform.position) > 1.2f)
            {
                breadcrumbTrail.Push(transform.position);
            }
        }
    }

    void ReturnAlongBreadcrumbs()
    {
        Vector3 backTarget = breadcrumbTrail.Peek();

        MoveTowardWithObstacleCheck(backTarget, patrolSpeed);

        float flatDist = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(backTarget.x, backTarget.z)
        );

        if (flatDist <= 0.6f)
            breadcrumbTrail.Pop();
    }

    void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        currentWaypointIndex = Mathf.Clamp(
            currentWaypointIndex,
            0,
            waypoints.Length - 1
        );

        Transform targetPoint = waypoints[currentWaypointIndex];

        if (targetPoint == null)
            return;

        MoveTowardWithObstacleCheck(
            targetPoint.position,
            patrolSpeed
        );

        float flatDist = Vector2.Distance(
            new Vector2(transform.position.x, transform.position.z),
            new Vector2(targetPoint.position.x, targetPoint.position.z)
        );

        if (flatDist <= 0.45f)
        {
            waitTimer += Time.deltaTime;

            if (waitTimer >= waitAtPointTime)
            {
                waitTimer = 0f;
                AdvancePingPongWaypoint();
            }
        }
    }

    void AdvancePingPongWaypoint()
    {
        if (waypoints.Length <= 1)
            return;

        if (currentWaypointIndex >= waypoints.Length - 1)
            patrolDirection = -1;
        else if (currentWaypointIndex <= 0)
            patrolDirection = 1;

        currentWaypointIndex += patrolDirection;
    }

    bool IsPlayerInAnyCloset()
    {
        if (allClosets == null || allClosets.Length == 0)
        {
            allClosets = FindObjectsByType<ClosetHiding>(
                FindObjectsSortMode.None
            );
        }

        foreach (ClosetHiding closet in allClosets)
        {
            if (closet != null && closet.IsPlayerInside)
                return true;
        }

        return false;
    }

    void CatchPlayer()
    {
        if (hasCaughtPlayer)
            return;

        hasCaughtPlayer = true;

        if (footstepSource != null)
            footstepSource.Stop();

        // หยุดการควบคุมผู้เล่น
        if (playerController != null)
            playerController.enabled = false;

        // หยุด Rigidbody ผู้เล่น
        Rigidbody playerRb = playerTransform.GetComponent<Rigidbody>();

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
            playerRb.isKinematic = true;
        }

        // เริ่ม Jumpscare ทันที
        if (jumpscareController != null)
        {
            jumpscareController.StartJumpscare();
        }
        else
        {
            Debug.LogError("ไม่ได้กำหนด JumpscareController");
        }
    }
}
