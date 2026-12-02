using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NavMeshAgent that walks between farmyard waypoints. Drives a Mecanim Animator ("Speed" float, used as the
/// walk state's speed multiplier) or a legacy Animation (Walk/idle clips), matched to the agent's real velocity.
/// The agent is saved disabled and enabled in Start so it is created after the NavMesh data is loaded.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public sealed class FarmVillager : MonoBehaviour {
    public Vector3[] waypoints = new Vector3[0];
    public int seed = 7;
    public float pause = 2f;
    public float clipSpeedAtOneMetrePerSecond = 1f;
    public string legacyWalk = "Walk", legacyIdle = "Survey";
    NavMeshAgent agent; Animator animator; Animation legacy; System.Random rng; float waitUntil = -1f;
    public float Travelled { get; private set; }
    Vector3 last;

    void Awake() {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        legacy = GetComponentInChildren<Animation>();
        rng = new System.Random(seed);
    }

    void Start() { agent.enabled = true; last = transform.position; }

    void Update() {
        Travelled += Vector3.Distance(last, transform.position); last = transform.position;
        if (!agent.enabled || waypoints.Length == 0) return;
        if (!agent.isOnNavMesh) {
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas)) agent.Warp(hit.position);
            return;
        }
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + .05f) {
            if (waitUntil < 0f) waitUntil = Time.time + pause;
            if (Time.time >= waitUntil) {
                var target = waypoints[rng.Next(waypoints.Length)];
                if (NavMesh.SamplePosition(target, out var hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
                waitUntil = -1f;
            }
        }
        float v = agent.velocity.magnitude;
        if (animator != null && animator.runtimeAnimatorController != null) animator.SetFloat("Speed", v * clipSpeedAtOneMetrePerSecond);
        if (legacy != null) {
            string clip = v > .12f ? legacyWalk : legacyIdle;
            if (legacy.GetClip(clip) != null) { legacy.CrossFade(clip, .25f); if (clip == legacyWalk) legacy[clip].speed = Mathf.Max(.3f, v * clipSpeedAtOneMetrePerSecond); }
        }
    }
}
