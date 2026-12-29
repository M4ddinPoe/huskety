#!/usr/bin/env bash
# Zerlegt einen Release-Tag und gibt Zeilen fuer $GITHUB_OUTPUT aus.
# Aufruf: release-version.sh v1.2.3 | v1.2.3-rc.1
#
#   version       Version ohne "v"
#   version_code  Android-Versionsnummer, steigt mit jeder Version: 1.2.3-rc.1 < 1.2.3-rc.2 < 1.2.3 < 1.2.4
#   prerelease    true bei -rc.N
#
# Andere Schreibweisen werden abgelehnt, weil sich daraus keine eindeutig steigende Android-Nummer ergibt.
set -euo pipefail

tag="${1:-}"
number='(0|[1-9][0-9]?)'
if ! [[ "$tag" =~ ^v(0|[1-9][0-9]{0,2})\.${number}\.${number}(-rc\.([1-9][0-9]?))?$ ]]; then
  echo "Ungueltiger Release-Tag '$tag'. Erlaubt sind v1.2.3 und v1.2.3-rc.1 (Minor und Patch bis 99, rc bis 98)." >&2
  exit 1
fi

major="${BASH_REMATCH[1]}"
minor="${BASH_REMATCH[2]}"
patch="${BASH_REMATCH[3]}"
candidate="${BASH_REMATCH[5]:-}"
if [ "$candidate" = 99 ]; then
  echo "Ungueltiger Release-Tag '$tag': 99 ist fuer die fertige Version reserviert." >&2
  exit 1
fi

echo "version=${tag#v}"
echo "version_code=$((major * 1000000 + minor * 10000 + patch * 100 + ${candidate:-99}))"
if [ -n "$candidate" ]; then echo "prerelease=true"; else echo "prerelease=false"; fi
