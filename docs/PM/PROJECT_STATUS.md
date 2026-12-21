# Finding Memories｜專案狀態總覽（PM）

> 基準日期：2026-12-21（含 Issue #15 最新驗收與合併紀錄）  
> Repository：`XUEkfk/Finding_Memories`（Private）  
> 預設分支：`master`  
> 本文件是 PM 狀態快照；每次完成 Issue、合併 PR、重大修正或驗收後更新。

## 1. 專案定位

第一人稱 3D 解謎遊戲原型。玩家透過照片與當前場景進行空間對位；確認對位後，照片中的物品以完整 3D 物件形式出現在現在。核心概念是「過去的物品重新回到現在」。

目前優先驗證核心互動機制，不以完成完整商業遊戲為目標。

## 2. Repository 基線

- Unity：6000.3.17f1
- URP：17.3.0
- Input System：1.19.0
- 預設分支：`master`
- 目前已查得分支：
  - `master`
  - `docs/project-documentation`
  - `feature/first-person-camera-controls`
  - 本 PM 文件工作分支：`docs/pm-project-management`
- 已查得 Issue：#1、#2
- 截至本快照，尚未查得已建立的 Pull Request。

## 3. 狀態定義

| 狀態 | 定義 |
|---|---|
| 已提交 | Git 中已有對應 Commit |
| 已修正（待驗證） | 程式或資產已有修改，但尚無足夠測試證據 |
| 已測試 | 有明確測試方式與結果紀錄 |
| 已驗收 | 符合 Issue 驗收條件，PM/負責人確認 |
| 進行中 | 工作正在實作或整理 |
| 待處理 | 尚未開始或等待依賴項目 |
| 阻塞 | 因外部依賴或未解決問題無法繼續 |

**注意：Commit 不等於測試；測試不等於驗收。**

## 2026-12-21 最新進度：Issue #15 已完成並合併

> 本節為目前最新狀態。下方較早日期的狀態表是歷史快照，不應覆蓋本節的最新驗收結論。

### Issue #15 — A 場景視錐切割、外部保留與照片幾何置換

- 狀態：**Closed（Completed）**
- Unity 驗收日期：2026-12-21
- 程式合併：PR #25 已合併至 `master`。
- Merge commit：`be3653a031df86bd747ab96fed3056daf7d7a753`
- 實作分支：`feature/issue15-destination-frustum-replacement`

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

**Unity 實測結果：** A 端切割與保留、B 端幾何準備及置換、材質顯示、MeshCollider、Rigidbody 狀態恢復，以及取消對焦後暫存副本清理均已由開發者實際測試確認正常。

**已知限制：** 切割邊界仍可能出現接縫。此限制已由開發者確認不影響目前功能與體驗，接受為非阻擋視覺瑕疵，不影響 #15 結案。

### #12／#13／#15 模組狀態

- **#12 Mesh Cutting Core：** 共用 Runtime Mesh Cutting 核心，提供 Inside／Outside 幾何切割結果。
- **#13 Source Capture：** B 場景擷取與 Inside 幾何取得，已關閉。
- **#15 Scene Fusion：** A 場景視錐切割、Outside 保留、Inside 移除、B 幾何置換、交易式提交／回復，已完成並關閉。

### 合併紀錄

- PR #25：`feat: complete Issue #15 destination scene fusion`
- 15 commits，15 個變更檔案。
- 比較結果：實作分支相對合併前 master 為 ahead 15、behind 0；PR 最終狀態為 clean，無檔案衝突。
- 合併方式：Merge commit，未使用 force push 或覆寫 master。

## 4. 目前進度

### 4.1 玩家第一人稱控制（Issue #1）

Issue：[ #1 — 完成 Player 第一人稱移動與視角控制 ](https://github.com/XUEkfk/Finding_Memories/issues/1)

| 項目 | 狀態 | 證據／說明 |
|---|---|---|
| 整理 Player 移動程式 | 已提交／待驗證 | 最新 Commit 涉及 Player 控制與場景引用 |
| PlayerMouseAttack 改名 MouseController | 已提交 | Commit 歷史包含改名與 GUID 保留 |
| 滑鼠與手把 Look 輸入 | 已提交／待驗證 | `0ed9dfc` |
| MouseController 連接 Cinemachine | 已提交／待驗證 | Commit 歷史包含接線修改 |
| Cursor 鎖定 | 已提交／待驗證 | Commit `00a8de2` |
| 移動方向依照相機方向 | 已提交／待驗證 | Commit `d579711` |
| Pan 範圍改為 -90 至 90、Wrap 關閉 | 已提交／待驗證 | 最新 Commit `3e8c377` |
| Pan 自動回正 | 已提交／待驗證 | 最新場景差異顯示 Recentering Enabled |
| WASD 實際移動 | 待驗證 | 需 Play Mode 測試 |
| 滑鼠視角邊界行為 | 待驗證 | 需確認到達限制時不跳轉、不穿越 |
| 手把右搖桿視角 | 待驗證 | 需接實際控制器測試 |
| 角色碰撞與移動穩定性 | 待驗證 | 需測試地板、牆面與斜面 |
| Console 無新增錯誤 | 待驗證 | 需提供最新測試結果 |

PM 判定：Issue #1 保持 Open。已有多項修改提交，但目前缺少完整驗收證據，不能關閉。

### 4.2 PM 文件與職位交接（Issue #2）

Issue：[ #2 — 建立專案進度監控與職位交接文件 ](https://github.com/XUEkfk/Finding_Memories/issues/2)

- 狀態：進行中。
- 工作分支：`docs/pm-project-management`。
- 本次範圍：只新增 PM 文件，不修改 Unity 程式或場景。
- 驗收：三份 PM 文件完成、內容核對、建立 PR；不直接合併 master。

## 5. 已知風險與待確認

1. 第一人稱視角邊界與 Cinemachine Pan/Tilt 行為仍需實機測試。
2. Pan Recentering 已在場景設定中啟用；需要確認是否符合玩家操作預期，避免使用者停止輸入後鏡頭自行回正造成不適。
3. MouseController 的 InputAction 啟用／停用生命週期需要確認，避免與其他 Player Input 管理方式互相干擾。
4. 場景中仍可見 InteractHandler、Inventory 等元件引用；其是否為當前原型必要依賴，需由程式負責人盤點，不能僅憑存在就判定錯誤。
5. Issue #1 的既有勾選與最新程式提交尚未完整對齊，需補上測試結果。
6. `docs/project-documentation` 相較 `master` 落後 11 個 Commit（本次查核結果）；不可將該分支視為最新狀態來源。

## 6. 下一步工作順序

### P0 — 程式負責人
- 檢查 MouseController 與 CinemachinePanTilt 實際連接。
- 測試 Pan/Tilt 到達最大角度時的行為，確認不會 Wrap 或瞬間跳轉。
- 測試 Recentering 是否應保留。
- 測試滑鼠、手把右搖桿、WASD、碰撞。
- 對照 Issue #1 更新實際完成項目與測試證據。

### P1 — PM
- 追蹤 Issue #1 的驗收證據。
- 審查 Issue #2 文件 PR。
- 維護 Issue、Branch、Commit、PR 對照紀錄。
- 發現無 Issue 的新問題時，先確認範圍再建立追蹤項目。

### P2 — 原型後續
- 玩家控制穩定後，依原型計畫建立最小測試空間、已知 3D 物件與參照照片。
- 再進入照片操作、對位判定與 3D 物件呈現，不提前擴張功能。

## 7. PM 更新規則

每次更新狀態時記錄：
- 日期與對應 Issue。
- 修改的 Branch、Commit、PR。
- 變更檔案與實際影響。
- 測試環境、測試步驟、測試結果。
- 尚未測試或未通過的項目。
- 負責職位與下一步。

不得只以「已完成」「已修好」作為狀態描述，必須附上可追溯證據。
