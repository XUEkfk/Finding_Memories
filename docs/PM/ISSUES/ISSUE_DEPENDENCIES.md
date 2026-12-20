# Finding Memories｜Issue 依賴與責任關係

> 更新日期：2026-12-20  
> 本文件描述目前採用的工作責任，不取代各 Issue 的詳細規格。

## 1. 目前照片幾何流程

```mermaid
flowchart TD
    A["#12 共用 Runtime Mesh Cutting 核心"] --> B["#13 Capture Camera 擷取與 Inside 切割"]
    B --> C["#15 B Camera 複製與呈現"]
    D["#9 照片對焦／擺放流程"] --> E["#10 照片位置、深度與旋轉"]
    E --> F["#11 擺放合法性驗證"]
    F --> C
```

### #12 → #13 → #15

- **#12｜共用切割核心**
  - 提供通用 Runtime Mesh Cutting。
  - 保留 Inside／Outside 策略。
  - 不負責 Capture Camera、照片流程或 B Camera 呈現。
  - 目前 #13 使用 Inside；#15 不執行目的地切割。

- **#13｜拍攝端幾何擷取**
  - 使用 Capture Camera 與 Render Texture。
  - 依視錐偵測來源候選物件。
  - 呼叫 #12，以 Inside 取得視錐內來源幾何。
  - 建立相機空間切割結果物件。
  - GitHub Issue #13 已於 2026-12-20 關閉。

- **#15｜B Camera 幾何接收與呈現**
  - 接收 #13 的切割結果物件。
  - 複製至 B Camera 底下。
  - 驗證 Local Transform、MeshFilter／MeshRenderer、材質、相機投影、遮擋、多張照片並存及清理。
  - 不建立 Photo Geometry Data 容器。
  - 不切割、刪除或替換目的地原始 Mesh。
  - 目前仍 Open，是 #13 完成後的下一階段主線。

### #9 → #10 → #11 → #15

- **#9：**管理拿起照片、進入對焦／擺放模式、確認或取消等操作狀態。
- **#10：**管理照片在 3D 空間中的位置、深度及平面旋轉。
- **#11：**驗證照片擺放位置是否合法。
- **#15：**負責幾何複製與 B Camera 呈現。

這些 Issue 彼此需要整合，但不能把玩家操作、合法性驗證與 Mesh Cutting 混成同一個責任模組。

## 2. 輔助與延後工作

| Issue | 與主線的關係 | 處理原則 |
|---|---|---|
| #14 | 複雜外部模型切割相容性 | 目前暫緩；核心流程遇到實際阻礙或排程到達時再處理。 |
| #16 | 技術研究問題彙整 | 需要依目前相機空間複製架構重新篩選，不能直接沿用舊版目的地替換假設。 |
| #20 | 核心程式 UML／職責審查 | 需先確認目前有效分支與程式版本，再進行審查。 |
| #4 | 舊版 Mapping／Prefab 原型 | 僅保留歷史資料，不作為目前流程的前置依賴。 |
| #8 | 居家場景美術素材 | 美術工作線；素材選擇已確認，但匯入與場景驗收仍待確認。 |
| #1、#6、#7 | Player 操作、抓取及 Ray 偵測 | 較早期的玩家功能追蹤；需重新核對目前實作與測試狀態。 |

## 3. 目前明確不採用的舊流程

以下內容已被目前架構取代，不可再當成 #13／#15 的實作要求：

- 以 Photo Geometry Data 作為每張照片的幾何封裝容器。
- 在 B Camera／目的地建立視錐並切割目的地 Mesh。
- 使用 Outside 切割保留目的地外側，再刪除或替換原始物件。
- 將 Render Texture 當成可以直接還原完整 3D 幾何的資料來源。
- 直接移植 TNTC 專案的整套架構。

目前幾何來源是 Unity 場景既有 Mesh 經 #12 切割後的結果；Render Texture 只提供照片畫面。

## 4. 目前建議工作順序

1. 以已關閉的 #13 為拍攝端完成基準，保留其測試與交接紀錄。
2. 開始 #15 前，先檢查目前工作分支、場景 B Camera 引用與 #13 結果物件的實際介面。
3. 先完成單一結果物件複製與 Local Transform 驗證。
4. 再驗證 B Camera 與 Capture Camera 投影相容、材質、Layer、遮擋及畫面對齊。
5. 最後驗證多張照片並存、單筆清理與 Mesh／Material 資源生命週期。
6. #9／#10／#11 依目前實際玩家流程接合；不因 #15 開始就假設玩家完整擺放流程已驗收。
7. 另行安排 #12 核心 API／測試維護及 #20 UML 審查，不把它們混入 #15 的未經確認重構。

## 5. 分支管理提醒

本次查核發現：

- `feature/issue13-15-camera-copy` 相較 master 為 27 commits ahead、4 commits behind，屬 diverged。
- `feature/mesh-cutting-restart-db1ed2e9` 相較 master 為 behind 22、ahead 0。
- `feature/shared-mesh-cutting-core` 保留舊整合版本，不能直接當成最新主線。

以上分支狀態只代表 Git 比對結果，不代表分支內容已通過 Unity 測試。任何合併或移植前，必須重新檢查完整差異與場景／資產引用。
