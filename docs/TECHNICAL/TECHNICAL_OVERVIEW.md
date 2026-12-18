# 技術總覽

## 技術方向
本專案目前正式採用「相機空間複製」流程。Capture Camera 拍攝來源場景，依相機視錐偵測候選物件，使用共用 Runtime Mesh Cutting 核心取得視錐內的來源幾何，再將結果轉換至 Capture Camera 局部座標。後續由 #15 將切割結果複製到 B Camera 底下呈現。

目前不使用 Photo Geometry Data 容器，也不在放置端切割或替換目的地原始 Mesh。

## 參考遊戲與技術研究
本專案的參考來源、原始碼閱讀清單、技術差異與可借鑑範圍，集中記錄於 [參考遊戲與技術研究](REFERENCE_GAMES_AND_TECHNICAL_RESEARCH.md)。

- **Viewfinder**：遊戲概念與照片改變空間的設計參考。公開資料不等於原作完整內部技術規格。
- **TNTC**：第三方 Unity 技術重現，作為視錐偵測與 Mesh Cutting 的實作研究參考；不是 Viewfinder 原始程式碼，也不代表本專案直接移植整套方案。
- 研究 TNTC 時，必須區分 Trigger 候選物件偵測與真正的 Mesh Cutting；Trigger Collider 不是切割平面。
- TNTC 早期研究曾以預先配置 Geometry Package 為前提；Finding Memories 後續已改為 Capture Camera 動態擷取與相機空間複製，早期方案只保留為歷史背景。

## 系統責任

| Issue | 責任 |
|---|---|
| #12 | 共用四平面 Runtime Mesh Cutting 核心，提供 Inside／Outside 策略及結果 |
| #13 | Capture Camera、Render Texture、來源視錐偵測、候選收集、Inside 切割、相機空間幾何結果 |
| #15 | 接收 #13 切割結果，複製到 B Camera，驗證呈現與多照片並存 |
| #9／#10 | 照片持有、對焦、位置、深度與旋轉 |
| #11 | 照片放置合法性驗證 |

#12 提供通用切割能力；目前正式流程由 #13 呼叫 Inside。Outside 能力保留，但 #15 不再呼叫目的地 Outside 切割。

## 核心資料流程

### 拍攝與來源擷取（#13）
1. Capture Camera 拍攝來源場景。
2. Render Texture 保存照片畫面。
3. Frustum Detection 依視錐偵測候選物件。
4. 候選 Mesh 與 Inside 策略交給 #12。
5. 接收切割結果並轉換至 Capture Camera 局部座標。
6. 將相機空間幾何結果交給 #15。

### B Camera 複製與呈現（#15）
1. 接收 #13 的切割結果。
2. 複製切割結果物件至 B Camera 底下。
3. 初始 Local Transform 使用 Identity 作為預期基準。
4. 驗證 MeshFilter／MeshRenderer、材質與必要元件。
5. 驗證 B Camera 與 Capture Camera 的投影相容性。
6. 驗證遮擋、呈現及多張照片同時存在。

目前 #15 尚待實作與驗收，以上為目標流程，不代表已完成。

## 相機與座標關係
- Capture Camera 負責拍攝及視錐偵測。
- 切割結果轉換至 Capture Camera 局部座標。
- 已確認目前 Inside 結果位於 Capture Camera 底下，會跟隨其移動與旋轉。
- B Camera 是複製結果的呈現端。
- B Camera 投影需與 Capture Camera 相容，具體參數需實測。
- 不得未經確認更改玩家 Main Camera。
- 不得在文件中預先指定未經測試的座標矩陣公式或乘法順序。

## 共用 Mesh Cutting
#12 保留 Inside／Outside 通用策略。現有測試程式包括：
- PhotoFrustumSequentialCutTest
- PhotoFrustumSceneCutTest

目前 #13 使用 #12 的 Inside 策略擷取視錐內來源幾何。#15 不執行目的地 Mesh Cutting。Outside 能力不代表目前放置流程會使用它。

## 已實測紀錄（2026-12-16）
- Scene Cut 候選 31 個、成功 31 個、失敗 0 個、不支援 0 個。
- Inside 31 個、Outside 15 個。
- 原始來源物件未刪除或隱藏。
- 31 個 Inside 結果位於 Capture Camera 底下，會跟隨其移動與旋轉。
- 使用者確認目前幾何位置與 Render Texture 畫面觀察吻合。
- Bottom Trigger 紅標經使用者後續修改後已消失，移動 Capture Camera 未復現。
- 偵測完成訊息重複兩次仍待查。

這些紀錄只支持來源偵測、切割與相機空間結果，不代表 B Camera 複製已完成。

## 技術基線
Unity 與套件版本以 ProjectSettings/ProjectVersion.txt、Packages/manifest.json 及 Packages/packages-lock.json 為準。

## 目前實作狀態
- **已實測**：Capture Camera、視錐候選偵測、Inside 切割、相機空間轉換與跟隨。
- **待 #15 實作**：將切割結果複製到 B Camera。
- **待 #15 驗收**：投影相容性、材質、遮擋、多張照片並存與清理。
- **待整合**：照片操作與合法性驗證流程的端到端串接。

## 不可混淆的技術限制
Render Texture 是影像，不是 3D 幾何資料。來源幾何取自 Unity 場景中的 Mesh。Mesh 支援範圍、材質、Collider、階層與複雜拓樸仍須逐項驗證。
