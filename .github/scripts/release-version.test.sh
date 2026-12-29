#!/usr/bin/env bash
# Test fuer release-version.sh: gueltige Tags werden zerlegt, alles andere wird abgelehnt.
set -euo pipefail

script="$(dirname "$(readlink -f "$0")")/release-version.sh"
failed=0

check() { # Tag, erwartet ("version code prerelease" oder ABGELEHNT)
  local actual
  if actual="$(bash "$script" "$1" 2>/dev/null)"; then
    actual="$(sed 's/^[^=]*=//' <<<"$actual" | paste -sd ' ' -)"
  else
    actual=ABGELEHNT
  fi
  if [ "$actual" != "$2" ]; then
    echo "FAIL '$1': erwartet '$2', war '$actual'"
    failed=1
  else
    echo "ok   '$1'"
  fi
}

check "v0.1.0" "0.1.0 10099 false"
check "v1.2.3-rc.1" "1.2.3-rc.1 1020301 true"
check "v1.2.3-rc.98" "1.2.3-rc.98 1020398 true"
check "v1.2.3" "1.2.3 1020399 false"
check "v1.2.4-rc.1" "1.2.4-rc.1 1020401 true"
check "v999.99.99" "999.99.99 999999999 false"
check "" ABGELEHNT
check "1.2.3" ABGELEHNT
check "v1.2" ABGELEHNT
check "v1.02.3" ABGELEHNT
check "v1.100.0" ABGELEHNT
check "v1.2.3-beta.1" ABGELEHNT
check "v1.2.3-rc.0" ABGELEHNT
check "v1.2.3-rc.99" ABGELEHNT
check 'v1.2.3;echo x' ABGELEHNT

exit "$failed"
