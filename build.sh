#!/usr/bin/env bash
# Huskety – Build-Skript fuer App und Server.
# Aufruf: ./build.sh [all|style|test|arch|format|run|server|android|help]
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
        *) usage; fail "Unbekannter Befehl: $1" ;;
    esac
    step "Fertig"
}
 
main "$@"
 