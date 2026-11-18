# Finding Memories｜Issue、Branch 與 Commit 追蹤表

> 基準日期：2026-11-18（核心技術方向更新）  
> 資料來源：GitHub Repository 查核與 Issue 內容。此表需隨每次工作更新。  
> 注意：下列 Issue 的 Open／Closed 狀態需以 GitHub 即時頁面為準；本表記錄工作定位與依賴，不以此推定已驗收。

## 1. Issue 清單與責任分工

| Issue | 標題／責任 | PM 定位 |
|---|---|---|
| [#1](https://github.com/XUEkfk/Finding_Memories/issues/1) | Player 第一人稱移動與視角控制 | 既有玩家控制工作；依原驗收證據追蹤 |
| [#2](https://github.com/XUEkfk/Finding_Memories/issues/2) | 專案進度監控與職位交接文件 | PM 文件與跨職位協調 |
| [#4](https://github.com/XUEkfk/Finding_Memories/issues/4) | 舊版 PhotoSceneMapping／Prefab Generator 原型 | 歷史原型紀錄；不再作為核心方案 |
| [#9](https://github.com/XUEkfk/Finding_Memories/issues/9) | 照片拿取、對焦、確認、取消流程 | 玩家互動流程 |
| [#10](https://github.com/XUEkfk/Finding_Memories/issues/10) | 照片目的地位置、深度與平面旋轉 | 照片 Transform 操作 |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片擺放範圍與合法性驗證 | Validator；不可誤擋可替換場景物件 |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | Phase A：照片 Geometry Data 與 Virtual Frustum 偵測原型 | **目前優先；先提交方案，待使用者確認** |
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | Phase B：Runtime Mesh Cutting 與幾何替換 | **依賴 #13；等待 Phase A 驗收** |

### 1.1 核心依賴

`#13 → #12`

- #13 定義照片資料、來源透視、Virtual Camera、局部座標、四側邊界偵測體積與中央視錐偵測體積。
- #13 的方案需先交使用者確認，原型完成後再由使用者確認結果。
- #12 使用 #13 已確認的座標與視錐規格，負責場景 Mesh 切割、視錐內外幾何處理及照片 Geometry Package 替換。
- 未完成 #13 前，不開始 #12 的完整 Mesh Cutting。

#9、#10、#11 是玩家擺放流程、操作與合法性驗證，不取代 #13／#12 的空間幾何工作。

## 2. Branch 清單

| Branch | 用途 | PM 判定 |
|---|---|---|
| `master` | 預設分支 | 不直接在此開發 |
| `feature/first-person-camera-controls` | 第一人稱鏡頭控制 | 依 GitHub 最新差異及 PR 狀態追蹤 |
| `docs/project-documentation` | 專案文件 | 舊文件分支；更新前先比較差異 |
| `docs/pm-project-management` | PM 文件更新 | 本次 PM 文件工作分支 |

新增核心技術分支時，需依 #13 或 #12 的實際開發工作建立，不預先假設分支已存在。

## 3. 近期技術決策紀錄（2026-11-18）

使用者確認：
- 照片媒介採混合方式：預先存在的 2D 照片對應預先配置的 3D Geometry Package。
- 放置行為採場景替換：切除／移除照片視錐範圍內原場景幾何，再放入照片幾何。
- 偵測參考 TNTC：四個邊界偵測體積＋中央視錐偵測體積。
- Trigger 偵測器與 Mesh Cutting 平面分離。
- TNTC 是第三方 Unity 重現，不是 Viewfinder 原作程式碼。

技術參考：
- GitHub：https://github.com/ToughNutToCrack/ViewFinder
- YouTube：https://www.youtube.com/watch?v=rdExK08zYBI

## 4. Commit 與 PR 追蹤規則

本文件不複製舊快照中可能過期的 Commit 清單作為最新狀態。每次技術工作應從 GitHub 查詢實際 Commit SHA、變更檔案及 PR，再更新本節。

| 工作 | Branch | Commit | PR | 測試／驗收 |
|---|---|---|---|---|
| #13 Phase A | 待建立／確認 | 尚無本次實作紀錄 | 尚無 | 尚未實作 |
| #12 Phase B | 等待 #13 | 尚無 | 尚無 | 等待依賴 |
| PM 文件 | `docs/pm-project-management` | 本次文件更新 Commit 由 GitHub 回傳 | 依既有流程建立／審查 | 文件內容待 PM 核對 |

## 5. 工作追蹤規則

所有工作遵循：

`Issue → Branch → Commit → Pull Request → Review → Merge`

### Issue
必須包含：
- 問題或需求背景。
- 目標與工作範圍。
- 不包含的項目（避免範圍膨脹）。
- 驗收條件。
- 測試方式與限制。
- 前置依賴與相關 Issue。

### Branch
- 一個 Branch 對應一個主要工作目的。
- 從最新且正確的基準分支建立。
- 不把無關修正混入同一分支。
- 不在未確認差異前直接合併過期分支。

### Commit
- 一次 Commit 儘量只處理一個邏輯單位。
- 訊息需說明實際修改，不可把預期功能寫成已完成。
- PM 追蹤 Commit SHA 與變更檔案。

### Pull Request
- PR 必須連結對應 Issue。
- 說明修改內容、測試方式與測試結果。
- 明列尚未驗證的功能。
- 確認 Unity 資產與 .meta 檔案完整。
- 審查通過後才合併；不得由 PM 自行跳過使用者確認。

## 6. PM 狀態用語

- **已提交**：Git 有 Commit。
- **已修正／待驗證**：差異顯示修正已寫入，但未有測試證據。
- **已測試**：附測試步驟與結果。
- **已驗收**：符合 Issue 驗收條件並經確認。
- **待處理／阻塞**：尚未開始或缺少依賴。

不得把 Commit 存在當成 Issue 可關閉的理由；不得將技術方案提交視為程式已完成。
