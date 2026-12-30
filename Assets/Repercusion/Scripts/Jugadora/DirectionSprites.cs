using UnityEngine;

//--animation with sprites depending on direction of movement witohout using an animator controller. This script requires a SpriteRenderer component to work properly.
[RequireComponent(typeof(SpriteRenderer))]
public class DirectionSprites : MonoBehaviour
{
    [Header("Walk frames, in order (4 per direction)")]
    public Sprite[] front;       //--walk down
    public Sprite[] back;        //--walk up
    public Sprite[] right;       //--walk right
    public Sprite[] left;        //--walk left

    [Header("Settings")]
    public float squarePerSecond = 8f;

    private const float GraceTime = 0.08f;   //----avoid flickering when changing direction

    private SpriteRenderer sr;
    private Vector2 lastPosition;
    private Sprite[] current;
    private float time;
    private float withoutMovement = 10f;
    private TopDownMovement movement;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        lastPosition = transform.position;
        current = front;
    }

    private void LateUpdate()
    {
        Vector2 pos = transform.position;
        Vector2 delta = pos - lastPosition;
        lastPosition = pos;

        //--the player: direction comes from the keys (bumping into walls never turns her)
        if (movement == null) movement = GetComponentInParent<TopDownMovement>();
        if (movement != null)
        {
            if (movement.IsMoving) withoutMovement = 0f; else withoutMovement += Time.deltaTime;
            Vector2 d = movement.LastDirection;
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) current = d.x > 0f ? right : left;
            else current = d.y > 0f ? back : front;
        }
        //--echoes and others: direction from their movement
        else if (delta.sqrMagnitude > 0.00001f)
        {
            withoutMovement = 0f;
            //--tiny pushes (bumping into a wall or prop) don't change where she is looking
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (speed < 1f) { }
            else if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                current = delta.x > 0f ? right : left;
            else
                current = delta.y > 0f ? back : front;
        }
        else
        {
            withoutMovement += Time.deltaTime;
        }

        if (current == null || current.Length == 0) return;

        if (withoutMovement < GraceTime)                       //--walk
        {
            time += Time.deltaTime * squarePerSecond;
            sr.sprite = current[(int)time % current.Length];
        }
        else                                               //--idle
        {
            time = 0f;
            sr.sprite = current[0];
        }
    }
}
