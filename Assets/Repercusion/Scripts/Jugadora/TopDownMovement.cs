using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM //--keyboard classes of the new Input System
using UnityEngine.InputSystem;
#endif

//--╔══════════════════════════════════════════════════════════════════════════╗
//--║  TopDownMovement                                                         ║
//--╠══════════════════════════════════════════════════════════════════════════╣
//--║  OBJECT: Player                                                          ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  COMPONENTS:                                                             ║
//--║    Rigidbody2D · Animator · BoxCollider2D · SpriteRenderer               ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  WORKS WITH:                                                             ║
//--║    DirectionSprites ...... reads LastDirection to face the right way     ║
//--║    Footsteps ............. sounds while she moves                        ║
//--║    FootMarker ............ feet point (plates, fire)                     ║
//--║    EcoLight .............. her sanity, on the same object                ║
//--║    PlaytestBot ........... walks for her through BotInput                ║
//--╟──────────────────────────────────────────────────────────────────────────╢
//--║  WHAT IT DOES: moves Eco with the keyboard                               ║
//--║    · WASD or arrows, diagonals not faster                                ║
//--║    · moves with physics so walls stop her                                ║
//--║    · remembers the last direction, so DirectionSprites knows where       ║
//--║      she looks even when she stops                                       ║
//--╚══════════════════════════════════════════════════════════════════════════╝

//--RequireComponent: Unity adds a Rigidbody2D if it's missing (we need it to collide with walls)
[RequireComponent(typeof(Rigidbody2D))]
//--MonoBehaviour: a script you can attach to an object in Unity
public class TopDownMovement : MonoBehaviour
{
    //--[Header] writes a title in the Inspector
    [Header("Movement")]
    //--FormerlySerializedAs: the field was called "velocidad"; this keeps the value saved in the scene after the rename
    [FormerlySerializedAs("velocidad")] public float speed = 4f;

    //--below this length the input counts as "not moving" (a joystick is never exactly 0)
    private const float Move = 0.01f;

    //--Animator parameter names - string to hash is faster than using strings directly
    //--static means "shared by all instances of this class": only one copy of these variables exists, not one per Eco
    private static readonly int Moving = Animator.StringToHash("IsMoving");
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveY = Animator.StringToHash("MoveY");

    //--variables
    private Rigidbody2D rigidBody;
    private Animator animator;
    private Vector2 input;                       //--keys pressed this frame, as (x, y)
    private Vector2 direction = Vector2.down;    //--last direction she walked (starts looking down)

    //--"=>" means "return this": read-only properties other scripts use
    //--where she looks comes from the keys, not from physics pushes
    public Vector2 LastDirection => direction;
    //--sqrMagnitude = length squared of the vector 
    public bool IsMoving => input.sqrMagnitude > Move;

    //--the playtest bot writes here to walk for her; null = read the real keyboard
    public static Vector2? BotInput;

    //--the project enters Play without reloading scripts, so static values survive between plays.
    //--if a bot run was stopped mid-walk, BotInput stayed set and Eco walked by herself: clear it on every Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    
    //---erases bot input when the game starts, so Eco doesn't walk by herself if a bot run was stopped mid-walk
    private static void ResetBotInput() { BotInput = null; }

    //--Awake: Unity calls it once, before start, saves rigidbody and animator, sets gravity to 0 so she doesn't fall, freezes rotation so walls don't spin her
    private void Awake()
    {
        rigidBody = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        rigidBody.gravityScale = 0f;      //--top-down: no gravity
        rigidBody.freezeRotation = true;  //--walls can't spin her
    }

    //--Update: every frame. Reads the keys and updates the animation
    private void Update()
    {
        input = BotInput ?? ReadInput();              //--"??": if BotInput is null, use the keyboard
        if (input.sqrMagnitude > 1f) input.Normalize(); //--diagonals aren't faster than straight lines
        if (IsMoving) direction = input;               //--remember where she was going
        UpdateAnimator();
    }

    //--FixedUpdate: physics steps (fixed rate) direction x speed . Moves the body so walls stop her
    private void FixedUpdate()
    {
        Vector2 velocity = input * speed;
        #if UNITY_6000_0_OR_NEWER //--Unity 6 renamed velocity to linearVelocity
                rigidBody.linearVelocity = velocity;
        #else
                rigidBody.velocity = velocity;
        #endif
    }

    //--WASD or arrows -> a vector like (1, 0) right, (0, 1) up, (1, 1) diagonal, or (0, 0) standing still
    private Vector2 ReadInput()
    {
        #if ENABLE_INPUT_SYSTEM
                Keyboard key = Keyboard.current;
                if (key == null) return Vector2.zero;   //--no keyboard connected
                float x = Axis(key.dKey.isPressed || key.rightArrowKey.isPressed, key.aKey.isPressed || key.leftArrowKey.isPressed);
                float y = Axis(key.wKey.isPressed || key.upArrowKey.isPressed, key.sKey.isPressed || key.downArrowKey.isPressed);
                return new Vector2(x, y);
                #else
                        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); //--old Input Manager
        #endif
    }

    //--one axis from two keys: positive key = +1, negative key = -1, both or none = 0
    private static float Axis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }

    //--sends the movement to the Animator: walking or standing, and which way
    private void UpdateAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return; //--no animations set up
        bool moving = IsMoving;
        animator.SetBool(Moving, moving);
        //--while standing, keep the last direction so she doesn't snap to facing down
        animator.SetFloat(MoveX, moving ? input.x : direction.x);
        animator.SetFloat(MoveY, moving ? input.y : direction.y);
    }
}
