using UnityEngine;
using UnityEngine.InputSystem;

namespace FoodTruckHustle
{
    /// <summary>
    /// First-person player movement & mouse look using InputSystem_Actions.
    /// Automatically locks movement and camera when GameState != Prep &amp;&amp; != Open, or when UI (Phone) is open.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFPSController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] float walkSpeed = 2.4f;
        [SerializeField] float sprintSpeed = 3.5f;
        [SerializeField] float gravity = -14f;

        [Header("Look")]
        [SerializeField] float mouseSensitivity = 0.14f;
        [SerializeField] float minPitch = -78f;
        [SerializeField] float maxPitch = 78f;

        [Header("State")]
        [SerializeField] GameState initialState = GameState.Prep;

        CharacterController controller;
        InputAction moveAction;
        InputAction lookAction;
        InputAction sprintAction;
        InputAction pauseAction;

        GameState currentState;
        float pitch;
        float verticalVelocity;
        bool uiModalOpen;
        bool manualCursorUnlock;
        float speedMultiplier = 1f;

        public bool ControlsEnabled =>
            (currentState == GameState.Prep || currentState == GameState.Open) && !uiModalOpen && !manualCursorUnlock;

        public float SpeedMultiplier
        {
            get => speedMultiplier;
            set => speedMultiplier = Mathf.Max(0.25f, value);
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            currentState = initialState;

            if (cameraPivot == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }

            if (inputActions != null)
            {
                var playerMap = inputActions.FindActionMap("Player", true);
                moveAction = playerMap.FindAction("Move", false);
                lookAction = playerMap.FindAction("Look", false);
                sprintAction = playerMap.FindAction("Sprint", false);
                pauseAction = playerMap.FindAction("Pause", false);
            }
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += OnGameStateChanged;
            moveAction?.Enable();
            lookAction?.Enable();
            sprintAction?.Enable();
            pauseAction?.Enable();
            ApplyCursorState();
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= OnGameStateChanged;
            moveAction?.Disable();
            lookAction?.Disable();
            sprintAction?.Disable();
            pauseAction?.Disable();
        }

        void Start()
        {
            if (cameraPivot != null)
            {
                float x = cameraPivot.localEulerAngles.x;
                pitch = x > 180f ? x - 360f : x;
            }
            ApplyCursorState();
        }

        void Update()
        {
            if (pauseAction != null && pauseAction.WasPressedThisFrame() && !uiModalOpen)
            {
                manualCursorUnlock = !manualCursorUnlock;
                ApplyCursorState();
            }

            // Clicking back into the Game view re-locks cursor during gameplay when no UI modal is open.
            if (manualCursorUnlock && !uiModalOpen && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                manualCursorUnlock = false;
                ApplyCursorState();
            }

            if (!ControlsEnabled) return;

            HandleLook();
            HandleMove();
        }

        public void SetUIModalOpen(bool isOpen)
        {
            uiModalOpen = isOpen;
            if (!isOpen) manualCursorUnlock = false;
            ApplyCursorState();
        }

        void OnGameStateChanged(GameState state)
        {
            currentState = state;
            if (state == GameState.Prep || state == GameState.Open)
                manualCursorUnlock = false;
            ApplyCursorState();
        }

        void HandleLook()
        {
            if (lookAction == null) return;
            Vector2 delta = lookAction.ReadValue<Vector2>();
            if (delta.sqrMagnitude < 0.00001f) return;

            transform.Rotate(Vector3.up, delta.x * mouseSensitivity);
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);

            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void HandleMove()
        {
            Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            bool sprinting = sprintAction != null && sprintAction.IsPressed();
            float speed = (sprinting ? sprintSpeed : walkSpeed) * speedMultiplier;

            Vector3 move = (transform.right * input.x + transform.forward * input.y);
            if (move.sqrMagnitude > 1f) move.Normalize();

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = move * speed + Vector3.up * verticalVelocity;
            controller.Move(velocity * Time.deltaTime);
        }

        void ApplyCursorState()
        {
            bool lockCursor = ControlsEnabled;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }
    }
}
