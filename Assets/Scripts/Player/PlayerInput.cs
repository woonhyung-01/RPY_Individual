using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput : MonoBehaviour
{
    public float Move { get; private set; }
    public float Side { get; private set; }

    private InputAction moveAction;

    private void Awake()
    {
        CreateMoveAction();
    }

    private void OnEnable()
    {
        ResetInput();
        if (moveAction != null)
        {
            moveAction.Enable();
        }
    }

    private void OnDisable()
    {
        if (moveAction != null)
        {
            moveAction.Disable();
        }
        ResetInput();
    }

    private void Update()
    {
        if (moveAction == null) return;

        Vector2 inputVector = moveAction.ReadValue<Vector2>();
        Side = Mathf.Abs(inputVector.x) > 0.01f ? Mathf.Sign(inputVector.x) : 0f;
        Move = Mathf.Abs(inputVector.y) > 0.01f ? Mathf.Sign(inputVector.y) : 0f;
    }

    private void CreateMoveAction()
    {
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");
    }

    private void ResetInput()
    {
        Move = 0f;
        Side = 0f;
    }
}