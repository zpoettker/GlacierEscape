using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CreatureSprite : MonoBehaviour
{
    public float tilt = 50f;

    SpriteRenderer sprite;
    Companion companion;
    Vector3 offset;
    float lastX;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        companion = GetComponentInParent<Companion>();
        offset = transform.localPosition;
        lastX = transform.parent.position.x;
    }

    void LateUpdate()
    {
        bool dead = companion != null && companion.IsDead;

        float x = transform.parent.position.x;
        if (!dead && Mathf.Abs(x - lastX) > 0.0001f) sprite.flipX = x < lastX;
        lastX = x;

        transform.position = transform.parent.position + offset;
        transform.rotation = Quaternion.Euler(tilt, 0f, dead ? 90f : 0f);
    }
}
