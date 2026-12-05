# Değişiklik Günlüğü

Bu projedeki tüm önemli değişiklikler bu dosyada belgelenir.

Biçim [Keep a Changelog](https://keepachangelog.com/tr/1.1.0/) standardına dayanır ve bu proje [Semantic Versioning](https://semver.org/lang/tr/) ilkelerini izler.

## [Unreleased]

## [2.0.0] - 2026-12-03

### Değiştirilenler
- Masaüstü arayüzü klasik WinForms pencerelerinden **WebView2 hibrit kokpit arayüzüne** taşındı (mat karbon siyahı tasarım, ince ayırıcılar, kontrollü MorPulse moru vurgu, anlık otomatik kayıt, pencere gizlendiğinde `TrySuspendAsync()` ile sıfır arka plan yükü).
- Tüm ayarlar `%LocalAppData%\MorPulse\ayarlar.json` altında birleştirildi (mevcut `esikler.json` değerleri otomatik göç edilir).

### Eklenenler
- **Genişletilmiş donanım telemetrisi:** CPU/GPU saat hızları (MHz), GPU Hot Spot, VRAM kullanımı/toplam, GPU Fan %, 3 katmanlı RAM kırılımı (Aktif / Bekleme / Boş) ve dizüstü sistemlerde otomatik pil gücü/sağlık takibi.
- **Canlı zaman serisi grafikleri:** 60 sn ve 5 dk pencereli CPU/GPU sıcaklık ve güç grafikleri.
- **Pro Oyun HUD'ı:** 3 düzen (Yatay / Dikey / Minimal), canlı Frametime (ms) grafiği, `0.1% Low FPS`, `CPU %`, `GPU %`, `VRAM`, `Güç (W)`, X/Y piksel ofseti ve özelleştirilebilir çift global kısayol (`Ctrl+Shift+O` ve `Ctrl+Shift+R`).
- **Oyun Oturum Karnesi & Benchmark:** Oyun oturumlarını otomatik veya manuel kaydetme (son 25 oturum), takılma (stutter) analizi ve tek tıkla paylaşılabilir **1200×630 PNG karne** / **CSV** dışa aktarma.
- **Sistem & Güç Merkezi:** MorPulse moru basınç kadranlı gerçek Standby+Combining RAM rahatlatıcı (otomatik eşik temizliği dahil), `powrprof.dll` üzerinden tek tıkla Windows Güç Planı değiştirme, akıllı **Oyun Otomasyonu**, sürdürülebilir sıcaklık uyarıları, Top 5 CPU/RAM süreç izleyici ve canlı **TR | EN** dil desteği.
- Çekirdek telemetri, kare analizi, oturum kaydı, eşik uyarıları ve ayarlar için xUnit birim test paketi ve otomatik temizlikli `build.ps1`.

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

[Unreleased]: https://github.com/Morvotko/MorPulse/compare/v2.0.0...HEAD
[2.0.0]: https://github.com/Morvotko/MorPulse/compare/v1.1.0...v2.0.0
[1.1.0]: https://github.com/Morvotko/MorPulse/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/Morvotko/MorPulse/releases/tag/v1.0.0
