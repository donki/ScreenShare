# Changelog — sOC ScreenShare

## 2027.1.1.0 — Francés, italiano y portugués de Brasil

**Español**

- **La aplicación está en cinco idiomas** (General §7): a español e inglés se suman francés, italiano y
  portugués de Brasil, también en la guía, las novedades y el aviso legal. La primera vez se usa el
  idioma de Windows si es uno de los cinco (cualquier portugués lleva al de Brasil); si no, inglés.
- El selector enseña los cinco, cada uno con su bandera y su nombre en su idioma.
- La **extensión** del navegador también está en los cinco idiomas; en un navegador en otro idioma
  sale en inglés (antes, en español). Versión 2027.1.1.0.
- Pruebas: las cinco tablas con las mismas claves y los mismos huecos, la detección y el selector.

**English**

- **The app speaks five languages** (General §7): French, Italian and Brazilian Portuguese join Spanish
  and English, also in the guide, the release notes and the legal notice. The first time, the Windows
  language is used if it is one of the five (any Portuguese leads to Brazilian); otherwise, English.
- The selector shows all five, each with its flag and its name in its own language.
- The browser **extension** also speaks the five languages; in a browser in any other language it
  shows English (it used to show Spanish). Version 2027.1.1.0.
- Tests: the five tables with the same keys and placeholders, the detection and the selector.

**Français**

- **L'application parle cinq langues** : le français, l'italien et le portugais du Brésil s'ajoutent à
  l'espagnol et à l'anglais, y compris dans le guide, les nouveautés et les mentions légales. La
  première fois, la langue de Windows est utilisée si elle en fait partie ; sinon, l'anglais.
- Le sélecteur affiche les cinq langues, chacune avec son drapeau et son nom.
- L'**extension** du navigateur est aussi dans les cinq langues ; ailleurs, elle s'affiche en anglais.

**Italiano**

- **L'applicazione parla cinque lingue**: francese, italiano e portoghese brasiliano si aggiungono a
  spagnolo e inglese, anche nella guida, nelle novità e nell'avviso legale. La prima volta si usa la
  lingua di Windows se è una delle cinque; altrimenti, l'inglese.
- Il selettore mostra le cinque lingue, ognuna con la sua bandiera e il suo nome.
- Anche l'**estensione** del browser è nelle cinque lingue; negli altri casi appare in inglese.

**Português (Brasil)**

- **O aplicativo fala cinco idiomas**: francês, italiano e português do Brasil se juntam ao espanhol e
  ao inglês, também no guia, nas novidades e no aviso legal. Na primeira vez é usado o idioma do
  Windows, se for um dos cinco; senão, o inglês.
- O seletor mostra os cinco idiomas, cada um com sua bandeira e seu nome.
- A **extensão** do navegador também está nos cinco idiomas; nos demais, aparece em inglês.

## 2026.12.7.0 — Menú de los cuadros de texto · Text-box menu

**Español**

- **Botón derecho en los cuadros de texto**: Cortar, Copiar, Pegar y Seleccionar todo, con sus iconos,
  en el idioma de la aplicación y con el aspecto de los demás menús, en claro y en oscuro.
- **La grabación automática ya no falla a veces** al empezar o al pasar a una ventana que se acaba de
  abrir (Windows aún no la deja capturar): lo vuelve a intentar unos instantes mientras siga abierta.
  La línea de órdenes (`--auto`) ya no se cierra con un error de Windows en ese caso.
- Banco de pruebas: la decisión de la grabación automática se prueba con un vigilante de mentira,
  `--auto` con ventanas del programa de tonos, la bandeja, el arranque con Windows y los atajos sin
  tocar los de verdad; la prueba que fallaba de vez en cuando (seguir a la segunda ventana) ya no falla.
  236 pruebas; cobertura de toda la app del 84,0 % al **90,0 %**.

**English**

- **Right-click on text boxes**: Cut, Copy, Paste and Select all, with their icons, in the app's
  language and with the look of the other menus, in light and dark.
- **Automatic recording no longer sometimes fails** when starting or moving to a window that has just
  opened (Windows doesn't let it be captured yet): it tries again for a moment while it stays open. The
  command line (`--auto`) no longer exits with a Windows error in that case.
- Test bench: the automatic-recording decision is tested with a fake watcher, `--auto` with windows from
  the tone program, the tray, start with Windows and the hotkeys without touching the real ones; the
  flaky test (following the second window) no longer fails.
  236 tests; whole-app coverage from 84.0 % to **90.0 %**.

## 2026.11.5.1 — Duración de la grabación · Recording length

**Español**

- **Casillas de horas, minutos y segundos** para decidir cuánto dura una grabación: al llegar, se para y se
  guarda sola. Por defecto, sin límite. Las pausas no cuentan y no afecta a la grabación automática.
- La extensión del navegador tiene las mismas casillas.

**English**

- **Hours, minutes and seconds boxes** to decide how long a recording lasts: when it gets there, it stops and
  saves by itself. By default, no limit. Pauses do not count and automatic recording is not affected.
- The browser extension has the same boxes.

## Extensión 2026.11.5.0 — Grabar una pestaña · Record a tab

**Español**

- **Extensión nueva para Edge y navegadores Chromium** (carpeta `Extension`): graba una pestaña en MP4
  aunque esté detrás de otras y con el sonido silenciado, en Windows o en la propia pestaña; con
  opción de que el vídeo ocupe toda la imagen. Los vídeos con protección anticopia salen en negro.

**English**

- **New extension for Edge and Chromium browsers** (`Extension` folder): records a tab to MP4 even when it
  is behind others and with sound muted, in Windows or on the tab itself; the video can fill the
  whole picture. Copy-protected videos come out black.

## 2026.11.5.0 — Sin nombres comerciales de terceros · No third-party brand names

**Español**

- Los textos, las novedades y las capturas ya no nombran productos ajenos como ejemplo: se describe qué
  hacen («un programa de control remoto», «una aplicación de reuniones»).

**English**

- Texts, what's new and screenshots no longer name other companies' products as examples: they describe
  what they do ("a remote control program", "a meetings app").

## 2026.11.1.0 — La grabación automática se pausa en segundo plano; Microsoft Store · Automatic recording pauses in the background; Microsoft Store

**Español**

- **La grabación automática se pausa mientras la aplicación no está delante**: si se minimiza o pasa
  otra aplicación al primer plano, la grabación se pausa; cuando vuelve, sigue **en el mismo vídeo**.
  Cuentan como «delante» todas las ventanas del mismo programa (sus diálogos, la lista de conexiones)
  y no cuenta sOC ScreenShare (abrir su menú de la bandeja no pausa ni reanuda). Espera 0,4 s antes de
  decidir, para no cortar al pasar por la barra de tareas o Alt+Tab. Una pausa puesta a mano no se
  quita sola. Casilla nueva en cada regla, activada por defecto: «Pausar mientras la aplicación está
  minimizada o detrás de otra, y seguir al volver».
- **Microsoft Store**: paquete MSIX (`tools\empaquetar-msix.ps1`) con imágenes y fichas en
  `store/microsoft`. Instalada desde la Store no ofrece «Arrancar con Windows» (la clave Run
  quedaría en el registro privado del paquete).

**English**

- **Automatic recording pauses while the app is not in front**: if it is minimized or another app
  comes to the foreground, the recording pauses; when it comes back, it carries on **in the same
  video**. Every window of the same program counts as "in front" (its dialogs, the connection list) and
  sOC ScreenShare does not (opening its tray menu neither pauses nor resumes). It waits 0.4 s before
  deciding, so going through the taskbar or Alt+Tab does not cut it. A pause you set yourself is not
  lifted on its own. New box in each rule, on by default: "Pause while the app is minimized or behind
  another, and carry on when it comes back".
- **Microsoft Store**: MSIX package (`tools\empaquetar-msix.ps1`) with images and listings in
  `store/microsoft`. Installed from the Store it does not offer "Start with Windows" (the Run key
  would end up in the package's private registry).

## 2026.10.15.0 — La grabación automática sigue a la ventana nueva · Automatic recording follows the new window

**Español**

- **La grabación automática sigue a la ventana nueva del programa**: si mientras graba la misma
  aplicación abre otra ventana de la regla (un programa de control remoto abre primero la lista de conexiones y la
  conexión sale en otra ventana), la grabación se pasa a ella **en el mismo vídeo**. Al cerrarse,
  vuelve a la anterior si sigue abierta y, si no queda ninguna, para y guarda. Los diálogos del
  programa no se llevan la grabación.

**English**

- **Automatic recording follows the app's new window**: if, while recording, the same app opens
  another window that matches the rule (a remote control program first opens the connection list and the connection
  appears in a different window), the recording moves to it **in the same video**. When it closes, it
  goes back to the previous one if it is still open and, if none is left, stops and saves. The app's
  dialogs do not take the recording.

## 2026.10.13.0 — Primera versión · First version

**Español**

- Antes de publicarse se llamaba «ShareXCreen»; pasa a llamarse **sOC ScreenShare** (exe `sOCScreenShare.exe`, ajustes en `%AppData%\sOCScreenShare`).

- Graba **una pantalla, todas o una ventana** en un **MP4 listo para compartir** (H.264 y AAC): ligero
  por defecto (hasta 1080p, 30 imágenes/s, unos 28 MB por minuto) o en calidad alta (hasta 4K, 60
  imágenes/s). Usa el codificador de la tarjeta gráfica si lo hay.
- **Sonido a elegir**: en una pantalla, todo lo que suena por el dispositivo de salida que elijas o
  solo una aplicación; **al grabar una ventana, solo su sonido** (también el de sus procesos
  auxiliares, como en los navegadores), y si Windows no sabe separarlo se avisa y no se graba otro. El
  micrófono, aparte. Cada uno con su volumen.
- **Atajos desde cualquier sitio**: Ctrl+Mayús+F9 empieza y Ctrl+Mayús+F10 para (se pueden cambiar);
  se ven junto a los botones. Mientras graba, la ventana se aparta y el icono junto al reloj lleva un
  punto rojo; desde él se pausa o se para.
- **Grabación automática**: cuando se abre una ventana de la aplicación que elijas (y, si quieres, con
  un título concreto), la graba con su sonido y la guarda al cerrarse. Puede arrancar con Windows.
- **Calidad a medida**: además de «Óptima para compartir» y «Alta», una «Personalizada» con resolución
  máxima, imágenes por segundo, tasa de bits (automática o a mano), códec H.264 o H.265/HEVC (si el
  equipo lo tiene), control de tasa (VBR, CBR o calidad constante) y audio AAC (96-192 kbit/s, 44,1 o
  48 kHz, mono o estéreo), con los MB por minuto a la vista antes de grabar.
- Al terminar: reproducir, enseñar en su carpeta o **copiar el fichero** para pegarlo donde quieras.
- Carpeta y opciones recordadas, línea de órdenes (`--record`, `--auto`, `--probe`), español e
  inglés, tema claro y oscuro, guía de configuración y novedades.
- Por dentro: 153 pruebas automáticas (99,4 % de la lógica; con las de integración, 92,5 % de lógica
  y motor) y 10 de interfaz. **Toda la aplicación queda en ≈ 52 %** porque la interfaz WPF no se
  instrumenta: plan para llegar al 90 % → medir también las pruebas de interfaz con cobertura y sacar
  de `MainWindow` a clases propias lo que queda de lógica (estimación de tamaño, textos de la última
  grabación, construcción de la petición).
- Sin probar a mano todavía: la letra grande de Windows, el tema claro, un equipo sin captura por
  proceso (Windows 10 anterior a 20348) y la entrega desde el exe publicado con arranque con Windows.

**English**

- Records **one screen, all of them or a window** to an **MP4 that is ready to share** (H.264 and
  AAC): light by default (up to 1080p, 30 fps, about 28 MB per minute) or high quality (up to 4K, 60
  fps). It uses the graphics card encoder when there is one.
- **Choose the sound**: on a screen, everything playing on the output device you choose or only one
  app; **recording a window records only its own sound** (including its helper processes, as browsers
  have), and if Windows cannot separate it you are told and nothing else is recorded instead. The
  microphone on top. Each one with its own volume.
- **Shortcuts from anywhere**: Ctrl+Shift+F9 starts and Ctrl+Shift+F10 stops (you can change them);
  they are shown next to the buttons. While recording the window steps aside and the icon next to the
  clock gets a red dot; pause or stop from it.
- **Automatic recording**: when a window of the app you choose opens (and, if you want, with a given
  title), it is recorded with its sound and saved when it closes. It can start with Windows.
- **Quality your way**: besides «Best for sharing» and «High quality», a «Custom» one with maximum
  resolution, frames per second, bitrate (automatic or by hand), H.264 or H.265/HEVC codec (if the
  computer has it), bitrate control (VBR, CBR or constant quality) and AAC audio (96-192 kbit/s, 44.1
  or 48 kHz, mono or stereo), with the MB per minute shown before recording.
- When it ends: play it, show it in its folder or **copy the file** to paste it anywhere.
- Folder and options remembered, command line (`--record`, `--auto`, `--probe`), Spanish and English,
  light and dark theme, setup guide and what's new.
