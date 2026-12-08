# BoundaryModelScaler

每個新模型的根物件各掛一份，可獨立選擇 X／Y／Z 是否隨 WalkingBoundary 限縮。
目前五個模型預設 X、Z 開啟，Y 關閉；需要高度也變化時再勾 Y。

元件保留初始位置與縮放，以邊界中心及地板高度作為縮放基準。
X／Z 使用邊界提供的對應倍率，Y 使用兩者中較小的倍率。每次新目標以 `Shrink Duration` 做 SmoothStep 平滑縮放，場景設為 5 秒。

切換模型時直接還原該根物件初始 Transform，不產生臨時父物件或重新改父層，所以可反覆開關模型。
若開啟 Scale Y，天花板網格高度也同步縮放。

操作與場景結構見 [WalkingExperience.md](WalkingExperience.md)。
