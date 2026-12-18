# Finding Memories｜尋找記憶

> 第一人稱 3D 解謎遊戲。玩家透過舊照片重新理解住宅中的生活痕跡，並讓照片所保存的過去物件重新回到現在。

## 專案概念
故事圍繞一對母女與一棟承載共同生活記憶的住宅。女兒從小習慣用照片記錄日常；當母親逐漸失去記憶，照片、信件與熟悉的生活物件成為重新拼湊過去的線索。

玩家不是進入照片，也不是回到過去，而是透過照片視角取得來源場景中的既有 3D 幾何，再將切割結果複製到 B Camera 的相機空間中呈現，讓過去的物件重新出現在眼前。

**核心概念：過去的物品重新回到現在。**

## 目前正式技術方向：相機空間複製

目前不採用 Photo Geometry Data 容器，也不在照片放置端切割目的地原始 Mesh。正式方向如下：

1. Capture Camera 拍攝來源場景，輸出 Render Texture，作為照片畫面。
2. 依 Capture Camera 的視錐偵測來源場景候選物件。
3. 使用 #12 Runtime Mesh Cutting，以 Inside 策略切割視錐內的來源 Mesh。
4. 將切割結果轉換至 Capture Camera 局部座標，建立相機空間幾何結果。
5. #15 將這些切割結果物件複製到 B Camera 底下，透過 B Camera 呈現。

Render Texture 只負責照片影像，不包含完整深度或 3D 幾何。幾何來自 Unity 場景中既有的 Mesh，並由 Runtime Mesh Cutting 產生。

### Issue 責任分工

| Issue | 工作範圍 |
|---|---|
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | 共用 Runtime Mesh Cutting 核心，提供 Inside／Outside 策略 |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | Capture Camera、Render Texture、視錐候選偵測、Inside 切割、相機空間幾何結果 |
| [#15](https://github.com/XUEkfk/Finding_Memories/issues/15) | 將 #13 的切割結果複製到 B Camera，確認呈現與多張照片並存 |
| [#9](https://github.com/XUEkfk/Finding_Memories/issues/9) | 照片對焦與擺放流程控制 |
| [#10](https://github.com/XUEkfk/Finding_Memories/issues/10) | 照片空間操作 |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片放置合法性驗證 |
| [#14](https://github.com/XUEkfk/Finding_Memories/issues/14) | 複雜模型與 Mesh 支援問題 |

## 目前技術驗證狀態

### 已實測
- Capture Camera 視錐候選偵測。
- Scene Cut：候選 31 個、成功 31 個、失敗 0 個、不支援 0 個。
- 本次測試結果：Inside 31 個、Outside 15 個。
- 原始來源物件沒有因測試而刪除或隱藏。
- 31 個 Inside 切割結果位於 Capture Camera 底下，移動或旋轉 Capture Camera 時會跟隨。
- 使用者已確認目前幾何位置與 Render Texture 畫面觀察吻合。
- Bottom Trigger 紅標已由後續修改排除；再次移動 Capture Camera 未復現。

### 尚待實作或驗收
- #15 將切割結果複製到 B Camera。
- B Camera 與 Capture Camera 的投影設定相容性。
- 複製結果的材質、遮擋與顯示效果。
- 多張照片同時存在時，各自結果不互相覆寫，以及結果的清理時機。
- 從拍攝、照片操作到 B Camera 呈現的端到端驗收。

偵測完成訊息重複出現兩次仍列為待查事項；不能僅憑訊息重複就判定幾何被重複切割。

## 世界與敘事
- 主角：逐漸失去記憶的母親。
- 重要人物：習慣以照片記錄生活的女兒。
- 主要場景：熟悉卻逐漸陌生的住宅空間。
- 敘事方式：透過照片、信件、生活物件與場景變化，逐步理解母女共同生活的片段。
- 情感方向：以日常照顧、擔心與想念為主，不依賴大量說明文字。

詳細內容見 [故事與世界觀](docs/STORY_AND_WORLD.md)。

## 文件導覽
- [專案概述](docs/PROJECT_OVERVIEW.md)
- [故事與世界觀](docs/STORY_AND_WORLD.md)
- [核心機制](docs/CORE_MECHANIC.md)
- [技術總覽](docs/TECHNICAL/TECHNICAL_OVERVIEW.md)
- [參考遊戲與技術研究](docs/TECHNICAL/REFERENCE_GAMES_AND_TECHNICAL_RESEARCH.md)
- [照片空間與幾何流程](docs/TECHNICAL/PHOTO_SPATIAL_MAPPING.md)
- [技術限制](docs/TECHNICAL/TECHNICAL_LIMITATIONS.md)
- [原型計畫](docs/DEVELOPMENT/PROTOTYPE_PLAN.md)
- [開發規範](docs/DEVELOPMENT/DEVELOPMENT_RULES.md)
- [Git 工作流程](docs/DEVELOPMENT/GIT_WORKFLOW.md)

## 開發原則
1. 先驗證核心技術，再擴充完整遊戲內容。
2. 區分原型測試、正式實作與端到端驗收。
3. 未驗證的技術推測不得寫成已完成或已證實功能。
4. Render Texture 與場景 Mesh 的幾何來源必須明確區分。
5. 不額外建立目前架構不需要的 Photo Geometry Data 容器。
6. 不在放置端切割、刪除或替換目的地原始 Mesh；目前由 #15 複製相機空間結果到 B Camera。
7. 工作以 Issue、分支、Commit 與 PR 追蹤。

## 狀態標記
- **已確認**：有明確決策或實際設定支持。
- **已實測**：有具體測試結果支持，但不代表端到端完成。
- **實作中**：已進入正式開發，尚未驗收。
- **待驗證**：需要實際場景測試確認。
- **未實作**：尚未在專案中完成。
