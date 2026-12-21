# S1 Spatial Audio 接線與參數

修改前 GitHub 備份：967f749da79ec70744b14d34c3ad3d400771cd25
https://github.com/ChenPinJhen/WalkingBoundaryTest/tree/backup/before-spatial-audio-2026-12-21-1640

## 已實作

- 使用 World_S1S2 場景中使用者新增的 AudioSource／Meta Building Blocks，不額外新增第二組聲源。
- 蝴蝶沿路徑移動時播 S1 Butterfly.wav，停等或抵達時用 0.08 秒淡出再 Pause；原地浮動不算移動。再次出發 UnPause 接續播放。聲源就在蝴蝶物件上，位置自然跟隨。
- D2 網格觸發、Contacts 到 2 時，D3 的 S1 Metro door.wav 開始播放，並保留原有 Loop。不是等 D2 隱藏限縮提交後才播放。每次體驗只啟動一次，不會每幀重播開頭；D3 隨進入 S2 停用時，聲音也停止。
- 三個定位音源都啟用 AudioSource.Spatialize；Spatial Blend 維持 1，Project spatializer 已是 Meta XR Audio。
- D1 的 S1 Taiwan Door.wav、音量、Loop、Play On Awake 保留原設定；本次未新增 D1 播放事件。
- 背景配樂不更動。音檔匯入與聲道設定不更動。

S1_VR 的 S1 S2 Audio 元件可調 Butterfly Fade Seconds。蝴蝶音量請在 Play 前調 AudioSource.Volume；Play 時此控制器會用音量做淡出／淡入。
目前音效接線儲存在 World_S1S2 的場景 Prefab instance override，沒有將引用只存在此場景中的 AudioSource 強行寫入原始 Prefab。

## 可試參數

AudioSource：Volume、Pitch、Loop、Doppler Level、Min Distance、Max Distance、Volume Rolloff、Output Mixer。
MetaXRAudioSource：Gain Boost dB、Enable Acoustics、Reverb Send dB、Enable Spatialization。
Experimental Features：HRTF Intensity、Volumetric Radius、Directivity Pattern／Intensity、Early Reflections Send、Reverb Reach、Occlusion Intensity、Direct Sound Enabled、Medium Absorption。

目前三個定位聲源的 Min/Max Distance 是 1/500m、Logarithmic Rolloff、Doppler 1；Radius 0、HRTF 1。
想要超過指定距離真的靜音，使用 Linear 或 Custom 的歸零曲線；Logarithmic 不能把 Max Distance 當成靜音邊界。
建議試聽起點（不是已套用的設定）：蝴蝶 Min Distance 0.3m、Doppler 0、Radius 0.03m、HRTF 1；門 Radius 0.3～0.6m、Min Distance 0.5～1m。
混響需要對應的聲學／反射引擎；Occlusion Intensity 需要 Acoustic Ray Tracing 與聲學幾何，僅放 GLB 或勾選欄位不會自動讓牆壁擋聲音。
可試效果：門後低通濾波→開門逐漸恢復高頻；寬聲源讓整扇門發聲；降低直達聲、增加混響營造難定位的遠處空間。
D1 音檔是雙聲道，蝴蝶和 Metro 是單聲道。Meta 定位音源建議 mono；可考慮 D1 的 Force To Mono，但這會影響同音檔所有用途，本次未套用。

## 驗證與參考

13 項桌面 Play 檢查通過：移動播／停等暫停、聲源同物件、D2 啟動、無提早播放、無每幀重啟、空間化與停用清理。
Console 0 errors。尚未戴 Quest 進行方向感、遮擋與音量平衡的實機試聽。

參考：Unity CLI 的 scripts／scenes 文件、Unity 6.3 Audio Source component reference、Meta Apply Spatialization in Unity。
https://docs.unity.com/en-us/engine/6000.3/manual/audio/reference/class-audio-source/source-reference
https://developers.meta.com/horizon/documentation/unity/meta-xr-audio-sdk-unity-spatialize/