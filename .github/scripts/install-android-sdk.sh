#!/usr/bin/env bash
# Richtet Android SDK und JDK fuer den Android-Build ein, wenn der Runner keines mitbringt (homeserver).
# GitHub-Runner haben beides vorinstalliert, dort passiert nichts. Ohne SDK bricht der Build mit XA5300 ab.
# Ohne Android-Workload laesst build.sh das Android-Projekt aus, dann ist auch kein SDK noetig.
# Das Target InstallAndroidDependencies laedt genau die Versionen, die das Projekt braucht, und
# ueberspringt bereits vorhandene. Aufruf aus dem Hauptordner des Repos.
set -euo pipefail

project="src/Huskety.App.Android/Huskety.App.Android.csproj"
sdk_dir="${ANDROID_SDK_DIR:-$HOME/.huskety-android/sdk}"
jdk_dir="${ANDROID_JDK_DIR:-$HOME/.huskety-android/jdk}"

if [ -n "${ANDROID_HOME:-}" ] && [ -d "$ANDROID_HOME" ]; then
  echo "Android SDK vorhanden: $ANDROID_HOME"
  exit 0
fi

# Zuweisung statt Pipe: grep -q wuerde dotnet mit SIGPIPE beenden (pipefail).
workloads=$(dotnet workload list)
if ! grep -q '^ *android' <<<"$workloads"; then
  echo "Android-Workload nicht installiert, Android SDK wird nicht gebraucht."
  exit 0
fi

mkdir -p "$sdk_dir" "$jdk_dir"
dotnet build "$project" -t:InstallAndroidDependencies \
  -p:AndroidSdkDirectory="$sdk_dir" \
  -p:JavaSdkDirectory="$jdk_dir" \
  -p:AcceptAndroidSdkLicenses=True

# Fuer die folgenden Schritte des Jobs.
{
  echo "ANDROID_HOME=$sdk_dir"
  echo "JAVA_HOME=$jdk_dir"
} >> "${GITHUB_ENV:-/dev/stdout}"
