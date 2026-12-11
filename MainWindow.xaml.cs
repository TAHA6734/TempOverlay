using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using TempOverlay.Services;
// WinForms'tan sadece Screen'i alıyoruz; tüm isim alanını açarsak WPF ile isim çakışır.
using Screen = System.Windows.Forms.Screen;

namespace TempOverlay;

public partial class MainWindow : Window
{
    // Kenarlardan bırakılacak boşluk (WPF birimiyle; DPI'a göre piksele çevrilir).
    private const double EdgeMargin = 20;

    private readonly SensorService _sensors = new();

    // DispatcherTimer, Tick olayını arayüz (UI) iş parçacığında çalıştırır; yazıları doğrudan değiştirebiliriz.
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public MainWindow()
    {
        InitializeComponent();

        _timer.Tick += (_, _) => UpdateTemperatures();
        _timer.Start();

        // İlk değeri 2 saniye beklemeden hemen göster.
        UpdateTemperatures();
    }

    // Sensörleri okuyup iki satırı günceller.
    private void UpdateTemperatures()
    {
        (float? cpu, float? gpu) = _sensors.Read();
        ShowTemperature(CpuText, "CPU", cpu);
        ShowTemperature(GpuText, "GPU", gpu);
    }

    // Tek bir satırın yazısını ve rengini ayarlar.
    private static void ShowTemperature(TextBlock text, string label, float? value)
    {
        // Değer yoksa "--", varsa küsuratsız sayı (":0" yuvarlar).
        text.Text = value is null ? $"{label}: --°C" : $"{label}: {value:0}°C";
        text.Foreground = ColorFor(value);
    }

    // 70 altı beyaz, 70–84 turuncu, 85 ve üstü kırmızı.
    private static Brush ColorFor(float? value)
    {
        if (value >= 85) return Brushes.Red;
        if (value >= 70) return Brushes.Orange;
        return Brushes.White; // null (okunamadı) da buraya düşer
    }

    // Pencere boyutu her değiştiğinde (ilk açılış, yazı uzaması, DPI değişimi) sağ üst köşeye yeniden yerleş.
    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        PlaceTopRight();
    }

    private void PlaceTopRight()
    {
        // Ana (Primary) olmayan ilk ekran = ikinci monitör. Yoksa ana ekrana düş.
        Screen screen = Screen.AllScreens.FirstOrDefault(s => !s.Primary) ?? Screen.PrimaryScreen!;

        // WorkingArea: görev çubuğu hariç alan, gerçek ekran pikseli cinsinden.
        System.Drawing.Rectangle area = screen.WorkingArea;

        // WPF ölçüleri "DPI'dan bağımsız birim"dir; %125 ölçekte 100 birim = 125 piksel.
        // Pencere başka DPI'lı monitöre geçince WPF boyutu değiştirir, SizeChanged yine tetiklenir ve konum düzelir.
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        int width = (int)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
        int margin = (int)Math.Round(EdgeMargin * dpi.DpiScaleX);

        int x = area.Right - width - margin; // sağa yaslı: sağ kenardan genişlik + boşluk kadar içeride
        int y = area.Top + margin;

        // Konumu doğrudan piksel cinsinden veriyoruz; farklı ölçekli iki monitörde Left/Top'tan daha güvenilir.
        IntPtr handle = new WindowInteropHelper(this).Handle;
        SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    // Sağ tık → "Her zaman üstte": tik durumuna göre Topmost'u aç/kapa.
    private void TopmostMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Topmost = ((MenuItem)sender).IsChecked;
    }

    // Sağ tık → "Çıkış"
    private void ExitMenuItem_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // Pencere kapanınca zamanlayıcıyı durdur ve sensör servisini (Computer nesnesini) kapat.
    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        _sensors.Dispose();
        base.OnClosed(e);
    }

    // Windows API: pencereyi piksel koordinatıyla taşır.
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    private const uint SWP_NOSIZE = 0x0001;     // boyutu değiştirme
    private const uint SWP_NOZORDER = 0x0004;   // üstte/altta sırasını değiştirme (Topmost bozulmasın)
    private const uint SWP_NOACTIVATE = 0x0010; // pencereyi odaklama
}
