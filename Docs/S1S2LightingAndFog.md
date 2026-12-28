# S1S2 暗場、薄霧與蝴蝶引導光

> 最新操作以 [製作版操作手冊](操作手冊.md) 第 9 節為準。本頁下表保留初版紀錄；最新 S1S2／S3 已改為 World Brightness 0.012、主光 0、霧 1.2～4.5m、蝴蝶燈 1.6／2.3m，新增 Falloff Power 與 Light Wrap。天空使用獨立 ButterflyNightSky 材質，Exposure 0.01；保留原 Sky1。

修改前備份：GitHub 分支 `backup/before-s1s2-dark-fog-2026-12-21`，commit `cef24c3`。

## 在哪裡自己調

停止 Play，開啟製作版的 Core 與 S1S2 場景，在 Hierarchy 選取 `World_S1S2 > Content`，找到 **S1S2 Atmosphere** 元件。Scene 和 Play 都會即時套用；要永久保存，請在停止 Play 的狀態修改，再儲存場景。Play 期間的試調停止後會還原。

| Inspector 欄位 | 初始設定 | 效果 |
|---|---:|---|
| World Brightness | 0.3 | 地板、牆壁的底光；增加可看清環境，降低可強調蝴蝶 |
| Ambient Tint | 淡藍色 | 環境底光色調 |
| Background Brightness | 0.1 | 原門洞 Shader 標記的天空／背景表面亮度 |
| Model Grid Brightness | 0.4 | 模型中原有網格表面的最低照明；獨立的接近提示網格保留原效果 |
| Main Light Intensity | 0.08 | 一般 Lit 材質的舞台主光，保留微弱底光 |
| Fog Enabled | 開 | 薄霧開關 |
| Fog Color | 深藍灰 | 遠處逐漸融入的顏色；太亮會讓整個世界發灰 |
| Fog Start / End | 2 / 10 公尺 | 2m 開始出現、10m 完全融入霧色；End 調小會更濃 |
| Emission Multiplier | 0.3 | 蝴蝶自身發光倍率，過高容易看不清翅膀 |
| Emission Tint | 淡青藍 | 蝴蝶自體發光顏色 |
| Butterfly Light Color | 青藍色 | 蝴蝶照到附近表面的光色 |
| Butterfly Light Intensity / Range | 1.3 / 1.8m | 照明強度和半徑；原本的蝴蝶子物件燈跟隨動畫位置 |
| Portal Light Strength | 2.5 | 蝴蝶對 S1S2 門洞材質的局部照明倍率 |
| Bloom Enabled / Intensity | 開 / 0.35 | 蝴蝶周圍柔光；太高會變成光團 |
| Bloom Threshold | 0.8 | 哪些亮度開始產生光暈；較低也支援未開 HDR 的 Mobile 設定 |
| Bloom Scatter | 0.6 | 光暈擴散大小 |

建議一次只改一組：先調 World Brightness，再調蝴蝶 Emission 和 Point Light，最後才調霧和 Bloom。霧的起點、終點以相機距離計算，會跟著觀眾視點變化，不是可以移動的霧模型。

若 Scene 看不到和 Game 相同的後製，確認 Scene 工具列的 Effects／Post Processing 與 Fog 預覽開啟。實際明暗請以頭顯為準。

## 修正原因與實作

1. 原 `S1/VR Door` 直接輸出貼圖色，不受 Unity 燈光影響，也沒有距離霧。新增 `Walking Experience/S1S2 Atmosphere Door`，保留原門洞的穿透、遮罩、裁切與程序表面顏色，再加入暗場底光、一盞蝴蝶的局部照明、線性距離霧。蝴蝶局部照明是為原自訂 Shader 加的單燈計算，使用相同燈位置／顏色／半徑，與一般 URP Lit 材質的光照曲線並非完全相同。
2. 製作版 S1S2 的 314 個材質槽改用 `Assets/Production/Materials/S1S2Atmosphere/` 的材質副本。原 `Assets/S1/Ready/` 材質與 `S1Portal.shader`、原 Prefab 保留，門的位置和門洞參照保留。
3. 新增 `S1S2Atmosphere.cs`，集中管理上述 Inspector 欄位，使用原蝴蝶的 Point Light，保持無陰影。自體發光透過個別 Renderer 的 MaterialPropertyBlock 調整，原 TestData 蝴蝶材質沒有被改色。
4. 在 Content 下新增專用 Global Volume。Bloom 使用低成本 Quarter、4 iterations、High Quality Filtering 關閉；它的臨時 Profile 由 Atmosphere 參數產生，請從 Atmosphere 調整，不必直接改 Volume Profile。
5. `ProductionStage.Show()` 新增套用章節 Atmosphere 的步驟。預載期間 Content 隱藏，效果不啟用；離開 S1S2 會釋放臨時效果，進入其他章節時恢復該章節原有的環境設定。返回 S1S2 會重新套用。

這是距離霧與光暈，不是體積光束，也沒有添加大量透明霧粒子。蝴蝶的單燈沒有陰影或遮擋判斷；靠近薄牆時可能照亮牆的另一面。

沒有切換建置平台或修改全專案的 Mobile HDR 設定。PC URP 原本開 HDR；Mobile URP 原本關 HDR，因此 Bloom Threshold 使用 0.8。尚未建置 APK 或完成 Quest 獨立執行的效能測試。

## 驗證方式

`AgentScripts/VerifyS1S2Atmosphere.cs` 驗證門洞可見性程式片段與原版完全一致、五扇門參照、Shader 編譯、後製相機／Volume Layer、即時亮度，以及 S1S2→下一章→S1S2 的效果關閉與恢復。

`AgentScripts/VerifyDoorGates.cs` 用於回歸檢查五扇門等待蝴蝶到位、開門動畫與原本 S1／D4／S2 的互動順序。

編輯器可見的既有 Meta 控制器警告保留；不清空 Console。
