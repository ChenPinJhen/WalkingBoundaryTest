# 隨行走旋轉與走上牆的模型效果

## 三個模型都可預覽

停止 Play，選 `VR Walking Boundary` 下的 `s3_長廊u字`、`s3_粉色房間` 或 `美援大樓`。
每個模型都有 `Boundary Model Scaler`，上方可按：

- 預覽此模型並聚焦行走範圍。
- 從行走區內部查看。
- 聚焦整個模型。
- 選取模型內容，檢查初始縮放與本地 XYZ。

編輯模式預覽保留自動切換設定。Play 中手動選模型會暫停自動切換，適合固定在某個場景測試效果。

## U 字長廊

`Walking Model Effect` 的 Mode 為 **Curved Walking**。

- `Effect Enabled`：開關效果。
- `Degrees Per Meter`：預設 **8.9 度／公尺**；改為負值可反轉世界旋轉方向。
- `Forward Only`：預設不勾，計算所有水平路程，可直接用原本的方向鍵模擬器測試。勾選後只計頭顯面向的正向位移。
- 旋轉以目前觀眾位置為樞軸，套用在模型；不直接旋轉或搬動頭顯。
- 原地轉頭、純上下移動不計入路程；單次過大追蹤跳動也不計入。
- `Rotate Butterfly Guide`：預設開啟，讓蝴蝶與場景使用相同視覺世界變換。

8.9 是本次採用的可調增益，並不保證所有人都察覺不到旋轉。實際轉彎感受也取決於觀眾是否跟隨旋轉後的場景／蝴蝶。

## 粉色房間

`Walking Model Effect` 的 Mode 為 **Floor To Wall**。

1. 預覽粉色房間，在 Scene 開啟 Gizmos。綠框是地板邊緣的判定範圍。
2. Play 時先站到綠框內，再走向任一側邊緣。
3. 跨出邊緣後，繼續往外走才累計翻轉；四個方向都支援。
4. 預設 `Wall Walk Distance = 1m`、`Maximum Wall Angle = 90°`。跨出後 0.5m 約為 45°，1m 為 90°。
5. 旋轉軸固定在當次跨過的邊緣，使原牆面逐步轉成前方的地面。往回走會逐步反轉效果。

地板綠框從房間主要外殼網格校正，保存於模型根物件的本地座標；會跟著 XYZ 限縮。
可調整 `Floor Center`／`Floor Size`，或在 Scene 拖曳中心控制柄。旋轉和限縮同時發生時，選定的邊緣仍維持在原接觸位置。

## 測試與重設

- Play 時 Inspector 顯示累積角度、有效路程及邊緣狀態。
- 按「重設本次旋轉效果」可重新開始。
- 離開模型、重新進入模型，或停止 Play 都會還原效果；美援大樓只提供預覽，不會自動套用這兩種旋轉。
- 原本的 XYZ 限縮先套用，再套用模型旋轉，避免互相覆寫。
- 真實行走範圍、網格與越界純色畫面仍由 WalkingBoundary 處理。如果房間的地板邊緣在當前可行走範圍外，越界畫面可能先遮擋效果；需配合當前限縮階段、房間大小、地板判定框與翻轉距離調整。Scene 預覽可以先檢查模型動作。

桌面 Play Mode 已驗證每米角度、正負方向、原地轉頭／閒置不累積、追蹤物件不被效果搬動、四面邊緣、只累計跨出後的路程、45／90 度、向後還原、邊緣樞軸與限縮相容、模型切換重設。
尚未以實際頭顯驗證空間對位與主觀錯覺感受。

## 程式與修改前備份

- `Assets/WalkingModelEffect.cs`：兩個效果與視覺座標映射。
- `Assets/Editor/WalkingModelEffectEditor.cs`：Inspector 與地板綠框編輯。
- `AgentScripts/ConfigureWalkingModelEffects.cs`：將效果接到對應模型的一次性設定來源。
- `BoundaryModelScaler` 與 `ButterflyGuide` 已加入相應的旋轉合成。

修改前 GitHub 備份：`f39a7e7e4213ae556fbdd746fca967ed7818fc0d`。
分支：`backup/before-walking-rotation-effects-2026-12-10`。
