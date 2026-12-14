# ProyectoJuegoPuzlesGranja

Proyecto Unity del juego en [`tierra/`](tierra/). Versión del editor: **6000.6.9f1**.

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

### Supervivencia online

El modo online está incluido en las compilaciones de Linux. Usa **Multiplayer Services** (sesiones y Relay) y **Netcode for GameObjects**; los paquetes y el símbolo `PUZLE_ONLINE` ya están configurados en el proyecto. No hace falta instalarlos manualmente para jugar el ejecutable.

1. Abre **Supervivencia online** y escribe tu nombre.
2. El anfitrión pulsa **Crear sala nueva** y comparte el código que aparece.
3. Los demás escriben su nombre y el código, y pulsan **Unirse**. El anfitrión puede empezar cuando estén listos.

Se necesita conexión a Internet. Si aparece un error al crear o unirse a una sala, comprueba que el proyecto de Unity Cloud asociado al juego tenga habilitados **Authentication** (inicio de sesión anónimo) y **Multiplayer/Relay**. El ID del proyecto ya está en `tierra/ProjectSettings/ProjectSettings.asset`; no se necesita una clave en el ejecutable.

### Compilar en GitHub Actions

El workflow [Ejecutable Linux](.github/workflows/linux.yml) compila al subir cambios de `tierra/` o del script a `master` o a la rama de trabajo de Arena. También se puede lanzar manualmente desde **Actions → Ejecutable Linux → Run workflow** cuando el workflow esté en la rama predeterminada del repositorio.

Para usar el workflow, configura los secretos de Actions en el repositorio (no los pongas en el código ni los envíes por chat):

- Licencia Personal: `UNITY_LICENSE` (contenido del archivo `.ulf`), `UNITY_EMAIL` y `UNITY_PASSWORD`. También se acepta `UNITY_LICENCE` como alias de `UNITY_LICENSE`.
- Licencia Pro/Plus: `UNITY_SERIAL`, `UNITY_EMAIL` y `UNITY_PASSWORD`.

Si la compilación termina correctamente, descarga el artefacto `tierra-linux-x86_64` desde la ejecución de Actions. GitHub lo descarga como ZIP; extráelo para obtener el `.tar.gz` y el `.sha256`. Puedes verificar la suma con `sha256sum -c tierra-linux-x86_64.tar.gz.sha256` antes de extraer el juego.
