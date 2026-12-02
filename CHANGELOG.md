# Değişiklik Günlüğü

Bu projedeki tüm önemli değişiklikler bu dosyada belgelenir.

Biçim [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) standardına dayanır ve bu proje [Semantic Versioning](https://semver.org/lang/tr/) ilkelerini izler.

## [Unreleased]

## [1.1.0] - 2026-12-02

### Değiştirilenler
- Uygulama adı *Sıcaklık Gösterge* yerine **MorPulse** olarak yenilendi (`MorPulse.exe`, `MorPulse-Kurulum-x64.exe`, `%LocalAppData%\MorPulse\`).

### Eklenenler
- `Ctrl+Shift+O` genel kısayolu ile oyun içi göstergeyi (overlay) herhangi bir uygulamadan anında açıp kapatma desteği.
- Oyun içi göstergede `1% Low FPS` ve `Kare süresi (ms)` (frame time) ölçümleri.
- Oyun içi gösterge için 4 köşe yerleşim seçeneği (Sol Üst, Sağ Üst, Sol Alt, Sağ Alt) ve ayarlar sırasında canlı önizleme.
- Windows Görev Zamanlayıcısı (Task Scheduler) üzerinden **Windows ile başlat** seçeneği ve uygulama kaldırılırken zamanlanmış görev ile çalışma dizininin otomatik temizlenmesi.
- Kurulumda sistemde PawnIO sürücüsü yoksa varsayılan olarak seçili isteğe bağlı **CPU sıcaklık sürücüsünü (PawnIO) kur** seçeneği.

### Düzeltilenler
- NVIDIA, AMD ve Intel GPU'lar için çoklu üretici sensör desteği eklendi; belirli donanımlara özgü sabit varsayımlar kaldırıldı.
- Çalışma zamanı dosyaları `%LocalAppData%\MorPulse\runtime\` dizinine taşındı; kapanışta PresentMon sürecinin güvenilir biçimde sonlandırılması ve geçici dosyaların temizlenmesi sağlandı.
- PresentMon çıktılarının tırnaklı ve özel karakterli satırlarda hatasız işlenmesi için RFC-4180 uyumlu CSV ayrıştırıcı eklendi.
- Oyun içi gösterge artık aktif FPS verisi olmadan da sıcaklık ve kullanım değerlerini gösterebiliyor; yüksek DPI ölçeklendirme, `TopMost` kalıcılığı ve GDI `Font` bellek sızıntısı giderildi.
- Inno Setup kurulum betiğine `CloseApplications=yes` ve `AppMutex` eklendi; güncelleme veya kaldırma sırasında çalışan örneğin güvenli biçimde kapatılması sağlandı.

## [1.0.0]

### Eklenenler
- Windows 11 x64 için gerçek zamanlı CPU, GPU, bellek ve sistem sıcaklık/kullanım izleme paneli.
- `LibreHardwareMonitorLib` ve `PawnIO` entegrasyonu ile düşük seviyeli donanım sensör okuma desteği.
- `Intel PresentMon` entegrasyonu ile oyun içi FPS göstergesi (overlay).
- Sistem tepsisi (tray) desteği, tek dosya (self-contained) taşınabilir derleme ve Inno Setup tabanlı x64 kurulum paketi.

[Unreleased]: https://github.com/Morvotko/MorPulse/compare/v1.1.0...HEAD
[1.1.0]: https://github.com/Morvotko/MorPulse/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/Morvotko/MorPulse/releases/tag/v1.0.0
