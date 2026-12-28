using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float _speed = 6f;
    [SerializeField] private Transform _handPoint;
    [SerializeField] private float _turnSpeed = 12f;
    [SerializeField] private float _interactRange = 2f;
    [SerializeField] private float _interactRadius = 0.45f;
    [SerializeField] private Transform _interactOrigin;


    private NetworkVariable<NetworkObjectReference> _heldItem = new NetworkVariable<NetworkObjectReference>();
    private List<Collider> _collidersList = new List<Collider>();

    public Transform HandPoint => _handPoint;
    public GrabbableItem HeldItem
    {
        get
        {
            if (_heldItem.Value.TryGet(out NetworkObject obj) && obj.TryGetComponent<GrabbableItem>(out var item)) return item;

            return null;
        }
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"[{name}] Owner: {OwnerClientId}, Ja: {NetworkManager.LocalClientId}, IsOwner: {IsOwner}");
    }

    void Update()
    {
        if (!IsOwner) return;

        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        Vector3 move = new Vector3(x, 0, z).normalized;
        transform.position += move * (_speed * Time.deltaTime);

        if (move != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, _turnSpeed * Time.deltaTime);
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            TryInteractWithItem();
        }

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryInteractWithStation();
        }


    }

    private void OnTriggerEnter(Collider collider)
    {
        if (!IsOwner) return;

        if (!_collidersList.Contains(collider))
        {
            _collidersList.Add(collider);
        }
    }

    private void OnTriggerExit(Collider collider)
    {
        if (!IsOwner) return;

        _collidersList.Remove(collider);
    }

    private void TryInteractWithItem()
    {
        StationSlot slot = FindClosestSlot();

        if (HeldItem != null)
        {

            if (slot != null && slot.parent != null)
            {
                RequestPlaceInSlotRpc(slot.parent.NetworkObject, slot.slotIndex);
            }
            else if (slot == null)
            {
                RequestDropItemRpc();
            }
        }
        else if (slot != null && slot.parent != null && slot.parent.CheckIfSlotIsTaken(slot.slotIndex))
        {
            RequestTakeFromSlotRpc(slot.parent.NetworkObject, slot.slotIndex);
        }
        else if (TrySphereCastInteract(out RaycastHit hit))
        {
            if (hit.collider.TryGetComponent<IInteractable>(out var interactable) &&
                hit.collider.TryGetComponent<NetworkObject>(out var targetNetObj))
            {
                if (interactable.CanInteract(NetworkObject))
                {
                    RequestInteractRpc(targetNetObj);
                }
            }
        }


    }

    private bool TrySphereCastInteract(out RaycastHit hit)
    {
        Vector3 origin = _interactOrigin != null
            ? _interactOrigin.position
            : transform.position + Vector3.down * 0.45f;

        return Physics.SphereCast(origin, _interactRadius, transform.forward, out hit, _interactRange);
    }

    private StationSlot FindClosestSlot()
    {
        if (_collidersList == null || _collidersList.Count == 0) return null;

        StationSlot closestSlot = null;
        float bestDist = float.MaxValue;

        foreach (var trigger in _collidersList)
        {
            if (trigger == null) continue;
            if (trigger.TryGetComponent<StationSlot>(out var slot))
            {
                float dist = Vector3.Distance(transform.position, trigger.transform.position);
                if (dist < bestDist)
                {
                    closestSlot = slot;
                    bestDist = dist;
                }
            }
        }

        return closestSlot;
    }

    private void TryInteractWithStation()
    {
        StationBase closestStation = null;
        float bestDist = float.MaxValue;

        foreach (var trigger in _collidersList)
        {
            if (trigger == null) continue;
            if (trigger.TryGetComponent<StationBase>(out var station))
            {
                float dist = Vector3.Distance(transform.position, trigger.transform.position);
                if (dist < bestDist)
                {
                    closestStation = station;
                    bestDist = dist;
                }
            }
        }

        if (closestStation != null && closestStation.CanInteract(NetworkObject)) RequestInteractRpc(closestStation.NetworkObject);
    }

    [Rpc(SendTo.Server)]
    private void RequestInteractRpc(NetworkObjectReference targetRef)
    {
        if (targetRef.TryGet(out NetworkObject targetNetObj) && targetNetObj.TryGetComponent<IInteractable>(out var interactable))
        {
            if (interactable.CanInteract(NetworkObject))
            {
                interactable.Interact(NetworkObject);
            }
        }
    }

    [Rpc(SendTo.Server)]
    private void RequestDropItemRpc()
    {
        if (HeldItem == null) return;
        HeldItem.DropServer();
        SetHeldItemServer(null);
    }

    [Rpc(SendTo.Server)]
    private void RequestPlaceInSlotRpc(NetworkObjectReference stationRef, int slotIndex)
    {
        if (stationRef.TryGet(out NetworkObject obj) && obj.TryGetComponent<StationBase>(out var station))
            station.PlaceItemInSlot(this, slotIndex);
    }

    [Rpc(SendTo.Server)]
    private void RequestTakeFromSlotRpc(NetworkObjectReference stationRef, int slotIndex)
    {
        if (stationRef.TryGet(out NetworkObject obj) && obj.TryGetComponent<StationBase>(out var station))
            station.TakeItemFromSlot(this, slotIndex);
    }

    public void SetHeldItemServer(GrabbableItem item)
    {
        if (!IsServer) return;

        _heldItem.Value = item != null ? item.NetworkObject : null;
    }
}