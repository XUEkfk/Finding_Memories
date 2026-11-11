using UnityEngine;

public class PlayerMouseAttack : MonoBehaviour
{
    [Header("攻擊設定")]
    [SerializeField] private float attackDamage = 20f;       // 點擊一次扣多少血
    [SerializeField] private float maxDistance = 100f;       // 點擊最遠距離
    [SerializeField] private LayerMask damageableLayer;      // 指定可被點擊攻擊的圖層 (例如: Damageable)

    private Camera _mainCamera;

    private void Awake()
    {
        // 快取主要攝影機，避免在 Update 裡頻繁呼叫 Camera.main 耗費效能
        _mainCamera = Camera.main;
    }

    private void Update()
    {
        // 偵測滑鼠左鍵點擊 (0: 左鍵, 1: 右鍵, 2: 中鍵)
        if (Input.GetMouseButtonDown(0))
        {
            PerformMouseAttack();
        }
    }

    private void PerformMouseAttack()
    {
        // 1. 從攝影機發射一條穿越滑鼠螢幕位置的射線 (Ray)
        Ray ray = _mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        // 2. 進行射線檢測 (加上 LayerMask 進行效能優化)
        if (Physics.Raycast(ray, out hit, maxDistance, damageableLayer))
        {
            // Debug 用：畫出射線打到的物件名稱
            Debug.Log($"[玩家點擊] 打中了物件：{hit.collider.name}");

            // 3. 嘗試抓取打中物件身上的 IDamageable 介面
            IDamageable target = hit.collider.GetComponent<IDamageable>();

            // 4. 解耦靈魂：管它是史萊姆還是炸藥桶，只要有 IDamageable 就扣血！
            if (target != null)
            {
                target.TakeDamage(attackDamage);
            }
        }
    }
}