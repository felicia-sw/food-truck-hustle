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
        [SerializeField] float crouchSpeed = 1.4f;
        [SerializeField] float gravity = -14f;

        [Header("Crouch")]
        [SerializeField] float standHeight = 1.66f;
        [SerializeField] float crouchHeight = 1.05f;
        [SerializeField] float standCameraY = 1.38f;
        [SerializeField] float crouchCameraY = 0.65f;
        [SerializeField] float crouchTransitionSpeed = 10f;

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
        InputAction crouchAction;
        InputAction pauseAction;

        Camera playerCamera;
        GameState currentState;
        float pitch;
        float verticalVelocity;
        bool isCrouching;
        bool uiModalOpen;
        bool manualCursorUnlock;
        float speedMultiplier = 1f;

        public bool IsCrouching => isCrouching;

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

            playerCamera = GetComponentInChildren<Camera>();
            if (cameraPivot == null && playerCamera != null)
                cameraPivot = playerCamera.transform;

            if (inputActions != null)
            {
                var playerMap = inputActions.FindActionMap("Player", true);
                moveAction = playerMap.FindAction("Move", false);
                lookAction = playerMap.FindAction("Look", false);
                sprintAction = playerMap.FindAction("Sprint", false);
                crouchAction = playerMap.FindAction("Crouch", false);
                pauseAction = playerMap.FindAction("Pause", false);
            }
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += OnGameStateChanged;
            GameSettings.OnSettingsChanged += ApplyCameraSettings;
            moveAction?.Enable();
            lookAction?.Enable();
            sprintAction?.Enable();
            crouchAction?.Enable();
            pauseAction?.Enable();
            ApplyCursorState();
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= OnGameStateChanged;
            GameSettings.OnSettingsChanged -= ApplyCameraSettings;
            moveAction?.Disable();
            lookAction?.Disable();
            sprintAction?.Disable();
            crouchAction?.Disable();
            pauseAction?.Disable();
        }

        void Start()
        {
            if (cameraPivot != null)
            {
                float x = cameraPivot.localEulerAngles.x;
                pitch = x > 180f ? x - 360f : x;
            }
            ApplyCameraSettings();
            ApplyCursorState();
        }

        void ApplyCameraSettings()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera != null)
                playerCamera.fieldOfView = GameSettings.FieldOfView;
        }

        void Update()
        {
            // Only allow standalone manual cursor toggle when GameManager is not present (e.g. Test_Player sandbox).
            // When GameManager exists, it owns ESC (Pause/Resume/Close Phone/Close Modal) and cursor locking.
            if (GameManager.Instance == null && pauseAction != null && pauseAction.WasPressedThisFrame() && !uiModalOpen && Time.frameCount != lastModalOrStateChangeFrame)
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

            HandleCrouch();
            HandleLook();
            HandleMove();
        }

        int lastModalOrStateChangeFrame = -1;

        public void SetUIModalOpen(bool isOpen)
        {
            uiModalOpen = isOpen;
            lastModalOrStateChangeFrame = Time.frameCount;
            if (!isOpen) manualCursorUnlock = false;
            ApplyCursorState();
        }

        void OnGameStateChanged(GameState state)
        {
            currentState = state;
            lastModalOrStateChangeFrame = Time.frameCount;
            if (state == GameState.Prep || state == GameState.Open)
                manualCursorUnlock = false;
            ApplyCursorState();
        }

        void HandleLook()
        {
            if (lookAction == null) return;
            Vector2 delta = lookAction.ReadValue<Vector2>();
            if (delta.sqrMagnitude < 0.00001f) return;

            float sens = mouseSensitivity * GameSettings.MouseSensitivity;
            float ySign = GameSettings.InvertY ? 1f : -1f;
            transform.Rotate(Vector3.up, delta.x * sens);
            pitch = Mathf.Clamp(pitch + delta.y * sens * ySign, minPitch, maxPitch);

            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void HandleCrouch()
        {
            bool togglePressed = (crouchAction != null && crouchAction.WasPressedThisFrame())
                || (Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame);
            if (togglePressed)
                isCrouching = !isCrouching;

            float targetHeight = isCrouching ? crouchHeight : standHeight;
            float targetCamY = isCrouching ? crouchCameraY : standCameraY;
            float t = Mathf.Clamp01(crouchTransitionSpeed * Time.deltaTime);

            if (controller != null)
            {
                float newHeight = Mathf.Lerp(controller.height, targetHeight, t);
                controller.height = newHeight;
                controller.center = new Vector3(0f, newHeight * 0.5f, 0f);
            }

            if (cameraPivot != null)
            {
                Vector3 lp = cameraPivot.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetCamY, t);
                cameraPivot.localPosition = lp;
            }
        }

        void HandleMove()
        {
            Vector2 input = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            bool sprinting = !isCrouching && sprintAction != null && sprintAction.IsPressed();
            float baseSpeed = isCrouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
            float speed = baseSpeed * speedMultiplier;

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
