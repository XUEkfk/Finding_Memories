# Finding Memories｜Issue、Branch 與 Commit 追蹤表

> 基準日期：2026-12-21  
> Repository：`XUEkfk/Finding_Memories`  
> 預設分支：`master`  
> 本文件以 GitHub 即時查核結果為準；分支狀態會隨後續提交變動。

## 1. Issue 清單

### Open

| Issue | 標題 | 狀態 | PM 判定 |
|---|---|---|---|
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | 共用 Runtime Mesh Cutting 核心（Inside／Outside） | Open | 已供 #13／#15 使用；仍需整理契約、資源生命週期及測試 |
| [#14](https://github.com/XUEkfk/Finding_Memories/issues/14) | 複雜外部匯入模型切割後破圖與材質異常 | Open | 外部模型相容性風險，延後處理 |
| [#16](https://github.com/XUEkfk/Finding_Memories/issues/16) | 動態照片擷取與目的地替換技術問題彙整 | Open | 依目前實作更新研究結論與未知項目 |
| [#20](https://github.com/XUEkfk/Finding_Memories/issues/20) | 核心程式 UML、職責分離與可讀性審查 | Open | 以最新 master 重新審查 |
| [#24](https://github.com/XUEkfk/Finding_Memories/issues/24) | PR 物件切割複製後停止 Play Mode 出現 MissingReferenceException | Open | 待重現與根因定位 |
| [#8](https://github.com/XUEkfk/Finding_Memories/issues/8) | 居家場景素材確認與整合 | Open | 已選素材，尚待匯入及相容性驗收 |

### Closed

| Issue | 標題 | GitHub 狀態 |
|---|---|---|
| [#1](https://github.com/XUEkfk/Finding_Memories/issues/1) | Player 第一人稱移動與視角控制 | Closed / Completed |
| [#2](https://github.com/XUEkfk/Finding_Memories/issues/2) | PM 進度監控與職位交接文件 | Closed / Completed |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片擺放範圍與合法性驗證 | Closed / Duplicate |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | Capture Camera、相機空間幾何擷取 | Closed / Completed |
| [#15](https://github.com/XUEkfk/Finding_Memories/issues/15) | A 場景視錐切割與照片幾何置換 | Closed / Completed |
| #21、#22 | 舊追蹤事項 | Closed |

## 2. 重要分支與整合狀態

| Branch | 用途 | 查核結果 | PM 判定 |
|---|---|---|---|
| `master` | 預設整合分支 | 基準分支 | 所有已合併成果以此為準 |
| `feature/issue15-destination-frustum-replacement` | Issue #15 場景置換實作 | 相對 master：ahead 0、behind 3、total commits 0；無檔案差異 | 實作內容已完整整合；分支本身仍存在 |
| `docs/issue-management` | 舊 PM 文件工作分支 | 曾落後 master 並分歧 | 未直接合併整條歷史；相關狀態更新已移植至新分支並透過 PR #26 合併 |
| `docs/issue15-project-status-sync` | #15 狀態文件同步 | PR #26 已合併 | 文件內容已進入 master |
| `docs/pm-status-sync-2026-12-21` | 本次 PM 文件同步 | 由最新 master 建立 | 本次文件更新分支，待 PR 審查與合併 |

注意：此表只列本次工作直接相關及已確認的分支，不宣稱是 Repository 全部分支清單。分支存在不代表尚有未合併差異。

## 3. 重要 Commit 與 PR

| 項目 | SHA／編號 | 結果 |
|---|---|---|
| Issue #15 實作合併 | PR #25 | 已合併，15 commits、15 個變更檔案 |
| Issue #15 實作 Merge commit | `be3653a031df86bd747ab96fed3056daf7d7a753` | 已進入 master |
| #15 文件同步 PR | PR #26 | 已合併 |
| PM 文件同步 Merge commit | `4316d36eb8cc5a69ce5c555332305bfe3c005612` | 查核時 master HEAD |
| 本次 PM 文件更新 | `docs/pm-status-sync-2026-12-21` | 待建立 PR |

## 4. PR 狀態

- 本次查核時，Repository 沒有 Open Pull Request。
- PR #25：已合併，Issue #15 實作。
- PR #26：已合併，Issue #15 PM 文件狀態同步。
- 本次文件更新將以新分支建立 PR，不直接提交至 master。

## 5. 工作追蹤規則

所有工作遵循：

`Issue → Branch → Commit → Pull Request → Review → Merge`

### Issue
必須包含：
- 問題或需求背景。
- 目標與工作範圍。
- 不包含的項目。
- 驗收條件。
- 測試方式與限制。

### Branch
- 一個 Branch 對應一個主要工作目的。
- 從最新且正確的基準分支建立。
- 不把無關修正混入同一分支。
- 不在未確認差異前直接合併過期分支。
- 合併後需確認分支相對 master 是否仍有未整合差異。

### Commit
- 一次 Commit 儘量只處理一個邏輯單位。
- 訊息需說明實際修改，不可把預期功能寫成已完成。
- PM 追蹤 Commit SHA 與變更檔案。

### Pull Request
- PR 必須連結對應 Issue（文件同步可連結相關完成 Issue）。
- 說明修改內容、測試方式與測試結果。
- 明列尚未驗證的功能。
- 確認 Unity 資產與 .meta 檔案完整。
- 確認無衝突且審查通過後才合併。
- 合併後確認 master SHA、PR 狀態與差異。

## 6. PM 狀態用語

- **已提交**：Git 有 Commit。
- **已修正／待驗證**：差異顯示修正已寫入，但未有測試證據。
- **已測試**：附測試步驟與結果。
- **已驗收**：符合 Issue 驗收條件並經確認。
- **待處理／阻塞**：尚未開始或缺少依賴。

不得把 Commit 存在當成 Issue 可關閉的理由。
