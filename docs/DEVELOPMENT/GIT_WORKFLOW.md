# Git 工作流程

## 分支角色
- master：目前 Repository 的預設穩定分支。
- 工作分支：依工作類型建立，不直接在 master 開發。
- 文件分支範例：docs/project-documentation。

本文件分支以 master 為基礎建立；本次文件不會自動合併回 master。

## 建議流程
**Issue → Branch → Commit → Pull Request → Review → Merge**

1. **Issue**：描述問題、目標、範圍與驗收條件。
2. **Branch**：從最新基準分支建立單一工作分支。
3. **Commit**：以清楚訊息記錄一組相關變更。
4. **Pull Request**：說明變更內容、測試結果與限制。
5. **Review**：確認差異符合 Issue，且沒有無關檔案。
6. **Merge**：審查完成後才合併。

## 分支命名建議
- docs/<topic>：文件。
- feature/<topic>：新功能。
- fix/<topic>：錯誤修正。
- refactor/<topic>：重構。
- test/<topic>：測試工作。

使用小寫英文與連字號，避免空格。

## Commit 訊息建議
- docs: add project overview
- feat: add photo alignment prototype
- fix: correct photo interaction input

一次 commit 儘量只涵蓋一個邏輯單位。

## Pull Request 檢查
- base 與 head 分支正確。
- 變更檔案符合 Issue 範圍。
- 沒有提交機密、個人設定或暫存資料。
- Unity 資產與 .meta 檔案完整。
- 測試結果如實記錄；未測試項目明確標示。
- 文件與實作狀態一致。

## 本次文件變更
本次使用 docs/project-documentation，基於 master 建立。此分支只新增專案說明與協作模板；是否建立 PR、何時合併，應由後續審查決定。
