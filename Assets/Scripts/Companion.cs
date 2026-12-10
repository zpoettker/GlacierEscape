using System.Collections.Generic;
using UnityEngine;

public class Companion : MonoBehaviour
{
    public Material ghostMaterial;
    public float ghostSize = 1.2f;
    public float followDistance = 0.8f;
    public float moveSpeed = 4.5f;

    public bool IsFreed { get; private set; }
    public bool IsDead { get; private set; }

    const float CrumbSpacing = 0.2f;

    readonly Queue<Vector3> trail = new Queue<Vector3>();
    Vector3 lastCrumb;
    IceGrid ice;
    Transform player;
    Renderer[] body;
    GameObject ghost;

    void Start()
    {
        ice = FindObjectOfType<IceGrid>();
        PlayerMelter melter = FindObjectOfType<PlayerMelter>();
        if (melter != null) player = melter.transform;

        body = GetComponentsInChildren<Renderer>();
        ShowBody(false);
        CreateGhost();
    }

    void Update()
    {
        if (IsDead || ice == null || player == null) return;

        if (!IsFreed)
        {
            if (!ice.IsSolid(new Vector2(transform.position.x, transform.position.z))) Free();
            return;
        }

        Follow();
    }

    public void Die()
    {
        if (IsDead || !IsFreed) return;
        IsDead = true;
        trail.Clear();

        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 90f);
        Vector3 scale = transform.localScale;
        transform.localScale = new Vector3(scale.x * 0.55f, scale.y, scale.z);

        foreach (Renderer part in body)
            if (part.material.HasProperty("_Color")) part.material.color = new Color(0.45f, 0.5f, 0.62f, 1f);

        PlayerSpeech speech = FindObjectOfType<PlayerSpeech>();
        if (speech != null) speech.SayCompanionDied();
    }

    void Free()
    {
        IsFreed = true;
        ShowBody(true);
        if (ghost != null) Destroy(ghost);
        PlayerSpeech speech = FindObjectOfType<PlayerSpeech>();
        if (speech != null) speech.SayCompanion();
        lastCrumb = Flat(player.position);
        trail.Enqueue(lastCrumb);
    }

    void Follow()
    {
        Vector3 target = Flat(player.position);
        if (Vector3.Distance(target, lastCrumb) >= CrumbSpacing)
        {
            trail.Enqueue(target);
            lastCrumb = target;
        }

        float gap = Vector3.Distance(transform.position, target);
        if (gap <= followDistance)
        {
            trail.Clear();
            lastCrumb = target;
            return;
        }

        if (trail.Count == 0) trail.Enqueue(target);

        float speed = gap > followDistance * 4f ? moveSpeed * 1.5f : moveSpeed;
        float step = speed * Time.deltaTime;

        while (step > 0f && trail.Count > 0)
        {
            Vector3 next = trail.Peek();
            float distance = Vector3.Distance(transform.position, next);

            Vector3 direction = next - transform.position;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);

            transform.position = Vector3.MoveTowards(transform.position, next, step);
            if (distance > step) break;

            step -= distance;
            trail.Dequeue();
        }
    }

    Vector3 Flat(Vector3 point)
    {
        return new Vector3(point.x, transform.position.y, point.z);
    }

    void ShowBody(bool show)
    {
        foreach (Renderer part in body) part.enabled = show;
    }

    void CreateGhost()
    {
        if (ghostMaterial == null) return;

        ghost = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ghost.name = "CompanionGhost";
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
