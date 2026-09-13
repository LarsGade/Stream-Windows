#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
output_dir="$project_dir/dist/linux-wine-x64"

if ! command -v wine >/dev/null 2>&1; then
  echo "Wine er ikke installeret. Installér det først, f.eks.: sudo apt install wine64" >&2
  exit 1
fi

dotnet publish "$project_dir/IPTVPlayer.csproj" \
  --configuration Release \
  --runtime win-x64 \
  --self-contained true \
  -p:StreamTarget=Windows \
  -p:EnableWindowsTargeting=true \
  --output "$output_dir"

cat > "$output_dir/Stream" <<'EOF'
#!/usr/bin/env bash
set -euo pipefail
app_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
exec wine "$app_dir/Stream.exe" "$@"
EOF
chmod +x "$output_dir/Stream"

echo "Den grafiske Linux/Wine-version er bygget: $output_dir/Stream"
