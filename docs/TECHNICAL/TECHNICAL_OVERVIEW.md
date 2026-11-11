# 技術總覽

## 專案環境
- Unity Editor：6000.3.17f1
- Universal Render Pipeline：17.3.0
- Input System：1.19.0

實際套件版本以 Packages/manifest.json 與 Packages/packages-lock.json 為準。

## 目前場景狀態
Assets/Scenes/SampleScene.unity 為 Unity URP 空白模板場景，包含模板預設相機、方向光與 Volume 等物件。尚無正式玩家、照片操作、物件對位或關卡系統。

## 建議的責任切分（規劃，非現有程式）
- **Photo Interaction**：照片取得、顯示與操作輸入。
- **Alignment Evaluation**：計算照片與場景參照的對位程度。
- **Object Presentation**：對位確認後呈現對應 3D 物件。
- **Prototype Flow**：管理測試流程與狀態切換。

這是概念層級的模組建議，尚未建立對應程式或資料夾。

## 輸入系統
專案目前包含 Unity 模板的 Input System Actions 資產。其動作與綁定仍是模板內容，不能視為已完成的遊戲操作配置。開始實作前，應先確認照片操作、玩家移動、互動與確認等動作，再決定 Action Map 與綁定。

## 技術原則
- 優先使用已安裝且確實需要的套件。
- 不因可能用途而提前加入外部套件。
- 將對位判定與物件呈現分開，避免機制難以測試。
- 先以單一照片、單一場景參照與單一 3D 物件驗證流程。
- 性能與平台支援結論必須以實際測試為依據。
