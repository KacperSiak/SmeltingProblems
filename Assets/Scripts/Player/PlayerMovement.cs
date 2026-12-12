using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float _speed = 6f;
    [SerializeField] private Transform _handPoint;
    [SerializeField] private float _turnSpeed = 12f;
    [SerializeField] private float _interactRange = 2f;

    private NetworkVariable<NetworkObjectReference> _heldItem = new NetworkVariable<NetworkObjectReference>();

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

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryInteract();
        }

    }

    private void TryInteract()
    {
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, _interactRange))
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

    public void SetHeldItemServer(GrabbableItem item)
    {
        if (!IsServer) return;

        _heldItem.Value = item != null ? item.NetworkObject : null;
    }
}