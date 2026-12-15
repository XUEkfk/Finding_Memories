# 技術總覽

## 技術方向
本專案正式採用動態擷取型照片幾何流程。Capture Camera 拍攝來源場景，依相機視錐擷取場景既有 Mesh；玩家放置照片時，再依照片的目的地範圍切割目前場景並放入保存的幾何。

技術參考分工：
- **Viewfinder**：遊戲概念與照片改變空間的設計參考。公開資料不等於原作完整內部技術規格。
- **TNTC**：第三方 Unity 技術重現，作為視錐偵測與 Mesh Cutting 的實作研究參考；不是 Viewfinder 原始程式碼，也不代表本專案直接移植整套方案。

## 系統責任
| Issue | 責任 |
|---|---|
| #12 | 共用四平面 Runtime Mesh Cutting 核心，Inside／Outside 策略、API 與核心測試 |
| #13 | Capture Camera、Render Texture、來源視錐偵測、候選收集、來源幾何擷取及 Photo Geometry Data |
| #15 | 目的地範圍、候選收集、Outside 切割、場景替換、幾何放置與失敗復原 |
| #9／#10 | 照片持有、對焦、位置、深度與旋轉 |
| #11 | 照片放置合法性驗證 |

拍攝端與放置端共用切割演算法，但各自保有獨立流程與責任。

## 核心資料流程

### 拍攝端
1. Capture Camera 拍攝來源場景。
2. Render Texture 保存照片畫面。
3. Frustum Detection 產生四個數學邊界平面及候選物件。
4. 將候選 Mesh 與 Inside 策略交給 #12。
5. 將回傳幾何轉換至照片參考座標並保存 Photo Geometry Data。

### 放置端
1. 讀取 Photo Geometry Data 與照片最終目的地 Transform。
2. 建立目的地替換視錐並收集目的地候選 Mesh。
3. 將候選 Mesh 與 Outside 策略交給 #12。
4. 保留目的地視錐外幾何。
5. 將照片保存幾何轉換並放入目的地。
6. 完成原場景替換或執行失敗復原。

## 場景配置概念
目前規劃 A、B 兩區位於同一個 Unity Scene：
- A：玩家可見的目前場景。
- B：Capture Camera 的來源場景區域，正常玩家視角下隱藏。

實際物件分類、候選收集規則與相機生命週期仍由 #13／#15 實作確認。

## 共用 Mesh Cutting
目前已有 MeshPlaneCutter 單平面切割原型，以及兩支四平面流程測試程式：
- PhotoFrustumSequentialCutTest
- PhotoFrustumSceneCutTest

現階段四平面流程與平面轉換邏輯仍存在於測試程式中。#12 的正式工作是整理成可由 #13、#15 共用的核心，而不是把測試程式直接當成最終架構。

## 座標轉換
來源幾何與目的地 Transform 的座標轉換方式尚未定案。需研究參考遊戲、TNTC 技術重現與本專案既有程式，並以實際測試確認座標基準、矩陣組合及乘法順序。未完成前不得將某個推測公式寫成正式規格。

## 技術基線
Unity 與套件版本以 ProjectSettings/ProjectVersion.txt、Packages/manifest.json 及 Packages/packages-lock.json 為準。

## 目前實作狀態
- **原型已測試**：視錐偵測、單平面切割、四平面連續切割、場景候選物件收集與結果生成。
- **待正式整理**：#12 共用核心 API、錯誤狀態與獨立測試。
- **待實作**：#13 動態 Capture Camera 與 Photo Geometry Data。
- **待實作**：#15 目的地正式替換與失敗復原。
- **待整合**：#9／#10／#11 與拍攝、放置流程的端到端串接。

## 不可混淆的技術限制
Render Texture 是影像，不是 3D 幾何資料。來源幾何取自 Unity 場景中的 Mesh。Mesh 支援範圍、材質、Collider、階層與複雜拓樸仍須逐項驗證。
