#!/usr/bin/env bash
# Huskety – Build-Skript fuer App und Server.
# Aufruf: ./build.sh [all|style|test|arch|format|run|server|android|package|help]
set -euo pipefail
 
cd "$(dirname "$0")"
 
readonly SOLUTION="Huskety.sln"
readonly FILTER="artifacts/Huskety.build.slnf"
readonly XAML_CONFIG="Settings.XamlStyler"
readonly DESKTOP_PROJECT="src/Huskety.App.Desktop"
readonly ANDROID_PROJECT="src/Huskety.App.Android"
readonly ARCH_TESTS="tests/Huskety.ArchitectureTests"
readonly CONFIGURATION="${CONFIGURATION:-Release}"
 
step() { printf '\n\033[1;34m==> %s\033[0m\n' "$*"; }
warn() { printf '\033[1;33mWarnung: %s\033[0m\n' "$*" >&2; }
fail() { printf '\033[1;31mFehler: %s\033[0m\n' "$*" >&2; exit 1; }
 
require() {
    command -v "$1" >/dev/null 2>&1 || fail "'$1' wurde nicht gefunden. $2"
}
 
has_android_workload() {
    dotnet workload list 2>/dev/null | grep -q '^ *android'
}
 
has_docker() {
    command -v docker >/dev/null 2>&1 && docker info >/dev/null 2>&1
}
 
# Schreibt einen Solution-Filter mit allen Projekten aus src/ und tests/.
# Ohne Android-Workload wird die Android-App ausgelassen, damit App-Desktop
# und Server trotzdem gebaut und getestet werden koennen.
write_filter() {
    local projects
    projects=$(find src tests -name '*.csproj' | sort)
    if ! has_android_workload; then
        warn "Android-Workload fehlt, ${ANDROID_PROJECT} wird uebersprungen (dotnet workload install android)."
        projects=$(grep -v "^${ANDROID_PROJECT}/" <<<"$projects" || true)
    fi
    [[ -n "$projects" ]] || fail "Keine Projekte unter src/ oder tests/ gefunden."
 
    mkdir -p "$(dirname "$FILTER")"
    {
        printf '{\n  "solution": {\n    "path": "../%s",\n    "projects": [\n' "$SOLUTION"
        sed 's|.*|      "&"|' <<<"$projects" | sed '$!s/$/,/'
        printf '    ]\n  }\n}\n'
    } >"$FILTER"
}
 
restore() {
    step "Restore"
    dotnet tool restore
    write_filter
    dotnet restore "$FILTER"
}
 
check_style() {
    step "Code-Style pruefen"
    dotnet format "$FILTER" --verify-no-changes --no-restore
    step "XAML-Style pruefen"
    dotnet tool run xstyler --recursive --directory src --config "$XAML_CONFIG" --passive
}
 
build() {
    step "Build ($CONFIGURATION)"
    dotnet build "$FILTER" --configuration "$CONFIGURATION" --no-restore
}
 
run_tests() {
    step "Tests"
    if ! has_docker; then
        warn "Docker laeuft nicht. Server-Integrationstests mit PostgreSQL (Testcontainers) werden fehlschlagen."
    fi
    dotnet test "$FILTER" --configuration "$CONFIGURATION" --no-build
}
 
run_arch_tests() {
    step "Architektur-, Clean-Code- und XAML-Regeltests"
    dotnet test "$ARCH_TESTS" --configuration "$CONFIGURATION"
}
 
format_all() {
    restore
    step "Code formatieren"
    dotnet format "$FILTER" --no-restore
    step "XAML formatieren"
    dotnet tool run xstyler --recursive --directory src --config "$XAML_CONFIG"
}
 
run_app() {
    step "Desktop-App starten"
    if [[ "$(uname -s)" == "Darwin" ]]; then
        # Dock-Name und -Symbol gibt es nur aus dem App-Bundle, das der Build anlegt (siehe Desktop-csproj).
        dotnet build "$DESKTOP_PROJECT" --configuration Debug
        exec "$DESKTOP_PROJECT/bin/Debug/macOS/Huskety.app/Contents/MacOS/Huskety.App.Desktop"
    fi
    dotnet run --project "$DESKTOP_PROJECT"
}
 
run_server() {
    require docker "Docker wird fuer den Server gebraucht."
    has_docker || fail "Docker ist installiert, laeuft aber nicht."
    step "Server mit PostgreSQL starten (Strg+C beendet)"
    docker compose up --build
}
 
build_android() {
    has_android_workload || fail "Android-Workload fehlt: dotnet workload install android"
    step "Android-App bauen"
    dotnet publish "$ANDROID_PROJECT" --configuration Release
    step "APK-Dateien"
    find "$ANDROID_PROJECT/bin/Release" -name '*-Signed.apk' -print
}
 
# Signiert mit dem Release-Schluessel, wenn ANDROID_KEYSTORE gesetzt ist, sonst mit dem Debug-Schluessel.
# Das Passwort liest MSBuild selbst aus der Umgebung, damit es weder in der Prozessliste noch im Log steht.
package_android() {
    local version="$1" output="$2"
    local options=(--configuration Release "-p:Version=$version" "-p:ApplicationVersion=${VERSION_CODE:-1}")
    has_android_workload || fail "Android-Workload fehlt: dotnet workload install android"
    if [[ -n "${ANDROID_KEYSTORE:-}" ]]; then
        [[ -n "${ANDROID_KEYSTORE_PASSWORD:-}" ]] || fail "ANDROID_KEYSTORE_PASSWORD fehlt."
        options+=(-p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$ANDROID_KEYSTORE"
            "-p:AndroidSigningKeyAlias=${ANDROID_KEY_ALIAS:-huskety}"
            -p:AndroidSigningStorePass=env:ANDROID_KEYSTORE_PASSWORD
            -p:AndroidSigningKeyPass=env:ANDROID_KEYSTORE_PASSWORD)
    else
        warn "ANDROID_KEYSTORE fehlt, das APK ist nur mit dem Debug-Schluessel signiert und nicht zum Verteilen."
    fi
    dotnet publish "$ANDROID_PROJECT" "${options[@]}"
    cp "$ANDROID_PROJECT"/bin/Release/net*-android/publish/*-Signed.apk "$output/Huskety-$version-android.apk"
}

# Das App-Bundle legt der Build an (siehe Desktop-csproj). Ohne Signatur ueber das ganze Bundle meldet
# macOS die App nach dem Herunterladen als beschaedigt; "-" signiert ohne Apple-Zertifikat.
package_macos() {
    local rid="$1" version="$2" stage="$3"
    [[ "$(uname -s)" == "Darwin" ]] || fail "macOS-Pakete lassen sich nur auf macOS bauen."
    dotnet build "$DESKTOP_PROJECT" --configuration Release --runtime "$rid" --self-contained "-p:Version=$version"
    ditto "$DESKTOP_PROJECT/bin/Release/macOS/Huskety.app" "$stage/Huskety.app"
    codesign --force --deep --sign - "$stage/Huskety.app"
    codesign --verify --deep --strict "$stage/Huskety.app"
}

package_desktop() {
    local rid="$1" version="$2" output="$3"
    local name="Huskety-$version-${rid/osx/macos}"
    local stage="artifacts/stage/$name"
    rm -rf "$stage"
    mkdir -p "$stage"
    if [[ "$rid" == osx-* ]]; then
        package_macos "$rid" "$version" "$stage"
    else
        dotnet publish "$DESKTOP_PROJECT" --configuration Release --runtime "$rid" --self-contained \
            "-p:Version=$version" --output "$stage"
    fi
    cp LICENSE THIRD_PARTY_NOTICES.md "$stage/"
    case "$rid" in
        osx-*)   ditto -c -k --keepParent "$stage" "$output/$name.zip" ;;
        win-*)   (cd artifacts/stage && zip -qr - "$name") >"$output/$name.zip" ;;
        linux-*) tar -czf "$output/$name.tar.gz" -C artifacts/stage "$name" ;;
    esac
}

# Baut ein Paket zum Verteilen nach artifacts/release. Ohne Version gilt die aus Directory.Build.props.
package() {
    local target="${1:-}" version="${2:-}"
    local output="artifacts/release"
    [[ -n "$version" ]] || version=$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' Directory.Build.props)
    mkdir -p "$output"
    step "Paket $target, Version $version"
    case "$target" in
        android) package_android "$version" "$output" ;;
        win-x64|linux-x64|linux-arm64|osx-x64|osx-arm64) package_desktop "$target" "$version" "$output" ;;
        *) fail "Unbekanntes Ziel '$target'. Erlaubt: android, win-x64, linux-x64, linux-arm64, osx-x64, osx-arm64" ;;
    esac
    ls -lh "$output"
}

usage() {
    sed -n '2,3p' "$0" | sed 's/^# \{0,1\}//'
    cat <<'EOF'
 
  (ohne)    Komplett: restore, Code-Style, XAML-Style, Build, alle Tests
  style     Nur dotnet format --verify-no-changes + XamlStyler
  test      Build + alle Tests
  arch      Nur Architektur-/Clean-Code-/XAML-Regeltests
  format    Code und XAML automatisch formatieren
  run       Desktop-App starten
  server    Server mit PostgreSQL per docker compose starten
  android   Android-App bauen (APK)
  package   Paket zum Verteilen: package <ziel> [version], z. B. package linux-x64 1.2.3
EOF
}
 
main() {
    case "${1:-all}" in
        help|-h|--help) usage; return ;;
    esac
    require dotnet "Bitte das .NET SDK installieren."
    case "${1:-all}" in
        all)     restore; check_style; build; run_tests ;;
        style)   restore; check_style ;;
        test)    restore; build; run_tests ;;
        arch)    restore; run_arch_tests ;;
        format)  format_all ;;
        run)     run_app ;;
        server)  run_server ;;
        android) build_android ;;
        package) package "${2:-}" "${3:-}" ;;
        *) usage; fail "Unbekannter Befehl: $1" ;;
    esac
    step "Fertig"
}
 
main "$@"
 