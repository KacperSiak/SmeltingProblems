using Unity.Netcode;
using UnityEngine;

public class Furnance : StationBase
{
    public override bool CanInteract(NetworkObject interactor)
    {
        return base.CanInteract(interactor);
    }

    protected override void OnInteractServer(NetworkObject interactor)
    {
        Debug.Log("[Furnance] Odpalam akcję / wytop pieca pod E!");
    }
}
