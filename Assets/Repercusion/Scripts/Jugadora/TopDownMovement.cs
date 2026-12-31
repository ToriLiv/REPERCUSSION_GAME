using UnityEngine;
using UnityEngine.Serialization;
#if ENABLE_INPUT_SYSTEM //---keyboard classes new input system
using UnityEngine.InputSystem;
#endif
//---object -> player
//--other components -> rigidbody, animator, boxcollider, sprite renderer, footstepes, footmaker, directionsprites, ecolight
[RequireComponent(typeof(Rigidbody2D))] //---for wall collision
//--monobehaviour means you can drag an object in unity

//--movement of echo with keyboard, saves last direction so that DirectionSprites knows where to look.
public class TopDownMovement : MonoBehaviour
{

//-----title in inspector - header
    [Header("Movement")]
    //---formelyserializedas is a tag it doesn't change the name of the variable but it allows to change the name in the inspector without losing the reference
    [FormerlySerializedAs("velocidad")] public float speed = 4f;

    private Rigidbody2D rigidBody;
    private Animator animator;
    //--vector uses (x,y)                  
    private Vector2 input;
    private Vector2 direction = Vector2.down;

    //--where she looks comes from the keys, not from physics pushes
    //----calculates direction 
    //--=> - means return this
    public Vector2 LastDirection => direction;
    //--sqrMagnitude measures how long is the vecor uses 0.01 cause a joystick is never 0
    public bool IsMoving => input.sqrMagnitude > 0.01f;

    //--playtest bot -- automatically testing 
    public static Vector2? BotInput;

//--unity calls it just one time, before start, for references
    private void Awake()
    {
        //--variables
        rigidBody = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>();
        rigidBody.gravityScale = 0f;                   
        rigidBody.freezeRotation = true;
    }

//---unity calls it each frame (60 times per second)
    private void Update()
    {
        input = BotInput ?? ReadInput(); //---if bot is null, read the input
        if (input.sqrMagnitude > 1f) input.Normalize();  //--diagonal movement normalization 
        if (input.sqrMagnitude > 0.01f) direction = input; //---if the player is moving, remember direction
        UpdateAnimator();
    }

//--calculates the physics of the player
    private void FixedUpdate()
    {
        Vector2 velocity = input * speed;
        #if UNITY_6000_0_OR_NEWER //---newer unity versions use linearVelocity instead of velocity
                rigidBody.linearVelocity = velocity;
        #else
                rigidBody.velocity = velocity;
        #endif
    }

//--reads the input from the keyboard, returns a vector with the direction
    private Vector2 ReadInput()
    {
        #if ENABLE_INPUT_SYSTEM
                var key = Keyboard.current;
                if (key == null) return Vector2.zero;
                float vectorX = ((key.dKey.isPressed || key.rightArrowKey.isPressed) ? 1f : 0f)
                        - ((key.aKey.isPressed || key.leftArrowKey.isPressed) ? 1f : 0f);
                float vectorY = ((key.wKey.isPressed || key.upArrowKey.isPressed) ? 1f : 0f)
                        - ((key.sKey.isPressed || key.downArrowKey.isPressed) ? 1f : 0f);
                return new Vector2(vectorX, vectorY);
        #else
                return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); //--old input system
        #endif
    }

//--updates the animator with the current movement and direction
    private void UpdateAnimator()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return; //--if no animator, do nothing
        bool itMoves = input.sqrMagnitude > 0.01f; //--if the player is moving
        animator.SetBool("IsMoving", itMoves);
        animator.SetFloat("MoveX", itMoves ? input.x : direction.x);
        animator.SetFloat("MoveY", itMoves ? input.y : direction.y);
    }
}
