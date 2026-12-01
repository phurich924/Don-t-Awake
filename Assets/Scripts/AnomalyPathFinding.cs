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
    public float obstacleCheckDistance = 1.6f;
    public float obstacleCheckRadius = 0.25f;

    [Header("Layers")]
    public LayerMask wallLayers;
    public LayerMask doorLayers;

    private Transform playerTransform;
    private ClosetHiding[] allClosets;

    private int currentWaypointIndex = 0;
    private int patrolDirection = 1; // 1 = เดินหน้า (1->5), -1 = เดินย้อนกลับ (5->1)
    private float waitTimer = 0f;
    private bool hasCaughtPlayer = false;

    private Stack<Vector3> breadcrumbTrail = new Stack<Vector3>();
    private float breadcrumbTimer = 0f;

    private Vector3 lockedAvoidDir = Vector3.zero;
    private float avoidLockTimer = 0f;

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
            if (pc != null) playerTransform = pc.transform;
        }

        allClosets = FindObjectsByType<ClosetHiding>(FindObjectsSortMode.None);
    }

    void Update()
    {
        if (hasCaughtPlayer || playerTransform == null) return;

        bool playerHidden = IsPlayerInAnyCloset();
        float distToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        if (!playerHidden && distToPlayer <= detectionRange && CanSeePlayer())
        {
            MoveTowardWithObstacleCheck(playerTransform.position, chaseSpeed);
            RecordBreadcrumb();

            if (distToPlayer <= catchRange)
            {
                CatchPlayer();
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
    }

    bool CanSeePlayer()
    {
        Vector3 eyePos = transform.position + Vector3.up * 1.2f;
        Vector3 targetPos = playerTransform.position + Vector3.up * 1.0f;
        Vector3 dir = targetPos - eyePos;
        LayerMask sightBlockers = wallLayers | doorLayers;

        if (Physics.Raycast(eyePos, dir.normalized, out RaycastHit hit, dir.magnitude, sightBlockers, QueryTriggerInteraction.Ignore))
        {
            if (IsClosedDoorHit(hit))
                return false;

            if (((1 << hit.collider.gameObject.layer) & wallLayers) != 0)
                return false;
        }
        return true;
    }

    bool IsClosedDoorHit(RaycastHit hit)
    {
        if (hit.collider == null) return false;
        if (((1 << hit.collider.gameObject.layer) & doorLayers) == 0) return false;

        var monoBehaviours = hit.collider.GetComponentsInParent<MonoBehaviour>();
        foreach (var mb in monoBehaviours)
        {
            if (mb == null || mb == this) continue;
            var type = mb.GetType();
            var isOpenField = type.GetField("isOpen");
            if (isOpenField != null && isOpenField.FieldType == typeof(bool))
            {
                bool open = (bool)isOpenField.GetValue(mb);
                return !open;
            }
            var isOpenProp = type.GetProperty("IsOpen");
            if (isOpenProp != null && isOpenProp.PropertyType == typeof(bool))
            {
                bool open = (bool)isOpenProp.GetValue(mb);
                return !open;
            }
        }

        return hit.collider.enabled;
    }

    bool IsBlockedByWallOrClosedDoor(Vector3 origin, Vector3 dir, float distance)
    {
        LayerMask checkMask = wallLayers | doorLayers;
        if (Physics.SphereCast(origin, obstacleCheckRadius, dir, out RaycastHit hit, distance, checkMask, QueryTriggerInteraction.Ignore))
        {
            if (((1 << hit.collider.gameObject.layer) & doorLayers) != 0)
            {
                return IsClosedDoorHit(hit);
            }
            return true;
        }
        return false;
    }

    void MoveTowardWithObstacleCheck(Vector3 targetPos, float speed)
    {
        Vector3 toTarget = new Vector3(targetPos.x - transform.position.x, 0f, targetPos.z - transform.position.z);
        if (toTarget.sqrMagnitude <= 0.001f) return;

        Vector3 desiredDir = toTarget.normalized;
        Vector3 moveDir = GetBestMoveDirection(desiredDir);

        Quaternion targetRot = Quaternion.LookRotation(moveDir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);

        Vector3 step = moveDir * speed * Time.deltaTime;
        Vector3 castOrigin = transform.position + Vector3.up * 0.9f;

        if (!IsBlockedByWallOrClosedDoor(castOrigin, moveDir, step.magnitude + 0.08f))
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

        if (!IsBlockedByWallOrClosedDoor(origin, desiredDir, obstacleCheckDistance))
        {
            avoidLockTimer = 0f;
            return desiredDir;
        }

        if (avoidLockTimer > 0f && lockedAvoidDir != Vector3.zero)
        {
            avoidLockTimer -= Time.deltaTime;
            if (!IsBlockedByWallOrClosedDoor(origin, lockedAvoidDir, obstacleCheckDistance * 0.85f))
            {
                return lockedAvoidDir;
            }
        }

        Vector3 bestDir = desiredDir;
        float bestScore = float.NegativeInfinity;

        for (int angle = -160; angle <= 180; angle += 20)
        {
            Vector3 candidate = (Quaternion.Euler(0f, angle, 0f) * desiredDir).normalized;
            if (!IsBlockedByWallOrClosedDoor(origin, candidate, obstacleCheckDistance))
            {
                float alignScore = Vector3.Dot(candidate, desiredDir);
                float forwardBias = Vector3.Dot(candidate, transform.forward) * 0.2f;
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
            if (breadcrumbTrail.Count == 0 || Vector3.Distance(breadcrumbTrail.Peek(), transform.position) > 1.2f)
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
        {
            breadcrumbTrail.Pop();
        }
    }

    void Patrol()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        currentWaypointIndex = Mathf.Clamp(currentWaypointIndex, 0, waypoints.Length - 1);
        Transform targetPoint = waypoints[currentWaypointIndex];
        if (targetPoint == null) return;

        MoveTowardWithObstacleCheck(targetPoint.position, patrolSpeed);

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
        if (waypoints.Length <= 1) return;

        // ถึงจุดสุดท้าย (เช่น จุดที่ 5) -> กลับทิศเดินย้อนลง
        if (currentWaypointIndex >= waypoints.Length - 1)
        {
            patrolDirection = -1;
        }
        // กลับมาถึงจุดแรก (จุดที่ 1) -> กลับทิศเดินหน้าต่อ
        else if (currentWaypointIndex <= 0)
        {
            patrolDirection = 1;
        }

        currentWaypointIndex += patrolDirection;
    }

    bool IsPlayerInAnyCloset()
    {
        if (allClosets == null || allClosets.Length == 0)
            allClosets = FindObjectsByType<ClosetHiding>(FindObjectsSortMode.None);

        foreach (ClosetHiding closet in allClosets)
        {
            if (closet != null && closet.IsPlayerInside)
            {
                return true;
            }
        }
        return false;
    }

    void CatchPlayer()
    {
        hasCaughtPlayer = true;
        if (NightClockManager.Instance != null)
        {
            NightClockManager.Instance.TriggerGameOver();
        }
    }
}