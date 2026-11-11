# Finding Memories｜尋找記憶

> 以照片與現實場景對位，讓過去的物品重新回到現在的第一人稱 3D 解謎遊戲原型。

## 專案定位
本專案以驗證核心互動機制為優先，不以完成完整商業遊戲為前提。玩家透過照片與眼前場景進行空間對位；對位成立並確認後，照片中的物品以完整 3D 物件形式出現在當前場景。核心概念是「過去的物品重新回到現在」，不是讓玩家進入照片或回到過去。

## 目前狀態
- Unity：6000.3.17f1；URP：17.3.0；Input System：1.19.0。
- 目前為 URP 3D 空白模板起始專案。
- 照片對位、物件呈現、玩家控制與關卡流程尚未實作。
- 技術可行性與互動細節仍待原型驗證。

## 文件導覽
- [專案概述](docs/PROJECT_OVERVIEW.md)
- [故事與世界觀](docs/STORY_AND_WORLD.md)
- [核心機制](docs/CORE_MECHANIC.md)
- [技術總覽](docs/TECHNICAL/TECHNICAL_OVERVIEW.md)
- [照片空間對位](docs/TECHNICAL/PHOTO_SPATIAL_MAPPING.md)
- [技術限制](docs/TECHNICAL/TECHNICAL_LIMITATIONS.md)
- [開發規範](docs/DEVELOPMENT/DEVELOPMENT_RULES.md)
- [Git 工作流程](docs/DEVELOPMENT/GIT_WORKFLOW.md)
- [原型計畫](docs/DEVELOPMENT/PROTOTYPE_PLAN.md)

## 開發原則
1. 先驗證核心機制，再擴充完整內容。
2. 未驗證的技術推測不得寫成已完成或已證實功能。
3. 單張 2D 照片不具備完整物件深度資訊；完整 3D 物件需要既有模型、場景參照或其他額外資料。
4. 工作以 Issue、分支、Commit 與 PR 追蹤。
5. 不為尚未需要的功能提前加入程式碼、素材或套件。

## 狀態標記
- **已確認**：有明確決策或實際設定支持。
- **暫定**：目前方向，仍可能修訂。
- **待驗證**：需要原型或技術研究確認。
- **未實作**：尚未在專案中完成。
