#!/usr/bin/env bash
set -euo pipefail

# Fails when unresolved Git merge-conflict markers are committed.
# Keep the tracked-file list from Git so build artifacts and local caches are ignored.
if git grep -n -E '^(<<<<<<<|=======|>>>>>>>)' -- . ':!scripts/check-conflict-markers.sh'; then
  echo "Unresolved merge-conflict markers were found. Resolve them before merging." >&2
  exit 1
fi

echo "No unresolved merge-conflict markers found."
