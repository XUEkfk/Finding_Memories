# 參考遊戲與技術研究

本文件集中保存 Finding Memories 的遊戲設計參考、第三方技術重現資料、原始碼閱讀範圍，以及本專案實際採用／不採用的部分。參考資料是研究依據，不等於原作內部規格，也不代表本專案已實作相同方案。

## 1. 參考遊戲：Viewfinder

- Steam 遊戲頁：[Viewfinder](https://store.steampowered.com/app/1382070/Viewfinder/)
- 參考定位：核心遊戲概念與玩家體驗。
- 主要觀察方向：
  - 透過照片／影像改變玩家對空間的理解。
  - 將影像內容與遊戲世界中的空間結果建立關係。
  - 以「影像中的內容影響現實空間」作為解謎體驗的一部分。

### 對 Finding Memories 的啟發

Finding Memories 參考的是「照片改變／延伸現實空間」的遊戲概念，不是複製 Viewfinder 的完整解謎設計或內部技術。

本專案目前採用的實作方向，是由 Capture Camera 拍攝來源場景，從場景既有 Mesh 擷取視錐內幾何，再將切割結果以相機空間方式交給 B Camera 呈現。這是本專案自行選定的技術方案，不能描述成 Viewfinder 已公開證實的內部實作。

> 若後續補入 Viewfinder 開發者訪談、演講或技術文章，應在此列出原始標題、作者／講者、發布平台、日期與直接連結，並標示哪些內容是公開陳述、哪些是本專案的推論。目前不以未核實的訪談摘要作為技術規格。

## 2. 技術參考：TNTC Unity ViewFinder 重現專案

- GitHub：[ToughNutToCrack/ViewFinder](https://github.com/ToughNutToCrack/ViewFinder)
- 技術重現影片：[YouTube](https://www.youtube.com/watch?v=rdExK08zYBI)
- 參考定位：第三方 Unity 技術重現，研究相機視錐候選物件偵測、Mesh Cutting 與照片流程的實作方式。
- 重要界線：這不是 Viewfinder 官方原始碼，也不能據此推定 Viewfinder 原作內部如何實作。本專案不直接移植 TNTC 整套專案。

### 2.1 原始碼閱讀清單

以下檔案名稱與研究方向，整理自 2026-11-18 的技術研究紀錄。

| 檔案 | 研究用途 |
|---|---|
| `CustomFrustumLocalSpace.cs` | 建立 Left／Right／Top／Bottom 邊界偵測體積及中央視錐偵測體積；計算視錐角點與邊界平面，協調候選收集與切割流程。 |
| `CollisionChecker.cs` | 透過 Trigger 進入事件依 side 分類候選物件，並使用 Layer 過濾。 |
| `Cutter.cs` | 將切割平面轉入目標 Mesh 局部座標；逐 SubMesh／Triangle 判斷頂點側別、計算交點、拆分三角面、插值頂點資料並補切面。 |
| `CutPiece.cs` | 管理連續切割過程中的切割片段。 |
| `GeneratedMesh.cs` | 管理／產生切割後的 Mesh 結果。 |
| `MeshTriangle.cs` | 表示與處理 Mesh 三角形資料。 |
| `Polaroid.cs` | 研究照片物件及拍攝／放置流程的整合方式。 |
| `PolaroidFilm.cs` | 研究照片畫面與幾何內容的保存／呈現方式。 |

原始碼閱讀應以 TNTC Repository 當前版本為準；若檔案名稱或實作已變動，需重新檢查，不可只依本表推定目前程式內容。

### 2.2 偵測與切割的責任差異

TNTC 的研究紀錄特別指出：

- Left／Right／Top／Bottom 邊界 Collider 與中央 Collider 是**候選物件偵測器**。
- Trigger 事件負責收集、分類候選物件及 Layer 過濾。
- Collider 本身不是 Mesh Cutting。
- 真正切割使用獨立的平面／幾何資料。
- TNTC 中央偵測體積是由相機頂點與遠端四角構成的四角錐；不可未經檢查就稱為完整 Near／Far 截錐體。

這項區分是本專案設計偵測流程時的重要參考：候選收集與 Mesh 幾何切割必須分開理解、分開驗證。

## 3. 參考方案與本專案目前架構的差異

TNTC 的程式流程與 Finding Memories 的需求並不完全相同。本專案曾經規劃過預先配置 Geometry Package／Photo Geometry Data 的方案，但後續已改為 Capture Camera 動態擷取與相機空間複製。

| 面向 | TNTC 研究對象 | Finding Memories 目前方向 |
|---|---|---|
| 幾何來源 | 即時相機所拍攝場景中的 Mesh | Capture Camera 拍攝來源場景時，從 Unity 場景既有 Mesh 擷取 |
| 候選偵測 | Trigger 體積收集候選物件 | 依 Capture Camera 視錐偵測候選物件 |
| 幾何切割 | 使用獨立切割平面處理 Mesh | 使用 #12 共用 Runtime Mesh Cutting；#13 目前採 Inside |
| 照片與幾何關係 | 依 TNTC 專案自身的 Polaroid／Film 流程 | Render Texture 保存畫面；切割結果 GameObject／Mesh 直接交接 |
| 結果呈現 | 依 TNTC 專案自身流程 | #13 建立 Capture Camera 底下的相機空間結果；#15 負責複製至 B Camera |
| 資料封裝 | 以原始專案實作為準 | 不建立 Photo Geometry Data 容器，不額外序列化／封裝 Mesh |
| 目的地處理 | 以原始專案實作為準 | #15 不切割、刪除或替換目的地原始 Mesh |

### 目前 Finding Memories 的責任分工

- **#12**：共用 Runtime Mesh Cutting 核心，保留 Inside／Outside 通用能力。
- **#13**：Capture Camera、Render Texture、視錐候選偵測、呼叫 #12 取得 Inside 結果，並建立相機空間切割結果物件。
- **#15**：接收 #13 的結果物件，複製到 B Camera 底下並負責呈現；不執行目的地 Mesh Cutting。

## 4. 可借鑑與不可直接移植的內容

### 可作為研究參考

- 視錐幾何與候選物件偵測的拆分方式。
- Trigger 偵測與真正 Mesh Cutting 的責任分離。
- 多個偵測區域的候選物件分類、Layer 過濾與去重。
- 將切割平面轉換至 Mesh 局部座標的處理思路。
- 三角形跨越切割平面時的交點計算、頂點資料插值與切面封口。
- 照片物件、畫面與幾何結果之間的流程關係。

### 不可直接視為本專案需求

- TNTC 的完整資料結構、物件階層與生命週期。
- TNTC 的照片／Film 封裝方式。
- TNTC 的相機投影、座標轉換與切割平面計算細節，未經本專案驗證不得直接照搬。
- 將 Trigger Collider 當成實際 Mesh Cutting 平面。
- 將 TNTC 的四角錐偵測體積直接描述成完整 Near／Far 截錐體。
- 將第三方重現專案的實作宣稱為 Viewfinder 官方技術。

## 5. 研究與決策紀錄

- **2026-11-18**：在 Issue #13 留存 TNTC 技術研究指示、Repository／影片連結、原始碼閱讀清單，以及當時 Geometry Package 方案的研究要求。
- **後續架構決策**：Finding Memories 改採 Capture Camera 動態擷取與相機空間複製；早期預先配置 Geometry Package 的要求僅保留作為歷史背景，不再是目前實作規格。
- **目前原則**：參考專案只提供研究方向。任何座標、投影、幾何或效能結論，都必須由 Finding Memories 自身的程式與 Unity 測試證實。

原始研究紀錄：[Issue #13，2026-11-18 技術人員執行通知](https://github.com/XUEkfk/Finding_Memories/issues/13#issuecomment-6971481331)。
