# Finding Memories｜專案狀態總覽（PM）

> 基準日期：2026-12-21（GitHub 即時狀態核對）  
> Repository：`XUEkfk/Finding_Memories`（Private）  
> 預設分支：`master`  
> 本文件記錄已確認的專案狀態；未經 Unity 實測的項目不得標記為已驗收。

## 1. 專案定位

第一人稱 3D 解謎遊戲原型。玩家透過照片與當前場景進行空間對位；確認對位後，照片中的物品以完整 3D 物件形式出現在現在。核心概念是「過去的物品重新回到現在」。

目前優先驗證核心互動機制與可維護性，不以完成完整商業遊戲為目標。

## 2. 技術環境與管理基線

- Unity：6000.3.17f1
- URP：17.3.0
- Input System：1.19.0
- 預設分支：`master`
- 工作流程：`Issue → Branch → Commit → Pull Request → Review → Merge`
- 本次文件更新分支：`docs/pm-status-sync-2026-12-21`
- 本次查核：目前沒有 Open Pull Request。
- 本次查核：目前共有 6 個 Open Issues（詳見第 5 節）。

**狀態原則：Commit 不等於測試；測試不等於驗收。GitHub Issue 狀態、開發者實測回報與程式差異必須分開記錄。**

## 3. 核心玩法技術架構

### 3.1 核心流程

1. B／來源場景：Capture Camera 偵測照片視錐範圍，取得 Inside 幾何。
2. 共用切割核心：提供 Runtime Mesh Cutting，支援 Inside／Outside 幾何結果。
3. A／目的地場景：依玩家當前放置視角切割場景。
4. A 場景完全位於視錐外的物件保留；完全位於視錐內的物件移除；跨界物件切割並保留外部部分。
5. 將照片取得的 B Inside 幾何生成於 A 場景世界座標，完成區域置換。
6. 以 Prepare／Commit／Rollback 管理替換流程，避免準備失敗時先破壞原場景。

### 3.2 模組責任

| Issue | 模組責任 | GitHub 狀態 |
|---|---|---|
| #12 | 共用 Runtime Mesh Cutting 核心，提供 Inside／Outside 切割結果 | Open |
| #13 | B 端來源擷取與 Inside 幾何取得 | Closed / Completed |
| #15 | A 端視錐切割、Outside 保留、Inside 移除、B 幾何置換與交易式提交 | Closed / Completed |

注意：#13、#15 的功能完成，不代表 #12 的核心整理、API 契約、資源生命週期與測試工作自動完成。

## 4. 已完成且已合併的核心工作

### 4.1 Issue #13 — B 端來源擷取

- 狀態：Closed（Completed）。
- 已完成 B 場景 Capture Camera 偵測與 Inside 幾何取得。
- 以 GitHub Issue 狀態及既有專案驗收紀錄為依據。
- Issue：[ #13 — Capture Camera、相機空間幾何擷取 ](https://github.com/XUEkfk/Finding_Memories/issues/13)

### 4.2 Issue #15 — A／B 場景幾何置換

- 狀態：Closed（Completed）。
- Unity 驗收日期：2026-12-21。
- 實作分支：`feature/issue15-destination-frustum-replacement`。
- PR #25 已合併至 `master`。
- 實作 Merge commit：`be3653a031df86bd747ab96fed3056daf7d7a753`。

| 驗收項目 | 結果 | 說明 |
|---|---|---|
| A 場景視錐分類 | 完成 | 可辨識視錐內、外及跨越邊界物件 |
| A 場景外部保留 | 完成 | 完全位於視錐外的物件保留 |
| A 場景內部移除 | 完成 | 完全位於視錐內的物件移除 |
| 邊界幾何切割 | 完成 | 跨界物件切割並保留視錐外部分 |
| B Inside 幾何取得 | 完成 | 取得照片對應的 B 端 Inside 幾何 |
| B 幾何置換至 A | 完成 | 生成於 A 場景世界座標，不依附玩家相機 |
| 交易式替換 | 完成 | 整合 Prepare／Commit／Rollback |
| 材質處理 | 完成 | 保留原材質，支援 Inspector 備用材質 |
| MeshCollider | 完成 | 保留主要設定 |
| Rigidbody | 完成 | 暫時凍結與恢復問題已處理 |
| 取消對焦清理 | 完成 | 清除暫存 Inside／Outside 副本，避免重複物件 |

**Unity 實測回報：** A 端切割與保留、B 端幾何準備及置換、材質顯示、MeshCollider、Rigidbody 狀態恢復，以及取消對焦後暫存副本清理均已由開發者實際測試確認正常。

**已知限制：** 切割邊界仍可能出現接縫。開發者確認目前不影響功能與體驗，接受為非阻擋視覺瑕疵。

### 4.3 合併紀錄

- PR #25：Issue #15 實作，15 commits、15 個變更檔案，無衝突並已合併。
- PR #26：將 PM 狀態文件更新移植至最新 master 後合併，避免直接合併落後過多的舊文件分支。
- PR #26 Merge commit／查核時 master HEAD：`4316d36eb8cc5a69ce5c555332305bfe3c005612`。
- Issue #15 實作分支相對 master：ahead 0、behind 3、total commits 0、無檔案差異；實作內容已整合。

## 5. 目前 GitHub Issue 狀態

### 5.1 Open — 尚待處理

| Issue | 標題／工作 | PM 判定與下一步 |
|---|---|---|
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | 共用 Runtime Mesh Cutting 核心（Inside／Outside） | 已被 #13／#15 使用；仍需盤點正式 API、切割結果契約、資源所有權、錯誤處理與測試 |
| [#14](https://github.com/XUEkfk/Finding_Memories/issues/14) | 複雜外部匯入模型切割後破圖與材質異常 | 已知外部模型相容性風險；依優先級延後，不能宣告已解決 |
| [#16](https://github.com/XUEkfk/Finding_Memories/issues/16) | 動態照片擷取與目的地替換技術問題彙整 | 技術研究追蹤；對照目前 #13／#15 實作，標記已解決、仍未知及不再適用項目 |
| [#20](https://github.com/XUEkfk/Finding_Memories/issues/20) | 核心程式 UML、職責分離與可讀性審查 | 以目前已合併 master 的有效程式為基準重新檢視 |
| [#24](https://github.com/XUEkfk/Finding_Memories/issues/24) | PR 物件切割複製後停止 Play Mode 出現 MissingReferenceException | Bug 尚未關閉；需取得可重現步驟、Console 堆疊與觸發條件後定位 |
| [#8](https://github.com/XUEkfk/Finding_Memories/issues/8) | 居家場景素材 DOLLHOUSE - FREE - Modular Low Poly Interiors | 素材已選定，但匯入、URP 相容性、Prefab／材質與場景整合仍未驗收 |

### 5.2 Closed — 已關閉

| Issue | 標題／工作 | GitHub 狀態 |
|---|---|---|
| [#1](https://github.com/XUEkfk/Finding_Memories/issues/1) | Player 第一人稱移動與視角控制 | Closed / Completed |
| [#2](https://github.com/XUEkfk/Finding_Memories/issues/2) | PM 進度監控與職位交接文件 | Closed / Completed |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片擺放範圍與合法性驗證 | Closed / Duplicate |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | Capture Camera、相機空間幾何擷取 | Closed / Completed |
| [#15](https://github.com/XUEkfk/Finding_Memories/issues/15) | A 場景視錐切割與照片幾何置換 | Closed / Completed |
| [#21](https://github.com/XUEkfk/Finding_Memories/issues/21) | 舊追蹤事項 | Closed |
| [#22](https://github.com/XUEkfk/Finding_Memories/issues/22) | 舊追蹤事項 | Closed |

Issue 關閉狀態以 GitHub 為準；若 Issue 內仍有未勾選項目，需依實際關閉原因與後續工作判斷，不可自行推定每個勾選項都已完成。

## 6. 目前風險與限制

1. #12 核心模組仍開啟；場景功能已可運作，但需要確認共用核心的長期維護品質。
2. #24 的 MissingReferenceException 尚未完成根因定位與回歸驗收。
3. #14 外部匯入模型相容性問題仍未解決，不能把一般測試模型成功切割等同於所有模型均支援。
4. 切割邊界可能出現接縫；目前接受為非阻擋瑕疵，後續視視覺品質需求另行處理。
5. #16 研究內容需隨 #13／#15 已完成的實作更新，避免保留過時假設。
6. 本次查核僅確認 GitHub Issue、PR、分支差異及文件；沒有重新執行 Unity 編譯或 Play Mode。

## 7. 建議工作順序

### P0 — Bug 定位與核心品質
- #24：重現停止 Play Mode 時的 MissingReferenceException，確認物件銷毀、事件回呼、暫存 Mesh／Collider 或引用生命週期。
- #12：盤點 Mesh Cutting Core 的輸入輸出契約、例外情況、Mesh 資源釋放責任及測試覆蓋。

### P1 — 架構與技術文件
- #20：依目前 master 程式重新檢視 UML、類別職責與依賴方向。
- #16：逐項核對研究問題與已完成實作，更新仍未知的技術風險。

### P2 — 美術資產整合與相容性
- #8：確認素材匯入、URP 材質、Prefab 與場景整合。
- #14：以明確測試模型與重現案例處理複雜外部模型問題。

## 8. PM 更新規則

每次更新至少記錄：
- 日期與 Issue 編號。
- Branch、Commit SHA、PR。
- 變更檔案與實際影響。
- 測試環境、步驟、結果。
- 尚未測試、未通過及已知限制。
- 負責職位與下一步。

不得只以「已完成」「已修好」作為狀態描述，必須附上可追溯證據。
