> 2026-12-28 更新：Hub 的同版本路徑衝突已修正，現在從 Hub 開專案也會使用 E 槽完整版本。詳見 [後續修復紀錄](AndroidSDKHubRepair-20261228.md)。下文為 12/19 當時的處理紀錄。

# Windows 重設後的 Unity 環境修復（2026-12-19）

修復前已建立 GitHub 備份：
- Branch: backup/before-windows-reset-repair-2026-12-19
- Commit: cd3020baa88a208d4db0cf3974d7ff14f44d4ed4
- https://github.com/ChenPinJhen/WalkingBoundaryTest/tree/backup/before-windows-reset-repair-2026-12-19

## 使用方式

雙擊專案根目錄的 `Open-With-Complete-Unity.cmd`。它會用原本保留在 E 槽、Android 模組完整的 Unity 6000.3.15f1 開啟此專案：

`E:\Programs\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe`

Unity Hub 目前登錄的同版本仍位於 C 槽，該安裝缺少 Android Build Support；直接從 Hub 的原本項目開啟仍可能遇到 SDK not found。Hub 拒絕同版本重複登錄。曾嘗試將 E 槽相同版本的 Android 模組補回 C 槽，但 Windows 拒絕寫入 Program Files，沒有複製成功，也未改動 C 槽模組。無須先解除安裝 C 槽版本，即可使用上述啟動檔正常開啟。

## 修復內容

`Assets/S1/Textures/T020.png` 原本實際為 WebP，造成 Unity 無法讀取。已轉為真正的 PNG；640×455 原始尺寸與解碼後 BGRA 像素逐位元組驗證一致，保留原有 .meta GUID。Unity Texture Importer 仍沿用原設定，載入的 Texture2D 為 512×512。

## 驗證結果

- 活動場景：Assets/Scenes/ImportTest.unity；未切換、覆寫或還原場景。
- Unity Editor 來源：E 槽上述路徑，6000.3.15f1。
- Android Build Support：BuildPipeline.IsBuildTargetSupported(Android) = true。
- SDK、NDK、JDK 均解析至 E 槽 AndroidPlayer 內建目錄。
- T020 貼圖成功載入。
- 重新編譯成功；Console 0 errors、2 warnings。
- 2 筆警告為 Meta Project Setup Tool 的建議摘要。實際待辦：Data Use Checkup、App ID/package name、更新 Meta XR Simulator，以及 Standalone 的 Meta XR Operator 啟用建議。這些不屬於 SDK 遺失或編譯錯誤，未自動改動。
- Meta Horizon 的 OpenXR runtime 已註冊；此次未進行頭顯實機或 APK 建置測試。

場景、蝴蝶引導、模型預覽與隨行走旋轉等功能未在此次修復中更動。