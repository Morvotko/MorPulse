# Sıcaklık Gösterge

Sıcaklık Gösterge, Windows 11 x64 için saat yanında çalışan bir donanım izleyicisidir.

## Başlatma

1. Ana klasördeki `SicaklikGosterge.exe` dosyasını açıp Windows yönetici istemini onayla. .NET çalışma zamanı EXE’ye dahildir.
2. Uygulama normal ölçüm penceresiyle açılır. Küçült düğmesi pencereyi saat yanındaki tek simgeye indirir. EXE’yi tekrar açmak mevcut pencereyi geri getirir. Simge gizliyse görev çubuğundaki `^` menüsünde bulabilirsin.
3. CPU sıcaklığı ve gücü için sürücü gerekiyorsa panelden **CPU sürücüsünü kur** seçeneğini aç. EXE içindeki resmi PawnIO 2.2.0 kurulumunu tamamlayıp uygulamayı yeniden başlat. [PawnIO sürümü](https://github.com/namazso/PawnIO.Setup/releases/tag/2.2.0)

Simgeye bir kez tıklayarak pencereyi geri aç. Simgenin üzerine geldiğinde CPU ve RTX sıcaklıkları ile güç değerlerini görebilirsin. Panelde her bileşenin bir kartı vardır. İbre sıcaklığı, kart içindeki dijital alanlar güç, kullanım ve diğer ölçümleri gösterir. RAM kartı doluluk oranını bölmeli bir çubukta, kullanılan ve toplam belleği GiB cinsinden gösterir. Kartın üzerine geldiğinde tüm ölçümlerin min ve maks değerlerini görebilirsin. CPU ve RTX sıcaklıkları uyarı eşiğine 10 °C kala turuncuya, eşiğe ulaştığında kırmızıya döner. Eşikleri **Sıcaklık eşikleri** düğmesinden değiştirebilirsin. **Min/Maks sıfırla** yeni bir ölçüm dönemi başlatır. Uygulamayı kapatmak için simgeye sağ tıklayıp **Çıkış** seçeneğini kullan.

## Derleme

.NET 10 SDK ile proje klasöründe şu komutu çalıştır.

```powershell
dotnet publish -c Release -o dist
```

Sıcaklık, güç ve diğer donanım ölçümleri [LibreHardwareMonitorLib 0.9.6](https://www.nuget.org/packages/LibreHardwareMonitorLib/0.9.6) üzerinden alınır. Kütüphanenin kaynak kodu ve lisans bildirimleri [LibreHardwareMonitor v0.9.6](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6) deposundadır.

## Oyun göstergesi

**Oyun göstergesi** sekmesinde CPU, GPU ve FPS alanlarını ayrı ayrı seçebilir, boyutu, saydamlığı, yazı ve arka plan rengini ayarlayabilirsin. Değişiklikleri önizlemede kontrol edip **Uygula** ile kaydet. Tüm ölçümleri kaldırırsan gösterge gizlenir.

Sekmedeki **Göstergeyi aç** düğmesine basıp oyuna geç. Seçtiğin değerler etkin oyun penceresinin sol üstünde görünür. Oyun odağı kaybedince gösterge gizlenir. Ölçümü durdurmak için aynı sekmede **Göstergeyi kapat** düğmesine bas.

Gösterge, kenarlıksız tam ekran ve pencereli oyunlarda Windows penceresi olarak çizilir. Özel tam ekran modunda oyun, Windows pencerelerini örtebilir. FPS, EXE’ye dahil olan [PresentMon 2.4.1](https://github.com/GameTechDev/PresentMon/releases/tag/v2.4.1) ile ölçülür. [PresentMon lisansı](Resources/PresentMon-LICENSE.txt)
