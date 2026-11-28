
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestAdventure
{
    public class GamepadInputTester : MonoBehaviour
    {
        private string lastInput = "請按下手把任意按鍵";
        private string gameAction = "等待輸入";

        private Vector2 leftStick;
        private Vector2 rightStick;

        private void Update()
        {
            Gamepad pad = Gamepad.current;

            if (pad == null)
            {
                lastInput = "找不到 Gamepad";
                gameAction = "請確認手把連線";
                return;
            }

            leftStick = pad.leftStick.ReadValue();
            rightStick = pad.rightStick.ReadValue();

            if (pad.buttonSouth.wasPressedThisFrame)
                ShowInput("South / Xbox A", "拾取、互動、開始遊戲");

            if (pad.buttonNorth.wasPressedThisFrame)
                ShowInput("North / Xbox Y", "切換武器");

            if (pad.buttonWest.wasPressedThisFrame)
                ShowInput("West / Xbox X", "裝填子彈");

            if (pad.buttonEast.wasPressedThisFrame)
                ShowInput("East / Xbox B", "尚未指定");

            if (pad.leftShoulder.wasPressedThisFrame)
                ShowInput("Left Shoulder / LB", "尚未指定");

            if (pad.rightShoulder.wasPressedThisFrame)
                ShowInput("Right Shoulder / RB", "尚未指定");

            if (pad.leftTrigger.wasPressedThisFrame)
                ShowInput("Left Trigger / LT", "尚未指定");

            if (pad.rightTrigger.wasPressedThisFrame)
                ShowInput("Right Trigger / RT", "攻擊、射擊");

            if (pad.leftStickButton.wasPressedThisFrame)
                ShowInput("L3 / 左搖桿按下", "切換準心");

            if (pad.rightStickButton.wasPressedThisFrame)
                ShowInput("R3 / 右搖桿按下", "尚未指定");

            if (pad.startButton.wasPressedThisFrame)
                ShowInput("Start / Menu", "暫停、繼續");

            if (pad.selectButton.wasPressedThisFrame)
                ShowInput("Select / View", "尚未指定");

            if (pad.dpad.up.wasPressedThisFrame)
                ShowInput("方向鍵 上", "UI 導航");

            if (pad.dpad.down.wasPressedThisFrame)
                ShowInput("方向鍵 下", "UI 導航");

            if (pad.dpad.left.wasPressedThisFrame)
                ShowInput("方向鍵 左", "UI 導航");

            if (pad.dpad.right.wasPressedThisFrame)
                ShowInput("方向鍵 右", "UI 導航");
        }

        private void ShowInput(string input, string action)
        {
            lastInput = input;
            gameAction = action;

            Debug.Log(
                "[P201BK] " + input +
                " → " + action
            );
        }

        private void OnGUI()
        {
            GUIStyle title = new GUIStyle(GUI.skin.label);
            title.fontSize = 26;
            title.fontStyle = FontStyle.Bold;
            title.normal.textColor = Color.white;

            GUIStyle text = new GUIStyle(GUI.skin.label);
            text.fontSize = 20;
            text.normal.textColor = Color.white;

            GUI.Box(
                new Rect(20, 20, 520, 260),
                "P201BK 手把按鍵測試"
            );

            GUI.Label(
                new Rect(40, 65, 480, 40),
                "偵測按鍵：" + lastInput,
                title
            );

            GUI.Label(
                new Rect(40, 115, 480, 35),
                "遊戲功能：" + gameAction,
                text
            );

            GUI.Label(
                new Rect(40, 165, 480, 35),
                "左搖桿：" + leftStick.ToString("F2"),
                text
            );

            GUI.Label(
                new Rect(40, 205, 480, 35),
                "右搖桿：" + rightStick.ToString("F2"),
                text
            );
        }
    }
}
