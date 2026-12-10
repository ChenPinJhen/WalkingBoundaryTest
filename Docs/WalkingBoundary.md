# WalkingBoundary

目前實作詳見 [完整操作說明](WalkingExperience.md)。舊版 5 × 4 → 4 × 3 和腳步流程已由新版替換。

Hybrid 以 5 × 6m 自由探索起跑。四面網格各觸發一次後，觀眾回到斜線走廊內才自動切換。探索不限縮；斜線於兩端折返後逐步限縮，最後為中央 1 × 1m。

- `Exploration Size`：本地 X／Z 的範圍，預設 5、6。
- `Reveal Distance`：側牆顯示距離，場景為 0.3m。
- `Spawn Inset`：左下角出生時往內保留的距離，預設 0.35m。
- `Start With Exploration`：每次 Play 重設為探索；關閉可從手動預覽階段起跑。
- `Shrink Step`：場景為每端 0.15m。網格在新舊範圍都不顯示時才套用內縮。
- `CurrentArea`、`CurrentModelScale`、`TargetModelScale`：提供模型縮放與蝴蝶路線使用。
- `VisitedEdgesMask`：左=1、右=2、下=4、上=8。
- `HasVisitedEdgesAt`：避免蝴蝶略過觀眾尚未真正觸發的側牆。
- `SetHybridDiagonal`：自動流程與 Inspector 共用的路線切換入口。

Square／Straight 枚舉數值保留，舊場景引用仍可讀取；本次 SampleScene 使用 Hybrid。
