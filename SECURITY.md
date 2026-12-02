# Güvenlik Politikası

## Desteklenen Sürümler

Güvenlik güncellemeleri yalnızca en son yayınlanan kararlı sürüm için sağlanır.

| Sürüm | Destek Durumu |
| --- | --- |
| En son sürüm (`1.x`) | Destekleniyor |
| Eski sürümler | Desteklenmiyor |

## Yönetici Yetkisi (`requireAdministrator`) Neden Gereklidir?

MorPulse, uygulama bildiriminde (`app.manifest`) `requireAdministrator` düzeyi ister. Bu yetki yalnızca aşağıdaki sistem işlevleri için kullanılır:

- **Donanım sensörlerine erişim (`LibreHardwareMonitorLib`):** CPU, GPU, anakart ve depolama sensörlerini doğrudan okumak için yükseltilmiş erişim gerekir.
- **CPU sensör sürücüsü (`PawnIO`):** İşlemci sıcaklık ve güç sayaçlarını güvenli biçimde okumak için `PawnIO` çekirdek modu sürücüsünün kurulumu ve iletişimi yönetici yetkisi gerektirir.
- **Oyun içi FPS ve kare süresi telemetrisi (`Intel PresentMon`):** `PresentMon`, Windows ETW (Event Tracing for Windows) oturumları açarak gerçek zamanlı kare sunum verilerini toplar; ETW oturum yönetimi yönetici hakları ister.
- **Windows bellek optimizasyonu:** Çalışma kümesi temizleme ve bellek sayfası birleştirme (memory page combining) sistem çağrıları yalnızca yükseltilmiş ayrıcalıklarla çalıştırılabilir.

Uygulama ağ üzerinden telemetri göndermez ve yalnızca yerel donanım/sistem API'leriyle çalışır.

## Windows SmartScreen Uyarısı ve Dosya Doğrulama

Açık kaynak ve topluluk destekli bu proje henüz ticari bir kod imzalama (Code Signing / EV) sertifikasıyla imzalanmamaktadır. Bu nedenle kurulum veya taşınabilir yürütülebilir dosya çalıştırılırken **Windows Defender SmartScreen** "Windows bilgisayarınızı korudu" uyarısı gösterebilir.

İndirdiğiniz dosyaların doğrudan GitHub Actions derleme hattından üretildiğini ve değiştirilmediğini doğrulamak için her GitHub Release ile birlikte yayınlanan `SHA256SUMS.txt` dosyasını kullanabilirsiniz:

```powershell
Get-FileHash .\MorPulse-Kurulum-x64.exe -Algorithm SHA256
Get-FileHash .\MorPulse.exe -Algorithm SHA256
```

Çıktıdaki SHA-256 özet değerini ilgili sürümün `SHA256SUMS.txt` dosyasındaki satırla karşılaştırın.

## Güvenlik Açığı Bildirimi

Bir güvenlik açığı tespit ettiyseniz lütfen **herkese açık bir GitHub Issue açmayın**. Bunun yerine doğrudan özel bildirim kanalını kullanın:

- **GitHub Security Advisories:** [https://github.com/Morvotko/MorPulse/security/advisories/new](https://github.com/Morvotko/MorPulse/security/advisories/new)

Bildiriminizde mümkünse yeniden oluşturma adımlarını, etkilenen sürümü ve Windows sürüm bilgisini paylaşın. Bildirimler en kısa sürede incelenerek geri dönüş yapılacaktır.

---

## Security Policy (English Summary)

- **Why Administrator privileges (`requireAdministrator`) are required:** Low-level hardware sensor access via `LibreHardwareMonitorLib`, installing/communicating with the `PawnIO` kernel driver for CPU sensors, running `Intel PresentMon` ETW frame-telemetry sessions, and invoking Windows memory page combining / working-set optimization APIs.
- **Windows SmartScreen & Checksum Verification:** Unsigned open-source builds may trigger a Windows SmartScreen prompt. Every GitHub Release includes a `SHA256SUMS.txt` file built directly by GitHub Actions so you can verify `MorPulse-Kurulum-x64.exe` and `MorPulse.exe` with `Get-FileHash -Algorithm SHA256`.
- **Reporting Vulnerabilities:** Please report security issues privately through [GitHub Security Advisories](https://github.com/Morvotko/MorPulse/security/advisories/new) on `Morvotko/MorPulse` instead of opening a public issue.
