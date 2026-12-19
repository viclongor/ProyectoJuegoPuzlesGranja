# L'horta

Proyecto Unity del juego en [`tierra/`](tierra/). Versión del editor: **6000.6.9f1**.

## Mundos

El orden de la campaña es **Primavera → Verano → Otoño → Invierno → Extra** (**90 niveles**):

- **Primavera**: 20 niveles de riego normal; cada cubo moja hasta 2 casillas alrededor, incluidas las diagonales.
- **Verano**: 20 niveles con tierra árida y sin piedras muro. La tierra árida se reconoce por las grietas y dos indicadores: necesita que **dos cubos distintos** lleguen a esa misma casilla. Un cubo, incluso colocado encima de la tierra árida, solo cuenta como uno; los dos indicadores llenos indican que está mojada. La tierra normal sigue necesitando un solo cubo. Las rocas normales no cortan el agua. Al mojar toda la tierra de un nivel crecen girasoles.
- **Otoño**: 20 niveles con piedras muro que cortan el agua; las rocas normales siguen sin bloquearlo.
- **Invierno**: 20 niveles sin tierra árida ni piedras muro. Al colocar un cubo se congela y se marca con un copo de nieve: sigue regando, pero no se puede recoger con clic, clic derecho o pulsación larga, ni deshacer para moverlo. Puedes reiniciar el nivel completo si te equivocas; en Supervivencia, el reloj sigue corriendo al reiniciar.
- **Extra**: 10 niveles más difíciles después de Invierno (de 13 a 18 cubos mínimos). Cada uno combina tierra normal, tierra árida que necesita dos cubos distintos, rocas que no bloquean, piedras muro que sí bloquean y cubos congelados que no se pueden recoger ni deshacer. Reiniciar sí permite volver a empezar. Su estética es un **jardín crepuscular** propio: césped violeta, plantas y cristales de colores, brillos dorados y cubos congelados con un candado, sin nieve ni copos ambientales.

Cada mundo se desbloquea al completar los niveles del anterior. Los diez niveles originales de Verano, Otoño e Invierno conservan sus posiciones; los nuevos se añaden después de ellos. Si ya tenías un guardado de 40 o 50 niveles, se conservan las victorias de cada mundo y se desbloquean los nuevos niveles en orden. El menú principal permite continuar la campaña, entrar en el **Multijugador online**, abrir **Niveles**, entrar en **Ajustes** y **Cerrar juego** (guarda y cierra la sala online antes de salir). El selector tiene pestañas por mundo; también puedes abrirlo con **L** durante la campaña. Para probar cualquier nivel, pulsa **º** (la tecla a la izquierda del **1**; también funciona **ª** con Shift), desde el menú principal o el selector. Vuelve a pulsar la tecla para bloquear de nuevo los niveles: se conserva el progreso real y las victorias conseguidas, y solo se abre temporalmente el acceso, sin marcar niveles como completados. El selector no muestra un botón de desbloqueo; los mundos y niveles bloqueados se indican con un candado más grande y contrastado. El modo también se guarda al cerrar. En el multijugador online se juegan diez puzles de dificultad creciente, elegidos de la campaña.

## Música, sonidos y ajustes

- Hay una pista distinta para **Primavera, Verano, Otoño, Invierno, Extra y Supervivencia online**, además de otra para el menú. La música y los efectos se sintetizan en el juego: no requieren archivos adicionales, Internet ni licencias externas. Los efectos cubren botones, cubos, recoger agua, errores, victoria, deshacer, reiniciar y las rondas online.
- Abre **Ajustes** desde el menú principal, la barra inferior durante una partida o las pantallas del multijugador; en ordenador también puedes usar **Esc**. Puedes cambiar el volumen general, de la música y de los efectos por separado; al poner uno a cero se silencia inmediatamente su canal.
- Idiomas disponibles: **Español** (predeterminado), **Valencià** e **English**. El cambio es inmediato y abarca menú, selector, tutoriales, mensajes y modo online; los nombres de jugadores se conservan tal como los escriben.
- En Windows y Linux puedes elegir una resolución disponible y alternar pantalla completa/ventana. En Android se muestra la resolución nativa y puedes elegir una escala de renderizado del **50 %, 75 % o 100 %** para ahorrar batería. Las preferencias se guardan automáticamente y **Restablecer** vuelve a los valores iniciales sin borrar el progreso. El identificador Android se mantiene para conservar la instalación y los guardados; en Linux se importan las preferencias de la versión anterior al cambiar el nombre.

## Ejecutable para Linux (x86_64)

El paquete contiene el ejecutable, `lhorta_Data`, `UnityPlayer.so` y un lanzador `jugar.sh`. Está pensado para Linux de 64 bits Intel/AMD; no es para ARM. Para jugar no hace falta instalar Unity, pero sí un entorno gráfico de escritorio.

### Compilar en Linux

1. Instala Unity Hub y el editor **6000.6.9f1** con **Linux Build Support**.
2. Desde la raíz del repositorio, ejecuta:

   ```bash
   bash scripts/build-linux.sh
   ```

   Si el editor no está en una ruta estándar, puedes indicar su ubicación:

   ```bash
   UNITY_EDITOR='/ruta/a/Unity/Editor/Unity' bash scripts/build-linux.sh
   ```

El resultado es `dist/lhorta-linux-x86_64.tar.gz` y su suma SHA-256 en `dist/lhorta-linux-x86_64.tar.gz.sha256`. Los archivos generados no se añaden a Git. Si Unity falla, consulta `build/unity-linux.log`.

### Jugar

Extrae todo el paquete; no copies solo el ejecutable, porque necesita los archivos que están junto a él:

```bash
tar -xzf lhorta-linux-x86_64.tar.gz
cd lhorta-linux-x86_64
./jugar.sh
```

También puedes ejecutar `./lhorta.x86_64` desde esa misma carpeta. El lanzador acepta argumentos de Unity, por ejemplo `./jugar.sh -screen-fullscreen 0` para iniciar en ventana.

### Multijugador (Online o LAN)

Al entrar en **Multijugador por puntos** se elige entre dos opciones:

- **Online**: por Internet, con Unity Relay (ver abajo).
- **LAN**: misma red Wi-Fi o cable, sin Internet. El anfitrión crea la sala y ve un **código de 7 caracteres** y su **IP**; los demás escriben el código o la IP. Si no se conectan, comprueba que el cortafuegos del anfitrión permita **UDP 7777** y que la red no aísle los equipos entre sí (redes de invitados).

En **Online**, el modo funciona **por Internet**: el que crea la sala hace de anfitrión y los demás se conectan a través de **Unity Relay**, con una sesión de **Lobby** que da el código de la sala. Nadie tiene que abrir puertos del router ni estar en la misma red, y funciona en Windows, Linux y Android. Usa **Netcode for GameObjects**, **Unity Transport** y **Multiplayer Services** (`com.unity.services.multiplayer`). Los jugadores entran de forma anónima, sin cuenta. Pueden jugar hasta **20 jugadores** (incluido el anfitrión).

1. Abre el juego en cada dispositivo (con Internet) y entra en **Multijugador por puntos**.
2. Uno escribe su nombre y pulsa **Crear sala nueva**. La sala muestra un **código**; pulsa **Copiar código** y pásaselo a los demás.
3. Los demás escriben su nombre y el **código** y pulsan **Unirse**. El anfitrión pulsa **¡Empezar!** cuando todos estén en la sala.

Cada partida tiene **10 puzles aleatorios** (distintos en cada partida), en ambos modos:

| Puzles | Dificultad | Tiempo |
| --- | --- | --- |
| 1 a 3 | Fáciles: primavera, 3-4 cubos | 30 s |
| 4 a 6 | Intermedios: mundo al azar, 6-7 cubos | 60 s |
| 7 a 9 | Difíciles: mundo al azar, 9-11 cubos | 90 s |
| 10 | Como los niveles Extra (tierra árida, rocas, piedras muro y cubos congelados), 11-13 cubos | 120 s |

La dificultad la marca el número de cubos necesarios y el tamaño del tablero, no el mundo. Los puzles se generan en segundo plano al empezar la partida.

**No hay vidas**: todos juegan los diez puzles. Cada puzle tiene un límite de tiempo y da puntos según el **tiempo que sobra**: resolverlo al instante vale **100 puntos**, y justo al final del tiempo, **10**; en medio, proporcional (por ejemplo, si sobra el 60 % del tiempo, 60 puntos). Quien no lo resuelve a tiempo no suma puntos en ese puzle. Gana quien acumule más puntos; los empatados comparten posición.

Quien entra con la partida ya empezada mira el tablero de otro jugador (se puede cambiar pulsando su nombre en el marcador superior) y juega desde la siguiente partida. El anfitrión debe mantener el juego abierto: si lo cierra, la sala termina.

#### Configurar Unity Relay y Lobby (una sola vez)

El proyecto ya está vinculado a Unity Cloud (`cloudProjectId` en `ProjectSettings`). Para que las salas funcionen:

1. Entra en [Unity Cloud](https://cloud.unity.com) con la cuenta de la organización del proyecto y abre el proyecto **L'horta**.
2. En **Products** (o **Multiplayer**), activa **Relay** y **Lobby**. El plan gratuito es suficiente para este juego.
3. En Unity, comprueba en **Edit → Project Settings → Services** que el proyecto está vinculado a ese proyecto de Unity Cloud. Si cambias de proyecto, vuelve a compilar.

Si al crear una sala aparece un error de Relay o Lobby, suele ser porque falta activar alguno de los dos servicios, o porque el dispositivo no tiene Internet.

Para probar automáticamente una compilación existente con tres procesos (anfitrión y dos clientes), ejecuta `python3 scripts/test-lan.py build/StandaloneLinux64`. Esta prueba usa la red local directa (argumento `-lan-test`, sin Relay ni Internet) y comprueba la unión por código y por IP, que los tres reciban el mismo puzle y que los puntos por tiempo se sincronicen.

Para comprobar el orden, las soluciones y los mínimos de los 90 niveles, además del menú, la estética de Extra y los ajustes/idiomas/audio, sin Unity, ejecuta `python3 scripts/test-verano.py`. Con una compilación existente, `python3 scripts/test-verano.py --player build/StandaloneLinux64` también resuelve los 90 niveles en el tablero y comprueba los guardados, la tecla `º` (incluida la alternancia), los candados del selector, el deshacer, los cubos congelados, el reinicio, la victoria, la generación de supervivencia y los ajustes/audio dentro del ejecutable.

### Compilar en GitHub Actions

El workflow [Ejecutable Linux](.github/workflows/linux.yml) compila y prueba la campaña completa y la LAN al subir cambios de `tierra/` o de los scripts a `master` o a la rama de trabajo de Arena. También se puede lanzar manualmente desde **Actions → Ejecutable Linux → Run workflow** cuando el workflow esté en la rama predeterminada del repositorio.

Para usar el workflow, configura los secretos de Actions en el repositorio (no los pongas en el código ni los envíes por chat):

- Licencia Personal: `UNITY_LICENSE` (contenido del archivo `.ulf`), `UNITY_EMAIL` y `UNITY_PASSWORD`. También se acepta `UNITY_LICENCE` como alias de `UNITY_LICENSE`.
- Licencia Pro/Plus: `UNITY_SERIAL`, `UNITY_EMAIL` y `UNITY_PASSWORD`.

Si la compilación termina correctamente, descarga el artefacto `lhorta-linux-x86_64` desde la ejecución de Actions. GitHub lo descarga como ZIP; extráelo para obtener el `.tar.gz` y el `.sha256`. Puedes verificar la suma con `sha256sum -c lhorta-linux-x86_64.tar.gz.sha256` antes de extraer el juego.

## Ejecutable para Windows (x86_64)

El paquete `lhorta-windows-x86_64.zip` contiene `lhorta.exe`, `UnityPlayer.dll`, `lhorta_Data` y el runtime de Unity. Está pensado para **Windows 10/11 de 64 bits en Intel/AMD (x86_64)**; no es para Windows ARM ni para Windows de 32 bits. No requiere instalar Unity. Para jugar:

1. Descarga el artefacto `lhorta-windows-x86_64` desde [Ejecutable Windows](.github/workflows/windows.yml) en GitHub Actions y extrae el ZIP que devuelve GitHub para obtener el ZIP del juego y su suma SHA-256.
2. Extrae `lhorta-windows-x86_64.zip` completo y abre `lhorta.exe` dentro de la carpeta `lhorta-windows-x86_64`. No copies solo el ejecutable: necesita los archivos que lo acompañan.
3. Si Windows SmartScreen advierte que no reconoce el editor, puedes revisar el archivo y elegir **Más información → Ejecutar de todas formas** solo si lo descargaste de este repositorio. El ejecutable no está firmado con un certificado comercial.

Para comprobar la suma en PowerShell, ejecuta `Get-FileHash .\lhorta-windows-x86_64.zip -Algorithm SHA256` y compara el resultado con `lhorta-windows-x86_64.zip.sha256`.

### Compilar para Windows

1. Instala Python 3 y Unity **6000.6.9f1** con **Windows Build Support** (incluido para el editor de Windows; si compilas desde Linux, instala el módulo para Windows).
2. Desde la raíz del repositorio, ejecuta `python scripts/build-windows.py` en Windows, o `python3 scripts/build-windows.py` en Linux. Si Unity no está en una ruta estándar, define `UNITY_EDITOR` con la ruta al editor (`Unity.exe` en Windows, `Unity` en Linux).

El resultado es `dist/lhorta-windows-x86_64.zip` y `dist/lhorta-windows-x86_64.zip.sha256`. Si ya tienes una compilación, puedes validarla y empaquetarla sin Unity con `python scripts/build-windows.py --package-only build/StandaloneWindows64`. El workflow [Ejecutable Windows](.github/workflows/windows.yml) usa los mismos secretos de Unity que Linux, publica el paquete y prueba los 90 niveles y los ajustes en un runner de Windows; también se puede lanzar manualmente desde **Actions → Ejecutable Windows → Run workflow** cuando el workflow esté en la rama predeterminada.

## APK para Android (ARM64)

El APK está pensado para teléfonos y tabletas **Android 8.0 o superior con procesador ARM64** (64 bits). Incluye la campaña de 90 niveles y el multijugador online por Unity Relay. El identificador de la aplicación es `com.viclongor.tierra` y el SDK objetivo es Android 15 (API 35).

### Compilar en GitHub Actions

El workflow [APK Android](.github/workflows/android.yml) genera `lhorta-android-arm64.apk` y su suma SHA-256 al subir cambios de `tierra/` o de los scripts Android a `master` o a la rama de trabajo de Arena. También se puede lanzar manualmente desde **Actions → APK Android → Run workflow** cuando el workflow esté en la rama predeterminada. Usa los mismos secretos de Unity que el workflow de Linux; no se necesita una clave de firma para generar el APK de prueba.

Descarga el artefacto `lhorta-android-arm64` y extrae el ZIP de GitHub. El APK se firma con la clave de desarrollo predeterminada de Unity para poder instalarlo directamente; **no es un APK de publicación para Google Play**. Para actualizar una instalación previa, conserva la misma clave de firma.

### Compilar localmente

1. Instala Unity Hub y el editor **6000.6.9f1** con **Android Build Support**, incluyendo **OpenJDK** y **Android SDK & NDK Tools**.
2. Ejecuta desde la raíz del repositorio:

   ```bash
   bash scripts/build-android.sh
   ```

   Si el editor no está en una ruta estándar, define `UNITY_EDITOR='/ruta/a/Unity/Editor/Unity'` antes de ejecutar el script.

El resultado es `dist/lhorta-android-arm64.apk` y `dist/lhorta-android-arm64.apk.sha256`. Puedes validar un APK ya compilado con `python3 scripts/check-android.py ruta/al.apk`; el script comprueba el manifiesto, ARM64/IL2CPP y el permiso de Internet para el multijugador. Para instalarlo con ADB, ejecuta `adb install -r dist/lhorta-android-arm64.apk`. Si lo instalas desde el teléfono, puede que Android pida permitir la instalación de aplicaciones de esa fuente.
