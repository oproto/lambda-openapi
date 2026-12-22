#!/bin/sh
# Check the dependencies between the packages of one release.
#
# Usage: check-package-dependencies.sh <packages-dir> <version>
#
# For every <packages-dir>/*.nupkg the script reads the nuspec and collects every
# <dependency> whose id is Oproto.Lambda.OpenApi or starts with Oproto.Lambda.OpenApi.
# Each one must
#   1. have the released <version> (the exact range "[1.2.0]" and the minimum range
#      "[1.2.0, )" are read as "1.2.0"; any other range is compared as written), and
#   2. exist as <id>.<version>.nupkg in <packages-dir>.
# The second rule catches a package that references a project which is not packed
# (IsPackable=false), which would make the published package impossible to install.
# A package may have one dependency group per target framework, so the same
# dependency can appear several times; all of them are checked.
# Exits 1 on the first problem, 2 on a usage error.
set -eu

if [ "$#" -ne 2 ]; then
  echo "Usage: $0 <packages-dir> <version>" >&2
  exit 2
fi
packages_dir=$1
VERSION=$2

work=$(mktemp -d "${TMPDIR:-/tmp}/check-package-dependencies.XXXXXX")
trap 'rm -rf "$work"' EXIT HUP INT TERM

# Prints "<id> <version>" for every Oproto.Lambda.OpenApi dependency in a nuspec.
# Newlines are turned into spaces first, so an element that spans lines is found too.
dependencies() {
  tr '\r\n' '  ' < "$1" \
    | grep -o '<dependency [^>]*>' \
    | sed -n 's/.* id="\(Oproto\.Lambda\.OpenApi[^"]*\)".* version="\([^"]*\)".*/\1 \2/p' \
    | sed -e 's/ \[\([^],]*\)\]$/ \1/' -e 's/ \[\([^],]*\), *)$/ \1/' \
    || true
}

echo "📦 Validating package dependencies for version: $VERSION"

found=0
for package_file in "$packages_dir"/*.nupkg; do
  [ -f "$package_file" ] || continue
  found=1
  name=$(basename "$package_file")
  echo "Checking $name..."

  rm -rf "${work:?}/nuspec"
  mkdir -p "$work/nuspec"
  unzip -q -o "$package_file" '*.nuspec' -d "$work/nuspec" || true
  nuspec_file=$(find "$work/nuspec" -maxdepth 1 -name '*.nuspec' | head -n 1)
  if [ -z "$nuspec_file" ]; then
    echo "  ❌ ERROR: no nuspec found in $name"
    exit 1
  fi

  dependencies "$nuspec_file" > "$work/deps.txt"
  if [ ! -s "$work/deps.txt" ]; then
    echo "  No Oproto.Lambda.OpenApi dependencies"
    continue
  fi

  while IFS=' ' read -r dep_id dep_version; do
    echo "  Found dependency: $dep_id $dep_version"
    if [ "$dep_version" != "$VERSION" ]; then
      echo "  ❌ ERROR: Dependency version mismatch! Expected $VERSION but got $dep_version"
      exit 1
    fi
    if [ ! -f "$packages_dir/$dep_id.$VERSION.nupkg" ]; then
      echo "  ❌ ERROR: $dep_id $VERSION is not among the packed packages, so $name could not be installed"
      echo "     Make the project packable, or reference it without a package dependency."
      exit 1
    fi
  done < "$work/deps.txt"
  echo "  ✅ Dependencies match: $VERSION"
done

if [ "$found" -eq 0 ]; then
  echo "❌ ERROR: no .nupkg files found in $packages_dir"
  exit 1
fi

echo "✅ All package dependencies validated"
