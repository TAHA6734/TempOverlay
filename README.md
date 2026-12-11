# TempOverlay

CPU ve GPU sıcaklığını harici (ikinci) monitörün sağ üst köşesinde küçük, yarı saydam bir şeritte gösteren hafif bir Windows uygulaması. Değerler 2 saniyede bir güncellenir.

## Ekran görüntüsü

<!-- Buraya ekran görüntüsü eklenecek, ör: ![TempOverlay](docs/screenshot.png) -->
_Yakında eklenecek._

## Özellikler

- Tek satır: `CPU 55°C | GPU 48°C`; okunamazsa `--°C` (gri)
- Renkler (eşikler MSI GL66 Pulse'a göre, `MainWindow.xaml.cs` içinden değiştirilebilir):

  | | Mavi (soğuk) | Yeşil (ideal) | Turuncu (dikkat) | Kırmızı (sıcak) |
  |---|---|---|---|---|
  | CPU | 50°C altı | 50–79°C | 80–94°C | 95°C+ |
  | GPU | 45°C altı | 45–74°C | 75–84°C | 85°C+ |
- Sadece harici monitörde görünür (laptop ekranında değil). Harici monitör yoksa gizli bekler, takılınca kendiliğinden çıkar.
- Görev çubuğunda görünmez; sağ tık menüsünde **Her zaman üstte** (aç/kapa) ve **Çıkış**

## Gereksinimler

- Windows 10/11 (64 bit)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (sadece çalıştırmak için .NET 8 Desktop Runtime yeterli)
- **Yönetici izni**: uygulama açılırken UAC penceresi çıkar, "Evet" deyin. CPU sıcaklığı yönetici izni olmadan okunamaz.
- **PawnIO sürücüsü**: LibreHardwareMonitorLib 0.9.5 ve sonrası eski WinRing0 sürücüsü yerine PawnIO kullanır. Kütüphane bu sürücüyü kendisi kurmaz; kurulu değilse CPU satırı `--°C` kalır (GPU genelde yine okunur).

### PawnIO kurulumu (bir kere)

PowerShell'de:

```powershell
winget install namazso.PawnIO
```

veya [PawnIO.Setup sürümler sayfasından](https://github.com/namazso/PawnIO.Setup/releases) `PawnIO_setup.exe` dosyasını indirip çalıştırın. Kurulumdan sonra bilgisayarı yeniden başlatmanız gerekebilir.

## Nasıl çalıştırılır

Komutlar yönetici izni istediği için **PowerShell'i "Yönetici olarak çalıştır"** ile açın, sonra:

```powershell
git clone https://github.com/TAHA6734/TempOverlay.git
cd TempOverlay
dotnet run
```

### Release build alma

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o publish
```

Çıktı `publish\TempOverlay.exe` olur. Çift tıklayınca UAC sorar ve açılır.

## Windows açılışında otomatik başlatma

Uygulama yönetici izni istediği için "Başlangıç" klasörüne kısayol koymak her açılışta UAC sorar. Bunun yerine Görev Zamanlayıcı kullanın:

1. Başlat menüsünde **Görev Zamanlayıcı**'yı (Task Scheduler) açın.
2. Sağdan **Görev Oluştur...** (Create Task, "Temel Görev" değil) seçin.
3. **Genel** sekmesi: ad `TempOverlay`, **En yüksek ayrıcalıklarla çalıştır** kutusunu işaretleyin, "Yalnızca kullanıcı oturum açtığında çalıştır" seçili kalsın (pencere görünsün diye).
4. **Tetikleyiciler** → Yeni → **Oturum açıldığında**.
5. **Eylemler** → Yeni → **Program başlat** → `publish\TempOverlay.exe` dosyasının tam yolunu seçin.
6. **Koşullar** sekmesinde "Yalnızca bilgisayar AC gücündeyse başlat" işaretini kaldırın (dizüstüyse).
7. **Tamam** deyin. Bir sonraki oturum açışta UAC sormadan başlar.

## Kullanılan teknolojiler

- C# / .NET 8 / WPF
- [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (sensör okuma)
- [PawnIO](https://github.com/namazso/PawnIO) (çekirdek sürücüsü)
- `System.Windows.Forms.Screen` (monitörleri bulmak için)

## Lisans

[MIT](LICENSE)
