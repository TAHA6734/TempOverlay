using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using TempOverlay.Services;
// WinForms'tan sadece Screen'i alıyoruz; tüm isim alanını açarsak WPF ile isim çakışır.
using Screen = System.Windows.Forms.Screen;

namespace TempOverlay;

public partial class MainWindow : Window
{
    // Kenarlardan bırakılacak boşluk (WPF birimiyle; DPI'a göre piksele çevrilir).
    private const double EdgeMargin = 20;

    // Üstten boşluk daha büyük: sağ üstteki FPS/GPU/CPU göstergesiyle üst üste binmesin, onun altında dursun.
    private const double TopMargin = 50;

    // Sıcaklık renkleri: soğuk mavi, ideal yeşil, ılık turuncu, sıcak kırmızı, okunamadı gri.
    private static readonly Brush ColdBrush = new SolidColorBrush(Color.FromRgb(0x4F, 0xC3, 0xF7));
    private static readonly Brush IdealBrush = new SolidColorBrush(Color.FromRgb(0x66, 0xDD, 0x6E));
    private static readonly Brush WarmBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xA7, 0x26));
    private static readonly Brush HotBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0x53, 0x50));
    private static readonly Brush UnknownBrush = Brushes.Gray;

    private readonly SensorService _sensors = new();

    // DispatcherTimer, Tick olayını arayüz (UI) iş parçacığında çalıştırır; yazıları doğrudan değiştirebiliriz.
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public MainWindow()
    {
        InitializeComponent();

        _timer.Tick += (_, _) => UpdateTemperatures();
        _timer.Start();

        // Monitör takılıp çıkarılınca veya ekran ayarı değişince göster/gizle kararını yeniden ver.
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        // İlk değeri 2 saniye beklemeden hemen göster.
        UpdateTemperatures();
    }

    // Harici monitör varsa pencereyi orada göster, yoksa gizle. App.xaml.cs açılışta bunu çağırır.
    public void ShowOnExternalScreen()
    {
        Screen? screen = ScreenFinder.FindExternalScreen();
        if (screen is null)
        {
            Hide();
            return;
        }

        // Show() ilk kez çağrıldığında pencere boyutlanır, SizeChanged tetiklenir ve konum oradan ayarlanır.
        if (!IsVisible)
        {
            Show();
        }
        PlaceTopRight(screen);
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        // Bu olay arayüz dışındaki bir iş parçacığından gelebilir; pencereye dokunmadan önce UI'a geç.
        Dispatcher.InvokeAsync(ShowOnExternalScreen);
    }

    // Sensörleri okuyup iki değeri günceller.
    private void UpdateTemperatures()
    {
        (float? cpu, float? gpu) = _sensors.Read();
        // Eşikler MSI GL66 Pulse'a göre: Intel H serisi CPU 100°C'de, RTX 30 laptop GPU ~87°C'de yavaşlar.
        // CPU: 50 altı mavi, 50–79 yeşil, 80–94 turuncu, 95+ kırmızı.
        ShowTemperature(CpuValue, cpu, idealFrom: 50, warmFrom: 80, hotFrom: 95);
        // GPU: 45 altı mavi, 45–74 yeşil, 75–84 turuncu, 85+ kırmızı.
        ShowTemperature(GpuValue, gpu, idealFrom: 45, warmFrom: 75, hotFrom: 85);
    }

    // Tek bir değerin yazısını ve rengini ayarlar.
    private static void ShowTemperature(Run run, float? value, int idealFrom, int warmFrom, int hotFrom)
    {
        // Değer yoksa "--", varsa küsuratsız sayı (":0" yuvarlar).
        run.Text = value is null ? "--°C" : $"{value:0}°C";
        run.Foreground = ColorFor(value, idealFrom, warmFrom, hotFrom);
    }

    // Değeri eşiklerle karşılaştırıp rengi seçer: soğuk mavi, ideal yeşil, ılık turuncu, sıcak kırmızı.
    private static Brush ColorFor(float? value, int idealFrom, int warmFrom, int hotFrom)
    {
        if (value is null) return UnknownBrush;
        if (value >= hotFrom) return HotBrush;
        if (value >= warmFrom) return WarmBrush;
        if (value >= idealFrom) return IdealBrush;
        return ColdBrush;
    }

    // Pencere boyutu her değiştiğinde (ilk açılış, yazı uzaması, DPI değişimi) sağ üst köşeye yeniden yerleş.
    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Screen? screen = ScreenFinder.FindExternalScreen();
        if (screen is not null)
        {
            PlaceTopRight(screen);
        }
    }

    private void PlaceTopRight(Screen screen)
    {
        // WorkingArea: görev çubuğu hariç alan, gerçek ekran pikseli cinsinden.
        System.Drawing.Rectangle area = screen.WorkingArea;

        // WPF ölçüleri "DPI'dan bağımsız birim"dir; %125 ölçekte 100 birim = 125 piksel.
        // Pencere başka DPI'lı monitöre geçince WPF boyutu değiştirir, SizeChanged yine tetiklenir ve konum düzelir.
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        int width = (int)Math.Ceiling(ActualWidth * dpi.DpiScaleX);
        int margin = (int)Math.Round(EdgeMargin * dpi.DpiScaleX);

        int x = area.Right - width - margin; // sağa yaslı: sağ kenardan genişlik + boşluk kadar içeride
        int y = area.Top + (int)Math.Round(TopMargin * dpi.DpiScaleY);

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

    // Pencere kapanınca zamanlayıcıyı durdur, olay aboneliğini bırak ve sensör servisini (Computer nesnesini) kapat.
    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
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
