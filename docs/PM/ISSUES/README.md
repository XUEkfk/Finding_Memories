# Finding Memories｜Issues 管理資料夾

> 更新日期：2026-12-20  
> Repository：`XUEkfk/Finding_Memories`  
> 本資料夾以 GitHub Issues 為正式工作紀錄來源，提供專案內的整理索引與依賴關係。

## 目的

集中整理專案 Issues，讓 PM、工程與其他職位能快速確認：

- 哪些 Issues 仍開啟、已關閉或需要重新檢視。
- 目前開發主線與 Issue 之間的依賴關係。
- 哪些 Issue 描述、驗收清單或技術決策已經過期。
- 下一步應先處理什麼，以及哪些事項不能被誤認為已驗收。

## 文件索引

| 文件 | 用途 |
|---|---|
| [ISSUE_STATUS.md](ISSUE_STATUS.md) | Issue 狀態總表、分類與待整理事項 |
| [ISSUE_DEPENDENCIES.md](ISSUE_DEPENDENCIES.md) | 技術工作依賴、責任分工與目前流程 |

## 資料來源與權責

1. **GitHub Issue 是單一事實來源（Source of Truth）。** 本資料夾只做索引、摘要及管理判斷，不取代 Issue 內的完整需求、討論、測試紀錄與驗收清單。
2. Issue 的 Open／Closed 狀態以 GitHub 當下狀態為準；文件中的狀態是本次更新時的快照。
3. 不因程式已提交、分支存在或靜態檢查通過，就將 Issue 標示為已測試或已驗收。
4. Closed 不一定代表技術問題已完整解決；若是使用者決定暫不處理，必須保留這個原因。
5. 舊方案與歷史測試可以保留，但必須清楚標記為 Legacy／歷史紀錄，不得當成目前正式流程。
6. 不在本資料夾複製整份 Issue 內容，避免 GitHub 與文件出現兩套互相矛盾的規格。

## 狀態用語

- **Open**：GitHub Issue 目前仍開啟。
- **Closed**：GitHub Issue 目前已關閉。
- **進行中／目前主線**：依目前專案決策，近期應優先處理；不代表已實作完成。
- **待確認**：需要重新檢查現況、補充決策或驗收證據。
- **暫緩**：目前不列入近期工作。
- **Legacy／封存**：保留歷史紀錄，不再作為現行實作依據。

## 更新規則

每次完成以下事件時，應更新相關索引：

- Issue 建立、關閉或重新開啟。
- Issue 工作範圍、責任分工或驗收條件有重大變更。
- 主要工作分支建立、替換、合併或停止採用。
- 技術架構決策改變。
- Unity 實際測試結果或驗收狀態改變。

更新時記錄日期、Issue 編號、GitHub 連結，以及狀態改變的依據。若尚未取得 Unity 實測結果，明確寫「待驗證」。

## 本次盤點基準

- 查核日期：2026-12-20。
- GitHub 預設分支：`master`。
- 查核時 master HEAD：`54c860430adcd7892fdd267d03379e90fc982ccb`。
- 本次查得：13 個 Open Issues、4 個 Closed Issues。
- 本次確認 #13 目前為 Closed（GitHub closed_at：2026-12-17；最後更新：2026-12-20）；#15 仍為 Open。
- 本次只新增 PM 文件，沒有修改任何 Issue 內容、Unity 程式、場景或資產。
