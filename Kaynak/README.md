# MorPulse — Teknik Bilgiler ve Derleme

MorPulse, Windows 11 x64 için .NET 10 ve Windows Forms ile geliştirilmiş bir donanım izleyicisi ve oyun içi FPS göstergesidir.

## Çalıştırma ve Kullanım

Son kullanıcılar için önerilen yol [GitHub Releases](https://github.com/Morvotko/MorPulse/releases/latest) üzerinden `MorPulse-Kurulum-x64.exe` kurulumunu indirip çalıştırmaktır. Kaynaktan yerel olarak derlediğinde oluşan tek dosyalı yürütülebilir `Kaynak\dist\MorPulse.exe` konumunda bulunur.

1. Uygulama yönetici ayrıcalığı (`requireAdministrator`) ister; .NET 10 çalışma zamanı tek dosya EXE içine gömülüdür.
2. Küçült düğmesi pencereyi sistem tepsisindeki (saat yanındaki) tek simgeye indirir. Uygulamayı tekrar açmak mevcut pencereyi öne getirir; simge gizliyse görev çubuğundaki `^` menüsünde görünür.
3. CPU sıcaklığı ve gücü için sürücü gerekiyorsa panelden **CPU sürücüsünü kur** seçeneğini açarak gömülü resmi [PawnIO 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0) kurulumunu tamamla ve uygulamayı yeniden başlat.

Panelde CPU ve desteklenen NVIDIA / AMD / Intel GPU’lar için ibreli sıcaklık kartları; güç, kullanım, RAM (GiB), disk ve fan ölçümleri yer alır. Kartın üzerine geldiğinde oturumun en düşük/en yüksek değerleri görünür. CPU ve GPU sıcaklıkları uyarı eşiğine 10 °C kala turuncuya, eşiğe ulaştığında kırmızıya döner. Eşikleri **Sıcaklık eşikleri** düğmesinden değiştirebilir, **Windows ile başlat** seçeneğiyle Görev Zamanlayıcı görevini tek tıkla yönetebilir, **Min/Maks sıfırla** ile yeni bir ölçüm dönemi başlatabilirsin. Uygulamayı kapatmak için tepsi simgesine sağ tıklayıp **Çıkış**’ı seç.

## Oyun Göstergesi

**Oyun göstergesi** sekmesinde CPU, GPU, FPS, **1% Low FPS** ve **Kare süresi (ms)** alanlarını ayrı ayrı seçebilir; 4 köşe konumunu, boyutu, saydamlığı, yazı ve arka plan rengini canlı önizlemede ayarlayıp **Uygula** ile kaydedebilirsin. Tüm ölçümleri kaldırırsan gösterge gizlenir.

Göstergeyi sekmedeki **Göstergeyi aç / kapat** düğmesiyle veya herhangi bir ekranda **`Ctrl+Shift+O`** global kısayoluyla açıp kapatabilirsin. Seçilen değerler etkin oyun penceresinin seçili köşesinde görünür ve oyun odağı kaybedince gizlenir. Gösterge, pencereli ve kenarlıksız tam ekran oyunlarda Windows penceresi olarak çizilir; özel tam ekran modunda oyun, Windows pencerelerini örtebilir.

## Derleme ve Kurulum Paketi

Gereksinimler:
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Windows kurulum paketi için [Inno Setup 6](https://jrsoftware.org/isinfo.php) (`ISCC.exe`)

Depo kökünden derleme ve tek dosya yayımlama:

```powershell
dotnet build Kaynak\MorPulse.csproj -c Release
dotnet publish Kaynak\MorPulse.csproj -c Release -o Kaynak\dist
```

(Alternatif olarak `Kaynak` klasörü içinde `dotnet publish -c Release -o dist` komutunu çalıştırabilirsin.)

Inno Setup 6 ile Windows x64 kurulum paketini üretmek için depo kökünden şu komutu çalıştır:

```powershell
ISCC.exe /DAppVersion=1.1.0 /DSourceExe=..\Kaynak\dist\MorPulse.exe kurulum\windows.iss
```

Komut, depo kökünde `MorPulse-Kurulum-x64.exe` dosyasını oluşturur.

## Çalışma Zamanı ve Ayar Dosyaları

Uygulama kullanıcı ayarlarını ve geçici çalışma dosyalarını `%LocalAppData%\MorPulse\` altında tutar:

| Yol | Açıklama |
| --- | --- |
| `%LocalAppData%\MorPulse\esikler.json` | CPU ve GPU sıcaklık uyarı eşikleri. |
| `%LocalAppData%\MorPulse\oyun-gostergesi.json` | Oyun göstergesi metrik seçimi, köşe, boyut, saydamlık ve renk tercihleri. |
| `%LocalAppData%\MorPulse\runtime\` | Oyun göstergesi aktifken gömülü `PresentMon.exe` için geçici çalışma dizini (kapanışta ve kaldırmada temizlenir). |

## Bağımlılıklar ve Lisans Bildirimleri

- Donanım sensör ölçümleri: [LibreHardwareMonitorLib 0.9.6](https://www.nuget.org/packages/LibreHardwareMonitorLib/0.9.6) ([kaynak kod](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6))
- Oyun içi kare ölçümü: gömülü [PresentMon 2.4.1](https://github.com/GameTechDev/PresentMon/releases/tag/v2.4.1) ([PresentMon lisansı](Resources/PresentMon-LICENSE.txt))
- CPU sensör sürücü kurulumu: gömülü [PawnIO 2.2.0](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0)

Tüm üçüncü taraf bileşenlerin lisans ve telif bilgileri için [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md) dosyasına bak.
