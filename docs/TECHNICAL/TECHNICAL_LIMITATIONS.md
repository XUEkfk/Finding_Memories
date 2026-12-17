# 技術限制與待驗證事項

本文件區分已知限制、目前已實測能力與尚未完成的技術工作。原型測試成功不代表 B Camera 呈現或完整遊戲流程已完成。

## 幾何資料來源
Render Texture 只保存 Capture Camera 的影像，不會自動提供完整深度或 3D Mesh。本專案的來源幾何必須從 Unity 場景中既有的 Mesh 取得，再透過 Runtime Mesh Cutting 產生視錐內的幾何結果。

因此不得將本專案描述為「從單張照片自動重建任意完整 3D 物件」。

## 目前正式流程
1. Capture Camera 拍攝來源場景並輸出 Render Texture。
2. 依視錐偵測來源候選物件。
3. #12 使用 Inside 策略切割來源 Mesh。
4. 將切割結果轉換至 Capture Camera 局部座標。
5. #15 將結果複製到 B Camera 呈現。

目前不使用 Photo Geometry Data 容器；#15 不在目的地切割原始 Mesh，也不執行 Outside 保留目的地外側幾何的流程。

## 已實測能力（2026-12-16）
- Scene Cut 候選 31 個、成功 31 個、失敗 0 個、不支援 0 個。
- Inside 31 個、Outside 15 個。
- 原始來源物件未刪除或隱藏。
- 31 個 Inside 結果位於 Capture Camera 底下，會跟隨其移動與旋轉。
- 使用者確認目前幾何位置與 Render Texture 畫面觀察吻合。
- Bottom Trigger 紅標經使用者後續修改後已消失，移動 Capture Camera 未復現。

偵測完成訊息重複出現兩次仍待查。分類統計可能重疊，不能將分類數字直接相加當成去重後候選數。

## 尚未完成
- #15 將切割結果複製到 B Camera。
- B Camera 與 Capture Camera 的投影相容性。
- MeshFilter／MeshRenderer、材質與必要元件複製後的正確性。
- B Camera 畫面中的遮擋、裁切與對位。
- 多張照片同時存在時，結果不互相覆寫。
- 複製結果與來源結果的清理生命週期。
- 從拍攝、照片操作到 B Camera 呈現的端到端驗收。

## Mesh Cutting 限制
MeshPlaneCutter 的現有實作註解限定：
- 封閉 Mesh。
- 凸 Mesh。
- 每個切面形成單一凸多邊形截面。

其他 Mesh 類型、複雜拓樸、多材質、階層、Collider、Cap UV／法線等，需逐項驗證。不能在沒有測試前承諾全面支援。

## 待驗證技術問題
1. 不同來源 Mesh 條件下，Inside 切割是否穩定。
2. 切割平面與非等比縮放、父子階層的座標轉換是否正確。
3. B Camera 的 Projection Mode、FOV 或等效參數、Aspect Ratio、Near／Far Clip Plane 是否與 Capture Camera 相容。
4. 複製結果的材質、Renderer 設定與遮擋行為是否正確。
5. 多張照片同時存在時，複製結果如何分組、避免覆寫及清理。
6. 多個候選物件中部分成功、部分失敗時如何處理結果。
7. 目標硬體上的切割與複製效能是否足夠。

## 參考資料界線
- Viewfinder 的公開訪談與開發回顧可作為遊戲概念參考，但不能視為原作完整內部程式規格。
- TNTC 是第三方 Unity 技術重現，可供研究視錐偵測與 Mesh Cutting，不代表原作程式碼，也不代表本專案已完整移植。
- 所有座標與投影結論均須由本專案實際測試支持。

## 驗證紀錄原則
每項技術結論應記錄測試日期、Unity 版本、場景與模型條件、操作步驟、實際結果及限制，並標示已實測、部分驗證或正式驗收。
