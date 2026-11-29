# Sıcaklık Gösterge

Windows 11 x64 için Türkçe donanım paneli ve oyun içi FPS göstergesi. Masaüstünde işlemci ve ekran kartı sıcaklıklarını ibrelerden takip edebilir, oyunda seçtiğin ölçümleri sol üst köşede görebilirsin.

**[Windows x64 kurulumunu indir](https://github.com/Morvotko/sicaklik-gosterge/releases/latest/download/SicaklikGosterge-Kurulum-x64.exe)** · [Sürüm notları](https://github.com/Morvotko/sicaklik-gosterge/releases/latest)

![Donanım panelinde işlemci ve ekran kartı sıcaklık göstergeleri. Örnek ölçüm verileri.](docs/donanim-paneli.png)

## Kurulum

1. Bu deponun **Releases** bölümünde son sürümü aç ve **SicaklikGosterge-Kurulum-x64.exe** dosyasını indir.
2. Dosyayı çalıştırıp Windows’un yönetici istemini onayla. Türkçe kurulum programı dosyaları yerleştirir ve Başlat menüsüne **Sıcaklık Gösterge** kısayolunu ekler. .NET çalışma zamanı pakete dahildir.
3. Başlat menüsünden uygulamayı aç. Panel CPU sensörü için sürücü gerektiğini bildirirse **CPU sürücüsünü kur** seçeneğini kullanıp uygulamayı yeniden başlat.

<details>
<summary>GitHub CLI ile otomatik indirip kur</summary>

Windows PowerShell’de, depoya erişimi olan bir hesapla GitHub CLI oturumu açtıktan sonra aşağıdaki komutları birlikte çalıştır. Windows yönetici onayını aldıktan sonra kurulum otomatik tamamlanır.

```powershell
$klasor = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
gh release download --repo Morvotko/sicaklik-gosterge --pattern SicaklikGosterge-Kurulum-x64.exe --dir $klasor.FullName
if ($LASTEXITCODE -ne 0) { throw "Kurulum dosyası indirilemedi." }
$kurulum = Join-Path $klasor.FullName 'SicaklikGosterge-Kurulum-x64.exe'
$islem = Start-Process -FilePath $kurulum -Verb RunAs -ArgumentList '/VERYSILENT','/NORESTART' -Wait -PassThru
if ($islem.ExitCode -ne 0) { throw "Kurulum tamamlanamadı ($($islem.ExitCode))." }
```

</details>

## Panelde neler var?

| Özellik | Ne gösterir? |
| --- | --- |
| Donanım paneli | CPU ve desteklenen NVIDIA GPU sıcaklıkları, güç ve kullanım. RAM kartında doluluk oranı ile kullanılan ve toplam bellek. Disk ve fan ölçümleri donanıma göre görünür. |
| Sıcaklık eşikleri | Kendi uyarı sıcaklığını seçebilir, oturumun en düşük ve en yüksek değerlerini izleyebilirsin. |
| Oyun göstergesi | CPU, GPU ve FPS alanlarını ayrı ayrı seçebilir, renk, boyut ve saydamlığı önizlemede ayarlayabilirsin. |
| Arka planı rahatlat | Windows’tan yinelenen RAM sayfalarını birleştirmesini ister ve sonucu bildirir. Açık uygulamalar çalışmaya devam eder. |

**Oyunda kullanmak için** ikinci sekmede **Göstergeyi aç** düğmesine basıp oyuna geç. Gösterge pencereli ve kenarlıksız tam ekran oyunlar için tasarlanmıştır. Özel tam ekran modunda görünmeyebilir.

**Kapatmak için** saat yanındaki simgeye sağ tıklayıp **Çıkış**’ı seç. Küçültme düğmesi izlemeyi arka planda sürdürür. Uygulamayı Windows’un **Yüklü uygulamalar** bölümünden kaldırabilirsin.

## Geliştirme

Donanım ölçümleri LibreHardwareMonitor, oyun içi kare ölçümü PresentMon kullanır. CPU sensör erişimi için PawnIO kurulum paketi uygulamaya dahildir. [Teknik bilgiler, bağımlılıklar ve derleme](Kaynak/README.md)

Windows kurulum paketini üretmek için .NET 10 SDK ile yayımlanan `SicaklikGosterge.exe` dosyasını depo köküne yerleştir ve Inno Setup 6 ile `kurulum/windows.iss` dosyasını derle.
