using UnityEngine;
using UnityEngine.UI;
using System.Reflection;
using TMPro; // Для доступа к приватным полям

public class KartHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private KartController _kartController;

    [Header("Text Displays")]
    [SerializeField] private TextMeshProUGUI _speedText;
    [SerializeField] private TextMeshProUGUI _rpmText;
    [SerializeField] private TextMeshProUGUI _torqueText;
    [SerializeField] private TextMeshProUGUI _rearFxText;
    [SerializeField] private TextMeshProUGUI _frontFyText;
    [SerializeField] private TextMeshProUGUI _wheelDataText;

    [Header("Data Update Rate")]
    [SerializeField] private float _updateInterval = 0.1f; // Обновлять каждые 0.1 секунды

    private float _updateTimer;
    private KartEngine _engine;

    // Кэш для полей KartController через рефлексию
    private FieldInfo _totalRearFxField;
    private FieldInfo _totalFrontFyField;
    private FieldInfo _wheelVLatField;
    private FieldInfo _wheelVLongField;
    private FieldInfo _wheelSlipRatioField;

    private void Start()
    {
        if (_kartController == null)
            _kartController = FindObjectOfType<KartController>();

        // Находим двигатель через рефлексию
        FindEngine();

        // Инициализируем доступ к приватным полям через рефлексию
        InitializeReflection();
    }

    private void FindEngine()
    {
        if (_kartController == null) return;

        // Получаем поле _engine через рефлексию
        FieldInfo engineField = typeof(KartController).GetField("_engine",
            BindingFlags.NonPublic | BindingFlags.Instance);

        if (engineField != null)
        {
            _engine = engineField.GetValue(_kartController) as KartEngine;
        }
    }

    private void InitializeReflection()
    {
        if (_kartController == null) return;

        // Получаем доступ к приватным полям KartController
        _totalRearFxField = typeof(KartController).GetField("TotalRearFx",
            BindingFlags.Public | BindingFlags.Instance);

        _totalFrontFyField = typeof(KartController).GetField("TotalFrontFy",
            BindingFlags.Public | BindingFlags.Instance);

        _wheelVLatField = typeof(KartController).GetField("WheelVLat",
            BindingFlags.Public | BindingFlags.Instance);

        _wheelVLongField = typeof(KartController).GetField("WheelVLong",
            BindingFlags.Public | BindingFlags.Instance);

        _wheelSlipRatioField = typeof(KartController).GetField("WheelSlipRatio",
            BindingFlags.Public | BindingFlags.Instance);
    }

    private void Update()
    {
        _updateTimer += Time.deltaTime;

        if (_updateTimer >= _updateInterval)
        {
            UpdateAllDisplays();
            _updateTimer = 0f;
        }
    }

    private void UpdateAllDisplays()
    {
        UpdateSpeedDisplay();
        UpdateEngineDisplay();
        UpdateForcesDisplay();
        UpdateWheelDataDisplay();
    }

    private void UpdateSpeedDisplay()
    {
        if (_speedText == null || _kartController == null) return;

        // Получаем скорость через публичное свойство или рефлексию
        float speedMs = 0f;

        PropertyInfo speedProperty = typeof(KartController).GetProperty("CurrentSpeed");
        if (speedProperty != null)
        {
            speedMs = (float)speedProperty.GetValue(_kartController);
        }
        else
        {
            // Альтернативный способ через Rigidbody
            Rigidbody rb = _kartController.GetComponent<Rigidbody>();
            if (rb != null) speedMs = rb.linearVelocity.magnitude;
        }

        float speedKmh = speedMs * 3.6f;

        _speedText.text = $"Скорость:\n" +
                         $"{speedMs:F2} м/с\n" +
                         $"{speedKmh:F1} км/ч";
    }

    private void UpdateEngineDisplay()
    {
        // RPM
        if (_rpmText != null && _engine != null)
        {
            PropertyInfo rpmProperty = typeof(KartEngine).GetProperty("CurrentRpm");
            if (rpmProperty != null)
            {
                float rpm = (float)rpmProperty.GetValue(_engine);
                _rpmText.text = $"Обороты:\n{rpm:F0} RPM";
            }
            else
            {
                // Через приватное поле
                FieldInfo rpmField = typeof(KartEngine).GetField("CurrentRpm",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (rpmField != null)
                {
                    float rpm = (float)rpmField.GetValue(_engine);
                    _rpmText.text = $"Обороты:\n{rpm:F0} RPM";
                }
            }
        }

        // Torque
        if (_torqueText != null && _engine != null)
        {
            PropertyInfo torqueProperty = typeof(KartEngine).GetProperty("CurrentTorque");
            if (torqueProperty != null)
            {
                float torque = (float)torqueProperty.GetValue(_engine);
                _torqueText.text = $"Момент:\n{torque:F1} Н·м";
            }
            else
            {
                // Через приватное поле
                FieldInfo torqueField = typeof(KartEngine).GetField("CurrentTorque",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (torqueField != null)
                {
                    float torque = (float)torqueField.GetValue(_engine);
                    _torqueText.text = $"Момент:\n{torque:F1} Н·м";
                }
            }
        }
    }

    private void UpdateForcesDisplay()
    {
        // Суммарная продольная сила задней оси (Fx)
        if (_rearFxText != null && _kartController != null)
        {
            float rearFx = 0f;

            if (_totalRearFxField != null)
            {
                rearFx = (float)_totalRearFxField.GetValue(_kartController);
            }
            else
            {
                // Альтернативный способ
                FieldInfo privateField = typeof(KartController).GetField("TotalRearFx",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (privateField != null)
                {
                    rearFx = (float)privateField.GetValue(_kartController);
                }
            }

            string direction = rearFx > 0 ? "? Тяга" : rearFx < 0 ? "? Тормоз" : "—";
            _rearFxText.text = $"Задняя ось (Fx):\n" +
                              $"{rearFx:F0} Н\n" +
                              $"{direction}";
        }

        // Суммарная боковая сила передней оси (Fy)
        if (_frontFyText != null && _kartController != null)
        {
            float frontFy = 0f;

            if (_totalFrontFyField != null)
            {
                frontFy = (float)_totalFrontFyField.GetValue(_kartController);
            }
            else
            {
                FieldInfo privateField = typeof(KartController).GetField("TotalFrontFy",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (privateField != null)
                {
                    frontFy = (float)privateField.GetValue(_kartController);
                }
            }

            // Определяем знак бокового скольжения
            Vector4 vLat = GetWheelVLat();
            float frontVLatAvg = (vLat.x + vLat.y) / 2f;
            string slideDir = frontVLatAvg > 0.1f ? "? Вправо" :
                            frontVLatAvg < -0.1f ? "? Влево" : "Прямо";

            _frontFyText.text = $"Передняя ось (Fy):\n" +
                               $"{Mathf.Abs(frontFy):F0} Н\n" +
                               $"{slideDir}";
        }
    }

    private void UpdateWheelDataDisplay()
    {
        if (_wheelDataText == null || _kartController == null) return;

        Vector4 vLat = GetWheelVLat();
        Vector4 slipRatio = GetWheelSlipRatio();

        string wheelInfo = "Колеса (v_lat / slip):\n";

        // Передние колеса
        wheelInfo += $"FL: {vLat.x:?0.00;?0.00;—} / {slipRatio.x:+0.00;-0.00;0.00}\n";
        wheelInfo += $"FR: {vLat.y:?0.00;?0.00;—} / {slipRatio.y:+0.00;-0.00;0.00}\n";

        // Задние колеса  
        wheelInfo += $"RL: {vLat.z:?0.00;?0.00;—} / {slipRatio.z:+0.00;-0.00;0.00}\n";
        wheelInfo += $"RR: {vLat.w:?0.00;?0.00;—} / {slipRatio.w:+0.00;-0.00;0.00}";

        // Добавляем информацию о проскальзывании
        wheelInfo += $"\n\nПроскальзывание:";
        wheelInfo += $"\nFL: {GetSlipIndicator(slipRatio.x)}";
        wheelInfo += $" FR: {GetSlipIndicator(slipRatio.y)}";
        wheelInfo += $"\nRL: {GetSlipIndicator(slipRatio.z)}";
        wheelInfo += $" RR: {GetSlipIndicator(slipRatio.w)}";

        _wheelDataText.text = wheelInfo;
    }

    private Vector4 GetWheelVLat()
    {
        if (_wheelVLatField != null)
        {
            return (Vector4)_wheelVLatField.GetValue(_kartController);
        }
        else
        {
            FieldInfo privateField = typeof(KartController).GetField("WheelVLat",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (privateField != null)
            {
                return (Vector4)privateField.GetValue(_kartController);
            }
        }

        return Vector4.zero;
    }

    private Vector4 GetWheelSlipRatio()
    {
        if (_wheelSlipRatioField != null)
        {
            return (Vector4)_wheelSlipRatioField.GetValue(_kartController);
        }
        else
        {
            FieldInfo privateField = typeof(KartController).GetField("WheelSlipRatio",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (privateField != null)
            {
                return (Vector4)privateField.GetValue(_kartController);
            }
        }

        return Vector4.zero;
    }

    private string GetSlipIndicator(float slip)
    {
        float absSlip = Mathf.Abs(slip);

        if (absSlip < 0.05f) return "—";
        else if (absSlip < 0.2f) return "?";
        else if (absSlip < 0.5f) return "?";
        else return "?";
    }

    // Вспомогательный метод для получения данных о вводе
    private string GetInputData()
    {
        if (_kartController == null) return "";

        string inputInfo = "";

        // Получаем throttle через рефлексию
        FieldInfo throttleField = typeof(KartController).GetField("_throttleInput",
            BindingFlags.NonPublic | BindingFlags.Instance);
        if (throttleField != null)
        {
            float throttle = (float)throttleField.GetValue(_kartController);
            inputInfo += $"Газ: {throttle * 100f:F0}%\n";
        }

        // Получаем steer через рефлексию
        FieldInfo steerField = typeof(KartController).GetField("_steerInput",
            BindingFlags.NonPublic | BindingFlags.Instance);
        if (steerField != null)
        {
            float steer = (float)steerField.GetValue(_kartController);
            inputInfo += $"Руль: {steer * 100f:F0}%\n";
        }

        // Получаем handbrake через рефлексию
        FieldInfo handbrakeField = typeof(KartController).GetField("_isHandbrake",
            BindingFlags.NonPublic | BindingFlags.Instance);
        if (handbrakeField != null)
        {
            bool handbrake = (bool)handbrakeField.GetValue(_kartController);
            inputInfo += handbrake ? "Ручник: АКТИВЕН" : "Ручник: —";
        }

        return inputInfo;
    }

    // Метод для отображения всех данных в одной строке (компактный режим)
    public string GetCompactDisplay()
    {
        if (_kartController == null) return "Нет данных";

        float speedMs = 0f;
        Rigidbody rb = _kartController.GetComponent<Rigidbody>();
        if (rb != null) speedMs = rb.linearVelocity.magnitude;

        Vector4 vLat = GetWheelVLat();
        Vector4 slip = GetWheelSlipRatio();

        return $"V: {speedMs:F1}m/s | " +
               $"Fx: {GetRearFx():F0}N | " +
               $"Fy: {GetFrontFy():F0}N | " +
               $"Slip: {slip.z:F2}/{slip.w:F2}";
    }

    private float GetRearFx()
    {
        if (_totalRearFxField != null)
            return (float)_totalRearFxField.GetValue(_kartController);
        return 0f;
    }

    private float GetFrontFy()
    {
        if (_totalFrontFyField != null)
            return (float)_totalFrontFyField.GetValue(_kartController);
        return 0f;
    }

    // Метод для проверки доступности данных
    public bool IsDataAvailable()
    {
        return _kartController != null;
    }
}