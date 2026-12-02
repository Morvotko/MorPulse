# MorPulse

[![Son Sürüm](https://img.shields.io/github/v/release/Morvotko/MorPulse?label=S%C3%BCr%C3%BCm)](https://github.com/Morvotko/MorPulse/releases/latest)
[![CI](https://img.shields.io/github/actions/workflow/status/Morvotko/MorPulse/ci-release.yml?label=Derleme)](https://github.com/Morvotko/MorPulse/actions/workflows/ci-release.yml)
[![Lisans: MIT](https://img.shields.io/badge/Lisans-MIT-blue.svg)](LICENSE)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![Windows 11 x64](https://img.shields.io/badge/Windows-11%20x64-0078D4)

Windows 11 x64 için Türkçe donanım paneli ve oyun içi FPS göstergesi. Masaüstünde işlemci ve ekran kartı sıcaklıklarını ibrelerden takip edebilir, oyunda seçtiğin ölçümleri ekranın istediğin köşesinde görebilirsin.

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
| **Donanım paneli** | CPU ve NVIDIA / AMD / Intel GPU sıcaklık, güç ve kullanım; RAM doluluk oranı ile kullanılan/toplam bellek, disk ve fan ölçümleri. |
| **Sıcaklık eşikleri** | Özelleştirilebilir CPU/GPU uyarı eşikleri ve oturum min/maks takibi. |
| **Oyun göstergesi** | CPU, GPU, FPS, **1% Low FPS** ve **Kare süresi (ms)**; 4 köşe konumu, renk/boyut/saydamlık canlı önizleme ve **`Ctrl+Shift+O`** global kısayolu. |
| **Windows ile başlatma** | Görev Zamanlayıcı üzerinden tek tıkla başlangıç ayarı. |
| **Arka planı rahatlat** | Windows’tan yinelenen RAM sayfalarını birleştirmesini ister ve sonucu bildirir. Açık uygulamalar çalışmaya devam eder. |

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
