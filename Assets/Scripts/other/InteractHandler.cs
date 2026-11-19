using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 負責「撿取」與「丟出」物品的邏輯。
/// playerController 只需呼叫 TryPickup() / Drop()，不需要知道細節。
/// </summary>
[RequireComponent(typeof(Inventory))]
public class InteractHandler : MonoBehaviour
{
    [Header("丟出位置")]
    public Transform spawnPoint;

    private Inventory inventory;
    private List<Pickable> pickablesInRange = new List<Pickable>();

    void Awake()
    {
        inventory = GetComponent<Inventory>();
    }

    // ──────────────────────────────────────────
    // 公開介面（給 playerController 呼叫）
    // ──────────────────────────────────────────

    /// <summary>撿起範圍內最近的物件</summary>
    public void TryPickup()
    {
        Pickable nearest = GetNearest();
        if (nearest == null) return;

        inventory.Add(nearest.data);
        pickablesInRange.Remove(nearest);
        Destroy(nearest.gameObject);

        Debug.Log($"撿起：{nearest.data.itemName}");
    }

    /// <summary>丟出背包最後一個物品</summary>
    public void Drop()
    {
        ItemData data = inventory.TakeLast();
        if (data == null) return;

        if (data.prefab == null)
        {
            Debug.LogError($"ItemData '{data.itemName}' 沒有設定 prefab！");
            return;
        }

        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position + transform.forward;
        GameObject obj = Instantiate(data.prefab, pos, Quaternion.identity);
        obj.name = data.itemName;

        // 確保生成出來的物件也有 Pickable，之後還能再被撿起
        Pickable pickable = obj.GetComponent<Pickable>();
        if (pickable == null)
            pickable = obj.AddComponent<Pickable>();

        pickable.data = data;

        Debug.Log($"丟出：{data.itemName}");
    }

    // ──────────────────────────────────────────
    // 碰撞偵測
    // ──────────────────────────────────────────

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Pickable p) && !pickablesInRange.Contains(p))
        {
            pickablesInRange.Add(p);
            Debug.Log($"偵測到：{p.data?.itemName}");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out Pickable p))
        {
            pickablesInRange.Remove(p);
            Debug.Log($"離開：{p.data?.itemName}");
        }
    }

    // ──────────────────────────────────────────
    // 內部輔助
    // ──────────────────────────────────────────

    private Pickable GetNearest()
    {
        Pickable nearest = null;
        float minDist = Mathf.Infinity;

        for (int i = pickablesInRange.Count - 1; i >= 0; i--)
        {
            if (pickablesInRange[i] == null)
            {
                pickablesInRange.RemoveAt(i);
                continue;
            }

            float dist = Vector3.Distance(transform.position, pickablesInRange[i].transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                nearest = pickablesInRange[i];
            }
        }

        return nearest;
    }
}
