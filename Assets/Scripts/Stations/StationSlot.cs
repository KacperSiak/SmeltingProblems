using UnityEngine;

public class StationSlot : MonoBehaviour
{
    public StationBase parent;
    public int slotIndex;
    private void Awake()
    {
        parent = GetComponentInParent<StationBase>();
    }
}
