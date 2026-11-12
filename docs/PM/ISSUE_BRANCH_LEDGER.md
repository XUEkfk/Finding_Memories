# Finding Memories｜Issue、Branch 與 Commit 追蹤表

> 基準日期：2026-11-12  
> 資料來源：GitHub Repository 實際查詢。此表需隨每次工作更新。

## 1. Issue 清單

| Issue | 標題 | 狀態 | PM 判定 |
|---|---|---|---|
| [#1](https://github.com/XUEkfk/Finding_Memories/issues/1) | [Prototype] 完成 Player 第一人稱移動與視角控制 | Open | 有修改提交，仍缺 Play Mode 驗收證據 |
| [#2](https://github.com/XUEkfk/Finding_Memories/issues/2) | [PM] 建立專案進度監控與職位交接文件 | Open | 本文件組的追蹤 Issue |

## 2. Branch 清單

| Branch | 用途 | 與 master 比對 | PM 判定 |
|---|---|---|---|
| `master` | 預設穩定分支 | 基準 | 不直接在此開發 |
| `feature/first-person-camera-controls` | 第一人稱鏡頭控制 | 查核時 identical，ahead 0 / behind 0 | 已與 master 同步；後續確認是否保留或刪除由專案負責人決定 |
| `docs/project-documentation` | 專案文件 | 查核時 behind 11 | 過期分支；先比較內容再決定更新、PR 或封存 |
| `docs/pm-project-management` | PM 文件 | 從 master 建立 | 本次文件工作分支 |

## 3. 已查得的近期 Commit

以下依 GitHub 回傳的 Commit 訊息與差異整理；功能是否通過測試仍需另行確認。

| Commit（短 SHA） | 訊息摘要 | PM 記錄 |
|---|---|---|
| `3e8c377` | 修正鏡頭問題、整理移動 | 修改 MouseController、場景 Pan 範圍與 Recentering；待驗證 |
| `d579711` | Camera Look Target 與相機方向移動 | 已提交；待驗證 |
| `00a8de2` | Look 啟用時鎖定游標 | 已提交；待驗證 |
| `88b62da` | MouseController 連接 Cinemachine、停用拾取背包元件 | 已提交；需確認元件停用範圍 |
| `9e1ae67` | 移動 PlayerMouseAttack 腳本 metadata | 改名相關紀錄 |
| `41d13b0` | PlayerMouseAttack 改為 MouseController | 已提交 |
| `d61f2ef` | 改名時保留 Script GUID | 已提交 |
| `0ed9dfc` | 新增滑鼠與手把鏡頭 Look 控制 | 已提交；待驗證 |
| `2358637` | Player 移動改為相機相對控制 | 已提交；待驗證 |
| `34a188c` | 玩家控制尚未修正、加入第一人稱視角 | 早期工作紀錄 |
| `9bd6ba0` | 移入舊檔案與移動程式碼，尚待整理 | Issue #1 的背景依據 |

## 4. PR 狀態

截至本次查核，未查得此 Repository 的 Pull Request。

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
- 審查通過後才合併。

## 6. PM 狀態用語

- **已提交**：Git 有 Commit。
- **已修正／待驗證**：差異顯示修正已寫入，但未有測試證據。
- **已測試**：附測試步驟與結果。
- **已驗收**：符合 Issue 驗收條件並經確認。
- **待處理／阻塞**：尚未開始或缺少依賴。

不得把 Commit 存在當成 Issue 可關閉的理由。
