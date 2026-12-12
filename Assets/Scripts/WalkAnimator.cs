using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class WalkAnimator : MonoBehaviour
{
    public string darkState = "WalkAnimation";
    public string lanternState = "LanternWalk";
    public string backpackDarkState = "BackpackWalk";
    public string backpackLanternState = "BackpackLanternWalk";

    Animator animator;
    SpriteRenderer sprite;
    PlayerMelter player;
    Inventory inventory;
    string playing;

    void Awake()
    {
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        player = GetComponentInParent<PlayerMelter>();
        inventory = GetComponentInParent<Inventory>();
    }

    void Update()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");
        bool walking = !MapViewer.IsOpen && Time.timeScale > 0f && (x != 0f || y != 0f);

        if (walking && x != 0f) sprite.flipX = x < 0f;

        bool lantern = player != null && player.LanternOn;
        bool backpack = inventory != null && inventory.Slots != null && inventory.Slots.Length > inventory.startingSlots;
        string state = backpack ? (lantern ? backpackLanternState : backpackDarkState) : (lantern ? lanternState : darkState);
        animator.speed = walking ? 1f : 0f;

        if (!walking || state != playing)
        {
            animator.Play(state, 0, 0f);
            playing = state;
        }
    }
}
