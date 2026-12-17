# 照片空間與相機空間幾何流程

## 目標
Capture Camera 拍攝來源場景時，系統依相機視錐取得其中的來源 Mesh 幾何，將切割結果轉換至 Capture Camera 局部座標。之後 #15 將這些相機空間結果複製到 B Camera 底下呈現。

這不是從照片像素自動重建 3D 模型，也不是把完整幾何封裝成 Photo Geometry Data 容器後，在目的地重新切割場景。

## 資料來源與責任

| 元件 | 責任 |
|---|---|
| Capture Camera | 提供拍攝視角與視錐依據 |
| Render Texture | 保存 Capture Camera 的 2D 畫面 |
| Frustum Detection | 偵測視錐內的來源候選物件 |
| 來源 Mesh | 提供實際 3D 幾何 |
| #12 Runtime Mesh Cutting | 依 Inside 策略切割候選 Mesh |
| 相機空間結果 | 保存本次切割生成、已轉換至 Capture Camera 局部座標的結果物件 |
| B Camera（#15） | 接收並呈現複製後的相機空間結果 |

Render Texture 不提供完整深度、背面或 Mesh。幾何資料必須由場景中的既有 Mesh 取得。

## 正式流程

### 1. 拍攝畫面
Capture Camera 對來源場景拍攝，將影像輸出至 Render Texture。Render Texture 作為照片畫面使用，不負責產生幾何。

### 2. 偵測來源候選物件
依 Capture Camera 的視錐邊界偵測可能需要處理的來源物件，並整理候選清單。

### 3. Inside 幾何切割
將候選物件的 Mesh、切割平面及 Inside 策略交給 #12。#12 保留視錐內的幾何結果。

### 4. 轉換至 Capture Camera 局部座標
將切割結果轉換至 Capture Camera 局部座標，形成相機空間結果。已實測目前結果位於 Capture Camera 底下，會跟隨 Capture Camera 移動與旋轉。

### 5. 複製到 B Camera
#15 接收相機空間結果，將結果物件複製到 B Camera 底下。預期以 Identity Local Transform 作為初始基準，並實測投影、材質與遮擋效果。

## Photo Geometry Data 不再是目前架構
舊設計曾規劃 Photo Geometry Data，包含照片畫面、相機參數、幾何參考座標及 Mesh 資料。此容器式設計已不再是目前正式流程的必要架構。

目前不要求：
- 每張照片建立獨立 Photo Geometry Data 容器。
- 將切割 Mesh 序列化或封裝成獨立幾何資料包。
- #15 讀取 Photo Geometry Data 後再做座標重建。
- #15 依目的地視錐呼叫 Outside 切割。

這些舊設計僅作為歷史決策背景，不應再當作目前實作要求。

## 相機投影與呈現條件
B Camera 必須能正確呈現從 Capture Camera 局部座標複製過來的幾何。需實際檢查：
- Projection Mode 是否相容。
- FOV 或等效投影參數是否相容。
- Aspect Ratio 是否相容。
- Near／Far Clip Plane 是否造成裁切差異。
- MeshRenderer、材質與必要元件是否完整。
- 其他場景物件對複製結果的遮擋是否符合預期。

以上均為 #15 待驗收項目，不可預先標記為完成。不得未經確認直接更改玩家 Main Camera。

## 多張照片與物件生命週期
多張照片同時存在是需求。不同拍攝結果不可互相覆寫。#15 實作時需確認：
- 每次拍攝結果如何對應到正確照片。
- 複製到 B Camera 的物件如何區分不同照片。
- 移除或替換照片時，對應複製物件何時清理。
- 清理流程不可誤刪其他照片仍在使用的結果。

具體生命週期與清理機制尚待 #15 實作決定及測試。

## 已實測紀錄（2026-12-16）
- Scene Cut 候選 31 個、成功 31 個、失敗 0 個、不支援 0 個。
- Inside 31 個、Outside 15 個。
- 原始來源物件未刪除或隱藏。
- 31 個 Inside 結果位於 Capture Camera 底下，移動或旋轉 Capture Camera 時會跟隨。
- 使用者確認目前幾何位置與 Render Texture 畫面觀察吻合。
- Bottom Trigger 紅標經使用者後續修改後已消失，移動 Capture Camera 未復現。
- 偵測完成訊息重複出現兩次仍待查。

這些測試沒有驗證 #15 的 B Camera 複製。

## 座標與幾何限制
- 來源幾何取自場景既有 Mesh，不是由 Render Texture 重建。
- 切割結果的相機空間轉換已完成目前測試，但 B Camera 投影呈現仍待驗收。
- 不應自行推導或寫入未經專案測試確認的座標公式。
- Mesh 拓樸、材質、Collider、階層與效能仍需逐項驗證。
