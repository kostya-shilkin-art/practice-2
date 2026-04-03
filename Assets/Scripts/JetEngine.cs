using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class JetEngine : MonoBehaviour
{
    [SerializeField] private Transform _nozzle;
    [SerializeField] private InputActionAsset _actionAsset;
    [SerializeField] private Transform centreMass;

    [Header("Тяга")]
    [SerializeField] public float _thrustDrySL = 79000f;  
    [SerializeField] public float _thrustABSL = 129000f;  
    [SerializeField] public float _throttleRate = 0.5f;   
    [SerializeField] public float _throttleStep = 0.1f;   

    private Rigidbody _rigidbody;

    public float _throttle01; 
    public bool _afterBurner;

    private float _speedMS;
    public float _lastAppliedThrust;

    private InputAction _throttleUpHold;
    private InputAction _throttleDownHold;
    private InputAction _throttleStepUp;
    private InputAction _throttleStepDown;
    private InputAction _toggleAB;

    private float _startPosition;
    private bool IsGround;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (centreMass != null)
        {
            _rigidbody.centerOfMass = centreMass.localPosition;
        }

        _throttle01 = 0.0f;
        _afterBurner = false;

        InitializeActions();
    }

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Ground"))
        {
            _startPosition = transform.position.y;
            IsGround = true;
        }
    }

    private void InitializeActions()
    {
        if (_actionAsset == null)
        {
            Debug.LogError("JetEngine: Не назначен Action Asset!");
            return;
        }

        var map = _actionAsset.FindActionMap("JetEngine");
        _throttleUpHold = map.FindAction("ThrottleUp");
        _throttleDownHold = map.FindAction("ThrottleDown");
        _throttleStepUp = map.FindAction("ThrottleStepUp");
        _throttleStepDown = map.FindAction("ThrottleStepDown");
        _toggleAB = map.FindAction("ToggleAB");

        _throttleStepUp.performed += _ => AdjustThrottle(_throttleStep);
        _throttleStepDown.performed += _ => AdjustThrottle(-_throttleStep);

        _toggleAB.performed += _ => { _afterBurner = !_afterBurner; };
    }

    private void AdjustThrottle(float delta)
    {
        _throttle01 = Mathf.Clamp01(_throttle01 + delta);
    }

    private void OnEnable()
    {
        if (_throttleUpHold != null)
        {
            _throttleUpHold.Enable();
            _throttleDownHold.Enable();
            _throttleStepDown.Enable();
            _throttleStepUp.Enable();
            _toggleAB.Enable();
        }
    }

    private void OnDisable()
    {
        if (_throttleUpHold != null)
        {
            _throttleUpHold.Disable();
            _throttleDownHold.Disable();
            _throttleStepDown.Disable();
            _throttleStepUp.Disable();
            _toggleAB.Disable();
        }
    }

    private void FixedUpdate()
    {
        if (_rigidbody == null) return;

        _speedMS = _rigidbody.linearVelocity.magnitude;
        float dt = Time.fixedDeltaTime;

        if (transform.position.y - 0.5f > _startPosition && IsGround && _nozzle != null)
        {
            _nozzle.localEulerAngles = Vector3.zero;
        }

        if (_throttleUpHold != null && _throttleUpHold.IsPressed())
            _throttle01 = Mathf.Clamp01(_throttle01 + _throttleRate * dt);

        if (_throttleDownHold != null && _throttleDownHold.IsPressed())
            _throttle01 = Mathf.Clamp01(_throttle01 - _throttleRate * dt);

        float currentMaxThrust = _afterBurner ? _thrustABSL : _thrustDrySL;
        float finalThrust = _throttle01 * currentMaxThrust;

        _lastAppliedThrust = finalThrust;

        if (_nozzle != null && finalThrust > 0)
        {
            Vector3 forceVector = _nozzle.forward * finalThrust;

            _rigidbody.AddForceAtPosition(forceVector, _nozzle.position, ForceMode.Impulse);
        }
    }
}