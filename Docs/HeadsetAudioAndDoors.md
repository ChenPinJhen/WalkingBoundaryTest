> 最新操作請看 [製作版操作手冊](操作手冊.md)。本頁保留當時製作紀錄；D5 已改為關門交接 S3、D3 門聲已改開場播放，舊段落請以新手冊為準。

# 頭顯音訊輸出與蝴蝶到門前開門

修改前備份：aac5adf706072536ea882f325300efe5483a8637
https://github.com/ChenPinJhen/WalkingBoundaryTest/tree/backup/before-audio-routing-doors-2026-12-21-1859

## 為什麼新增 Mixer 還會從電腦出聲

Audio Mixer 負責把 Butterfly、Door、Background 混音，實際播放裝置由 Windows／Quest Link 決定。Unity Editor 的 Play 在電腦執行，不是 Quest 獨立 APK。

本次確認：
- Quest 3 已連線，Oculus Virtual Audio Device 存在且啟用。
- Quest Link → 裝置 → Meta Quest 3 →「在 VR 中聆聽電腦音訊」原本已開啟，未改動。
- Windows 系統輸出已是 Oculus Virtual Audio Device，但 Unity 的個別應用程式輸出仍為「預設」。
- 將 Unity 個別輸出從「預設」明確改成「耳機（Oculus Virtual Audio Device）」。原本音量與輸入裝置維持不變。
- 停止 Play 時用 AudioSettings.Reset(AudioSettings.GetConfiguration()) 重新初始化音訊引擎，回傳 true，維持原設定的 48000Hz，未更改 Audio Mixer／音檔。
- 使用者實際戴頭顯確認已聽到場景聲音。

以後自行操作：
1. 先停止 Play。
2. Windows 設定 → 系統 → 音效 → 音量混音程式。
3. 在應用程式清單找到 WalkingBoundaryTest／Unity，展開右邊箭頭。
4. 輸出裝置選「耳機（Oculus Virtual Audio Device）」。不要誤改到輸入裝置。
5. 回 Unity 再 Play。若 Unity 還沿用舊音效連線，先儲存並重新開啟 Editor。
6. 需要恢復一般電腦輸出時，在同一個 Unity 輸出下拉選「預設」或電腦喇叭。

這是電腦端測試的裝置指派；正式 Quest 獨立 APK 在頭顯執行，使用頭顯的音訊輸出。

## 五扇門的新流程

原本 D1～D5 的 Animator 預設狀態就是開門動畫，因此物件啟用就會播放。本次保留原 AnimationClip／AnimatorController，新增 ButterflyDoorGate 控制：

蝴蝶飛到門前 → 播放該門的開門動畫 → 等動畫完成 → 蝴蝶繼續飛向原本設定的門後路點。

- 初始先 Sample 原動畫第 0 幀，停用 Animator，維持原閉門姿勢。
- 每扇門只有在對應的 Guide Index 且蝴蝶進入門前範圍時才開啟，觸發一次。
- 原動畫前段的靜止等待可透過 Start Normalized Time 略過，不修改原 anim 檔。
- D1～D5 均已接線；D4 原本出現／進 S2 的條件保留。
- D3 音效仍依上一版規則，在 D2 網格觸發後開始播；音效的啟動與門動畫的啟動是兩個獨立條件。

自行調整：
1. 在 World_S1S2 / Content / S1_VR 展開各門。
2. 選「ButterflyApproach（蝴蝶到此才開門）」子物件。
3. 用 Scene 的移動箭頭拖到希望蝴蝶停等開門的位置；預設在門前 0.4m、約 1.3m 高處。
4. 選門根物件的 Butterfly Door Gate，Arrival Radius 是抵達判定半徑，預設 0.2m。
5. 門開完後的目的地，仍在 S1S2 Interaction → Flight Stops 調整。
6. 開門快慢由原動畫與 Animator 狀態速度決定。D5 原剪輯長約 26.2 秒，略過開頭靜止後仍約 23.5 秒，等待較長屬於原動畫時長；若要更快請調整 D5 動畫／狀態速度。

設定保存在 World_S1S2 場景的 Prefab overrides，原動畫檔與 Mixer 不改動。

## 驗證與範圍

30 項 Play 檢查通過：五扇門等待各自門前點、後續門不提早播放、沿用動畫、等開完再繼續、原 S1/D4/S2 流程保持。使用者確認頭顯音訊已正常。

連接頭顯時另觀察到 Meta 控制器的 XR_ERROR_ACTIONSET_NOT_ATTACHED（xrGetDeviceSampleRateFB）重複警告；不是此次門動畫／音訊播放的錯誤，未變更控制器 SDK 設定。

程式：Assets/Production/Scripts/ButterflyDoorGate.cs；S1S2Interaction 的門前引導；AgentScripts/VerifyDoorGates.cs。
AgentScripts/ConfigureDoorGates.cs 保留一次性接線腳本，已調整位置後不需重新執行。
