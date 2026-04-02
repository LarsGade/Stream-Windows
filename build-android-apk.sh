#!/usr/bin/env bash
set -euo pipefail

PROJECT="AndroidApp/IPTVPlayer.Android.csproj"
CONFIGURATION="${1:-Release}"


echo "Publishing $PROJECT ($CONFIGURATION) as APK..."
dotnet publish "$PROJECT" -f net8.0-android -c "$CONFIGURATION" -p:AndroidPackageFormat=apk

echo
echo "APK output (find):"
find AndroidApp/bin -type f \( -name "*.apk" -o -name "*.aab" \) | sort
