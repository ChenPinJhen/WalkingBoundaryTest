# Unity 重開後 Android SDK not Found：Hub 開錯安裝位置

修復前 GitHub 備份：`backup/before-sdk-hub-path-fix-20261228-1023`，commit `ff08abf`。

## 原因

電腦重設後，C 槽重新安裝了一份 `6000.3.15f1`，但沒有 Android Build Support。E 槽原有同版本的 Android／SDK／NDK／OpenJDK 仍完整。Unity Hub 原本開啟的是 C 槽那份，所以即使專案在 E 槽，仍然會跳 SDK 遺失。

專案的位置和 Editor 安裝的位置是兩件事；只看版本號也分不出兩份安裝。

## 本次修正

- Hub Editor 安裝根目錄設為 `E:\Programs\Unity\Hub\Editor`。
- 在 Hub 的 `editors-v2.json` 明確登錄 E 槽 `6000.3.15f1` 為外部 Editor，保留其他既有登錄。
- 在 `excludedEditorFolders.json` 排除 C 槽不完整的同版本目錄，避免自動掃描誤選。
- 重新啟動 Hub 載入登錄，再從 Hub 專案列實際開啟 WalkingBoundaryTest。
- C 槽與 E 槽安裝均保留，沒有解除安裝、搬動安裝資料夾或修改場景／互動程式。

只改安裝根目錄或排除清單時，Hub 4.0.4 實測仍可能選 C 槽；最後必須明確登錄 E 槽版本並重啟 Hub，且檢查實際啟動的 Editor 路徑。

Hub 路徑設定的本機備份在 `E:\畢制測試\UnityHub-SDK-Repair-20261228`。原本 Editor 安裝根目錄是 `C:\Program Files\Unity\Hub\Editor`。若要還原，先退出 Hub，恢復備份的 `editors-v2.json`、`excludedEditorFolders.json`，並把安裝根目錄改回 C 槽；這會重新出現原本同版本誤選問題。

## 之後你可以自己檢查

1. 在 Hub「安裝」找到 `6000.3.15f1`，從「管理 → 在檔案總管中顯示」確認是 E 槽那份。
2. 開專案後，到 `Edit → Preferences → External Tools` 檢查 Android SDK、NDK、JDK 使用該版本內建工具，路徑應在：
   `E:\Programs\Unity\Hub\Editor\6000.3.15f1\Editor\Data\PlaybackEngines\AndroidPlayer`。
3. SDK、NDK、JDK 分別位於其中的 `SDK`、`NDK`、`OpenJDK` 子資料夾。
4. 專案根目錄的 `Open-With-Complete-Unity.cmd` 仍可直接指定完整的 E 槽版本，是備用開啟方式。

## 驗證結果

- 從 Unity Hub 專案列啟動後，實際 Editor 路徑為 `E:/Programs/Unity/Hub/Editor/6000.3.15f1/Editor/Unity.exe`。
- `BuildPipeline.IsBuildTargetSupported(Android)` 為 true。
- AndroidExternalToolsSettings 的 SDK、NDK、JDK 全部解析到上述 E 槽 AndroidPlayer 內建目錄。
- ProductionCore 與 World_S1S2 場景正常開啟，沒有 SDK not Found 對話框。
- Console：0 errors、2 warnings；警告為 Meta Project Setup Tool 的既有待辦摘要，未清除或變更無關設定。
- 沒有進行 APK 建置，也沒有更動目前建置平台或升級 Editor。

參考：[Unity 6.3 Android environment setup](https://docs.unity3d.com/6000.3/Documentation/Manual/android-sdksetup.html)。
