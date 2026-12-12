using System.Collections.Generic;
using UnityEngine;

public class Snail : MonoBehaviour
{
    public static readonly List<Snail> All = new List<Snail>();

    public Material ghostMaterial;
    public float ghostSize = 1.2f;
    [Range(0.01f, 0.5f)] public float speedFraction = 0.08f;
    public float touchDistance = 0.4f;
    public float wakeDistance = 2f;
    public float repathSeconds = 0.5f;

    const float NodeSize = 0.4f;

    static readonly int[] StepX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    static readonly int[] StepY = { 0, 0, 1, -1, 1, -1, 1, -1 };

    IceGrid ice;
    PlayerMelter player;
    GameTimer timer;
    PlayerSpeech speech;
    Renderer[] body;
    GameObject ghost;
    bool freed;
    bool chasing;

    int size;
    Vector2 origin;
    int[] parent;
    readonly Queue<int> frontier = new Queue<int>();
    float repathTimer;
    Vector3 next;
    bool hasNext;

    public bool Waiting => freed && !chasing;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void Start()
    {
        ice = FindObjectOfType<IceGrid>();
        player = FindObjectOfType<PlayerMelter>();
        timer = FindObjectOfType<GameTimer>();
        speech = FindObjectOfType<PlayerSpeech>();

        body = GetComponentsInChildren<Renderer>();
        ShowBody(false);
        CreateGhost();

        if (ice == null) return;
        origin = ice.MapCenter - Vector2.one * ice.MapRadius;
        size = Mathf.CeilToInt(ice.MapRadius * 2f / NodeSize) + 1;
        parent = new int[size * size];
    }

    void OnDestroy()
    {
        if (ghost != null) Destroy(ghost);
    }

    void Update()
    {
        if (ice == null || player == null) return;

        if (!freed)
        {
            if (!ice.IsSolid(Ground(transform.position))) Free();
            return;
        }

        float gap = Vector2.Distance(Ground(transform.position), Ground(player.transform.position));
        if (!chasing)
        {
            if (gap < wakeDistance) return;
            chasing = true;
            if (speech != null) speech.SaySnail();
        }

        Chase();
        CheckCompanion();

        if (timer != null && Vector2.Distance(Ground(transform.position), Ground(player.transform.position)) <= touchDistance)
            timer.Caught("The snail got you.", "It was slow. It never stopped.");
    }

    Companion companion;

    void CheckCompanion()
    {
        if (companion == null) companion = FindObjectOfType<Companion>();
        if (companion == null || !companion.IsFreed || companion.IsDead) return;

        if (Vector2.Distance(Ground(transform.position), Ground(companion.transform.position)) <= touchDistance)
            companion.Die();
    }

    void Free()
    {
        freed = true;
        ShowBody(true);
        if (ghost != null) Destroy(ghost);
    }

    void Chase()
    {
        repathTimer -= Time.deltaTime;
        if (repathTimer <= 0f || !hasNext)
        {
            repathTimer = repathSeconds;
            hasNext = FindNextStep(out next);
        }

        if (!hasNext) return;

        Vector3 direction = next - transform.position;
        if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);

        float step = player.moveSpeed * speedFraction * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, next, step);
        if ((transform.position - next).sqrMagnitude < 0.0001f) hasNext = false;
    }

    bool FindNextStep(out Vector3 point)
    {
        point = transform.position;

        int mine = NodeAt(Ground(transform.position));
        int goal = NodeAt(Ground(player.transform.position));
        if (mine < 0 || goal < 0) return false;

        if (mine == goal)
        {
            point = new Vector3(player.transform.position.x, transform.position.y, player.transform.position.z);
            return true;
        }

        for (int i = 0; i < parent.Length; i++) parent[i] = -1;
        parent[goal] = goal;
        frontier.Clear();
        frontier.Enqueue(goal);

        while (frontier.Count > 0)
        {
            int node = frontier.Dequeue();
            int x = node % size;
            int y = node / size;

            for (int k = 0; k < 8; k++)
            {
                int nx = x + StepX[k];
                int ny = y + StepY[k];
                if (nx < 0 || ny < 0 || nx >= size || ny >= size) continue;

                int neighbor = ny * size + nx;
                if (parent[neighbor] >= 0) continue;
                if (neighbor != mine && !Open(nx, ny)) continue;
                if (k >= 4 && (!Open(nx, y) || !Open(x, ny))) continue;

                parent[neighbor] = node;
                if (neighbor == mine)
                {
                    Vector2 center = NodeCenter(node % size, node / size);
                    point = new Vector3(center.x, transform.position.y, center.y);
                    return true;
                }
                frontier.Enqueue(neighbor);
            }
        }

        return false;
    }

    bool Open(int x, int y)
    {
        return !ice.IsSolid(NodeCenter(x, y));
    }

    Vector2 NodeCenter(int x, int y)
    {
        return origin + new Vector2(x + 0.5f, y + 0.5f) * NodeSize;
    }

    int NodeAt(Vector2 position)
    {
        int x = Mathf.FloorToInt((position.x - origin.x) / NodeSize);
        int y = Mathf.FloorToInt((position.y - origin.y) / NodeSize);
        if (x < 0 || y < 0 || x >= size || y >= size) return -1;
        return y * size + x;
    }

    static Vector2 Ground(Vector3 point)
    {
        return new Vector2(point.x, point.z);
    }

    void ShowBody(bool show)
    {
        foreach (Renderer part in body) part.enabled = show;
    }

    void CreateGhost()
    {
        if (ghostMaterial == null) return;

        ghost = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ghost.name = "SnailGhost";
        Destroy(ghost.GetComponent<Collider>());
        ghost.transform.position = transform.position + Vector3.up * 0.01f;
        ghost.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ghost.transform.localScale = Vector3.one * ghostSize;

        var renderer = ghost.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = ghostMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }
}
