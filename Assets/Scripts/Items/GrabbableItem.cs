using Unity.Netcode;
using UnityEngine;

public class GrabbableItem : NetworkBehaviour, IInteractable
{
    [SerializeField] private ItemStage _stage = ItemStage.Raw;
    public ItemStage Stage => _stage;

    private NetworkVariable<NetworkObjectReference> _currentHolder = new NetworkVariable<NetworkObjectReference>();
    private NetworkVariable<int> _slotIndex = new NetworkVariable<int>(-1);

    private Collider _itemCollider;
    private Transform _targetPoint;

    private void Awake()
    {
        _itemCollider = GetComponent<Collider>();
    }

    public override void OnNetworkSpawn()
    {
        _currentHolder.OnValueChanged += OnHolderChanged;
        _slotIndex.OnValueChanged += OnSlotChanged;
        RefreshTargetPoint();
    }

    public override void OnNetworkDespawn()
    {
        _currentHolder.OnValueChanged -= OnHolderChanged;
        _slotIndex.OnValueChanged -= OnSlotChanged;
    }

    public bool CanInteract(NetworkObject interactor)
    {
        if (!IsSpawned || _targetPoint != null) return false;
        return interactor.TryGetComponent<PlayerMovement>(out var player) && player.HeldItem == null;
    }

    public void Interact(NetworkObject interactor)
    {
        if (!IsServer) return;
        if (!interactor.TryGetComponent<PlayerMovement>(out var player) || player.HeldItem != null) return;

        _slotIndex.Value = -1;
        _currentHolder.Value = interactor;
        player.SetHeldItemServer(this);
    }

    public void PlaceInStationServer(StationBase station, int slotIndex)
    {
        if (!IsServer) return;

        _slotIndex.Value = slotIndex;
        _currentHolder.Value = station.NetworkObject;
    }

    public void DropServer()
    {
        _slotIndex.Value = -1;
        _currentHolder.Value = (NetworkObject)null;
    }

    private void OnHolderChanged(NetworkObjectReference oldVal, NetworkObjectReference newVal) => RefreshTargetPoint();
    private void OnSlotChanged(int oldVal, int newVal) => RefreshTargetPoint();

    private void RefreshTargetPoint()
    {
        if (_currentHolder.Value.TryGet(out NetworkObject holder))
        {
            if (holder.TryGetComponent<PlayerMovement>(out var player))
                _targetPoint = player.HandPoint;
            else if (holder.TryGetComponent<StationBase>(out var station))
                _targetPoint = station.GetItemPoint(_slotIndex.Value);
            else
                _targetPoint = null;
        }
        else
        {
            _targetPoint = null;
        }

        if (_itemCollider != null)
            _itemCollider.enabled = (_targetPoint == null);
    }

    private void LateUpdate()
    {
        if (_targetPoint == null) return;

        transform.position = _targetPoint.position;
        transform.rotation = _targetPoint.rotation;
    }
}