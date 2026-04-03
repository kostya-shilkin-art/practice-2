using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class Gilder : MonoBehaviour
{
    [SerializeField] private Transform _wingCP;

    [Header("Плотность воздуха")]
    [SerializeField] private float _airDensity = 1.225f;

    [Header("Аэродинамические характеристики")]
    [SerializeField] private float _wingArea = 1.5f;
    [SerializeField] private float _wingAspect = 8.0f;
    [SerializeField] private float _wingCDD = 0.02f;
    [SerializeField] private float _wingClaplha = 5.5f;

    public JetEngine Engine { get; private set; }
    private Rigidbody _rigidbody;

    private float _speadMS;
    private float _alphaRad;
    private float _cl, _cd, _qDyn, _lMag, _dMag;

    public float SpeedMS => _speadMS;
    public float SpeedKmH => _speadMS * 3.6f;
    public float Altitude => transform.position.y;
    public float VerticalSpeed => _rigidbody.linearVelocity.y;
    public float AlphaDeg => _alphaRad * Mathf.Rad2Deg;
    public float Cl => _cl;
    public float Cd => _cd;
    public float LiftN => _lMag;
    public float DragN => _dMag;
    public float DynPressure => _qDyn;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (Engine == null)
        {
            Engine = GetComponent<JetEngine>();
        }
    }

    private void FixedUpdate()
    {
        if (_rigidbody == null) return;

        Vector3 worldVelocity = _rigidbody.GetPointVelocity(_wingCP.position);
        float speed = worldVelocity.magnitude;

        _speadMS = speed;

        if (speed < 0.1f)
        {
            _cl = 0; _cd = 0; _lMag = 0; _dMag = 0; _alphaRad = 0;
            return;
        }

        Vector3 localVelocity = _wingCP.InverseTransformDirection(worldVelocity);

        float angleOfAttack = Mathf.Atan2(-localVelocity.y, localVelocity.z);
        _alphaRad = angleOfAttack;



        float angleOfAttackDeg = _alphaRad * Mathf.Rad2Deg;
        float absAngle = Mathf.Abs(angleOfAttackDeg);
        float criticalAngle = 20.0f; 

        float idealCl = _wingClaplha * _alphaRad;

        if (absAngle < criticalAngle)
        {
            _cl = idealCl;
        }
        else
        {
            float stallRange = 25.0f;
            float stallProgress = (absAngle - criticalAngle) / stallRange;
            stallProgress = Mathf.Clamp01(stallProgress);

            _cl = Mathf.Lerp(idealCl, 0.0f, stallProgress);
        }

        _cl = Mathf.Clamp(_cl, -1.5f, 1.5f);


        float inducedDrag = (_cl * _cl) / (Mathf.PI * _wingAspect * 0.85f);

        float stallDrag = Mathf.Abs(Mathf.Sin(_alphaRad)) * 2.0f;

        _cd = _wingCDD + inducedDrag + stallDrag;

        _cd = Mathf.Clamp(_cd, 0.01f, 2.5f);


        _qDyn = 0.5f * _airDensity * speed * speed; 
        _lMag = _qDyn * _wingArea * _cl;            
        _dMag = _qDyn * _wingArea * _cd;            

        Vector3 liftDir = Vector3.Cross(worldVelocity, _wingCP.right).normalized;
        Vector3 dragDir = -worldVelocity.normalized;

        Vector3 liftForce = liftDir * _lMag;
        Vector3 dragForce = dragDir * _dMag;
        Vector3 totalForce = liftForce + dragForce;

        if (!float.IsNaN(totalForce.x) && !float.IsInfinity(totalForce.x))
        {
            _rigidbody.AddForceAtPosition(totalForce, _wingCP.position, ForceMode.Force);
        }
        else
        {
            Debug.LogError("NaN detected in aerodynamic forces!");
            _rigidbody.linearVelocity = Vector3.zero; 
        }


        if (_speadMS > 10f)
        {
            float stabilityForce = _alphaRad * _speadMS * 2000f;

            stabilityForce = Mathf.Clamp(stabilityForce, -30000f, 30000f);

            _rigidbody.AddRelativeTorque(Vector3.right * stabilityForce);
        }

        bool isIdling = (Engine != null && Engine._throttle01 < 0.05f);
        float targetDamping = isIdling ? 0.2f : 0.0f; 

        _rigidbody.linearDamping = Mathf.Lerp(_rigidbody.linearDamping, targetDamping, Time.fixedDeltaTime);
    }
}