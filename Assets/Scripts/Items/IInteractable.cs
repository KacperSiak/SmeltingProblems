using Unity.Netcode;

public interface IInteractable
{
    bool CanInteract(NetworkObject interactor);
    void Interact(NetworkObject interactor);
}
