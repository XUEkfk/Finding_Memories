# 核心機制：照片視角擷取與相機空間複製

## 機制目標
玩家透過照片取得某個場景視角中的物件幾何，並在照片操作流程中將對應結果呈現在 B Camera。照片中的物件不是單純影像或貼圖，而是來源場景既有 Mesh 經切割後得到的 3D 幾何。

目前正式方向是：**Capture Camera 擷取來源幾何，再將切割結果複製到 B Camera 的相機空間中呈現。**

## 正式技術流程

### 一、拍攝與來源擷取（Issue #13）
1. Capture Camera 對來源場景進行拍攝。
2. Camera 將畫面輸出至 Render Texture，作為照片影像。
3. 系統依 Capture Camera 的視錐偵測來源場景候選物件。
4. 從候選物件取得既有 Mesh，將 Mesh、視錐邊界平面與 Inside 保留策略交給 #12 共用切割核心。
5. 接收視錐內的幾何結果。
6. 將切割結果轉換至 Capture Camera 局部座標，建立相機空間幾何結果，供 #15 接收。

Render Texture 只保存畫面，不提供完整深度或 Mesh。幾何來自來源場景中的既有 Mesh。

### 二、照片操作（Issue #9／#10／#11）
1. 玩家取得並持有照片。
2. 玩家進入照片對焦／擺放狀態。
3. 玩家調整照片的目的地位置、深度與旋轉。
4. #11 驗證照片是否符合放置條件。
5. 確認後，將照片相關資訊與最終操作結果交給後續呈現流程。

照片操作流程提供擺放控制與合法性判斷；不負責來源 Mesh 切割，也不要求照片持有一份 Photo Geometry Data 容器。

### 三、B Camera 呈現（Issue #15）
1. 接收 #13 建立的相機空間切割結果。
2. 將切割結果物件複製到 B Camera 底下。
3. 初始以相機空間 Identity Local Transform 作為複製結果的基準。
4. 確認 MeshFilter／MeshRenderer、材質及必要元件在複製後仍可正常呈現。
5. 驗證 B Camera 的投影設定與 Capture Camera 相容。
6. 驗證遮擋、畫面對位及多張照片同時存在的行為。

#15 不在目的地切割原始 Mesh，也不使用 Outside 策略保留目的地外側幾何；不刪除或替換目的地原始物件。

## 共用 Mesh Cutting 核心（Issue #12）
#12 提供通用 Runtime Mesh Cutting 能力，保留 Inside／Outside 兩種策略。

| 使用情境 | 保留側 | 用途 |
|---|---|---|
| #13 拍攝端 | Inside | 取得 Capture Camera 視錐內的來源幾何 |
| 其他未來用途 | Outside | 保留切割範圍外的幾何；目前不是 #15 的正式流程 |

目前正式流程只有 #13 使用 Inside。#15 直接複製 #13 的切割結果，不呼叫目的地 Outside 切割。

## 相機與座標關係
- 切割結果轉換至 Capture Camera 局部座標。
- 相機空間結果目前位於 Capture Camera 底下，並已實測會跟隨 Capture Camera 移動與旋轉。
- #15 複製到 B Camera 時，初始 Local Transform 預期使用 Identity。
- B Camera 的投影需與 Capture Camera 相容；需實測 Projection Mode、FOV 或等效投影參數、Aspect Ratio、Near／Far Clip Plane。
- 不得未經確認直接更改玩家 Main Camera，也不得自行假設額外座標公式。

## 已有測試結果

### Scene Cut（2026-12-16）
- 候選物件：31。
- 成功：31。
- 失敗：0。
- 不支援：0。
- Inside：31。
- Outside：15。
- 原始來源物件均未刪除或隱藏。

Trigger 分類統計曾記錄 Left 8、Right 3、Top 0、Bottom 2、Interior 26；分類可能重疊，去重後候選總數為 31。

### 相機空間結果
- 31 個 Inside 切割結果位於 Capture Camera 底下。
- 移動或旋轉 Capture Camera 時，結果會跟隨。
- 使用者確認目前幾何位置與 Render Texture 畫面觀察吻合。
- Bottom Trigger 紅標已由使用者後續修改排除，移動 Capture Camera 未復現。
- 偵測完成訊息重複出現兩次仍待查，不能直接視為重複切割。

以上是來源擷取與相機空間結果的實測，不代表 #15 已完成。

## 尚未完成
- #15 複製結果到 B Camera 的正式實作。
- B Camera 與 Capture Camera 投影相容性測試。
- 材質、遮擋與顯示效果測試。
- 多張照片同時存在、不互相覆寫及清理生命週期。
- 從拍攝到 B Camera 呈現的端到端驗收。
- 複雜 Mesh 與效能限制的擴充測試。

## 技術限制
- Render Texture 不會自動提供完整 3D 深度或 Mesh。
- 切割能力受來源 Mesh 拓樸與目前切割實作限制。
- 不可將「切割結果成功生成」等同「B Camera 已正確呈現」。
- 不可將目前的相機空間複製流程描述為目的地原始 Mesh 替換。
