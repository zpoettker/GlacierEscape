using UnityEngine;

public class ExitZone : MonoBehaviour
{
    public PlayerMelter player;
    public GameTimer timer;
    public IceGrid ice;
    [Tooltip("The player escapes by walking inside this circle once its ice is melted, in world units")]
    public float radius = 1.2f;

    void Start()
    {
        if (player == null) player = FindObjectOfType<PlayerMelter>();
        if (timer == null) timer = FindObjectOfType<GameTimer>();
        if (ice == null) ice = FindObjectOfType<IceGrid>();
    }

    void Update()
    {
        if (player == null || timer == null) return;

        Vector2 exit = new Vector2(transform.position.x, transform.position.z);
        if (ice != null && ice.IsSolid(exit)) return;

        Vector2 me = new Vector2(player.transform.position.x, player.transform.position.z);
        if (Vector2.Distance(me, exit) <= radius) timer.Win();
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
