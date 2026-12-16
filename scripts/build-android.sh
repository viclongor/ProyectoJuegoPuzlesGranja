#!/usr/bin/env bash
set -euo pipefail

ROOT=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd -P)
PROJECT="$ROOT/tierra"
BUILD_DIR="$ROOT/build/Android"
APK="$BUILD_DIR/lhorta.apk"
DIST_DIR=${DIST_DIR:-"$ROOT/dist"}
LOG_FILE="$ROOT/build/unity-android.log"
PACKAGE_NAME=lhorta-android-arm64.apk

usage() {
    cat <<'EOF'
Uso: ./scripts/build-android.sh [--package-only APK]

Sin opciones: compila L'horta para Android ARM64 y copia el APK a dist/.
--package-only APK: valida y copia un APK ya compilado (sin Unity).

Variables opcionales:
  UNITY_EDITOR  Ruta al ejecutable del editor, p. ej. /opt/unity/Editor/Unity
  DIST_DIR      Directorio de salida (por defecto: dist/ en la raíz del repositorio)
EOF
}

fail() { printf 'Error: %s\n' "$*" >&2; exit 1; }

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
        if [[ -n $candidate && -x $candidate ]]; then printf '%s\n' "$candidate"; return; fi
    done
    fail "No se encontró Unity $version. Instala Android Build Support o define UNITY_EDITOR."
}

package_build() {
    local source=$1
    python3 "$ROOT/scripts/check-android.py" "$source"
    mkdir -p -- "$DIST_DIR"
    DIST_DIR=$(cd -- "$DIST_DIR" && pwd -P)
    cp -- "$source" "$DIST_DIR/$PACKAGE_NAME"
    (cd -- "$DIST_DIR" && sha256sum "$PACKAGE_NAME" > "$PACKAGE_NAME.sha256")
    printf 'APK: %s\nSHA-256: %s.sha256\n' "$DIST_DIR/$PACKAGE_NAME" "$DIST_DIR/$PACKAGE_NAME"
}

case ${1:-} in
    -h|--help) usage ;;
    --package-only)
        [[ $# == 2 ]] || { usage >&2; exit 2; }
        package_build "$2"
        ;;
    '')
        editor=$(find_unity)
        mkdir -p -- "$BUILD_DIR"
        rm -f -- "$APK"
        printf 'Compilando Android ARM64 con %s...\n' "$editor"
        if ! "$editor" -batchmode -nographics -quit -projectPath "$PROJECT" -buildTarget Android \
            -executeMethod PuzleCultivos.Build.AndroidBuild.Build -customBuildPath "$APK" -logFile "$LOG_FILE"; then
            [[ ! -f $LOG_FILE ]] || tail -n 60 "$LOG_FILE" >&2
            fail 'Unity no pudo compilar el APK.'
        fi
        package_build "$APK"
        ;;
    *) usage >&2; exit 2 ;;
esac
