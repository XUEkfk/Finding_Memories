using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 指定可放置物件的位置，並透過 Trigger 感測玩家是否靠近。
/// 請掛在爐灶的放置點物件上。
/// </summary>
[RequireComponent(typeof(Collider))]
public class PlacementPoint : MonoBehaviour
{
    [Header("感測與瞄準")]
    [SerializeField] private Collider proximityTrigger;
    [SerializeField] private Collider aimCollider;
    [SerializeField] private Transform placementAnchor;

    [Header("允許放置的物件")]
    [SerializeField] private string acceptedPlacementId = "Kettle";

    private readonly HashSet<Collider> playerColliders =
        new HashSet<Collider>();

    public Collider AimCollider => aimCollider;
    public Transform PlacementAnchor => placementAnchor;
    public string AcceptedPlacementId => acceptedPlacementId;
    public bool HasNearbyPlayer => playerColliders.Count > 0;
    public bool IsOccupied { get; private set; }

    public void MarkOccupied()
    {
        IsOccupied = true;
    }

    private void Reset()
    {
        Collider ownCollider = GetComponent<Collider>();
        ownCollider.isTrigger = true;
        proximityTrigger = ownCollider;
    }

    private void Awake()
    {
        if (proximityTrigger == null)
            proximityTrigger = GetComponent<Collider>();

        if (proximityTrigger != null && proximityTrigger.gameObject != gameObject)
        {
            Debug.LogError(
                "PlacementPoint 的 Proximity Trigger 必須與此腳本位於同一個 GameObject；瞄準 Collider 可以放在子物件。",
                this);
        }

        if (proximityTrigger != null && !proximityTrigger.isTrigger)
        {
            Debug.LogWarning(
                "PlacementPoint 的 Proximity Trigger 必須勾選 Is Trigger。",
                this);
        }

        if (aimCollider == null)
        {
            Debug.LogWarning(
                "PlacementPoint 尚未指定 Aim Collider，玩家無法瞄準放置位置。",
                this);
        }

        if (placementAnchor == null)
        {
            Debug.LogWarning(
                "PlacementPoint 尚未指定 Placement Anchor，無法正式放置物件。",
                this);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerInteraction player =
            other.GetComponentInParent<PlayerInteraction>();

        if (player == null)
            return;

        bool wasNearby = HasNearbyPlayer;
        playerColliders.Add(other);

        if (!wasNearby)
        {
            PlacementPreviewController preview =
                player.GetComponent<PlacementPreviewController>();

            if (preview != null)
                preview.SetPlacementPointNearby(this, true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerInteraction player =
            other.GetComponentInParent<PlayerInteraction>();

        if (player == null || !playerColliders.Remove(other))
            return;

        if (!HasNearbyPlayer)
        {
            PlacementPreviewController preview =
                player.GetComponent<PlacementPreviewController>();

            if (preview != null)
                preview.SetPlacementPointNearby(this, false);
        }
    }

    private void OnDisable()
    {
        // 感測區被停用時，清除已登記的玩家，避免殘留附近狀態。
        foreach (Collider playerCollider in playerColliders)
        {
            if (playerCollider == null)
                continue;

            PlayerInteraction player =
                playerCollider.GetComponentInParent<PlayerInteraction>();

            if (player == null)
                continue;

            PlacementPreviewController preview =
                player.GetComponent<PlacementPreviewController>();

            if (preview != null)
                preview.SetPlacementPointNearby(this, false);
        }

        playerColliders.Clear();
    }
}
