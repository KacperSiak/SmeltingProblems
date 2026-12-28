using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class FurnanceBellows : StationBase
{
    [SerializeField] private Furnance _furnance;
    [SerializeField] private float _maxHeatPerPump = 30f;
    [SerializeField] private Slider _miniGameSlider;
    [SerializeField] private float _speed = 1f;
    [SerializeField] private float _minHitAccuracy = 0.6f;
    [SerializeField] private float _delay = 0.5f;

    private float _delayTime = 0f;

    private NetworkVariable<bool> _miniGameOn = new NetworkVariable<bool>(false);
    private NetworkVariable<float> _value = new NetworkVariable<float>(0f);

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        _miniGameOn.OnValueChanged += OnMiniGameStateChanged;
        _value.OnValueChanged += OnSliderValueChanged;

        OnMiniGameStateChanged(false, _miniGameOn.Value);
        OnSliderValueChanged(0f, _value.Value);
    }

    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();

        _miniGameOn.OnValueChanged -= OnMiniGameStateChanged;
        _value.OnValueChanged -= OnSliderValueChanged;

    }

    private void Update()
    {
        if (!IsServer) return;
        if (!_miniGameOn.Value) return;

        _delayTime += Time.deltaTime;

        if (_delayTime < _delay) return;

        _value.Value += Time.deltaTime * _speed;

        if (_value.Value >= 1f)
        {
            _miniGameOn.Value = false;
            _value.Value = 0f;
        }
    }

    public override bool CanInteract(NetworkObject interactor)
    {
        return base.CanInteract(interactor);
    }

    protected override void OnInteractServer(NetworkObject interactor)
    {
        if (!_miniGameOn.Value)
        {
            _value.Value = 0;
            _delayTime = 0;
            _miniGameOn.Value = true;
        }
        else
        {
            if (_delayTime < _delay) return;
            float dist = MathF.Abs(_value.Value - 0.5f);
            float accuracy = 1f - (dist * 2);

            AddHeat(Mathf.Clamp01(accuracy) * _maxHeatPerPump);

            if (accuracy >= _minHitAccuracy)
            {
                _value.Value = 0;
            }
            else
            {
                _miniGameOn.Value = false;
                _value.Value = 0;
            }
        }
    }

    private void OnMiniGameStateChanged(bool oldVal, bool newVal)
    {
        if (_miniGameSlider != null)
            _miniGameSlider.gameObject.SetActive(newVal);
    }

    private void OnSliderValueChanged(float oldVal, float newVal)
    {
        if (_miniGameSlider != null)
            _miniGameSlider.value = newVal;
    }

    private void AddHeat(float heat)
    {
        if (_furnance != null)
            _furnance.AddHeat(heat);
    }
}
