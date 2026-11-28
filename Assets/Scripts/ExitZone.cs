using UnityEngine;

public class ExitZone : MonoBehaviour
{
    public PlayerMelter player;
    public GameTimer timer;
    public IceGrid ice;
    [Tooltip("How close along the wall, in world units, the player has to be to this exit's spot on the wall")]
    public float radius = 1.2f;
    [Tooltip("How close to the wall the player has to be to count as touching it, in world units")]
    public float touchTolerance = 0.15f;

    void Start()
    {
        if (player == null) player = FindObjectOfType<PlayerMelter>();
        if (timer == null) timer = FindObjectOfType<GameTimer>();
        if (ice == null) ice = FindObjectOfType<IceGrid>();
    }

    public bool IsOpen { get; private set; }

    void Update()
    {
        if (ice == null)
        {
            IsOpen = false;
            return;
        }

        Vector2 exit = new Vector2(transform.position.x, transform.position.z);

        Vector2 center = ice.MapCenter;
        Vector2 direction = (exit - center).normalized;
        Vector2 wallPoint = center + direction * ice.MapRadius;

        IsOpen = !ice.IsSolid(center + direction * (ice.MapRadius - 1f));

        if (player == null || timer == null) return;

        Vector2 me = new Vector2(player.transform.position.x, player.transform.position.z);
        bool touchingWall = (me - center).magnitude >= ice.MapRadius - player.bodyRadius - touchTolerance;

        if (touchingWall && Vector2.Distance(me, wallPoint) <= radius) timer.Win();
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Vector3 c = transform.position;
        Vector3 prev = c + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= 64; i++)
        {
            float a = i / 64f * Mathf.PI * 2f;
            Vector3 next = c + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
