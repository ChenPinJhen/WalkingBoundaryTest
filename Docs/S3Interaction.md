# S3：白房接續、走牆、蹲行與越界全藍

實作當時依指示未備份；2026-12-28 已補上 GitHub 備份，請見 [製作版操作手冊](操作手冊.md) 第 14 節。原始資料 `E:\畢制測試資料\S3_UnityVR` 保持不變。

## 已接上的流程

1. 蝴蝶到 5 號門前，門打開。頭顯進入白房黃色區域、深入門後至少 1.2m 並連續停留 0.6 秒才關門；關門中退回門後 0.9m 內會重開。S2S3 Handoff 的深度與時間可調，以頭顯位置預留身體空間。
2. 進入 S2 走廊就對齊並顯示預載 S3 的 WhiteRoom、TV 和 Door05。門完全關上後啟動電視影片並卸載 S2，頭顯 Rig 保持原位置與朝向。
3. 白房播放 LIMIT_TV，播完開門進粉色時鐘走廊。清空 S3 Experience 的 Video 欄位才會使用等待秒數。
4. 蝴蝶引導 06、07 號門。靠近網格就記錄嘗試、換下一個目標。門把／貓眼動畫保留，兩端無法通行。
5. 兩邊都嘗試後，蝴蝶移到走牆起點，再飛上牆。觀眾靠近起點後，以前進距離控制房間旋轉 0～90°。
6. 停住、原地蹲下或只往旁邊走不會增加旋轉；後退時保持目前進度。
7. 牆成為地板後，蝴蝶引導原天花板的洞口。只有頭顯低於設定高度、從開口內側穿到外側才算通過。
8. 穿過洞口後預載的 World_S4 會對齊 S3_VR，鑽出隧道後轉交 S4 並保留 Tunnel08。用 Tools → Walking Experience → 開啟 S4 第一間房編輯場景 可單獨編輯房間。

## 開啟與調整

完整測試：開 `ProductionCore` 與 `World_S1S2`，按 Play。

直接看 S3：選單 **Tools → Walking Experience → 開啟 S3 與旋轉預覽**。Play 預設仍從 S1 開始；要直接測 S3，Play 後在 Core 的 **Production Scene Flow** 按 **切換至 S3 粉色時鐘走廊／走牆**。

選取 `World_S3 > Content — S3互動與參數` 的 **S3 Experience**：

| 欄位 | 預設／用途 |
|---|---|
| White Room Wait Seconds | 8 秒 |
| Video | LIMIT_TV.mp4，約 66 秒 |
| Flight Speed / Maximum Lead | 0.65m/s／1.5m |
| Wall Approach Distance | 0.65m，走牆起點距離 |
| Rotation Walk Distance | 前進 0.9m 完成 90° |
| Movement Dead Zone | 0.02m，抑制小幅晃動 |
| Minimum Floor Lift | 0.25m，虛擬地面補償下限 |
| Rotated Room Height | 1.4m，原走廊寬度轉成高度 |
| Head Clearance | 0.12m，依頭高計算地面補償 |
| Crouch Head Height | 旋轉後地板上方 1.2m，另有站高限制 |
| Opening Margin | 洞口邊緣保留 0.03m 通過餘量 |

素材走廊轉 90° 後淨高只有 1.4m。地面補償只平移虛擬房間，保留模型比例與頭顯追蹤；請在頭顯裡確認觀感並依觀眾身高調整。

S3 的亮度、薄霧與蝴蝶光暈沿用 Content 上的 **S1S2 Atmosphere** 共用元件，使用獨立材質副本。請從 S3 Experience 調等待與影片，不必改套件內 S3Sequence 的 Preview Seconds。

## Scene 編輯

- 選 Content 可拖 8 個蝴蝶路點，能放到門後和洞口後。觀眾觸發網格就前進，不需要走到蝴蝶位置。
- Inspector 的 **Scene 旋轉預覽** 可拖 0～1，或按 **原始房間／90° 與洞口**。
- 預覽時可改選其他網格編輯；儲存、開始 Play 或重新編譯前會自動還原預覽角度。
- 網格在 `可旋轉世界 > S3 可編輯網格`。選 **S3 Grid Plane**，用移動／旋轉工具調整整面；Scene 方塊控制柄調尺寸，綠色控制柄調開口。
- 網格使用物件局部 XY 平面，能跟著房間旋轉，也適用地板和天花板。
- 天花板洞口實際為原座標 **X 方向 1.2m、Z 方向 1m**；轉牆後約 1m 寬、1.2m 高。
- 藍色 5×6m 框為固定的實體範圍參考。正式行走前需依展場對位路點與網格；移動網格不會自動改模型牆洞。
- S2 關門區域：選 S1_VR 的 **S2S3 Handoff**，在 Scene 拖黃色框。座標以 5 號門為基準。
- Headset 由 Core 在播放時指定，跨場景的編輯期欄位空白不影響播放接線。
- 永久保存數值，請停止 Play 後修改並儲存場景。

洞口補充：六面網格已確認都在可旋轉世界下，不需要另轉一次。Play 的 S3 Experience 現在顯示洞口狀態與頭高，指出是否未對準或還不夠低；Crouch Head Height 預設 1.2m，以旋轉後的虛擬地板為基準。實際頭高上限取「1.2m 加地面抬升量」與「記錄的站高減 0.18m」較低者。Opening Margin 預設 0.03m。對準有效開口後，先探頭進入 45cm 內再蹲低也能通過。超過此深度仍未蹲低，或穿過實牆、貼到框邊，仍會變藍。無頭顯的 Editor 測試可按住 C 蹲下，放開站起；XR 啟用時不覆寫真實追蹤，必須本人蹲下。1.15m 頭高對準中央的通過已測試；實牆和框邊仍會全藍。

最新暗場改為底光約 0.012、主光 0、蝴蝶燈半徑 2.3m、霧 1.2～4.5m；白房材質的最低底光改由 Model Grid Brightness 控制，不再固定自亮 0.65。細節見操作手冊第 9 節。

2026-12-28 更新：蝴蝶改用 Production/Animation/ButterflyWingLoop 的約 3.79 秒拍翅循環，移除舊片段的靜止尾段；原外觀、材質與飛行路點保留。D4 改用真正的 D4_Open 副本，開完才切 S1Background 至你指定的 S2AudioMixer／Background；D5 的綠色深度線與紅色重開線見 S2S3 Handoff。

## 越界全藍

Core 的 **Boundary Outside View** 可調 `Solid Color Outside`、`Outside Color`（純藍）與越界容差。

- S1S2 與 S3 越過實心邊界後，Rig 三個相機改為純色背景並關閉場景渲染；返回內側恢復原設定，做法沿用 TestData。
- S3 判定隨房間旋轉，合法走牆不會誤判。
- 蹲下從天花板開口通過是例外；站著或從洞旁實心區域出去仍會變藍。
- 通過後 S3 標記完成，洞穴內不再受粉色房間外框限制。

## 修改與驗證

新增 `World_S3`；原 `World_PinkRoom` 保留。新增 S3Experience、S3GridPlane、S2S3Handoff、BoundaryOutsideView 及對應 Inspector。

ProductionSceneFlow／ProductionStage 增加關門期間的門框定位交接。套件 S3Sequence 增加 BeginFromClosed，原 BeginSequence 仍保留。S2 舊 D5 整段 CloseWaitOpen 改由夥伴兩段 Door05 動畫接手，舊白房在走廊期間隱藏，沿用 S3 實際的房間與電視。

- 完整互動／越界：**41 項通過**。
- 原五扇門動畫：**30 項通過**。
- 已檢查走廊與 90° 洞口的 Editor 相機畫面，臨時相機已移除。
- 尚未建置 APK，也尚未完成 Quest 獨立執行的現場行走、蹲行與效能測試。既有 Meta/XR 警告保留，沒有清空 Console。

## 蝴蝶輪廓與發光修復

正式 S1S2 與 S3 的移動蝴蝶各 11 個 Renderer 已換上專用材質。原因是舊 `ButterflyEmission0～3` 的 Base Map 與 Emission Map 都空白，翅膀變成整片發光的幾何外形。ImportTest 原始蝴蝶使用 S1 的 T023／T024／T025 貼圖與 0.4 的透明裁切；這次沿用這些圖集，替現有 TestData FBX 補回紋理與透明輪廓。TestData 額外 B_4 群組指定為藍色 T024 圖集變體。

新材質在 `Assets/Production/Materials/Butterfly/ButterflyTexturedGlow0～3.mat`，原 ImportTest、TestData 及舊材質資產未改動。蝴蝶的動畫、路線、音源與 Point Light 保留。

你之後可以這樣調整：

1. 選蝴蝶模型內的 Renderer，點開它使用的材質。
2. **Base Map** 決定翅膀紋理；**Alpha Clipping** 已開啟，**Threshold = 0.4** 裁去透明區域。降低 Threshold 留下較多邊緣，提高則裁得更多；**Render Face = Both** 讓翅膀兩面都可見。
3. **Emission Map** 使用同一張翅膀圖集，讓光保留紋理，而不是整塊白色。
4. 選章節 Content 的 **S1S2 Atmosphere → 蝴蝶照明 → Emission Multiplier / Emission Tint**，調蝴蝶自身亮度與顏色。太亮看不到紋理時先降低 Emission Multiplier。
5. **Bloom Intensity** 決定外圍光暈；**Butterfly Light Intensity / Range** 決定蝴蝶照亮環境的強度和距離。這三者用途不同，可分開調。
6. 停止 Play 後修改並儲存，才能永久保留場景參數。

已檢查 S3 實際相機畫面、4 個材質的貼圖／裁切／雙面／發光設定，Shader 無錯誤，Console 0 errors。臨時預覽相機已移除，蝴蝶和房間回到原始編輯姿態。
