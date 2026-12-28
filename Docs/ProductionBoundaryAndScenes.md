> 最新操作請看 [製作版操作手冊](操作手冊.md)。本頁保留當時製作紀錄；D5 已改為關門交接 S3、D3 門聲已改開場播放，舊段落請以新手冊為準。

> S1/S2 已改接詳細互動；本頁舊 D5 直接換場／六面起始網格說明已被 [S1S2Interaction.md](S1S2Interaction.md) 取代。

# 網格編輯、限縮預覽與製作版換場

## 開啟

Unity 選單：**Tools → Walking Experience → 開啟製作版與 S1S2 編輯場景**。
會開啟 `Assets/Production/Scenes/ProductionCore.unity` 和 `World_S1S2.unity`。
原本的 ImportTest、TestData 場景保持原樣。

## 編輯 S1／S2 網格

選取 World_S1S2 / Content / S1_VR 上的 **Editable Boundary**。
原始來源是 `Assets/S1/Ready/S1_VR.prefab`，也可直接開啟 Prefab 編輯。

- 「Scene 編輯網格」選一面；拖兩端箭頭改長度／方向，拖底部中央控制柄移動整面；上方方塊改高度。
- 綠色箭頭表示內縮方向。方向相反時，在 Walls 對應項目切換 Flip Inward。
- 「Scene 編輯門洞」選一個門洞；拖中央箭頭改位置、側方方塊改寬度、頂端方塊改高度。
- 「此門洞開啟（無網格）」控制是否留下缺口；關閉後恢復完整網格。
- 「穿過此門切換下一場」開啟時，從內側穿出門洞會切換下一個內容 Scene。
- 初始建立 D1～D5 五個門前的網格面，以及一個 **S2 TV 前網格（請依展場調整）**。TV 面是明確標示的初始參考位置，沒有自動推定最終展場配置。
- D1～D3 初始封閉；D4、D5 有缺口；D5 初始設定為下一場出口。
- 這些是獨立邊界面，並非強制封閉多邊形。任意拖拉後不會自動補齊相鄰面的接縫，轉角位置由作者安排。

Scene 中的門洞是**網格缺口與穿越判定**，不會替任意 GLB 切開實體模型牆面。移動缺口後，請同時確認它與原模型的門對齊。

若在場景內編輯 Prefab instance，改動先保存為該場景的 override；要讓其他 instance 一起使用，請在 Prefab 模式編輯，或用 Unity 的 Overrides → Apply 套回原 Prefab。

## 限縮預覽

- 「已完成限縮次數」：選擇累積到第幾次事件。
- 「下一次限縮預覽」：0～100% 顯示下一次移動的中間位置。
- 綠：該步起點；橘：該步觸發後；白：滑桿中間位置；青：門洞；黃色平面：0.3m 距離參考。
- 「回到初始預覽」還原觀看狀態，預覽不會把位移寫回牆端點。
- 每個事件可選不同的網格面與內縮距離，預設 D1、D2、D3、S2 TV 各 0.15m。
- 「測試頭部位置」顯示可拖曳測試點及到實際網格實心部分的距離，並指出是否會顯現。它也考慮端點、門洞和限縮預覽進度。
- 實際 Play 的距離判定是到有限網格面實心區域的最短距離，不是整張無限平面。門洞中間不會因為有一面隱形牆而顯現網格；接近門框實心部分仍可能顯現。
- Play 中可按「觸發下一次限縮」「重設本次限縮」。Automatic Shrink On Approach 預設關閉，避免在尚未完成正式門事件流程時，僅靠近就推進所有章節；可自行開啟測試依序靠近觸發。

本次的限縮預覽針對網格。S3／S4 房間與網格共用行走距離縮放、三輪找門等詳細互動仍按本次範圍保留待接。

## 測試換場

按 Play，選取 **ProductionCore / Experience Flow（換場控制）**。
Inspector 有三個切換按鈕：S1＋S2、S3＋S4 粉色房間、S5 美援大樓。

- 下一段內容以 Additive 非同步預載；Inspector 顯示下一場是否準備完成。
- 切換時短暫淡出，交接內容後淡入；卸載上一場與釋放未用資源在遮罩期間進行。
- 頭顯 Rig 常駐，不在各內容 Scene 重複建立。
- 新內容的 EntryAnchor 對齊目前觀眾的水平位置與朝向；不移動頭顯或真實追蹤位置。
- 同時只執行一個換場請求，避免重複點按造成多個場景一起切換。
- D5 開啟的門洞也可觸發 S1/S2 → 粉房。粉房有供換場測試用的出口；其他詳細互動未接。
- Editor 無 XR 裝置時，Game 視窗用方向鍵移動、Q/E 轉向，提供 1.6m 測試眼高。這段模擬不在 Quest Player 中執行。
- 粉房與美援模型只做初始等比例平面尺寸與地面對齊，不修改原 GLB；最終入口、模型尺度與展場對位仍可在內容 Scene 中調整。

Build Settings 已把 ProductionCore 與三個內容 Scene 放入清單，原場景項目保留。本次沒有切換專案建置平台或製作 APK。

Quest 的實際載入速度、記憶體與幀時間需以頭顯上正式 APK 驗證。Editor 測試通過不代表已保證 Quest 完全零卡頓；尚未預載完成時按切換，遮罩會等內容準備好才放開。
最後 Passthrough 結尾屬後續互動，本次尚未接入。

## 修改前備份

- GitHub branch：`backup/before-boundary-editor-scenes-2026-12-21`
- Commit：`66dda9f38418fe869271b31f99a9cd61d1fe4627`
- https://github.com/ChenPinJhen/WalkingBoundaryTest/tree/backup/before-boundary-editor-scenes-2026-12-21

需要取回備份時，先保存目前改動，再從上述分支建立獨立 checkout，避免直接覆蓋後續工作。

## 程式與檢查

- Assets/Production/Scripts：EditableBoundary、ProductionStage、ProductionSceneFlow、ProductionRigSimulator。
- Assets/Production/Editor：網格 Scene／Inspector 編輯器、換場 Inspector 與開啟選單。
- AgentScripts/BuildProductionExperience.cs：一次性 Unity API 建置來源；已完成的內容場景不應再次執行建置器覆寫。
- AgentScripts/VerifyProductionExperience.cs：幾何／Prefab 與桌面換場驗證入口，不進入 Player 建置。
- 工具參考 Unity 6.3 的 Handles.PositionHandle、Editor.OnSceneGUI、Custom Editors、SceneManager.LoadSceneAsync 文件，及本機 Pipeline 的 scripts、scenes、prefabs、capture 文件。

## 本次驗證結果

- 48 項幾何／Prefab 檢查通過。
- 13 項桌面 Play 檢查通過：更新幀有前進、D5 實際穿越事件、預載粉房／美援、拒絕同時換場、全程一個 XR Rig、追蹤位置不變、淡出遮罩釋放、返回 S1。
- Editor 量測：S1/S2 → 粉房約 0.57 秒，粉房 → 美援約 0.29 秒，包含淡出入；內容啟用約 0.07／0.03ms。不是 Quest 效能保證。
- 實際滑鼠拖曳網格端點及門洞寬度成功；Undo 後場景網格資料與 Prefab 完全一致。
- 已檢查三段實際畫面，並調整粉房入口避開後牆家具。
- ADB 沒有連線裝置，未製作或安裝 APK，未驗證 Quest 幀率。
