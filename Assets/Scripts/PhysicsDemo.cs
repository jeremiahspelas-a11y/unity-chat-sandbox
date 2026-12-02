using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Touch-first physics playground. Tap empty space to fire a ball at that point, drag to orbit,
/// pinch (or scroll) to zoom. Buttons: Launch (classic stack shot), Swing (release wrecking ball),
/// Blast (radial explosion), Slow-mo, Reset. Every dynamic body is restored by Reset.
/// The original API (ball, blocks, Launch, ResetAll, BallStart, BlockStart) is kept for tests.
/// </summary>
public sealed class PhysicsDemo : MonoBehaviour {
    public Rigidbody ball;                 // classic launch ball
    public Rigidbody[] blocks;             // every block/plank/domino in the scene
    public Rigidbody wreckingBall;         // hinged; starts kinematic, pulled back
    public Material projectileMaterial;
    // Aimed at the tower's middle layers: hitting the loaded base only bounced off (PlayMode diagnostic).
    public Vector3 launchVelocity = new Vector3(0f, 5.4f, 12.5f);
    public Vector3 orbitTarget = new Vector3(0f, 1.5f, 3f);
    public float platformHalfSize = 6f, platformTop = 0f;
    public int maxProjectiles = 12;

    Vector3 ballStart; Vector3[] starts; Quaternion[] startRots;
    Vector3 wreckStart; Quaternion wreckRot;
    readonly List<Rigidbody> projectiles = new List<Rigidbody>();
    float yaw = -38f, pitch = 26f, distance = 15f;
    Vector2 pointerDown; bool dragging; float lastPinch;
    bool slowMo;
    public int Knocked { get; private set; }
    public int ProjectileCount => projectiles.Count;

    void Awake() {
        ballStart = ball.position;
        starts = new Vector3[blocks.Length]; startRots = new Quaternion[blocks.Length];
        for (int i = 0; i < blocks.Length; i++) { starts[i] = blocks[i].position; startRots[i] = blocks[i].rotation; }
        if (wreckingBall != null) { wreckStart = wreckingBall.position; wreckRot = wreckingBall.rotation; }
        Application.targetFrameRate = 60;
        PlaceCamera();
    }

    public Vector3 BallStart => ballStart;
    public Vector3 BlockStart(int i) => starts[i];

    public void Launch() { ResetBody(ball, ballStart, Quaternion.identity); ball.AddForce(launchVelocity, ForceMode.VelocityChange); }

    public void Swing() { if (wreckingBall != null) { wreckingBall.isKinematic = false; wreckingBall.WakeUp(); } }

    public void Blast() {
        foreach (var b in blocks) b.AddExplosionForce(900f, orbitTarget + Vector3.down * 1.2f, 9f, 0.6f, ForceMode.Impulse);
    }

    public void ToggleSlowMo() { slowMo = !slowMo; Time.timeScale = slowMo ? 0.3f : 1f; Time.fixedDeltaTime = 0.02f * Time.timeScale; }

    /// <summary>Fire a ball from the camera through a screen point (pixels).</summary>
    public Rigidbody FireAt(Vector2 screenPoint) {
        var cam = Camera.main; if (cam == null) return null;
        Ray ray = cam.ScreenPointToRay(screenPoint);
        Rigidbody p;
        if (projectiles.Count >= maxProjectiles) { p = projectiles[0]; projectiles.RemoveAt(0); }
        else {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "Projectile";
            go.transform.localScale = Vector3.one * 0.6f;
            if (projectileMaterial != null) go.GetComponent<Renderer>().sharedMaterial = projectileMaterial;
            p = go.AddComponent<Rigidbody>(); p.mass = 4f; p.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
        projectiles.Add(p);
        ResetBody(p, ray.origin + ray.direction * 1.5f, Quaternion.identity);
        p.AddForce(ray.direction * 26f, ForceMode.VelocityChange);
        return p;
    }

    public void ResetAll() {
        ResetBody(ball, ballStart, Quaternion.identity);
        for (int i = 0; i < blocks.Length; i++) ResetBody(blocks[i], starts[i], startRots[i]);
        if (wreckingBall != null) { ResetBody(wreckingBall, wreckStart, wreckRot); wreckingBall.isKinematic = true; }
        foreach (var p in projectiles) if (p != null) Destroy(p.gameObject);
        projectiles.Clear();
        if (slowMo) ToggleSlowMo();
    }

    static void ResetBody(Rigidbody body, Vector3 pos, Quaternion rot) {
        bool wasKinematic = body.isKinematic;
        body.isKinematic = false;
        body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        body.position = pos; body.rotation = rot; body.transform.SetPositionAndRotation(pos, rot);
        body.isKinematic = wasKinematic;
    }

    void Update() {
        int k = 0;
        foreach (var b in blocks) {
            Vector3 p = b.position;
            if (Mathf.Abs(p.x - orbitTarget.x) > platformHalfSize || Mathf.Abs(p.z - orbitTarget.z) > platformHalfSize || p.y < platformTop - 0.5f) k++;
        }
        Knocked = k;
        HandlePointer();
    }

    // ---- input: tap = fire, drag = orbit, pinch/scroll = zoom (works with touch and mouse)
    float GuiScale => Mathf.Max(1f, Screen.width / 700f);
    bool OverHud(Vector2 screen) => (Screen.height - screen.y) < 190f * GuiScale; // IMGUI is top-left origin

    void HandlePointer() {
        if (Input.touchCount >= 2) {
            float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
            if (lastPinch > 0f) { distance = Mathf.Clamp(distance - (d - lastPinch) * 0.02f, 7f, 30f); PlaceCamera(); }
            lastPinch = d; dragging = true; return;
        }
        lastPinch = 0f;
        bool down = Input.touchCount == 1 ? Input.GetTouch(0).phase == TouchPhase.Began : Input.GetMouseButtonDown(0);
        bool held = Input.touchCount == 1 ? Input.GetTouch(0).phase is TouchPhase.Moved or TouchPhase.Stationary : Input.GetMouseButton(0);
        bool up = Input.touchCount == 1 ? Input.GetTouch(0).phase is TouchPhase.Ended : Input.GetMouseButtonUp(0);
        Vector2 pos = Input.touchCount == 1 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        if (down) { pointerDown = pos; dragging = false; }
        if (held && !OverHud(pointerDown)) {
            Vector2 delta = pos - pointerDown;
            if (dragging || delta.magnitude > 18f * GuiScale) {
                dragging = true;
                Vector2 step = Input.touchCount == 1 ? Input.GetTouch(0).deltaPosition : (Vector2)Input.mousePositionDelta;
                yaw += step.x * 0.25f; pitch = Mathf.Clamp(pitch - step.y * 0.2f, 8f, 75f); PlaceCamera();
            }
        }
        if (up && !dragging && !OverHud(pointerDown)) FireAt(pos);
        float scroll = Input.mouseScrollDelta.y;
        if (Mathf.Abs(scroll) > 0.01f) { distance = Mathf.Clamp(distance - scroll, 7f, 30f); PlaceCamera(); }
    }

    void PlaceCamera() {
        var cam = Camera.main; if (cam == null) return;
        Quaternion q = Quaternion.Euler(pitch, yaw, 0f);
        cam.transform.position = orbitTarget + q * new Vector3(0f, 0f, -distance);
        cam.transform.LookAt(orbitTarget);
        // keep the whole scene visible in portrait phones too
        bool portrait = Screen.height > Screen.width;
        cam.fieldOfView = portrait ? 72f : 50f;
        if (portrait) cam.transform.position = orbitTarget + q * new Vector3(0f, 0f, -distance * 1.25f); // dominoes were off-screen
    }

    void OnGUI() {
        float scale = GuiScale;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
        float w = Screen.width / scale;
        float x = 16, bw = (Mathf.Min(w, 700) - 32 - 4 * 8) / 5f;
        // Narrow portrait phones: shrink labels so "Slow-mo" fits a ~70-unit button (was clipped).
        GUI.skin.label.fontSize = bw < 90f ? 16 : 20; GUI.skin.button.fontSize = bw < 90f ? 14 : 19;
        GUI.skin.label.wordWrap = true;
        GUI.Label(new Rect(16, 6, w - 32, 32), $"UNITY • Physics playground   knocked {Knocked}/{blocks.Length}");
        if (GUI.Button(new Rect(x, 44, bw, 56), "Launch")) Launch(); x += bw + 8;
        if (GUI.Button(new Rect(x, 44, bw, 56), "Swing")) Swing(); x += bw + 8;
        if (GUI.Button(new Rect(x, 44, bw, 56), "Blast")) Blast(); x += bw + 8;
        if (GUI.Button(new Rect(x, 44, bw, 56), slowMo ? "Normal" : "Slow-mo")) ToggleSlowMo(); x += bw + 8;
        if (GUI.Button(new Rect(x, 44, bw, 56), "Reset")) ResetAll();
        GUI.Label(new Rect(16, 106, w - 32, 35), "Tap to throw a ball there · drag to orbit · pinch to zoom");
        if (GUI.Button(new Rect(16, 145, Mathf.Min(w - 32, 230), 40), "Orlane Farm Lab")) { if (slowMo) ToggleSlowMo(); UnityEngine.SceneManagement.SceneManager.LoadScene("FarmLab"); }
    }
}
