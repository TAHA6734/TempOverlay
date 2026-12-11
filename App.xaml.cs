using System.Windows;

namespace TempOverlay;

// Uygulamanın giriş noktası.
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Pencereyi oluştur; harici monitör varsa orada göster, yoksa gizli bekle.
        // Gizliyken de uygulama çalışır: monitör takılınca pencere kendiliğinden görünür.
        var window = new MainWindow();
        window.ShowOnExternalScreen();
    }
}
