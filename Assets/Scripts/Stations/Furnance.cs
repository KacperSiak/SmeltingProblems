using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class Furnance : StationBase
{
    private NetworkVariable<float> _heat = new NetworkVariable<float>(0f);
    [SerializeField] private float _maxHeat = 100f;
    [SerializeField] private float _coolDownAmount = 5f;

    [Range(0.05f, 1f)]
    [SerializeField] private float _coolDownFrequency = 1f;
    [SerializeField] private Image _heatBar;

    private float _time = 0f;

    public float CurrentHeat => _heat.Value;

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        _heat.OnValueChanged += ChangeFurnanceVisuals;
        ChangeFurnanceVisuals(0, _heat.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        _heat.OnValueChanged -= ChangeFurnanceVisuals;
    }

    private void Update()
    {
        if (!IsServer) return;
        if (_heat.Value <= 0)
        {
            _time = 0f;
            return;
        }

        _time += Time.deltaTime;

        if (_time >= _coolDownFrequency)
        {
            _time -= _coolDownFrequency;
            _heat.Value = Mathf.Max(0f, _heat.Value - _coolDownAmount);
        }

    }


    private void ChangeFurnanceVisuals(float oldVal, float newVal)
    {
        if (_heatBar == null || _maxHeat <= 0f) return;

        newVal = Mathf.Clamp(newVal, 0, _maxHeat);

        _heatBar.fillAmount = newVal / _maxHeat;
    }

    public void AddHeat(float value)
    {
        if (!IsServer) return;

        _heat.Value = Mathf.Clamp(_heat.Value + value, 0, _maxHeat);
    }

    public override bool CanInteract(NetworkObject interactor)
    {
        return base.CanInteract(interactor);
    }

    protected override void OnInteractServer(NetworkObject interactor)
    {
        // nothing
    }
}
