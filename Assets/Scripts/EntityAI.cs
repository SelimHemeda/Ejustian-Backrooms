using UnityEngine;
using UnityEngine.AI;

// Attach to the entity (NavMeshAgent). Bake a NavMesh on the garage floor first.
// Escapable version: short vision, flashlight-off stealth, cars/pillars block sight,
// and the entity always gives up a chase after a limited time.
[RequireComponent(typeof(NavMeshAgent))]
public class EntityAI : MonoBehaviour
{
    public Transform player;
    public Transform[] patrolPoints;

    [Header("Speeds")]
    public float patrolSpeed = 2.6f;
    public float chaseSpeed = 5.3f;      // slower than player sprint (6), faster than walk (3.5)

    [Header("Senses")]
    public float sightRangeLit = 11f;     // when the flashlight is ON
    public float sightRangeDark = 4f;  // when the flashlight is OFF
    public float sightAngle = 65f;
    public float hearSprintRange = 8f;
    public float hearWalkRange = 2f;
    public float catchDistance = 1.1f;

    [Header("Giving up (this is what makes escape possible)")]
    public float loseSightTime = 3f;   // seconds without seeing/hearing you
    public float giveUpDistance = 16f;   // too far away = stops chasing
    public float maxChaseTime = 14f;     // always gives up after this long
    public float cooldownTime = 5f;      // after giving up, only notices you when very close

    [Header("Unreachable player (on a car, crate or in a tight gap)")]
    public float reachDistance = 2.2f;          // if he is this close (flat distance) but cannot path to you, he grabs you
    public float unreachableGiveUpTime = 3f;    // if he cannot reach you from farther away, he gives up after this

    enum State { Patrol, Chase, Search }
    State state = State.Patrol;
    NavMeshAgent agent;
    PlayerController pc;
    Light flashlight;
    int patrolIndex;
    float lostTimer, chaseTimer, cooldown, unreachableTimer;
    Vector3 lastKnownPos;

    float SightRange => (flashlight != null && flashlight.enabled) ? sightRangeLit : sightRangeDark;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        pc = player.GetComponent<PlayerController>();
        flashlight = player.GetComponentInChildren<Light>();
        agent.speed = patrolSpeed;
        GoToNextPatrolPoint();
    }

    void Update()
    {
        if (GameManager.Instance.Finished) { agent.isStopped = true; return; }

        if (cooldown > 0f) cooldown -= Time.deltaTime;
        float dist = Vector3.Distance(transform.position, player.position);

        // During cooldown he only notices you if you are almost touching him
        bool noticed = cooldown > 0f ? dist < 1.5f : (CanSee() || CanHear());

        switch (state)
        {
            case State.Patrol:
                agent.speed = patrolSpeed;
                if (noticed) { StartChase(); break; }
                if (!agent.pathPending && agent.remainingDistance < 1f) GoToNextPatrolPoint();
                break;

            case State.Chase:
                agent.speed = chaseSpeed;
                chaseTimer += Time.deltaTime;
                if (noticed) { lastKnownPos = player.position; lostTimer = 0f; }
                else lostTimer += Time.deltaTime;
                agent.SetDestination(lastKnownPos);

                if (dist <= catchDistance) { GameManager.Instance.GameOver(); break; }

                // The NavMesh cannot reach the player (standing on a car, crate or in a tight gap)
                if (!agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete)
                {
                    unreachableTimer += Time.deltaTime;
                    float flat = Vector2.Distance(
                        new Vector2(transform.position.x, transform.position.z),
                        new Vector2(player.position.x, player.position.z));
                    if (flat <= reachDistance) { GameManager.Instance.GameOver(); break; }
                    if (unreachableTimer > unreachableGiveUpTime) { GiveUp(); break; }
                }
                else unreachableTimer = 0f;

                if (lostTimer > loseSightTime || dist > giveUpDistance || chaseTimer > maxChaseTime)
                    GiveUp();
                break;

            case State.Search:
                agent.speed = patrolSpeed;
                if (noticed) { StartChase(); break; }
                if (!agent.pathPending && agent.remainingDistance < 1f)
                {
                    state = State.Patrol;
                    GoToNextPatrolPoint();
                }
                break;
        }
    }

    void StartChase()
    {
        state = State.Chase;
        chaseTimer = 0f;
        lostTimer = 0f;
        unreachableTimer = 0f;
        lastKnownPos = player.position;
    }

    void GiveUp()
    {
        state = State.Search;
        cooldown = cooldownTime;
        chaseTimer = 0f;
        lostTimer = 0f;
        unreachableTimer = 0f;
        agent.SetDestination(lastKnownPos);
    }

    bool CanSee()
    {
        // Eye at chest height so cars and pillars block the view
        Vector3 eye = transform.position;
        Vector3 target = player.position;
        Vector3 dir = target - eye;
        if (dir.magnitude > SightRange) return false;
        if (Vector3.Angle(transform.forward, dir) > sightAngle) return false;
        if (Physics.Raycast(eye, dir.normalized, out RaycastHit hit, SightRange, ~0, QueryTriggerInteraction.Ignore))
            return hit.transform == player || hit.transform.IsChildOf(player);
        return false;
    }

    bool CanHear()
    {
        float d = Vector3.Distance(transform.position, player.position);
        return d <= (pc.IsSprinting ? hearSprintRange : hearWalkRange);
    }

    void GoToNextPatrolPoint()
    {
        if (patrolPoints.Length == 0) return;
        agent.SetDestination(patrolPoints[patrolIndex].position);
        patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
    }
}
