using Unity.Netcode;
using UnityEngine;

public class GrabbableItem : NetworkBehaviour, IInteractable
{
    private NetworkVariable<NetworkObjectReference> _currentHolder = new NetworkVariable<NetworkObjectReference>();

    private Collider _itemCollider;
    private Transform _targetHandPoint;

    private void Awake()
    {
        _itemCollider = GetComponent<Collider>();
    }

    public override void OnNetworkSpawn()
    {
        _currentHolder.OnValueChanged += OnHolderChanged;

        UpdateHolder(_currentHolder.Value);
    }

    public override void OnNetworkDespawn()
    {
        _currentHolder.OnValueChanged -= OnHolderChanged;
    }

    public bool CanInteract(NetworkObject interactor)
    {
        return IsSpawned && _targetHandPoint == null;
    }

    public void Interact(NetworkObject interactor)
    {
        if (!IsServer) return;

        _currentHolder.Value = interactor;
    }

    private void OnHolderChanged(NetworkObjectReference oldHolder, NetworkObjectReference newHolder)
    {
        UpdateHolder(newHolder);
    }

    private void UpdateHolder(NetworkObjectReference holderRef)
    {
        if (holderRef.TryGet(out NetworkObject holderNetObj) && holderNetObj.TryGetComponent<PlayerMovement>(out var player))
        {
            _targetHandPoint = player.HandPoint;
            if (_itemCollider != null) _itemCollider.enabled = false;
        }
        else
        {
            _targetHandPoint = null;
            if (_itemCollider != null) _itemCollider.enabled = true;
        }
    }

    private void LateUpdate()
    {
        if (_targetHandPoint == null) return;

        transform.position = _targetHandPoint.position;
        transform.rotation = _targetHandPoint.rotation;
    }
}
