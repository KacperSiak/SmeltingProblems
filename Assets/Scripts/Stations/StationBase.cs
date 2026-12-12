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

    public Transform GetItemPoint(int index)
    {
        if (_itemPoints == null || index < 0 || index >= _itemPoints.Length) return null;

        return _itemPoints[index];
    }

    protected bool CanAcceptStage(ItemStage stage)
    {
        if (_acceptedStages == null) return false;

        foreach (ItemStage accepted in _acceptedStages)
        {
            if (accepted == stage) return true;
        }

        return false;
    }

    public virtual bool CanInteract(NetworkObject interactor)
    {
        return IsSpawned;
    }

    public void Interact(NetworkObject interactor)
    {
        if (!IsServer) return;

        OnInteractServer(interactor);
    }

    protected abstract void OnInteractServer(NetworkObject interactor);
}
