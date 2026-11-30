
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestAdventure
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        public Camera playerCamera;

        [Header("Movement")]
        public float moveSpeed = 6f;
        public float gravity = -18f;

        [Header("VR Settings")]
        public bool vrMode = false;
        public bool moveRelativeToHead = true;

        [Header("Desktop Look")]
        public float mouseSensitivity = 0.12f;
        public float gamepadLookSensitivity = 120f;

        [Header("Gamepad")]
        [Range(0f, 0.5f)]
        public float moveDeadzone = 0.15f;

        [Range(0f, 0.5f)]
        public float lookDeadzone = 0.15f;

        [Header("Camera Limits")]
        public float minPitch = -75f;
        public float maxPitch = 75f;

        private CharacterController controller;
        private float pitch;
        private float verticalVelocity;

        public bool Locked { get; private set; }

#if UNITY_EDITOR
        private Vector2 debugMove;
        private Vector3 debugDirection;
        private CollisionFlags debugCollision;
        private string debugInput = "None";

        private void OnGUI()
        {
            GUI.Box(
                new Rect(15, 15, 410, 180),
                "PlayerController Debug"
            );

            GUI.Label(
                new Rect(30, 45, 390, 25),
                "Locked: " + Locked +
                " | TimeScale: " + Time.timeScale
            );

            GUI.Label(
                new Rect(30, 70, 390, 25),
                "Grounded: " +
                (controller != null && controller.isGrounded)
            );

            GUI.Label(
                new Rect(30, 95, 390, 25),
                "Input: " + debugInput +
                " | Move: " + debugMove
            );

            GUI.Label(
                new Rect(30, 120, 390, 25),
                "Direction: " + debugDirection
            );

            GUI.Label(
                new Rect(30, 145, 390, 25),
                "Collision: " + debugCollision +
                " | Position: " + transform.position
            );
        }
#endif

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (playerCamera == null)
                playerCamera = GetComponentInChildren<Camera>();
        }

        private void Start()
        {
            // 滑鼠鎖定交由 GameUIController 處理
        }

        public void SetLocked(bool value)
        {
            Locked = value;

            Cursor.lockState = value
                ? CursorLockMode.None
                : CursorLockMode.Locked;

            Cursor.visible = value;

#if UNITY_EDITOR
            Debug.Log(
                "[PlayerController] SetLocked = " + value
            );
#endif
        }

        private void Update()
        {
            if (Locked || Time.timeScale <= 0f)
                return;

            Vector2 move = Vector2.zero;
            Vector2 mouseLook = Vector2.zero;
            Vector2 padLook = Vector2.zero;

#if UNITY_EDITOR
            debugInput = "None";
#endif

            // 鍵盤 WASD
            if (Keyboard.current != null)
            {
                Keyboard keyboard = Keyboard.current;

                move = new Vector2(
                    (keyboard.dKey.isPressed ? 1f : 0f) -
                    (keyboard.aKey.isPressed ? 1f : 0f),

                    (keyboard.wKey.isPressed ? 1f : 0f) -
                    (keyboard.sKey.isPressed ? 1f : 0f)
                );

#if UNITY_EDITOR
                if (move.sqrMagnitude > 0f)
                {
                    debugInput = "Keyboard";

                    if (keyboard.wKey.wasPressedThisFrame)
                    {
                        Debug.Log(
                            "[PlayerController] W 已按下，Move = " + move
                        );
                    }
                }
#endif
            }

            // 滑鼠
            if (Mouse.current != null)
            {
                mouseLook = Mouse.current.delta.ReadValue();
            }

            // P201BK 手把
            if (Gamepad.current != null)
            {
                Gamepad pad = Gamepad.current;

                Vector2 stickMove = pad.leftStick.ReadValue();

                if (stickMove.magnitude > moveDeadzone)
                {
                    move = stickMove;

#if UNITY_EDITOR
                    debugInput = "Gamepad";
#endif
                }

                Vector2 stickLook = pad.rightStick.ReadValue();

                if (stickLook.magnitude > lookDeadzone)
                {
                    padLook = stickLook;
                }
            }

            // 桌面模式才由程式控制視角
            if (!vrMode)
            {
                UpdateDesktopLook(mouseLook, padLook);
            }

            // VR 模式使用 Cardboard 追蹤的頭部方向
            Vector3 direction = GetMoveDirection(move);

            Vector3 horizontalVelocity =
                direction * moveSpeed;

            if (controller.isGrounded &&
                verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity =
                horizontalVelocity +
                Vector3.up * verticalVelocity;

            CollisionFlags collision =
                controller.Move(velocity * Time.deltaTime);

#if UNITY_EDITOR
            debugMove = move;
            debugDirection = direction;
            debugCollision = collision;
#endif
        }

        private void UpdateDesktopLook(
            Vector2 mouseLook,
            Vector2 padLook)
        {
            float yawInput =
                mouseLook.x * mouseSensitivity +
                padLook.x *
                gamepadLookSensitivity * Time.deltaTime;

            float pitchInput =
                mouseLook.y * mouseSensitivity +
                padLook.y *
                gamepadLookSensitivity * Time.deltaTime;

            transform.Rotate(
                Vector3.up,
                yawInput,
                Space.Self
            );

            pitch = Mathf.Clamp(
                pitch - pitchInput,
                minPitch,
                maxPitch
            );

            if (playerCamera != null)
            {
                playerCamera.transform.localRotation =
                    Quaternion.Euler(pitch, 0f, 0f);
            }
        }

        private Vector3 GetMoveDirection(Vector2 move)
        {
            Vector3 forward;
            Vector3 right;

            if (vrMode &&
                moveRelativeToHead &&
                playerCamera != null)
            {
                forward = Vector3.ProjectOnPlane(
                    playerCamera.transform.forward,
                    Vector3.up
                );

                if (forward.sqrMagnitude < 0.001f)
                {
                    forward = transform.forward;
                }

                forward.Normalize();

                right = Vector3.Cross(
                    Vector3.up,
                    forward
                ).normalized;
            }
            else
            {
                forward = transform.forward;
                right = transform.right;
            }

            Vector3 direction =
                right * move.x +
                forward * move.y;

            return Vector3.ClampMagnitude(direction, 1f);
        }
    }
}
