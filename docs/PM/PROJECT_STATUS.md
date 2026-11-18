# Finding Memories｜專案狀態總覽（PM）

> 基準日期：2026-11-18（核心技術方向更新）  
> Repository：`XUEkfk/Finding_Memories`（Private）  
> 預設分支：`master`  
> 本文件為 PM 狀態快照。歷史狀態保留作為追蹤依據；若與「2026-11-18 核心技術方向更新」衝突，以該更新為準。

## 1. 專案定位

第一人稱 3D 記憶解謎遊戲。玩家使用預先存在的 2D 照片作為空間媒介；每張照片對應預先配置的 3D Geometry Package。玩家將照片放置到場景後，系統依照片定義的虛擬相機視錐處理目的地空間：切割／移除視錐範圍內的原場景幾何，再放入照片對應的 3D 幾何。

目前優先驗證核心技術，不以完成完整商業遊戲為目標。

## 2. Repository 基線

- Unity：6000.3.17f1
- URP：17.3.0
- Input System：1.19.0
- 預設分支：`master`
- PM 文件工作分支：`docs/pm-project-management`
- Issue 與分支狀態請以 GitHub 即時資料為準；本文件不把歷史查核結果視為目前即時狀態。

## 3. 狀態定義

| 狀態 | 定義 |
|---|---|
| 已提交 | Git 中已有對應 Commit |
| 已修正（待驗證） | 程式或資產已有修改，但尚無足夠測試證據 |
| 已測試 | 有明確測試方式與結果紀錄 |
| 已驗收 | 符合 Issue 驗收條件，PM／負責人確認 |
| 進行中 | 工作正在實作或整理 |
| 待處理 | 尚未開始或等待依賴項目 |
| 阻塞 | 因外部依賴或未解決問題無法繼續 |

**Commit 不等於測試；測試不等於驗收。**

## 4. 核心技術方向決策（2026-11-18）

這是目前專案最新且已由使用者確認的核心技術方向。

### 4.1 照片媒介：混合方式

- 玩家操作媒介仍是預先存在的 2D 照片。
- 每張照片攜帶／對應預先配置的 3D Geometry Package。
- 不宣稱單張 2D 圖片本身具有完整深度、背面或真實尺寸資訊。
- 3D 幾何由製作階段預先準備；執行時處理透視參數、座標對應及空間轉換。

### 4.2 放置後行為：替換原場景

- 照片放置後，依照片對應的 Virtual Camera／Frustum 定義目的地空間範圍。
- 將視錐範圍內原場景幾何切割／移除。
- 保留視錐外側幾何。
- 將照片對應的 Geometry Package 放入該空間。
- 不是單純在原場景旁生成 Prefab。

### 4.3 偵測架構：參考 TNTC

參考 TNTC 的 Unity 第三方重現專案：
- GitHub：https://github.com/ToughNutToCrack/ViewFinder
- YouTube：https://www.youtube.com/watch?v=rdExK08zYBI

其偵測概念包含：
1. 四個邊界偵測體積：左、右、上、下，用於找出與視錐邊界相交的候選物件。
2. 一個中央視錐偵測體積：收集視錐內部物件。
3. Trigger／Collider 僅負責候選物件收集；真正 Mesh Cutting 使用獨立數學平面及幾何資料。
4. TNTC 中央體積為相機頂點與遠端四角構成的四角錐，不可不加辨別地稱為完整 Near/Far 截錐體。

TNTC 是第三方重現，不是 Viewfinder 原作程式碼；只能作為技術參考，不得宣稱兩者實作完全相同。

## 5. Issue 責任分工與目前順序

| Issue | 責任範圍 | 目前定位 |
|---|---|---|
| [#4](https://github.com/XUEkfk/Finding_Memories/issues/4) | 舊版 PhotoSceneMapping／Prefab Generator 原型紀錄 | 保留歷史，不再作為核心方案 |
| [#9](https://github.com/XUEkfk/Finding_Memories/issues/9) | 照片拿取、對焦、確認、取消與流程控制 | 玩家互動流程 |
| [#10](https://github.com/XUEkfk/Finding_Memories/issues/10) | 照片目的地 Position、深度、Rotation 操作 | 玩家照片操作 |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片放置合法性、不可替換障礙物驗證 | 放置驗證 |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | 照片 Geometry Data、Virtual Camera、五個偵測體積最小原型 | **目前核心技術優先項目** |
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | Runtime Mesh Cutting、原場景幾何替換與照片幾何整合 | **等待 #13 完成及使用者確認** |

### 5.1 依賴關係

`#9 / #10 / #11` 管理玩家擺放與合法性流程；它們不負責視錐幾何或 Mesh Cutting。

`#13 → #12` 是核心技術依賴順序：
1. #13 先確定照片資料、局部座標、Virtual Camera／Frustum 與候選物件偵測。
2. 技術人員提交方案，使用者確認後才開始 Phase A 原型。
3. #13 原型實測並經使用者確認後，才開始 #12。
4. #12 才負責場景 Mesh 切割、視錐內外幾何保留及 Geometry Package 替換。

#12 不可提前開始完整切割系統。

## 6. 各職位工作說明

### 6.1 技術人員（目前主要工作）

目前優先處理 #13，先交付技術方案，不是直接大規模寫程式。

方案必須說明：
- Photo Geometry Data／Geometry Package 的資料結構。
- 照片來源透視參數、Virtual Camera 與局部座標定義。
- 四個邊界偵測體積及中央視錐體積的計算方式。
- Trigger 候選物件收集與實際切割平面的責任分離。
- Layer 過濾、重複物件去重、Trigger 更新時序。
- Debug Gizmos、最小原型場景與測試案例。
- TNTC 可參考與不可直接移植的部分。
- 舊 PhotoSceneMapping／PhotoSceneGenerator 的可重用性評估。

必讀：
- GitHub：https://github.com/ToughNutToCrack/ViewFinder
- YouTube：https://www.youtube.com/watch?v=rdExK08zYBI

優先原始碼：`CustomFrustumLocalSpace.cs`、`CollisionChecker.cs`、`Cutter.cs`、`CutPiece.cs`、`GeneratedMesh.cs`、`MeshTriangle.cs`、`Polaroid.cs`、`PolaroidFilm.cs`。

使用者確認技術方案前，不得大規模重構或刪除舊程式。

### 6.2 PM

- 維護 Issue、Branch、Commit、PR 與驗收狀態。
- 確保 #13 優先、#12 等待依賴。
- 協調技術人員先交方案，將方案交由使用者確認。
- 技術規格確認後，再整理美術資產規範。
- 不可將 Commit 當成測試通過，也不可自行宣告使用者尚未驗收的技術已完成。

### 6.3 美術人員

目前不要求美術修改既有場景或重新製作 Mesh，但場景建置需避免與未來幾何處理衝突：
- 盡量保留合理物件分件，不要過早將多個可獨立物件合併成難以區分的大型 Mesh。
- 暫時不要自行更改 Layer、Collider、Mesh Import 設定或破壞性合併 Mesh。
- 保留現有材質與物件結構。
- 照片 Geometry Package 的局部座標原點、比例、透視規格尚待技術方案確認，不要自行猜測。
- 技術人員提出可切割資產條件與資料規格後，再由 PM 協調美術配合。
- 不涉及上述結構的場景搭建可以繼續，不需全面停工。

## 7. 已知風險與限制

1. 單張 2D 照片不包含完整 3D 深度、背面與真實尺寸；幾何需預先配置。
2. TNTC 的幾何來源是即時拍攝既有場景；Finding Memories 的來源是預先配置的 Geometry Package，不能整包移植。
3. Mesh Cutting 涉及 SubMesh、多材質、UV、法線、切面封口、Collider、Component 保留與失敗復原，需分階段驗證。
4. Trigger 偵測體積與真正切割平面不同，不可混為一談。
5. 舊版相機距離倍率公式不再作為正式核心技術。
6. #11 不可把所有可替換場景物件都視為禁止碰撞，否則會阻止核心替換行為。
7. 目前 #13 尚屬方案／原型規劃，不能標示為已實作或已測試；#12 尚未開始。

## 8. 下一步工作順序

### P0 — 技術人員
- 閱讀 #13 及 TNTC 參考原始碼。
- 提交完整技術方案與最小原型測試計畫。
- 暫不大規模重構。

### P0 — 使用者確認
- 審查技術方案、座標定義、視錐計算及測試範圍。
- 確認後才允許 Phase A 原型實作。

### P1 — PM
- 將本文件與 Issue Branch Ledger 維持同步。
- 追蹤 #13 方案提交與確認狀態。
- 保持 #12 等待，不提前排入實作。

### P1 — 美術
- 可繼續不涉及破壞性 Mesh／Layer 變更的場景搭建。
- 等待資產規格後再調整場景或製作 Geometry Package。

### P2 — Phase B
- #13 完成並經使用者確認後，才啟動 #12 場景 Mesh 切割與幾何替換。

## 9. PM 更新規則

每次更新狀態時記錄：
- 日期與對應 Issue。
- 修改的 Branch、Commit、PR。
- 變更檔案與實際影響。
- 測試環境、測試步驟、測試結果。
- 尚未測試或未通過的項目。
- 負責職位與下一步。

不得只以「已完成」「已修好」作為狀態描述，必須附上可追溯證據。
