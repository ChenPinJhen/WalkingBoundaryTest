# 網格觸發音效與開場門聲

修改前 GitHub 備份：`backup/before-boundary-door-audio-2026-12-21-2109`，commit `de24e29`。

## 目前行為

- 使用既有 `Sound > Boundry` 的 `S1 Boundry.wav`。每一面啟用的網格從隱藏變成顯示時播放一次，涵蓋 S1 外圍及 S2 走廊／房間網格。
- 持續停在同一面網格旁邊不會每幀重播；退出顯示範圍、網格隱藏後，再靠近就會再播。
- 因其他面的限縮而重建網格 Mesh 時，仍然可見的同一面不會被誤認為重新觸發。
- `PlayOneShot` 保留音檔完整播放；快速觸發其他面或離開再靠近時，新的播放可與前一次重疊。關閉 S1S2 時會停止。
- D3 `S1 Metro door.wav` 改為進入 S1S2 時開始，不再等待 D2。D1Sound 原本的開場播放保留；D1 上原本停用的舊 AudioSource 保留停用，避免重複播放。
- 門的開門動畫仍等待蝴蝶到前方；這次只改門聲的播放時機。

## 你可以自己調整的位置

1. 停止 Play，在 Hierarchy 選取 `S1_VR`，找到 **S1S2 Audio**。
2. `Boundary Source` 連到你新增的 `Sound > Boundry`，`Metro Source` 連到 D3。之後若要改用另一個 AudioSource，將它拖到對應欄位。
3. 在 `Sound > Boundry > Audio Source` 更換 Clip、調整 Volume 或 Mixer 的 Boundry 群組音量。保持 **Play On Awake 關、Loop 關**，讓網格事件控制播放。Spatialize、Spatial Blend、位置與 Mixer 路由保留你的設定。
4. D3 的 Audio Source 已開啟 **Play On Awake**；同時程式也已移除原本等待 `Contacts >= 2` 的判斷。因此不是只勾核取方塊，程式也必須同步修改，才不會在啟用時被舊邏輯停止或延遲。
5. D1Sound 保持 **Play On Awake 開**。門聲的 Loop、音量與原本空間位置不變；門模型所在物件停用時，該 AudioSource 也會跟著停止。

永久保存請在停止 Play 後修改，再儲存場景。

## 改了哪些程式

- `EditableBoundary.cs`：在每面網格由隱藏轉為顯示時發出 `GridRevealed` 事件，以穩定的 wall ID 記錄可見狀態；保留原限縮與穿門判斷。
- `S1S2Audio.cs`：訂閱事件並播放 Boundary 音效，停用時取消訂閱與停止播放；D3 改為開場啟動一次。蝴蝶的移動／停留音效規則保持原樣。
- `World_S1S2.unity`：透過 Unity Editor API 保存 AudioSource 參照與 D3 Play On Awake 設定，保留你新加的 Building Blocks 與 Mixer 設定。
- `AgentScripts/VerifySpatialAudio.cs`：更新舊有 D2 門聲測試，改驗證開場門聲、網格顯示／持續／再次靠近、S2 網格、Mesh 重建與關閉清理。

API 參考：[AudioSource.PlayOneShot](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource.PlayOneShot.html)、[AudioSource.playOnAwake](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioSource-playOnAwake.html)。
