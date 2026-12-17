# 技術總覽

## 專案環境
- Unity Editor：6000.3.17f1
- Universal Render Pipeline：17.3.0
- Input System：1.19.0

實際套件版本以 `Packages/manifest.json` 與 `Packages/packages-lock.json` 為準。

## 照片幾何擷取與呈現架構

目前正式方向為 **Capture Camera 動態擷取 + B Camera 相機空間複製**。

- A Camera（Capture Camera）拍攝來源場景；Render Texture 只負責照片畫面。
- Detector 使用 Capture Camera 的實際 FOV、Aspect、Near/Far 建立偵測體積。
- Trigger 只收集候選物件；真正切割使用四個數學平面。
- 偵測完成時，SceneCutTest 固定候選物件集合、候選物件 Transform／Mesh 參照、四個世界平面及建立平面時的 Capture Camera 座標矩陣。
- 進入照片對準模式後，SceneCutTest 使用該次快照呼叫共用 Mesh Cutting 核心，保留 Inside，轉換成 Capture Camera 局部座標。
- 確認放置後，PhotoSceneGenerator 將切割結果的 Mesh 複製成獨立 Mesh 實例，掛到玩家 B Camera 底下呈現。
- 不使用照片 Mapping、預製 GeometryPackage 配對、Photo Geometry Data 容器或目的地 Mesh Cutting。

## 類別關係 UML

```mermaid
classDiagram
    class PlayerInteraction {
        -PhotoFrustumSceneCutTest photoFrustumSceneCutTest
        -PhotoPlacementController placementController
        +CaptureGeometrySource
        +Pickup()
        +EnterAimMode()
    }

    class PhotoPlacementController {
        -PhotoSceneGenerator sceneGenerator
        -Transform cameraTransform
        +BeginPlacement()
        +ConfirmPlacement()
        +CancelPlacement()
    }

    class PhotoFrustumSceneCutTest {
        -PhotoFrustumDetector frustumDetector
        -HashSet~GameObject~ candidates
        -Dictionary~GameObject, Matrix4x4~ capturedCandidateMatrices
        -Dictionary~GameObject, Mesh~ capturedCandidateMeshes
        -List~GameObject~ generatedObjects
        -Plane[] capturedWorldPlanes
        -Matrix4x4 capturedWorldToCameraMatrix
        +CaptureOnPhotoPickup()
        +CutDetectedCandidatesOnAim()
        +GeneratedResults
        -CaptureDetectionRoutine()
        -CaptureDetectionSnapshot()
        -CutAllDetectedCandidatesInternal()
        -TryCutCandidate()
        -TryConvertMeshToCameraSpace()
        +ClearGeneratedResults()
    }

    class PhotoFrustumDetector {
        -Camera captureCamera
        -HashSet~GameObject~ detectedBySide
        -List~GameObject~ volumeObjects
        -Matrix4x4 captureCameraWorldToLocalMatrix
        +RunDetection()
        +RegisterCandidate()
        +CaptureCamera
        +CaptureCameraWorldToLocalMatrix
        +LeftBoundaryPlane
        +RightBoundaryPlane
        +TopBoundaryPlane
        +BottomBoundaryPlane
    }

    class PhotoFrustumTriggerRelay {
        -PhotoFrustumDetector detector
        -int side
        +Initialize()
        -OnTriggerEnter()
        -OnTriggerStay()
        -Register()
    }

    class PhotoSceneGenerator {
        -List~GameObject~ generatedRoots
        +TryGenerate(Transform, PhotoFrustumSceneCutTest)
        +ClearGeneratedResults()
    }

    class MeshFrustumCutter {
        +TryCut()
        -ClassifyMeshSide()
        -TransformPlaneToLocal()
    }

    class MeshPlaneCutter {
        +TryCut()
        -ClipTriangle()
        -BuildIntersectionLoop()
        -AddCap()
    }

    class MeshFrustumCutResult {
        +Mesh InsideMesh
        +List~Mesh~ OutsideMeshes
    }

    PlayerInteraction --> PhotoFrustumSceneCutTest : pickup / aim
    PlayerInteraction --> PhotoPlacementController : placement control
    PhotoFrustumSceneCutTest --> PhotoFrustumDetector : run detection / snapshot
    PhotoFrustumDetector ..> PhotoFrustumTriggerRelay : create and initialize
    PhotoFrustumTriggerRelay --> PhotoFrustumDetector : report Collider
    PhotoFrustumSceneCutTest ..> MeshFrustumCutter : Inside cutting
    MeshFrustumCutter ..> MeshPlaneCutter : sequential plane cutting
    MeshFrustumCutter ..> MeshFrustumCutResult : return meshes
    PhotoPlacementController --> PhotoSceneGenerator : pass B Camera and result source
    PhotoSceneGenerator --> PhotoFrustumSceneCutTest : read generated results
```

## 主要責任與資料流

### 1. 偵測階段
- `PlayerInteraction.Pickup()` 對可對焦互動物件啟動 `CaptureOnPhotoPickup()`，不再檢查照片是否掛有 Mapping；`PhotoFrustumSceneCutTest` 必須由 Inspector 明確指定，避免多個 Detector 時全域搜尋到錯誤來源。
- `PhotoFrustumDetector` 只接受明確指定的 Capture Camera；不再有 Photo Reference／PhotoSceneMapping 後備路徑。
- `PhotoFrustumTriggerRelay` 將 Trigger Collider 回報給 Detector。
- Detector 必須成功建立四個邊界 Trigger 與中央 Trigger，完整五個體積缺一不可；部分建立不會回報偵測成功。
- 候選解析使用 Collider 自身或最近父階層的 MeshFilter，並要求同一個 GameObject 具有 MeshRenderer，與目前 SceneCutTest 的切割支援條件一致。

### 2. 延後切割階段
- 偵測完成後，`PhotoFrustumSceneCutTest` 將五組候選集合去重，並保存候選物件、四個世界平面及 Detector 建立平面時的相機座標矩陣。
- 進入對準模式時只切割一次；不重新讀取 Detector 當下的候選集合或平面。若候選物件 Transform 或 Mesh 參照在偵測後改變，該候選會被拒絕並要求重新偵測。
- 切割核心保留 Inside／Outside／Both 通用策略；目前照片流程只使用 Inside。
- SceneCutTest 負責切割結果轉換、輸出 GameObject 建立及其 Mesh 資源清理。

### 3. B Camera 複製階段
- `PhotoPlacementController` 仍負責 Anchor 有效性與確認／取消。
- 確認後將玩家相機（B Camera）及目前的 `PhotoFrustumSceneCutTest` 明確傳給 `PhotoSceneGenerator`。
- Generator 只複製實際切割結果，不查詢 Mapping、不查找 GeometryPackage。
- B Camera 複製的 Mesh 使用獨立實例，避免 A Camera 測試輸出清理時破壞已複製結果。
- 不自動修改玩家 Main Camera 的 FOV、Aspect 或其他投影設定；兩台相機的投影相容性仍需在 Unity 實測。

## 資源生命週期

- `MeshFrustumCutter` 回傳的 Mesh 由呼叫端持有；核心不建立或修改場景 GameObject。
- SceneCutTest 將 Inside Mesh 指派給輸出 MeshFilter，並在清理輸出時 Destroy 自有 Mesh。
- PhotoSceneGenerator 複製 Mesh 時建立獨立 Mesh 實例；B Camera 複製物件由 Generator 管理與清理。
- Detector 建立的 Trigger Mesh 由 Detector 在移除 Trigger Volume 時釋放。
- 來源場景物件及來源 Mesh 不由本流程刪除或替換。

## 保留的測試工具

- `PhotoFrustumSequentialCutTest`：單物件四平面測試入口，保留 Inside／Outside 測試能力。
- `MeshFrustumCutterCoreTest`：共用切割核心的獨立測試入口。
- 測試工具不等於正式照片流程；其測試輸出與正式 B Camera 複製生命週期分開管理。

## Unity 驗證狀態

本次程式重構已提交至 `feature/shared-mesh-cutting-core`，但尚未由 Unity Editor 編譯及執行 Play Mode 回歸測試。GitHub Commit 或靜態程式檢查不能取代以下驗證：

- Capture Camera 偵測五個 Trigger 是否完整建立。
- 候選物件快照與四個數學平面是否一致。
- Inside 切割、相機空間轉換及輸出清理。
- 對準模式延後切割與單次執行。
- B Camera 複製、Mesh 獨立性及畫面對齊。
