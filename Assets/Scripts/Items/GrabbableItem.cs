using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class GrabbableItem : NetworkBehaviour, IInteractable
{
    [SerializeField] private ItemStage _stage = ItemStage.Raw;
    public ItemStage Stage => _stage;

    protected NetworkVariable<NetworkObjectReference> _currentHolder = new NetworkVariable<NetworkObjectReference>();
    private NetworkVariable<int> _slotIndex = new NetworkVariable<int>(-1);

    private Collider _itemCollider;
    private Transform _targetPoint;
    private Rigidbody _rb;
    private NetworkTransform _nt;

    private void Awake()
    {
        _itemCollider = GetComponent<Collider>();
        _rb = GetComponent<Rigidbody>();
        _nt = GetComponent<NetworkTransform>();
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
        return interactor.TryGetComponent<PlayerInteractions>(out var player) && player.HeldItem == null;
    }

    public void Interact(NetworkObject interactor)
    {
        if (!IsServer) return;
        if (!interactor.TryGetComponent<PlayerInteractions>(out var player) || player.HeldItem != null) return;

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
        if (!IsServer) return;

        _slotIndex.Value = -1;
        _currentHolder.Value = (NetworkObject)null;

        if (_nt != null && IsSpawned)
            _nt.Teleport(transform.position, transform.rotation, transform.localScale);
    }

    private void OnHolderChanged(NetworkObjectReference oldVal, NetworkObjectReference newVal) => RefreshTargetPoint();
    private void OnSlotChanged(int oldVal, int newVal) => RefreshTargetPoint();

    private void RefreshTargetPoint()
    {
        if (_currentHolder.Value.TryGet(out NetworkObject holder))
        {
            if (holder.TryGetComponent<PlayerInteractions>(out var player))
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

        bool isHeld = _targetPoint != null;

        if (_itemCollider != null)
            _itemCollider.enabled = !isHeld;

        if (_rb != null)
        {

            if (isHeld && !_rb.isKinematic)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }

            _rb.isKinematic = isHeld || !IsServer;
        }
    }

    private void LateUpdate()
    {
        if (_targetPoint == null) return;

        transform.position = _targetPoint.position;
        transform.rotation = _targetPoint.rotation;
    }
}