#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd -P)
PROJECT="$ROOT/tierra"
BUILD_DIR="$ROOT/build/StandaloneLinux64"
DIST_DIR=${DIST_DIR:-"$ROOT/dist"}
LOG_FILE="$ROOT/build/unity-linux.log"
PACKAGE_NAME=lhorta-linux-x86_64
STAGING=''
trap 'if [[ -n $STAGING ]]; then rm -rf -- "$STAGING"; fi' EXIT

usage() {
    cat <<'EOF'
Uso: ./scripts/build-linux.sh [--package-only DIRECTORIO]

Sin opciones: compila L'horta para Linux x86_64 y crea un .tar.gz en dist/.
--package-only DIRECTORIO: empaqueta una compilación ya realizada (sin Unity).

Variables opcionales:
  UNITY_EDITOR  Ruta al ejecutable del editor, p. ej. /opt/unity/Editor/Unity
  DIST_DIR      Directorio de salida (por defecto: dist/ en la raíz del repositorio)
EOF
}

fail() {
    printf 'Error: %s\n' "$*" >&2
    exit 1
}

find_unity() {
    if [[ -n ${UNITY_EDITOR:-} ]]; then
        [[ -x $UNITY_EDITOR ]] || fail "UNITY_EDITOR no es ejecutable: $UNITY_EDITOR"
        printf '%s\n' "$UNITY_EDITOR"
        return
    fi

    local version candidate
    version=$(sed -n 's/^m_EditorVersion: //p' "$PROJECT/ProjectSettings/ProjectVersion.txt")
    [[ -n $version ]] || fail 'No se pudo leer la versión de Unity del proyecto.'

    for candidate in \
        "$HOME/Unity/Hub/Editor/$version/Editor/Unity" \
        "$HOME/Unity/Hub/Editor/$version/Unity" \
        "/opt/unity/Editor/Unity" \
        "/opt/Unity/Editor/Unity" \
        "/opt/unity/editors/$version/Editor/Unity" \
        "$(command -v Unity || true)" \
        "$(command -v unity-editor || true)"; do
        if [[ -n $candidate && -x $candidate ]]; then
            printf '%s\n' "$candidate"
            return
        fi
    done

    fail "No se encontró Unity $version. Instálalo con el módulo Linux Build Support o define UNITY_EDITOR=/ruta/al/editor/Unity."
}

validate_build() {
    local source=$1 candidate data executable
    local -a header

    for candidate in "$source/lhorta.x86_64" "$source/lhorta" "$source/tierra.x86_64" "$source/tierra"; do
        if [[ -f $candidate ]]; then
            executable=$candidate
            break
        fi
    done
    [[ -n ${executable:-} ]] || fail "No se encontró el ejecutable en $source (se esperaba lhorta.x86_64)."

    for candidate in "$source/lhorta_Data" "$source/lhorta.x86_64_Data" "$source/tierra_Data" "$source/tierra.x86_64_Data"; do
        if [[ -d $candidate && -f $candidate/boot.config ]]; then
            data=$candidate
            break
        fi
    done
    [[ -n ${data:-} ]] || fail "No se encontró lhorta_Data/boot.config en $source. No se debe distribuir el ejecutable solo."
    [[ -f $source/UnityPlayer.so ]] || fail "Falta UnityPlayer.so en $source."

    read -r -a header <<< "$(od -An -v -tu1 -N20 -w20 "$executable")"
    if [[ ${#header[@]} -lt 20 || ${header[0]} != 127 || ${header[1]} != 69 ||
          ${header[2]} != 76 || ${header[3]} != 70 || ${header[4]} != 2 ||
          ${header[5]} != 1 || ${header[18]} != 62 || ${header[19]} != 0 ]]; then
        fail 'El ejecutable no es un ELF Linux de 64 bits x86_64.'
    fi
    basename -- "$executable"
}

package_build() {
    local source=$1 archive executable
    [[ -d $source ]] || fail "No existe el directorio de compilación: $source"
    source=$(cd -- "$source" && pwd -P)
    executable=$(validate_build "$source") || return 1
    mkdir -p -- "$DIST_DIR"
    DIST_DIR=$(cd -- "$DIST_DIR" && pwd -P)
    archive="$DIST_DIR/$PACKAGE_NAME.tar.gz"
    STAGING=$(mktemp -d "$DIST_DIR/.lhorta-package.XXXXXX")
    mkdir -p -- "$STAGING/$PACKAGE_NAME"
    cp -a -- "$source/." "$STAGING/$PACKAGE_NAME/"
    chmod a+x -- "$STAGING/$PACKAGE_NAME/$executable"

    cat > "$STAGING/$PACKAGE_NAME/jugar.sh" <<'EOF'
#!/bin/sh
set -eu
DIR=$(CDPATH='' cd -- "$(dirname -- "$0")" && pwd)
if [ -x "$DIR/lhorta.x86_64" ]; then
    exec "$DIR/lhorta.x86_64" "$@"
fi
if [ -x "$DIR/lhorta" ]; then
    exec "$DIR/lhorta" "$@"
fi
if [ -x "$DIR/tierra.x86_64" ]; then
    exec "$DIR/tierra.x86_64" "$@"
fi
if [ -x "$DIR/tierra" ]; then
    exec "$DIR/tierra" "$@"
fi
printf '%s\n' "No se encontró el ejecutable de L'horta." >&2
exit 1
EOF
    chmod 755 "$STAGING/$PACKAGE_NAME/jugar.sh"

    tar -czf "$STAGING/$PACKAGE_NAME.tar.gz" -C "$STAGING" "$PACKAGE_NAME"
    mv -f -- "$STAGING/$PACKAGE_NAME.tar.gz" "$archive"
    (cd -- "$DIST_DIR" && sha256sum "$PACKAGE_NAME.tar.gz" > "$PACKAGE_NAME.tar.gz.sha256")
    printf 'Paquete: %s\nSHA-256: %s.sha256\n' "$archive" "$archive"
}

case ${1:-} in
    -h|--help)
        usage
        exit 0
        ;;
    --package-only)
        [[ $# == 2 ]] || { usage >&2; exit 2; }
        package_build "$2"
        ;;
    '')
        editor=$(find_unity)
        mkdir -p -- "$ROOT/build"
        rm -rf -- "$BUILD_DIR"
        mkdir -p -- "$BUILD_DIR"
        printf 'Compilando con %s...\n' "$editor"
        if ! "$editor" -batchmode -nographics -quit \
            -projectPath "$PROJECT" -buildTarget StandaloneLinux64 \
            -executeMethod PuzleCultivos.Build.LinuxBuild.Build \
            -customBuildPath "$BUILD_DIR/lhorta.x86_64" -logFile "$LOG_FILE"; then
            [[ ! -f $LOG_FILE ]] || tail -n 60 "$LOG_FILE" >&2
            fail 'Unity no pudo compilar el juego.'
        fi
        if ! package_build "$BUILD_DIR"; then
            [[ ! -f $LOG_FILE ]] || tail -n 60 "$LOG_FILE" >&2
            exit 1
        fi
        ;;
    *)
        usage >&2
        exit 2
        ;;
esac
