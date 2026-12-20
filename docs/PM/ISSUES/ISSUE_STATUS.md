# Finding Memories｜Issue 狀態總表

> 盤點日期：2026-12-20  
> 狀態依 GitHub Issues 當次查詢結果整理。完整規格與最新討論請點擊 Issue 連結。

## 1. 目前 Open Issues

### A. 目前核心技術主線

| Issue | 主題 | 目前判斷 | 管理備註 |
|---|---|---|---|
| [#15](https://github.com/XUEkfk/Finding_Memories/issues/15) | B Camera 相機空間幾何複製與呈現 | **下一階段主線** | #13 目前為 Closed（GitHub closed_at：2026-12-17；最後更新：2026-12-20）；可依 #13 已完成的交接結果繼續 #15。仍需實測複製、投影、材質、遮擋、多照片並存與清理。 |
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | 共用 Runtime Mesh Cutting 核心（Inside／Outside） | 核心能力維護 | 保留 Inside／Outside 通用能力；目前 #13 使用 Inside。Issue 仍 Open，不能只憑歷史測試紀錄視為整份核心驗收完成。 |
| [#20](https://github.com/XUEkfk/Finding_Memories/issues/20) | 核心程式 UML、職責分離與可讀性 | 待重新檢查基準 | Issue 仍以舊分支 `feature/shared-mesh-cutting-core` 與舊 HEAD 作為檢查基準；重啟後需先選定目前有效程式版本，再進行審查。 |

### B. 照片操作與擺放流程

| Issue | 主題 | 目前判斷 | 管理備註 |
|---|---|---|---|
| [#9](https://github.com/XUEkfk/Finding_Memories/issues/9) | 照片對焦與擺放流程控制 | 待依目前架構整合 | 負責玩家操作狀態，不負責拍攝端幾何擷取或建立 Photo Geometry Data。 |
| [#10](https://github.com/XUEkfk/Finding_Memories/issues/10) | 照片 3D 空間操作：位置、深度與平面旋轉 | 待確認與 #9／#11 的整合 | 以目前照片操作規格為準，舊版目的地替換描述需檢查。 |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片擺放範圍與合法性驗證 | 待確認與 #9／#10 的整合 | 驗證擺放合法性；不負責幾何切割或 B Camera 複製。 |

### C. 其他仍開啟的 Issues

| Issue | 主題 | 目前判斷 | 管理備註 |
|---|---|---|---|
| [#1](https://github.com/XUEkfk/Finding_Memories/issues/1) | Player 第一人稱移動與視角控制 | 待重新確認剩餘範圍 | Issue 更新停留在 2026-11-16；部分項目已勾選，WASD 與程式盤點等仍未確認。需對照目前專案，不可直接沿用舊清單當成最新狀態。 |
| [#4](https://github.com/XUEkfk/Finding_Memories/issues/4) | 舊版照片 Mapping／Prefab 原型 | **Legacy／歷史封存** | 保留舊原型測試與資產紀錄；不得作為目前 #13／#15 相機空間複製流程的實作依據。可評估是否將 Issue 關閉並標記 not planned，但需先確認使用者意圖。 |
| [#6](https://github.com/XUEkfk/Finding_Memories/issues/6) | 玩家物件抓取與放下測試 | 待重新確認 | 測試清單仍大多未勾選；需確認目前互動系統是否仍使用相同操作規格。 |
| [#7](https://github.com/XUEkfk/Finding_Memories/issues/7) | 鏡頭自動回正與互動 Ray 偵測 | 待重新確認 | 基礎功能曾由使用者回報正常，但距離、遮擋、多目標及完整輸入情境未全數驗收。 |
| [#8](https://github.com/XUEkfk/Finding_Memories/issues/8) | DOLLHOUSE 居家場景素材 | 待確認資產整合 | 已確認選用素材；匯入後相容性、場景配置與美術驗收仍未記錄。 |
| [#14](https://github.com/XUEkfk/Finding_Memories/issues/14) | 複雜外部模型切割破圖與材質異常 | 暫緩 | Issue 原定待核心技術成熟後再處理；不應在沒有排程決策時擅自擴大支援範圍。 |
| [#16](https://github.com/XUEkfk/Finding_Memories/issues/16) | 舊版目的地替換研究問題彙整 | **Legacy／待改寫研究範圍** | 已於 2026-12-20 加註：原目的地視錐、Outside 切割及原始 Mesh 替換方案已被相機空間複製取代；僅投影對齊、多物件管理、材質／Component 支援等研究仍可能有價值。 |

## 2. 已 Closed Issues

| Issue | 主題 | 關閉日期（GitHub） | 關閉後的正確解讀 |
|---|---|---|---|
| [#2](https://github.com/XUEkfk/Finding_Memories/issues/2) | 建立 PM 進度監控與職位交接文件 | 2026-11-18 | PM 文件已建立；本資料夾是後續 Issue 管理的補充。 |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | Capture Camera、相機空間幾何擷取 | 2026-12-17 | GitHub 已關閉。使用者確認重啟版本的候選偵測／去重、Inside 切割、自動觸發、結果座標、相機跟隨及 Render Texture 對齊通過；B Camera 呈現獨立由 #15 負責。 |
| [#21](https://github.com/XUEkfk/Finding_Memories/issues/21) | 從已測試進度重新製作 Capture Camera 流程 | 2026-12-17 | 重啟工作入口 Issue 已關閉；不再將它當成目前 Open 工作項目。 |
| [#22](https://github.com/XUEkfk/Finding_Memories/issues/22) | Runtime Mesh Cutting 來源模型 Read/Write 問題 | 2026-12-17 | 使用者決定關閉，因目前不重要／不再規劃處理。**不可解讀為所有模型 Read/Write、Exporter 或相關效能問題均已完整驗收。** |

## 3. 需要優先整理的 Issue 內容

以下是文件／Issue 同步工作，不代表要立即修改 Issue：

1. **#15：**移除或更新「#13 未通過前不可開始 #15」的舊狀態說明；#13 現已 Closed。保留尚未完成的 #15 驗收清單。
2. **#12、#20：**Issue 內仍引用 #21 作為重啟入口，但 #21 已 Closed；需更新為目前實際採用的工作基準與分支。
3. **#20：**舊檢查基準為 `feature/shared-mesh-cutting-core` @ `51c68b3a3f50b715b1cb69ff713e86d72ea395fc`，不可直接當成目前有效版本。
4. **#16：**已於 2026-12-20 標記舊版目的地替換研究方向過時；若要繼續研究，需改寫成相機空間複製、投影對齊與多照片資源生命週期。
5. **#1、#6、#7、#8：**更新較早的 Issue 狀態，確認仍有沒有必要繼續追蹤，以及哪些驗收項目已在目前版本完成。
6. **#4：**明確維持 Legacy 封存定位；是否關閉由專案負責人決定。
7. **#14：**保留暫緩狀態，除非目前開發已實際遇到該問題，不要提前擴大工作範圍。

## 4. 本次 GitHub 專案檢查摘要

- 預設分支：`master`。
- 本次查核 master HEAD：`54c860430adcd7892fdd267d03379e90fc982ccb`。
- Open Issues：13 件（#1、#4、#6、#7、#8、#9、#10、#11、#12、#14、#15、#16、#20）。
- Closed Issues：4 件（#2、#13、#21、#22）。
- PR #23「Docs/reference games and technical research」已於 2026-12-18 合併至 master；參考遊戲／技術研究文件已存在於 master。
- `feature/issue13-15-camera-copy` 相較 master：27 commits ahead、4 commits behind，狀態 diverged。不得未檢查差異就合併。
- `feature/mesh-cutting-restart-db1ed2e9` 相較 master：behind 22、ahead 0；它是歷史重啟分支，不可直接視為最新工作分支。
- 既有 `docs/PM/PROJECT_STATUS.md` 與 `ISSUE_BRANCH_LEDGER.md` 的基準日期仍為 2026-11-12，內容已過時；後續應安排同步更新。
