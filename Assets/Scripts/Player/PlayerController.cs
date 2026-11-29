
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
        }

        private void Update()
        {
            if (Locked || Time.timeScale <= 0f)
                return;

            Vector2 move = Vector2.zero;
            Vector2 mouseLook = Vector2.zero;
            Vector2 padLook = Vector2.zero;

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
                }

                Vector2 stickLook = pad.rightStick.ReadValue();

                if (stickLook.magnitude > lookDeadzone)
                {
                    padLook = stickLook;
                }
            }

            // 只有桌面模式才由程式控制視角
            if (!vrMode)
            {
                UpdateDesktopLook(mouseLook, padLook);
            }

            // VR 模式由 Cardboard 追蹤 Camera 旋轉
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

            controller.Move(velocity * Time.deltaTime);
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
                // 使用頭部的水平方向移動
                // 忽略抬頭、低頭的垂直角度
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
