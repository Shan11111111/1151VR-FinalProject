# Forest huning

Unity3D 虛擬實境應用期末專題，以 **Google Cardboard VR** 搭配 **PS4 手把**操作的第一人稱森林冒險遊戲。玩家依序完成森林探索、動物狩獵及熊王挑戰三個關卡。

簡報投影片連結:https://canva.link/j1xkddy8tacvur0
YT demo:https://youtu.be/s2oADpwQyMM
GitHub連結:https://github.com/Shan11111111/1151VR-FinalProject
APK檔案連結: https://drive.google.com/file/d/1ZsGiRNsCkswfjvvWxTayBg-tfdLRPd7q/view?usp=sharing


## 一、專題資訊

- **專題名稱：** Forest hunting
- **開發工具：** Unity 6.3 LTS、C#
- **執行平台：** Android（APK）、Unity Editor（開發測試）
- **VR 裝置：** Google Cardboard
- **控制裝置：** PS4 手把；Editor 可使用鍵盤、滑鼠測試
- **課程：** Unity3D 虛擬實境應用

### 專題組員

| 學號 | 姓名 |
|---|---|
| 412402141 | 陳怡珊 |
| 414261199 | 陳郁文 |
| 414261369 | 邱煜翔 |

## 二、遊戲介紹

本遊戲以三階段任務為主軸，結合 NPC 互動、武器戰鬥、動物 AI、寶石收集及 Boss 有限狀態機（FSM）。玩家需要在指定時間內完成各關卡目標，並透過傳送門推進遊戲。

### 第一關：森林探索（180 秒）

1. 從森林中的甦醒情境開始遊戲。
2. 與 NPC 對話並接受任務。
3. 探索場景，拾取槍枝、彈藥等道具。
4. 完成任務後進入下一關傳送門。

### 第二關：動物狩獵（240 秒）

1. 地圖包含鹿、馬、老虎三種動物，各 10 隻，合計 30 隻。
2. 動物由生成器管理，具有巡邏、逃跑或接近玩家等 AI 行為。
3. 玩家使用徒手攻擊或槍枝進行狩獵；一般動物 HP 為 40。
4. 擊敗動物後產生寶石，可進行拾取。
5. **擊殺 30 隻動物並收集 30 顆寶石**，解鎖特殊武器與 Boss 傳送門。

### 第三關：熊王挑戰（120 秒）

1. 使用武器攻擊熊王，並觀察其行為變化。
2. 熊王以 FSM 控制追蹤、蓄力、衝撞、恢復及死亡狀態。
3. 熊王衝撞前會轉向玩家並顯示警告；正式衝撞時鎖定方向，玩家可進行閃避。
4. 熊王 HP 歸零後進入勝利流程；被衝撞命中或倒數結束則可能失敗。

## 三、操作方式

### PS4 手把

| 功能 | 按鍵／方式 |
|---|---|
| 角色移動 | 左類比搖桿 |
| 視角 | Cardboard 頭部轉向／右類比搖桿（依控制設定） |
| 攻擊／射擊 | R2 |
| 互動／拾取 | × |
| 切換武器 | △ |
| 重新裝彈 | □ |
| 暫停／繼續 | OPTIONS |

### Unity Editor 鍵盤／滑鼠

| 功能 | 按鍵／方式 |
|---|---|
| 角色移動 | W / A / S / D |
| 視角 | 滑鼠移動 |
| 攻擊／射擊 | 滑鼠左鍵／Space（依控制設定） |
| 互動／拾取 | E |
| 切換武器 | Q |
| 重新裝彈 | R |
| 暫停／繼續 | Esc |

> **注意：** 上表依專題開發紀錄整理，實際按鍵請以目前 Unity Input 設定及 Android 手把測試結果為準。

## 四、主要系統與程式架構

| 腳本／系統 | 功能 |
|---|---|
| `GameManager` | 遊戲階段、關卡目標、計時與勝負條件 |
| `LevelSceneManager` | 關卡場景載入與切換 |
| `PlayerController` | 玩家移動、視角與輸入控制 |
| `PlayerCombat` | 徒手攻擊、槍枝射擊、彈藥與換槍 |
| `PickupItem` | 寶石、槍枝及彈藥拾取 |
| `EnemySpawner` | 生成動物、控制種類與場上數量 |
| `EnemyAI` | 動物巡邏、逃跑、接近與受傷反應 |
| `EnemyHealth` | 動物血量及受傷、死亡事件 |
| `AnimalAnimationController` | 根據移動速度切換 Idle / Walk / Run |
| `SceneAnimalDeathHandler` | 處理動物死亡、寶石生成與清除 |
| `BossController` | 熊王 FSM、蓄力、衝撞與命中判定 |
| `BossEatSequence` | 熊王命中玩家後的吞食／失敗演出 |
| `BossChargeWarningUI` | 熊王蓄力與衝撞提示 |
| `GameUIController` | 遊戲 HUD 與開始、結束介面 |
| `AudioManager` | 背景音樂及遊戲音效 |

## 五、專案場景

| 場景 | 用途 |
|---|---|
| `ForestAdventure_VRTest` | 主場景，包含玩家、VR UI 與共用系統 |
| `Level 1` | 森林探索 |
| `Level 2` | 動物狩獵 |
| `Level 3` | 熊王挑戰 |

遊戲使用主場景與關卡場景整合的方式執行，關卡由 `LevelSceneManager` 管理。

## 六、執行與 Android 匯出

### 使用 Unity Editor

1. 使用 **Unity 6.3 LTS** 開啟本專案。
2. 開啟 `ForestAdventure_VRTest` 主場景。
3. 確認 Console 無編譯錯誤。
4. 按下 **Play** 進行測試。

### 匯出 Android APK

1. 開啟 **File → Build Profiles**，選擇並啟用 **Android**。
2. 在 Scene List 中，確保 `ForestAdventure_VRTest` 為**第一個啟用的場景（Scene 0）**，並包含 `Level 1`、`Level 2`、`Level 3`。
3. `Export Project` 與 `Build App Bundle (Google Play)` 保持未勾選，以輸出 APK。
4. 點選 **Build**，選擇輸出路徑與 APK 檔名。
5. 安裝 APK 到 Android 手機，搭配 Cardboard 與 PS4 手把進行實機測試。

> 專案可能仍保留舊版 `StartMenu` 測試場景。若手機顯示的開始畫面與 Unity Editor 不同，請確認第一個啟用的場景是 `ForestAdventure_VRTest`，而不是舊版 `StartMenu`。

## 七、測試重點

- 主選單及三個關卡能正常進入與切換。
- Cardboard 雙眼畫面、頭部追蹤及 PS4 手把輸入正常。
- 動物生成、AI 移動、受傷反應及死亡掉寶正常。
- 寶石進度、特殊武器解鎖及 Boss 傳送門正常。
- 熊王蓄力警告、衝撞閃避、死亡及勝負流程正常。
- 暫停、音效及結束畫面正常。

## 八、組員分工

- **陳怡珊：** C# 遊戲流程與系統腳本、玩家戰鬥、動物生成與 AI、拾取、計時及 Boss 行為、替換素材與專案整合、粒子特效、音樂與音效。
- **陳郁文、邱煜翔：** 場景、模型、動畫、UI圖片等工作。

---

本專案為課程期末專題，相關素材與套件之使用依各原始授權條款為準。
