#!/usr/bin/env bash
# Checks the tests themselves, not the system: every simulated weakness must make at least one test fail,
# and the reference model must pass everything except the guard test G00.
set -euo pipefail
cd "$(dirname "$0")"
dotnet build -v q >/dev/null
failed() { AVTAL_TEST_TARGET=$1 dotnet test --no-build --logger "console;verbosity=normal" 2>&1 \
  | grep -E "^\s+Failed " | sed -E 's/.*AccessTests\.AccessTests\.//; s/ \[.*//; s/\(.*//' | grep -v '^G00_' | sort -u | tr '\n' ' ' || true; }
status=0
ref=$(failed sim-reference)
if [ -n "$ref" ]; then echo "FEL: referensmodellen underkänns av: $ref"; status=1; else echo "OK  referensmodellen: bara G00 faller"; fi
defects=$(grep -oE '^\s+[A-Za-z]+ = 1L << [0-9]+' AccessTests/Simulation/InMemoryTarget.cs | awk '{print $1}')
for d in $defects; do
  f=$(failed "sim-defect:$d")
  if [ -z "$f" ]; then echo "FEL: ingen test upptäcker $d"; status=1; else echo "OK  $d -> $f"; fi
done
exit $status
