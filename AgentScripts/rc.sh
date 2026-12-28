#!/usr/bin/env bash
# Recompiles the project's scripts in the open Editor and prints the result.
unity command asset refresh --timeout 120 >/dev/null 2>&1
unity command script recompile >/dev/null 2>&1
for i in $(seq 1 60); do
  s=$(unity command script recompile_status --format json 2>/dev/null)
  echo "$s" | grep -qE '"status": ?"(completed|up_to_date)"' && break
  sleep 2
done
echo "$s" | grep -oE '"(failed|compilationFailed)": ?[a-z]*|"errors": ?\[[^]]+\]'
