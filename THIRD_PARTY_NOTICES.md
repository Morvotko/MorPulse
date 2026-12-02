# Üçüncü Parti Yazılım Bildirimleri

MorPulse aşağıdaki üçüncü parti açık kaynak kütüphane ve bileşenleri kullanır veya dağıtımına dahil eder. İlgili tüm haklar özgün telif hakkı sahiplerine aittir.

## Bileşen Özeti

| Bileşen | Sürüm | Lisans | Kaynak Deposu |
| --- | --- | --- | --- |
| **LibreHardwareMonitorLib** | `0.9.6` | MPL-2.0 | [https://github.com/LibreHardwareMonitor/LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) |
| **Intel PresentMon** | `2.4.1` | MIT | [https://github.com/GameTechDev/PresentMon](https://github.com/GameTechDev/PresentMon) |
| **PawnIO** | `2.2.0` | GPL-2.0-or-later (istisna maddeleriyle) | [https://github.com/namazso/PawnIO](https://github.com/namazso/PawnIO) |

---

## Bileşen Detayları

### LibreHardwareMonitorLib (`0.9.6`)

- **Kullanım:** CPU, GPU, anakart, depolama ve sistem sensör verilerinin okunması (NuGet paketi üzerinden).
- **Lisans:** Mozilla Public License 2.0 (`MPL-2.0`).
- **Kaynak:** [https://github.com/LibreHardwareMonitor/LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)

### Intel PresentMon (`2.4.1`)

- **Kullanım:** Windows ETW tabanlı gerçek zamanlı FPS, 1% Low FPS ve kare süresi (frame time) ölçümü (`Kaynak/Resources/PresentMon.exe`).
- **Telif Hakkı:** `Copyright (C) 2017-2024 Intel Corporation`
- **Lisans:** MIT Lisansı. Tam lisans metni bu depoda [`Kaynak/Resources/PresentMon-LICENSE.txt`](Kaynak/Resources/PresentMon-LICENSE.txt) konumunda yer almaktadır ve uygulama içine gömülü olarak dağıtılır.
- **Kaynak:** [https://github.com/GameTechDev/PresentMon](https://github.com/GameTechDev/PresentMon)

### PawnIO (`2.2.0`)

- **Kullanım:** İşlemci donanım sensörlerine çekirdek düzeyinde güvenli erişim sağlayan sürücü kurulum paketi (`Kaynak/Resources/PawnIO_setup.exe`, değiştirilmeden gömülü olarak dağıtılır).
- **Lisans:** GNU General Public License v2.0 veya sonrası (`GPL-2.0-or-later`), IOCTL/LGPL bağlama istisnalarıyla. Ayrıntılı lisans ve kaynak kod bilgileri için özgün depoya bakınız.
- **Kaynak:** [https://github.com/namazso/PawnIO](https://github.com/namazso/PawnIO)
