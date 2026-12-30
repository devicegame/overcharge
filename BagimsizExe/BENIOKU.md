# Bağımsız Windows exe'si

Bu klasör oyunu **Unity olmadan** çalışan tek bir exe'ye çevirir. Oyun kodu ve varlıklar bir üst klasördeki Unity projesinden alınır; buradaki kod onları Unity'nin yerine çalıştıran küçük motordur (pencere, OpenGL 4.5 çizim, ses, girdi, arayüz, çarpışma).

## Derlemek

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) ve Python 3.10 ya da üstünü kur.
2. Bu klasörde bir komut satırı aç:

```
pip install -r requirements.txt
python derle.py
```

Sonuç: `cikti/ProjectOvercharge.exe`

## Dosyalar

| Dosya | İş |
|---|---|
| `src/` | Motor: `Engine`, `Scene` (UnityEngine adlarıyla aynı sınıflar), `Phys`, `Gfx`, `Frame`, `Post`, `UiDraw`, `Input`, `Audio`, `Program` |
| `gl/` | Oyunun shader'larının hazır GLSL çevirisi |
| `ek/` | Exe'ye gömülen simge ve lisans metinleri |
| `derle.py` | Tek komutla derleme |
| `pak.py` | `Assets/Overcharge/Resources` klasörünü sıkıştırılmış tek veri dosyasına çevirir |
| `shaders.py`, `shaderlib/` | `.shader` dosyası değişirse `gl/` klasörünü yeniden üretir. `dxc` ve `spirv-cross` ister; yolları `DXC` ve `SPIRV_CROSS` ortam değişkenleriyle verilebilir |
| `ikon.py` | Simgeyi yeniden çizer |

## Çalıştırmak

64 bit Windows ve OpenGL 4.5 destekleyen bir ekran kartı gerekir. Kayıtlar, ayarlar ve `gunluk.txt` `%APPDATA%\ProjectOvercharge` klasöründedir. F11 tam ekran ile pencere arasında geçiş yapar.
