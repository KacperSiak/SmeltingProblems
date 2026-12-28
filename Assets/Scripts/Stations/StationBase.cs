using Unity.Netcode;
using UnityEngine;

public enum ItemStage
{
    Raw,
    Smelted
}

public abstract class StationBase : NetworkBehaviour, IInteractable
{
    [Header("Stations shared settings")]
    [SerializeField] protected ItemStage[] _acceptedStages;
    [SerializeField] protected Transform[] _itemPoints;

    protected NetworkList<NetworkObjectReference> _slots;

    protected virtual void Awake()
    {
        _slots = new NetworkList<NetworkObjectReference>();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsServer || _itemPoints == null) return;

        for (int i = 0; i < _itemPoints.Length; i++)
        {
            _slots.Add((NetworkObject)null);
        }
    }

    #region Public API (dla gracza i itemów)

    public virtual bool CanInteract(NetworkObject interactor)
    {
        return IsSpawned;
    }

    public void Interact(NetworkObject interactor)
    {
        if (!IsServer) return;

        OnInteractServer(interactor);
    }

    public virtual void PlaceItemInSlot(PlayerInteractions player, int slotIndex)
    {
        if (!IsServer) return;
        if (!IsValidSlotIndex(slotIndex) || CheckIfSlotIsTaken(slotIndex)) return;
        if (player == null || player.HeldItem == null) return;
        if (!CanAcceptStage(player.HeldItem.Stage)) return;

        GrabbableItem item = player.HeldItem;
        _slots[slotIndex] = item.NetworkObject;
        item.PlaceInStationServer(this, slotIndex);
        player.SetHeldItemServer(null);
    }

    public virtual void TakeItemFromSlot(PlayerInteractions player, int slotIndex)
    {
        if (!IsServer) return;
        if (!IsValidSlotIndex(slotIndex) || player == null || player.HeldItem != null) return;

        if (_slots[slotIndex].TryGet(out NetworkObject obj) && obj.TryGetComponent<GrabbableItem>(out var item))
        {
            _slots[slotIndex] = (NetworkObject)null;
            item.Interact(player.NetworkObject);
        }
    }

    public bool CheckIfSlotIsTaken(int index)
    {
        if (!IsValidSlotIndex(index)) return false;

        return _slots[index].TryGet(out _);
    }

    public Transform GetItemPoint(int index)
    {
        if (_itemPoints == null || index < 0 || index >= _itemPoints.Length) return null;

        return _itemPoints[index];
    }

    #endregion

    #region Protected Helpers (tylko dla stacji pochodnych)

    protected abstract void OnInteractServer(NetworkObject interactor);

    protected bool CanAcceptStage(ItemStage stage)
    {
        if (_acceptedStages == null) return false;

        foreach (ItemStage accepted in _acceptedStages)
        {
            if (accepted == stage) return true;
        }

        return false;
    }

    protected bool IsValidSlotIndex(int index)
    {
        return _slots != null && index >= 0 && index < _slots.Count;
    }

    #endregion
}
