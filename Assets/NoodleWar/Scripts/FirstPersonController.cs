using UnityEngine;
using UnityEngine.InputSystem;

namespace NoodleWar
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform view;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 7f;
        [SerializeField, Min(0f)] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -20f;

        [Header("Look")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.12f;
        [SerializeField, Min(0f)] private float stickLookSpeed = 140f;

        private CharacterController controller;
        private NoodleInventory inventory;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction sprintAction;
        private float pitch;
        private float verticalSpeed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            inventory = GetComponent<NoodleInventory>();
        }

        private void Start()
        {
            var actions = GetComponent<PlayerInput>().actions;
            moveAction = actions.FindAction("Player/Move", true);
            lookAction = actions.FindAction("Player/Look", true);
            jumpAction = actions.FindAction("Player/Jump", true);
            sprintAction = actions.FindAction("Player/Sprint", true);
            NookoSettings.ApplyCamera(view ? view.GetComponent<Camera>() : null);
            SetCursorCaptured(true);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Online.PracticeReturn.Toggle();
            if (Online.PracticeReturn.Open) return;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                    SetCursorCaptured(true);

                Move(Vector2.zero, false, false, Time.deltaTime);
                return;
            }

            var look = lookAction.ReadValue<Vector2>();
            float lookScale = lookAction.activeControl?.device is Pointer
                ? NookoSettings.MouseSensitivity
                : stickLookSpeed * Time.deltaTime;
            look *= lookScale;
            if (NookoSettings.InvertY) look.y = -look.y;
            Look(look);

            Move(moveAction.ReadValue<Vector2>(), sprintAction.IsPressed(),
                jumpAction.WasPressedThisFrame(), Time.deltaTime);
        }

        private void Look(Vector2 degrees)
        {
            transform.Rotate(0f, degrees.x, 0f);
            pitch = Mathf.Clamp(pitch - degrees.y, -85f, 85f);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move(Vector2 input, bool sprint, bool jump, float deltaTime)
        {
            Vector2 direction = Vector2.ClampMagnitude(input, 1f);
            Vector3 planar = transform.right * direction.x + transform.forward * direction.y;
            float speed = sprint ? sprintSpeed : moveSpeed;
            if (inventory != null) speed *= inventory.SpeedMultiplier;

            if (controller.isGrounded)
            {
                verticalSpeed = -2f;
                if (jump)
                    verticalSpeed = Mathf.Sqrt(jumpHeight * (inventory != null ? inventory.JumpMultiplier : 1f) * -2f * gravity);
            }

            verticalSpeed += gravity * deltaTime;
            Vector3 velocity = planar * speed + Vector3.up * verticalSpeed;
            CollisionFlags flags = controller.Move(velocity * deltaTime);

            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
        }

        public void ResetPose(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            pitch = 0f;
            verticalSpeed = 0f;
            view.localRotation = Quaternion.identity;
            controller.enabled = true;
        }

        private void OnDisable()
        {
            SetCursorCaptured(false);
        }

        private static void SetCursorCaptured(bool captured)
        {
            Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !captured;
        }
    }
}




