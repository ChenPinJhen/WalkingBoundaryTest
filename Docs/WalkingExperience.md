# 5 × 6 自由探索與蝴蝶引導操作

專案：E:\VRProjects\WalkingBoundaryTest；場景：Assets/Scenes/SampleScene.unity。

## 修改前備份

原始檔案備份：fa4107dcfc64c5553c8c133f211afc14e3a6ff32。
將當時 Unity 尚未儲存的場景內容也補存後，完整備份為 e0e4af7563ac386bfce92132ff8d90f2f80fe4e4。
GitHub 分支：backup/before-butterfly-exploration-2026-12-08。
備份網址：https://github.com/ChenPinJhen/WalkingBoundaryTest/tree/backup/before-butterfly-exploration-2026-12-08

需要回到原版時，先保存目前更動，再從此備份建立另外一個 checkout；不要直接覆蓋尚未保存的工作。

## 操作入口

在 Hierarchy 選取 **VR Walking Boundary**。同一個 Inspector 有三個主要元件：

| 元件 | 操作 |
| --- | --- |
| Walking Boundary | 手動切換至對角斜直線、重設為自由探索。Play 時顯示左／右／下／上四面是否觸發，並提供回出生點按鈕。 |
| Boundary Scene Sequence | 逐一點選草地、長廊、U 字長廊、粉色房間、美援大樓。編輯模式可預覽且保留自動切換；Play 中手動切換會暫停自動切換，可按「恢復依限縮進度自動切換」恢復。 |
| Butterfly Guide | 分別編輯 Exploration Path 和 Diagonal Path，設定速度、等待觀眾距離、飛行高度與上下浮動。 |

## 自由探索與限縮

- Hybrid 預設每次 Play 從本地 X 寬 5m、Z 長 6m 的探索範圍起跑。左下角指 Walking Boundary 物件自己的負 X／負 Z 方向。原場景的邊界位置和旋轉保留。
- 頭顯出生在左下角向內 0.35m，保留實際頭顯高度；移動整個 Camera Rig，不直接改追蹤頭顯。
- 距離任一側邊界不超過 0.3m 時顯示該面網格。角落可同時顯示兩面，每面只計一次。天花板不計入四面完成度。
- 探索階段沒有任何限縮。四面完成後蝴蝶先引導觀眾進入斜線走廊，再切換，避免把站在走廊外的觀眾直接關在新範圍外。
- 斜線由左下通往右上，走廊初寬 1.4m，完整走廊的四個角都落在原 5 × 6 的物理範圍內。
- 到達兩端的折返點後，每端登記內縮 0.15m；當舊／新網格都從視野隱藏且保留 2cm 緩衝時才套用新邊界。最後為同一中心、沿斜線方向的 1 × 1m 方形。
- 模型繼續使用 5 秒平滑縮放。Inspector 的手動路線按鈕可隨時測試；手動切換不會自動搬動觀眾。

## 模型切換與 XYZ

自動模型依限縮進度：0% 長廊 → 33% U 字長廊 → 66% 粉色房間 → 100% 美援大樓。
探索時顯示 s1_草地。所有五個模型根物件都在 VR Walking Boundary 下，各自有 Boundary Model Scaler。

**Scale X、Scale Z 預設勾選，Scale Y 預設不勾。** 這樣縮小平面時保留頭部高度。需要上下也壓縮時可勾 Scale Y；天花板網格高度會跟著該模型縮放。
每個模型的匯入內容已先置中、對齊地面並配合行走尺寸；室內模型初始高度約 2.8m。長廊順著斜線擺放，其他房間配合 5 × 6m。原本美援物件仍保留為停用狀態。

## 繪製蝴蝶路線

1. 選 VR Walking Boundary，找到 Butterfly Guide，開啟 Scene 的 Gizmos。
2. 不勾 Edit Diagonal Path 時編輯探索路線；勾選後編輯對角線路線。綠色是探索，粉色是斜線。
3. 在 Scene 拖曳帶編號的節點；在陣列可新增／刪除節點。每條路線至少保留兩點。
4. X、Z 以當前範圍的半寬／半長為比例；Y 是公尺。X/Z 可以超出 ±1，例如 X = 1.2 是位於右邊界之外，Scene 拖曳和實際飛行都不再裁切回邊界內。斜線路線仍隨限縮等比例縮短；觀眾行走邊界保持原本限制。
5. 探索路線循環，斜線路線依觀眾折返方向往返。蝴蝶超過 Maximum Lead 距離會停下等待；若外側節點較遠，可提高 Maximum Lead。靠牆的探索節點會等觀眾真的觸發對應網格才繼續，避免僅經過節點附近就漏掉一面。

蝴蝶沿用 s1_蝴蝶.fbx 的原有 20 秒原地飛動畫，另建循環播放 Clip／Animator Controller；未更動原始 FBX。

## 發光與薄霧

Assets/WalkingExperience 中有四個獨立的 ButterflyEmission 材質、ButterflyGlowProfile 和薄霧材質。
蝴蝶啟用 HDR emission，搭配無陰影的短距離 Point Light，以及已啟用相機後製的 Bloom。
場景加入低密度距離霧與少量柔邊霧粒子。這是輕量霧氣與光暈效果，不是體積光渲染。

Bloom 依 Unity 6.3 / URP 17.3 文件設定：https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/effect-list/bloom

## 已驗證與範圍

Unity 6000.3.15f1 桌面 Play Mode 已通過：出生、5 × 6 尺寸、0.3m 顯示、四面唯一計數、探索不縮、進入斜線、斜線在原範圍內、逐步到 1 × 1、四個模型依序顯示、手動切換、原動畫播放、Emission／Fog／後製，以及沒有腳步生成。Console 沒有編譯或執行錯誤。
測試時未連上 XR 裝置；Meta SDK 有裝置／擴充功能不可用警告。實際頭顯的空間對位與觀感仍需現場確認。
已退出測試 Play Mode 並還原背景執行設定。Pipeline 1.0.1 保留於專案供編輯器連線使用。

AgentScripts/ConfigureButterflyExperience.cs 是一次性的場景建置來源；已設定好的場景請直接使用 Inspector 編輯，不需要再執行建置器。


## 2026-12-10：模型預覽與長廊初始寬度

直接選模型根物件，在 Boundary Model Scaler 上方按「預覽此模型並聚焦行走範圍」。可另按「選取模型內容，檢查初始縮放與本地 XYZ」。編輯模式預覽不會關閉自動切換。長廊改以地板寬度配合 1.4m 行走寬度，修正原先只剩約 0.576m 的初始地板。詳見 [ModelPreview.md](ModelPreview.md)。


## 2026-12-10：隨行走旋轉與地板上牆

U 字長廊已加入每米 8.9 度的可調水平旋轉；粉色房間已加入跨過地板邊緣後的逐步 90 度翻轉。三個後段模型都能直接預覽。操作、重設與目前驗證範圍見 [WalkingModelEffects.md](WalkingModelEffects.md)。
