using Unity.Netcode;
using UnityEngine;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private float _speed = 6f;
    [SerializeField] private float _turnSpeed = 12f;

    public override void OnNetworkSpawn()
    {
        Debug.Log($"[{name}] Owner: {OwnerClientId}, Ja: {NetworkManager.LocalClientId}, IsOwner: {IsOwner}");
    }

    private void Update()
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
    }
}