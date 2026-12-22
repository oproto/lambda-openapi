#!/bin/sh
# Tests for .github/scripts/check-package-dependencies.sh.
# Usage: scripts/test-package-dependency-check.sh
# Needs a POSIX shell, zip and unzip. Exit status 0 when every case passes.
set -u

root=$(CDPATH='' cd -- "$(dirname -- "$0")/.." && pwd)
script="$root/.github/scripts/check-package-dependencies.sh"
work=$(mktemp -d "${TMPDIR:-/tmp}/pkg-dep-test.XXXXXX") || exit 1
trap 'rm -rf "$work"' EXIT HUP INT TERM
passed=0
failed=0

# make_pkg <dir> <id> <version> <dependencies xml>
make_pkg() {
  mkdir -p "$1" "$work/build"
  rm -rf "${work:?}/build/"*
  printf '<?xml version="1.0"?>\n<package><metadata><id>%s</id><version>%s</version>\n<dependencies>%s</dependencies>\n</metadata></package>\n' \
    "$2" "$3" "$4" > "$work/build/$2.nuspec"
  (cd "$work/build" && zip -q "$1/$2.$3.nupkg" "$2.nuspec")
}

# expect <name> <expected status 0|1> <expected output text or ""> <dir> <version>
expect() {
  out=$(sh "$script" "$4" "$5" 2>&1)
  status=$?
  if [ "$status" -eq "$2" ]; then
    if [ -z "$3" ] || printf '%s' "$out" | grep -q "$3"; then
      passed=$((passed + 1)); printf 'ok   %s\n' "$1"; return
    fi
  fi
  failed=$((failed + 1)); printf 'FAIL %s (status %s)\n%s\n' "$1" "$status" "$out"
}

d="$work/ok"
make_pkg "$d" Oproto.Lambda.OpenApi 1.3.0 ''
make_pkg "$d" Oproto.Lambda.OpenApi.Merge 1.3.0 '<group targetFramework="net8.0"><dependency id="Oproto.Lambda.OpenApi" version="1.3.0" /><dependency id="Newtonsoft.Json" version="13.0.1" /></group><group targetFramework="net10.0"><dependency id="Oproto.Lambda.OpenApi" version="1.3.0" /></group>'
expect "matching versions pass" 0 "All package dependencies validated" "$d" 1.3.0

d="$work/range"
make_pkg "$d" Oproto.Lambda.OpenApi 1.3.0 ''
make_pkg "$d" Oproto.Lambda.OpenApi.Merge 1.3.0 '<dependency id="Oproto.Lambda.OpenApi" version="[1.3.0, )" />'
expect "minimum range is read as the version" 0 "" "$d" 1.3.0

d="$work/mismatch"
make_pkg "$d" Oproto.Lambda.OpenApi 1.3.0 ''
make_pkg "$d" Oproto.Lambda.OpenApi.Merge 1.3.0 '<dependency id="Oproto.Lambda.OpenApi" version="1.2.0" />'
expect "version mismatch fails" 1 "Expected 1.3.0 but got 1.2.0" "$d" 1.3.0

d="$work/mismatch-second-group"
make_pkg "$d" Oproto.Lambda.OpenApi 1.3.0 ''
make_pkg "$d" Oproto.Lambda.OpenApi.Merge 1.3.0 '<group targetFramework="net8.0"><dependency id="Oproto.Lambda.OpenApi" version="1.3.0" /></group><group targetFramework="net10.0"><dependency id="Oproto.Lambda.OpenApi" version="1.2.0" /></group>'
expect "a mismatch in the second group fails" 1 "got 1.2.0" "$d" 1.3.0

d="$work/unpacked"
make_pkg "$d" Oproto.Lambda.OpenApi.Merge.Cdk 1.3.0 '<dependency id="Oproto.Lambda.OpenApi.Merge.Lambda" version="1.3.0" />'
expect "dependency on a package that was not packed fails" 1 "not among the packed packages" "$d" 1.3.0

d="$work/external"
make_pkg "$d" Oproto.Lambda.OpenApi.Merge 1.3.0 '<dependency id="Microsoft.OpenApi.Readers" version="1.6.22" />'
expect "external dependencies are ignored" 0 "" "$d" 1.3.0

mkdir -p "$work/empty"
expect "an empty directory fails" 1 "no .nupkg files" "$work/empty" 1.3.0

printf '\n%s passed, %s failed\n' "$passed" "$failed"
[ "$failed" -eq 0 ]
