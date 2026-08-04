# RipNConvert

Pega un enlace de YouTube y sale un MP4 o un MP3. O arrastra un vídeo que ya
tengas y conviértelo a MP3. Sin cuentas, sin anuncios, sin líos.

RipNConvert es una app de escritorio para Windows, gratuita y de código
abierto, pensada para **uso personal**.

![Captura de RipNConvert](landing/assets/screenshot-descargar.png)

## Qué hace

- **Descargar vídeo** — pega la URL, elige la calidad realmente disponible
  (2160p a 480p) y descarga el MP4.
- **Extraer audio** — el mismo vídeo, pero solo el audio en MP3 a 320 / 192 /
  128 kbps, con carátula y metadatos incrustados.
- **Convertir un MP4 local** — elige un vídeo desde tu equipo, o arrástralo
  sobre la ventana, y sale en MP3.
- **Cola de descargas** — añade varias a la vez, se procesan en orden, y
  puedes cancelar la que esté en curso.
- **Historial** — consulta lo que ya has descargado o convertido.

## Descargar

La última versión compilada (`RipNConvert.exe`) está en la sección
[Releases](../../releases) de este repositorio. No hace falta instalar nada:
al abrirlo por primera vez descarga automáticamente `yt-dlp` y `ffmpeg` junto
al ejecutable.

## Stack

- .NET 8 / WPF, patrón MVVM (CommunityToolkit.Mvvm)
- [YoutubeDLSharp](https://github.com/Bluegrams/YoutubeDLSharp) como wrapper
  de yt-dlp
- `Clipwave.Core` — toda la lógica de descarga/conversión, sin ninguna
  referencia a WPF
- Estilos e íconos propios (sin frameworks de UI de terceros)

## Compilar desde el código

```
dotnet build RipNConvert.sln
dotnet run --project RipNConvert
```

Requiere el SDK de .NET 8 y Windows (usa WPF).

## Términos de uso y licencia

- [TERMS.md](TERMS.md) — uso personal, responsabilidad sobre el contenido
  descargado, herramientas de terceros.
- [LICENSE](LICENSE) — licencia MIT.

## Estructura del repositorio

```
RipNConvert.Core/     Servicios y modelos (sin WPF)
RipNConvert/           App WPF (ViewModels, Views, Controls, Estilos)
RipNConvert.ConsoleTest/  Test de consola del servicio de descarga
landing/               Página web del proyecto
```
