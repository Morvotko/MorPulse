# MorPulse

[![Son Sürüm](https://img.shields.io/github/v/release/Morvotko/MorPulse?label=S%C3%BCr%C3%BCm)](https://github.com/Morvotko/MorPulse/releases/latest)
[![CI](https://img.shields.io/github/actions/workflow/status/Morvotko/MorPulse/ci-release.yml?label=Derleme)](https://github.com/Morvotko/MorPulse/actions/workflows/ci-release.yml)
[![Lisans: MIT](https://img.shields.io/badge/Lisans-MIT-blue.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Windows 11 x64](https://img.shields.io/badge/Windows-11%20x64-0078D4)

Windows 11 x64 için Türkçe/İngilizce donanım telemetri kokpiti, benchmark oturum kaydedici ve oyun içi FPS göstergesi. Masaüstünde işlemci, ekran kartı, saat hızı, VRAM ve bellek kırılımını canlı grafiklerle takip edebilir; oyunda seçtiğin ölçümleri ve frametime grafiğini ekranın istediğin noktasında görebilirsin.

**[Windows x64 kurulumunu indir](https://github.com/Morvotko/MorPulse/releases/latest/download/MorPulse-Kurulum-x64.exe)** · [Sürüm notları](https://github.com/Morvotko/MorPulse/releases/latest) · [Değişiklik günlüğü](CHANGELOG.md)

![Donanım panelinde işlemci ve ekran kartı sıcaklık göstergeleri. Örnek ölçüm verileri.](docs/donanim-paneli.png)

## Kurulum

1. Bu deponun **Releases** bölümünde son sürümü aç ve **MorPulse-Kurulum-x64.exe** dosyasını indir.
2. Dosyayı çalıştırıp Windows’un yönetici istemini onayla. Türkçe kurulum programı dosyaları yerleştirir, sistemde yoksa isteğe bağlı olarak **CPU sıcaklık sürücüsünü (PawnIO)** kurar ve Başlat menüsüne **MorPulse** kısayolunu ekler. .NET çalışma zamanı pakete dahildir.
3. Başlat menüsünden uygulamayı aç. Kurulumda sürücü adımını atladıysan, panel içindeki **CPU sürücüsünü kur** bağlantısıyla sonradan da kurabilirsin.

<details>
<summary>GitHub CLI ile otomatik indirip kur</summary>

Windows PowerShell’de, depoya erişimi olan bir hesapla GitHub CLI oturumu açtıktan sonra aşağıdaki komutları birlikte çalıştır. Windows yönetici onayını aldıktan sonra kurulum otomatik tamamlanır.

```powershell
$klasor = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
gh release download --repo Morvotko/MorPulse --pattern MorPulse-Kurulum-x64.exe --dir $klasor.FullName
if ($LASTEXITCODE -ne 0) { throw "Kurulum dosyası indirilemedi." }
$kurulum = Join-Path $klasor.FullName 'MorPulse-Kurulum-x64.exe'
$islem = Start-Process -FilePath $kurulum -Verb RunAs -ArgumentList '/VERYSILENT','/NORESTART' -Wait -PassThru
if ($islem.ExitCode -ne 0) { throw "Kurulum tamamlanamadı ($($islem.ExitCode))." }
```

</details>

## Panelde neler var?

| Özellik | Ne gösterir / ne yapar? |
| --- | --- |
| **Telemetri Kokpiti** | CPU/GPU sıcaklık, saat hızı (MHz), güç (W), kullanım (%), Hot Spot, VRAM, Fan %, 5 dakikalık canlı grafikler, 3 katmanlı RAM kırılımı ve dizüstü pil takibi. |
| **Pro Oyun HUD'ı** | Yatay, dikey veya minimal düzen; CPU/GPU °C ve %, VRAM, W, FPS, **1% / 0.1% Low FPS**, **Kare süresi (ms)** ve **canlı Frametime grafiği**; piksel ofseti ve özelleştirilebilir kısayol (`Ctrl+Shift+O`). |
| **Oturumlar (Benchmark)** | Oyun oturumlarını otomatik veya `Ctrl+Shift+R` ile kaydeder; Ort. FPS, 1%/0.1% Low, takılma (stutter) sayısı, maks. sıcaklıklar ve tek tıkla **PNG karne / CSV** çıktı. |
| **Sistem & Güç** | Mor basınç kadranlı gerçek Standby+Combining RAM temizleyici (otomatik eşik destekli), tek tıkla **Windows Güç Planı** seçimi, **Oyun Otomasyonu** ve Top 5 CPU/RAM süreç izleyici. |
| **TR \| EN & Başlangıç** | Canlı Türkçe/İngilizce geçişi, sürdürülebilir sıcaklık eşiği uyarıları ve Görev Zamanlayıcı ile tek tıkla Windows ile başlatma. |

**Oyunda kullanmak için** ikinci sekmede **Göstergeyi aç** düğmesine bas veya herhangi bir ekranda **`Ctrl+Shift+O`** kısayolunu kullan. Gösterge pencereli ve kenarlıksız tam ekran oyunlar için tasarlanmıştır; özel tam ekran modunda görünmeyebilir.

**Kapatmak için** saat yanındaki simgeye sağ tıklayıp **Çıkış**’ı seç. Küçültme düğmesi izlemeyi arka planda sürdürür. Uygulamayı Windows’un **Yüklü uygulamalar** bölümünden kaldırabilirsin.

## Güvenlik ve Doğrulama

Sürüm dosyaları dijital sertifika ile imzalanmamış açık kaynak ikili dosyalardır; bu nedenle ilk çalıştırmada Windows SmartScreen onay isteyebilir (**Ek bilgi** → **Yine de çalıştır**). İndirdiğin dosyanın bütünlüğünü doğrulamak için GitHub sürüm sayfasındaki `SHA256SUMS.txt` dosyasıyla aşağıdaki PowerShell komutunun çıktısını karşılaştırabilirsin:

```powershell
Get-FileHash .\MorPulse-Kurulum-x64.exe -Algorithm SHA256
```

Güvenlik bildirimleri ve ayrıntılar için [SECURITY.md](SECURITY.md) dosyasına bak.

## Geliştirme ve Belgeler

Donanım ölçümleri LibreHardwareMonitor, oyun içi kare ölçümü PresentMon kullanır. CPU sensör erişimi için PawnIO kurulum paketi uygulamaya dahildir.

- [Teknik bilgiler, bağımlılıklar ve derleme](Kaynak/README.md)
- [Değişiklik günlüğü](CHANGELOG.md)
- [Üçüncü taraf bildirimleri ve lisanslar](THIRD_PARTY_NOTICES.md)
- [Güvenlik politikası](SECURITY.md)
- [Lisans (MIT)](LICENSE)
