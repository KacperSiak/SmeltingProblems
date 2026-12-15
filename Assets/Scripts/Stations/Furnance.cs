using Unity.Netcode;
using UnityEngine;

public class Furnance : StationBase
{
    public override bool CanInteract(NetworkObject interactor)
    {
        if (!base.CanInteract(interactor)) return false;

        if (interactor.TryGetComponent<PlayerMovement>(out var player)
            && player.HeldItem != null && CanAcceptStage(player.HeldItem.Stage)
            && FindFreeSlot() > -1)
            return true;

        return false;
    }

    protected override void OnInteractServer(NetworkObject interactor)
    {
        GrabbableItem item;
        int index = FindFreeSlot();

        if (interactor.TryGetComponent<PlayerMovement>(out var player)
            && player.HeldItem != null && CanAcceptStage(player.HeldItem.Stage)
            && FindFreeSlot() > -1)
        {
            item = player.HeldItem;

            _slots[index] = item.NetworkObject;
            item.PlaceInStationServer(this, index);
            player.SetHeldItemServer(null);
        }



    }
}
