using System;
using System.Collections.Generic;
using System.Linq;
using LibreHardwareMonitor.Hardware;

namespace TempOverlay.Services;

// Donanım sensörlerini okuyan sınıf. IDisposable: işimiz bitince Dispose() ile kapatılmalı.
public sealed class SensorService : IDisposable
{
    // LibreHardwareMonitor'da "Computer", bilgisayardaki donanımların tamamını temsil eder.
    private readonly Computer _computer;

    public SensorService()
    {
        // Sadece CPU ve GPU'yu açıyoruz; diskleri, RAM'i vs. taramaya gerek yok (daha hızlı).
        _computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
        };

        // Sürücüyü yükler ve donanımları bulur. Yönetici izni burada önemli.
        _computer.Open();
    }

    // Sensörleri tazeler ve (CPU, GPU) sıcaklığını döner. Okunamayan değer null olur.
    public (float? Cpu, float? Gpu) Read()
    {
        var cpuSensors = new List<ISensor>();
        var gpuSensors = new List<ISensor>();

        foreach (IHardware hardware in _computer.Hardware)
        {
            // Update() çağrılmazsa sensör değerleri eski kalır.
            hardware.Update();
            foreach (IHardware sub in hardware.SubHardware)
            {
                sub.Update();
            }

            // Bu donanımın (ve alt parçalarının) tüm sıcaklık sensörleri.
            // Value > 0: sürücü yoksa bazı sensörler boş (null) ya da 0 gelir, onları sayma.
            IEnumerable<ISensor> temperatures = hardware.Sensors
                .Concat(hardware.SubHardware.SelectMany(sub => sub.Sensors))
                .Where(sensor => sensor.SensorType == SensorType.Temperature && sensor.Value > 0);

            // Donanım CPU mu GPU mu, ona göre doğru listeye ekle.
            if (hardware.HardwareType == HardwareType.Cpu)
            {
                cpuSensors.AddRange(temperatures);
            }
            else if (hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel)
            {
                gpuSensors.AddRange(temperatures);
            }
        }

        // Intel'de "CPU Package", AMD'de "Core (Tctl/Tdie)" en anlamlı CPU sıcaklığıdır.
        float? cpu = Pick(cpuSensors, "Package", "Tctl");
        float? gpu = Pick(gpuSensors, "GPU Core");
        return (cpu, gpu);
    }

    // Adında tercih edilen kelime geçen ilk sensörü seçer; hiçbiri yoksa ilk sıcaklık sensörünü alır.
    private static float? Pick(List<ISensor> sensors, params string[] preferredNames)
    {
        foreach (string name in preferredNames)
        {
            ISensor? match = sensors.FirstOrDefault(s => s.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                return match.Value;
            }
        }

        // Liste boşsa FirstOrDefault null döner, "?." sayesinde sonuç da null olur.
        return sensors.FirstOrDefault()?.Value;
    }

    // Uygulama kapanırken sürücü bağlantısını düzgünce kapatır.
    public void Dispose()
    {
        _computer.Close();
    }
}
