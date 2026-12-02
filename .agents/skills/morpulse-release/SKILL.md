---
name: morpulse-release
description: MorPulse için yeni sürüm (X.Y.Z) hazırlama, sürüm numaralarını eşitleme, CHANGELOG güncelleme, Release derleme/paketleme, SHA256SUMS üretme ve etiketleme adımlarını yürütmek için kullan. Use when cutting a new release of MorPulse.
---

# MorPulse Sürüm Alma (Release Runbook)

Bu beceri, `Morvotko/MorPulse` deposunda yeni bir `X.Y.Z` sürümünü eksiksiz ve tutarlı biçimde hazırlamak için izlenecek adımları tanımlar.

## Adım 1 — Yeni Sürüm Numarasını Doğrula

1. Kullanıcıyla hedef sürüm numarasını (`X.Y.Z`, örn. `1.1.0`) netleştir.
2. Çalışma ağacının beklenen durumda olduğunu kontrol et:
   ```powershell
   git status
   ```

## Adım 2 — Sürüm Numaralarını Eşitle

Aşağıdaki üç dosyada sürüm numarasını `X.Y.Z` olarak güncelle:

1. **`Kaynak/MorPulse.csproj`**
   - `<Version>X.Y.Z</Version>`
2. **`Kaynak/app.manifest`**
   - `<assemblyIdentity name="MorPulse" version="X.Y.Z.0" />`
3. **`kurulum/windows.iss`**
   - `#define AppVersion "X.Y.Z"`

## Adım 3 — `CHANGELOG.md` Dosyasını Güncelle

1. `## [Unreleased]` başlığı altındaki maddeleri yeni `## [X.Y.Z] - YYYY-MM-DD` (bugünün ISO tarihi) bölümüne taşı.
2. En üstte boş bir `## [Unreleased]` bölümü bırak.
3. Dosya sonunda sürüm karşılaştırma bağlantıları varsa `[Unreleased]` ve `[X.Y.Z]` bağlantılarını yeni etikete göre güncelle.

## Adım 4 — Release Derleme ve Yayımlama

Depo kökünden tek dosya Release derlemesini al ve **0 uyarı, 0 hata** (`0 Warning(s)`, `0 Error(s)`) ile tamamlandığını doğrula:

```powershell
dotnet publish Kaynak/MorPulse.csproj -c Release -o dist -p:Version=X.Y.Z
```

`dist/MorPulse.exe` dosyasının oluştuğunu ve dosya sürümünün `X.Y.Z` olduğunu doğrula:

```powershell
(Get-Item dist\MorPulse.exe).VersionInfo | Select-Object FileVersion, ProductVersion
```

## Adım 5 — Kurulum Paketi (Inno Setup) ve `SHA256SUMS.txt`

- Yerel makinede Inno Setup 6 (`ISCC.exe`) kuruluysa kurulum paketini üret:
  ```powershell
  ISCC.exe /DAppVersion=X.Y.Z /DSourceExe=..\dist\MorPulse.exe kurulum\windows.iss
  ```
- Yerel `ISCC.exe` yoksa kurulum paketini GitHub Actions (`.github/workflows/ci-release.yml`) etiket (`vX.Y.Z`) gönderildiğinde otomatik olarak derleyip Release’e ekler.
- Yerel doğrulama veya elle yükleme için `SHA256SUMS.txt` dosyasını üret:
  ```powershell
  $dosyalar = @("MorPulse-Kurulum-x64.exe", "dist\MorPulse.exe") | Where-Object { Test-Path $_ }
  $dosyalar | ForEach-Object {
      $hash = (Get-FileHash $_ -Algorithm SHA256).Hash.ToLowerInvariant()
      "$hash  $(Split-Path $_ -Leaf)"
  } | Set-Content -Path SHA256SUMS.txt -Encoding ascii
  ```

## Adım 6 — Commit, Etiketleme ve Gönderim (Push)

1. Değişiklikleri gözden geçir (`git diff`) ve yalnızca sürümle ilgili takip edilen dosyaları commit’le (`dist/`, `MorPulse-Kurulum-x64.exe`, `SHA256SUMS.txt` gitignored kalmalıdır):
   ```powershell
   git add Kaynak/MorPulse.csproj Kaynak/app.manifest kurulum/windows.iss CHANGELOG.md
   git commit -m "chore(release): vX.Y.Z"
   ```
2. Açıklamalı (annotated) sürüm etiketi oluştur:
   ```powershell
   git tag -a vX.Y.Z -m "Release vX.Y.Z"
   ```
3. **Kullanıcıdan açık onay almadan uzak depoya gönderme (push) yapma.** Onay aldıktan sonra gönder:
   ```powershell
   git push origin main
   git push origin vX.Y.Z
   ```
