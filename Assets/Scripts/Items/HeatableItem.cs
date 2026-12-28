using Unity.Netcode;
using UnityEngine;

public class HeatableItem : GrabbableItem
{
    [SerializeField] private float _maxHeat = 100f;
    [SerializeField] private float _coolDownAmount = 3f;
    [Range(0.05f, 1f)]
    [SerializeField] private float _coolDownFrequency = 1f;
    [SerializeField] private Renderer _renderer;
    [SerializeField] private Color _coldColor = Color.gray;
    [SerializeField] private Color _hotColor = Color.red;

    private float _coolTime;

    NetworkVariable<float> _itemHeat = new NetworkVariable<float>(0f);
    public float ItemHeat => _itemHeat.Value;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        _itemHeat.OnValueChanged += OnHeatChanged;

        OnHeatChanged(0f, _itemHeat.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        _itemHeat.OnValueChanged -= OnHeatChanged;
    }

    private void Update()
    {
        if (!IsServer) return;

        if (_itemHeat.Value <= 0f || IsInHotFurnance())
        {
            _coolTime = 0f;
            return;
        }

        _coolTime += Time.deltaTime;

        if (_coolTime >= _coolDownFrequency)
        {
            _coolTime -= _coolDownFrequency;
            _itemHeat.Value = Mathf.Max(0f, _itemHeat.Value - _coolDownAmount);
        }
    }

    private void OnHeatChanged(float oldVal, float newVal)
    {
        if (_renderer == null || _maxHeat <= 0f) return;

        _renderer.material.color = Color.Lerp(_coldColor, _hotColor, newVal / _maxHeat);
    }

    private bool IsInHotFurnance()
    {
        if (_currentHolder.Value.TryGet(out NetworkObject holder))
        {
            if (holder.TryGetComponent<Furnance>(out var furnance) && furnance.CurrentHeat > 0f) return true;
        }

        return false;
    }
}
