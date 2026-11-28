
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ForestAdventure
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("References")]
        public Camera playerCamera;

        [Header("Movement Settings")]
        public float moveSpeed = 6f;
        public float gravity = -18f;

        [Header("Look Settings")]
        public float mouseSensitivity = 0.12f;
        public float gamepadLookSensitivity = 120f;

        [Header("Gamepad Settings")]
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
            // 不在這裡強制鎖定滑鼠。
            // 開始畫面、暫停與結算時的滑鼠狀態，
            // 交由 GameUIController 管理。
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
            if (Locked)
                return;

            if (Time.timeScale <= 0f)
                return;

            Vector2 move = Vector2.zero;
            Vector2 mouseLook = Vector2.zero;
            Vector2 gamepadLook = Vector2.zero;

#if ENABLE_INPUT_SYSTEM

            // -----------------------------
            // 鍵盤 WASD 移動
            // -----------------------------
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

            // -----------------------------
            // 滑鼠視角
            // -----------------------------
            if (Mouse.current != null)
            {
                mouseLook = Mouse.current.delta.ReadValue();
            }

            // -----------------------------
            // P201BK / Xbox 相容手把
            // -----------------------------
            if (Gamepad.current != null)
            {
                Gamepad pad = Gamepad.current;

                Vector2 stickMove = pad.leftStick.ReadValue();

                // 有推動左搖桿時，優先使用手把移動
                if (stickMove.magnitude > moveDeadzone)
                {
                    move = stickMove;
                }

                Vector2 stickLook = pad.rightStick.ReadValue();

                if (stickLook.magnitude > lookDeadzone)
                {
                    gamepadLook = stickLook;
                }
            }

#else

            // 舊版 Input Manager 備用
            move = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")
            );

            mouseLook = new Vector2(
                Input.GetAxis("Mouse X"),
                Input.GetAxis("Mouse Y")
            );

#endif

            // -----------------------------
            // 分開計算滑鼠與手把視角
            // -----------------------------
            float yawInput =
                mouseLook.x * mouseSensitivity +
                gamepadLook.x *
                gamepadLookSensitivity * Time.deltaTime;

            float pitchInput =
                mouseLook.y * mouseSensitivity +
                gamepadLook.y *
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

            // -----------------------------
            // 玩家移動
            // -----------------------------
            Vector3 direction =
                transform.right * move.x +
                transform.forward * move.y;

            direction = Vector3.ClampMagnitude(
                direction,
                1f
            );

            Vector3 horizontalVelocity =
                direction * moveSpeed;

            // -----------------------------
            // 重力
            // -----------------------------
            if (controller.isGrounded &&
                verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity +=
                gravity * Time.deltaTime;

            Vector3 velocity =
                horizontalVelocity +
                Vector3.up * verticalVelocity;

            controller.Move(
                velocity * Time.deltaTime
            );
        }
    }
}
