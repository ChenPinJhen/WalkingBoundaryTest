# WalkingBoundaryEditor

選取 VR Walking Boundary，可在 Walking Boundary 元件下方操作：

- 手動切換至對角斜直線／重設為自由探索。
- Play Mode 顯示四面網格的完成狀態與安全交接提示。
- Play Mode 按「回到左下角出生點」。

路線按鈕會重設該階段尺寸與折返狀態。編輯模式支援 Undo 並標記場景需要儲存；Play Mode 的變動僅用於當次體驗。
模型切換由 BoundarySceneSequenceEditor 提供，蝴蝶節點由 ButterflyGuideEditor 的 Scene Handles 提供。

完整操作見 [WalkingExperience.md](WalkingExperience.md)。
