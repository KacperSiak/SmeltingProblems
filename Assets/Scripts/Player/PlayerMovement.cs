using Unity.Netcode;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float _speed = 6f;
    [SerializeField] private Transform _handPoint;
    public Transform HandPoint => _handPoint;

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

        if (Input.GetKeyDown(KeyCode.E))
        {
            TryInteract();
        }

    }

    private void TryInteract()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, 2f);

        foreach (Collider hit in hits)
        {
            if (hit.TryGetComponent<IInteractable>(out var interactable) && hit.TryGetComponent<NetworkObject>(out var targetNetObj))
            {
                if (interactable.CanInteract(NetworkObject))
                {
                    RequestInteractRpc(targetNetObj);
                    return;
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
}