using UnityEngine;
using TMPro;

public class HUDController : MonoBehaviour
{
    [Header("Настройки")]
    [SerializeField] private GameObject _planeObject;
    [SerializeField] private TextMeshProUGUI _telemetryText;

    private Gilder[] _wings;
    private JetEngine _engine;
    private Rigidbody _rb;

    private void Start()
    {
        if (_planeObject == null)
        {
            Debug.LogError("HUDController: Не назначен объект самолета!");
            enabled = false;
            return;
        }

        _wings = _planeObject.GetComponents<Gilder>();
        _engine = _planeObject.GetComponent<JetEngine>();
        _rb = _planeObject.GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if (_wings == null || _wings.Length == 0 || _telemetryText == null) return;

        float totalLift = 0f;
        float totalDrag = 0f;
        float avgAlpha = 0f;
        float avgCl = 0f;
        float avgCd = 0f;

        foreach (var wing in _wings)
        {
            totalLift += wing.LiftN;
            totalDrag += wing.DragN;

            avgAlpha += wing.AlphaDeg;
            avgCl += wing.Cl;
            avgCd += wing.Cd;
        }

        avgAlpha /= _wings.Length;
        avgCl /= _wings.Length;
        avgCd /= _wings.Length;

        float speedKmH = _wings[0].SpeedKmH;
        float altitude = _wings[0].Altitude;
        float vertSpeed = _wings[0].VerticalSpeed;

        string text =
            $"<b><size=130%><color=#00FFFF>FLIGHT HUD</color></size></b>\n" +
            $"<color=#555555>-----------------------------</color>\n\n" +

            $"<b><color=#00FF90>СКОРОСТЬ</color></b>   {speedKmH:000} km/h\n" +
            $"<b><color=#00FF90>ВЫСОТА</color></b>     {altitude:0000} m\n" +
            $"<b><color=#00FF90>V/S</color></b>        {vertSpeed:+0.0;-0.0} m/s\n\n" +

            $"<color=#555555>----- АЭРОДИНАМИКА -----</color>\n" +
            $"Pitch: {_planeObject.transform.rotation.eulerAngles.x:0.0}°\n" +
            $"AoA:   {avgAlpha:0.0}°\n" +
            $"Cl:    {avgCl:0.00}\n" +
            $"Cd:    {avgCd:0.000}\n" +
            $"Lift:  {totalLift:0} N\n" +
            $"Drag:  {totalDrag:0} N\n\n";

        if (_engine != null)
        {
            string abColor = _engine._afterBurner ? "#FF3030" : "#777777";
            string abText = _engine._afterBurner ? "AFTERBURNER" : "OFF";

            text +=
                $"<color=#555555>----- ENGINE -----</color>\n" +
                $"Throttle: {_engine._throttle01 * 100:0}%\n" +
                $"AB: <color={abColor}>{abText}</color>\n" +
                $"Thrust: {_engine._lastAppliedThrust:0} N";
        }

        _telemetryText.text = text;
    }
}