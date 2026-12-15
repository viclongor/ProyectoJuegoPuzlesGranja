# ProyectoJuegoPuzlesGranja

Proyecto Unity del juego en [`tierra/`](tierra/). Versión del editor: **6000.6.9f1**.

## Mundos

- **Primavera**: 20 niveles de riego normal; cada cubo moja hasta 2 casillas alrededor, incluidas las diagonales.
- **Otoño**: 10 niveles con piedras muro que cortan el agua.
- **Verano**: 10 niveles con tierra árida. Se reconoce por las grietas y dos indicadores: necesita que **dos cubos distintos** lleguen a esa misma casilla. Un cubo, incluso colocado encima de la tierra árida, solo cuenta como uno; los dos indicadores llenos indican que está mojada. La tierra normal sigue necesitando un solo cubo. Los muros también cortan el agua en verano. Al mojar toda la tierra de un nivel crecen girasoles.

Verano se desbloquea al completar Otoño y aparece en el selector de niveles. También puede aparecer en la Supervivencia LAN a partir de la ronda 7 (en las rondas 7, 11, 15…).

## Ejecutable para Linux (x86_64)

El paquete contiene el ejecutable, `tierra_Data`, `UnityPlayer.so` y un lanzador `jugar.sh`. Está pensado para Linux de 64 bits Intel/AMD; no es para ARM. Para jugar no hace falta instalar Unity, pero sí un entorno gráfico de escritorio.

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

El resultado es `dist/tierra-linux-x86_64.tar.gz` y su suma SHA-256 en `dist/tierra-linux-x86_64.tar.gz.sha256`. Los archivos generados no se añaden a Git. Si Unity falla, consulta `build/unity-linux.log`.

### Jugar

Extrae todo el paquete; no copies solo el ejecutable, porque necesita los archivos que están junto a él:

```bash
tar -xzf tierra-linux-x86_64.tar.gz
cd tierra-linux-x86_64
./jugar.sh
```

También puedes ejecutar `./tierra.x86_64` desde esa misma carpeta. El lanzador acepta argumentos de Unity, por ejemplo `./jugar.sh -screen-fullscreen 0` para iniciar en ventana.

### Supervivencia en LAN (sin Internet)

El modo **Supervivencia online** del menú funciona por **red local**: los ordenadores se conectan directamente al anfitrión con **Netcode for GameObjects** y **Unity Transport**. No usa Unity Cloud, Relay, cuentas ni Internet. Pueden jugar hasta **4 jugadores** (incluido el anfitrión).

1. Conecta todos los ordenadores a la misma red Wi-Fi o por cable. Abre el juego en cada uno y entra en **Supervivencia online**.
2. En un ordenador, escribe tu nombre y pulsa **Crear sala nueva**. La sala muestra un **código de 7 caracteres** y la **IP del anfitrión**. Si el ordenador tiene varias IP, puedes pulsar **Otra IP** para elegir la de la red del aula.
3. En los demás ordenadores, escribe tu nombre y el **código** o la **IP** del anfitrión (por ejemplo, `192.168.1.42`) y pulsa **Unirse**. El anfitrión pulsa **¡Empezar!** cuando todos estén en la sala.

El anfitrión debe mantener el juego abierto. Si no se conectan, comprueba que están en la misma red y que el cortafuegos del anfitrión permita **UDP 7777**; no hace falta abrir puertos del router. Si aparece `127.0.0.1`, esa dirección solo sirve para probar en el mismo ordenador: comprueba la conexión de red del anfitrión. Las redes de invitados o con aislamiento entre equipos pueden impedir la conexión aunque tengan Internet.

Para probar automáticamente una compilación existente con tres procesos (anfitrión y dos clientes), ejecuta `python3 scripts/test-lan.py build/StandaloneLinux64`. La prueba comprueba la unión por código y por IP y que los tres reciban el mismo puzle.

Para comprobar los niveles y las reglas de verano sin Unity, ejecuta `python3 scripts/test-verano.py`. Con una compilación existente, `python3 scripts/test-verano.py --player build/StandaloneLinux64` también comprueba el tablero, el deshacer, la victoria y la supervivencia dentro del ejecutable.

### Compilar en GitHub Actions

El workflow [Ejecutable Linux](.github/workflows/linux.yml) compila y prueba verano y la LAN al subir cambios de `tierra/` o de los scripts a `master` o a la rama de trabajo de Arena. También se puede lanzar manualmente desde **Actions → Ejecutable Linux → Run workflow** cuando el workflow esté en la rama predeterminada del repositorio.

Para usar el workflow, configura los secretos de Actions en el repositorio (no los pongas en el código ni los envíes por chat):

- Licencia Personal: `UNITY_LICENSE` (contenido del archivo `.ulf`), `UNITY_EMAIL` y `UNITY_PASSWORD`. También se acepta `UNITY_LICENCE` como alias de `UNITY_LICENSE`.
- Licencia Pro/Plus: `UNITY_SERIAL`, `UNITY_EMAIL` y `UNITY_PASSWORD`.

Si la compilación termina correctamente, descarga el artefacto `tierra-linux-x86_64` desde la ejecución de Actions. GitHub lo descarga como ZIP; extráelo para obtener el `.tar.gz` y el `.sha256`. Puedes verificar la suma con `sha256sum -c tierra-linux-x86_64.tar.gz.sha256` antes de extraer el juego.
