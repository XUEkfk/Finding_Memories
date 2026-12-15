# Finding Memories｜尋找記憶

> 第一人稱 3D 解謎遊戲。玩家透過舊照片重新理解住宅中的生活痕跡，並讓照片所保存的過去物件重新回到現在。

## 專案概念
故事圍繞一對母女與一棟承載共同生活記憶的住宅。女兒從小習慣用照片記錄日常；當母親逐漸失去記憶，照片、信件與熟悉的生活物件成為重新拼湊過去的線索。

玩家不是進入照片，也不是回到過去，而是透過照片改變現在場景中的空間。當照片被放置到合適的位置，系統會擷取照片視角所涵蓋的場景幾何，並將它與現在的場景進行切割及替換，讓過去的物件重新出現在眼前。

**核心概念：過去的物品重新回到現在。**

## 核心技術方向
目前正式採用「動態擷取型」架構：

1. Capture Camera 拍攝來源場景，產生 Render Texture 作為照片畫面。
2. 依 Capture Camera 的視錐範圍偵測來源場景物件。
3. 透過四個數學邊界平面及共用 Runtime Mesh Cutting 核心，擷取視錐內的來源 Mesh。
4. 將照片畫面、相機參數、幾何參考座標及擷取結果保存為獨立的 Photo Geometry Data。
5. 玩家將照片放置到另一個位置後，系統切割目的地原場景，保留視錐外側幾何，再放入照片保存的幾何。

拍攝端與放置端共用同一套 Mesh Cutting 核心，但使用不同保留策略：
- 拍攝端：Inside，保留照片視錐內的來源幾何。
- 放置端：Outside，保留目的地視錐外的原場景幾何。

照片畫面本身不會提供完整 3D 深度或模型。幾何資料來自 Unity 場景中既有的 Mesh；Render Texture 負責保存照片視覺，不負責重建 3D。

## 世界與敘事
- 主角：逐漸失去記憶的母親。
- 重要人物：習慣以照片記錄生活的女兒。
- 主要場景：熟悉卻逐漸陌生的住宅空間。
- 敘事方式：透過照片、信件、生活物件與場景變化，逐步理解母女共同生活的片段。
- 情感方向：以日常照顧、擔心與想念為主，不依賴大量說明文字。

詳細內容見 [故事與世界觀](docs/STORY_AND_WORLD.md)。

## 目前開發狀態
- **已完成原型測試**：視錐邊界偵測、單平面 Mesh 切割、四平面連續切割、場景候選物件收集與結果生成。
- **正在整理**：將現有切割原型抽成拍攝端與放置端共用的 Runtime Mesh Cutting 核心（#12）。
- **尚待實作**：正式 Capture Camera 拍攝流程、獨立 Photo Geometry Data、目的地場景正式替換、幾何座標整合與失敗復原。
- **尚未端到端驗收**：從拍照、保存幾何、移動照片到目的地替換的完整遊戲流程。

目前測試程式會額外生成切割結果，並不等於已完成正式場景替換。既有測試數據只代表當時測試條件，不代表所有 Mesh 類型均受支援。

## 主要 Issues
| Issue | 工作範圍 |
|---|---|
| [#12](https://github.com/XUEkfk/Finding_Memories/issues/12) | 共用 Runtime Mesh Cutting 核心（Inside／Outside） |
| [#13](https://github.com/XUEkfk/Finding_Memories/issues/13) | Capture Camera、來源幾何擷取與 Photo Geometry Data |
| [#15](https://github.com/XUEkfk/Finding_Memories/issues/15) | 目的地場景切割與幾何替換 |
| [#9](https://github.com/XUEkfk/Finding_Memories/issues/9) | 照片持有、對焦與擺放流程 |
| [#10](https://github.com/XUEkfk/Finding_Memories/issues/10) | 照片位置、深度與旋轉操作 |
| [#11](https://github.com/XUEkfk/Finding_Memories/issues/11) | 照片擺放範圍與合法性驗證 |
| [#14](https://github.com/XUEkfk/Finding_Memories/issues/14) | 複雜模型與 Mesh 支援問題 |

## 文件導覽
- [專案概述](docs/PROJECT_OVERVIEW.md)
- [故事與世界觀](docs/STORY_AND_WORLD.md)
- [核心機制](docs/CORE_MECHANIC.md)
- [技術總覽](docs/TECHNICAL/TECHNICAL_OVERVIEW.md)
- [照片空間與幾何資料](docs/TECHNICAL/PHOTO_SPATIAL_MAPPING.md)
- [技術限制](docs/TECHNICAL/TECHNICAL_LIMITATIONS.md)
- [原型計畫](docs/DEVELOPMENT/PROTOTYPE_PLAN.md)
- [開發規範](docs/DEVELOPMENT/DEVELOPMENT_RULES.md)
- [Git 工作流程](docs/DEVELOPMENT/GIT_WORKFLOW.md)

## 開發原則
1. 先驗證核心技術，再擴充完整遊戲內容。
2. 區分原型測試、正式實作與端到端驗收。
3. 未驗證的技術推測不得寫成已完成或已證實功能。
4. Render Texture 與場景 Mesh 的幾何來源必須明確區分。
5. 每張照片的資料必須獨立保存，不可被後續拍攝覆寫。
6. 工作以 Issue、分支、Commit 與 PR 追蹤。

## 狀態標記
- **已確認**：有明確決策或實際設定支持。
- **原型完成**：已有測試程式與測試紀錄，但不代表正式遊戲流程完成。
- **實作中**：已進入正式開發，尚未驗收。
- **待驗證**：需要原型、研究或實際場景測試確認。
- **未實作**：尚未在專案中完成。
