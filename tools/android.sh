#!/bin/bash
# Build the Android app, sign it, and check what came out.
#   tools/android.sh [-quick]              writes build/android/one-good-breath.apk
#   tools/android.sh --check <file.apk>    only the checks
# The key is made once and lives in ~/idle8/keys/one-good-breath, never in the repository. KEEP A COPY OF THAT FOLDER: a phone takes an update only when
# it is signed with the same key, so without it every player would have to remove the game, and their saved game, before the next version goes on.
set -euo pipefail
R="$(cd "$(dirname "$0")/.." && pwd)"; V=$(awk '/m_EditorVersion:/{print $2}' "$R/unity/ProjectSettings/ProjectVersion.txt")
D="${ANDROID_PLAYER:-$HOME/Unity/Hub/Editor/$V/Editor/Data/PlaybackEngines/AndroidPlayer}"; export JAVA_HOME="$D/OpenJDK" PATH="$D/OpenJDK/bin:$PATH"; T=$(ls -d "$D"/SDK/build-tools/* | sort -V | tail -1); K="${OGB_KEYS:-$HOME/idle8/keys/one-good-breath}"
[ -x "$JAVA_HOME/bin/keytool" ] || { echo "Unity $V has no Android support here"; exit 1; }
check() {
  local apk="$1" bad=0 info sign so small="" n=0 f a; [ -f "$apk" ] || { echo "no such file: $apk"; return 1; }; info=$("$T/aapt2" dump badging "$apk")
  echo "$info" | sed -nE "s/^package: name='([^']*)' versionCode='([^']*)' versionName='([^']*)'.*/package      \1\nversion      \3 (code \2)/p"; echo "$info" | sed -nE "s/^(minSdkVersion|targetSdkVersion):'([^']*)'.*/\1 \2/p"
  echo "ABIs        $(echo "$info" | sed -nE 's/^native-code://p')"; echo "permissions $(echo "$info" | sed -nE "s/^uses-permission: name='([^']*)'.*/\1/p" | tr '\n' ' ')"; echo "size         $(($(stat -c %s "$apk") / 1000000)) MB"; echo "sha256       $(sha256sum "$apk" | cut -d' ' -f1)"
  echo "$info" | grep -q "native-code: 'arm64-v8a'$" || { echo "PROBLEM: not ARM64 only"; bad=1; }; if echo "$info" | grep -q "application-debuggable"; then echo "PROBLEM: debuggable"; bad=1; fi
  sign=$("$T/apksigner" verify --verbose --print-certs "$apk" 2>&1) || { echo "$sign" | tail -5; echo "PROBLEM: the signature does not verify"; return 1; }
  echo "$sign" | grep -E "^Verified using v[234] |certificate (DN|SHA-256)"; echo "$sign" | grep -q "v2 scheme (APK Signature Scheme v2): true" || { echo "PROBLEM: no v2 signature"; bad=1; }; echo "$sign" | grep -q "CN=One Good Breath" || { echo "PROBLEM: not signed with the release key"; bad=1; }
  # Phones that work in 16 KB pages (Android 15 and later) start nothing whose libraries are laid out for 4 KB: neither in the zip nor in the library itself.
  if "$T/zipalign" -c -P 16 4 "$apk" >/dev/null; then echo "alignment    zip is fine for 16 KB pages"; else echo "PROBLEM: the zip is not aligned for 16 KB pages"; bad=1; fi
  so="$R/build/android/libs"; mkdir -p "$so"; bsdtar -xf "$apk" -C "$so" 'lib/arm64-v8a/*.so'
  # (Unity stores its metadata and resources under .so names too: those are data and are skipped.)
  for f in $(bsdtar -tf "$apk" | grep '^lib/arm64-v8a/.*\.so$'); do readelf -h "$so/$f" >/dev/null 2>&1 || continue; n=$((n + 1)); for a in $(readelf -lW "$so/$f" | awk '$1=="LOAD"{print $NF}' | sort -u); do [ $((a)) -ge 16384 ] || small="$small $(basename "$f")"; done; done
  if [ -n "$small" ]; then echo "PROBLEM: libraries laid out for small pages:$small"; bad=1; else echo "alignment    $n libraries are fine for 16 KB pages"; fi
  if bsdtar -xOf "$apk" | LC_ALL=C grep -qaF "$HOME/"; then echo "PROBLEM: folder names of this computer are in the file"; bad=1; fi; [ $bad = 0 ] && echo "APK OK"; return $bad
}
[ "${1:-}" = "--check" ] && { check "$2"; exit; }
umask 077; mkdir -p "$K"
if [ ! -f "$K/breath.keystore" ]; then
  [ -f "$K/breath.pass" ] || python3 -I -c 'import secrets,sys;sys.stdout.write(secrets.token_hex(24))' > "$K/breath.pass"; [ "$(wc -c < "$K/breath.pass")" -ge 40 ] || { echo "no password made"; exit 1; }
  "$JAVA_HOME/bin/keytool" -genkeypair -keystore "$K/breath.keystore" -storetype PKCS12 -alias breath -keyalg RSA -keysize 4096 -sigalg SHA256withRSA -validity 10958 -dname "CN=One Good Breath" -storepass:file "$K/breath.pass" -keypass:file "$K/breath.pass"; echo "new release key made: keep a copy of its folder somewhere safe"
fi
umask 022; export OGB_KEYSTORE="$K/breath.keystore" OGB_KEYPASS OGB_OUT="$R/build" OGB_ROOT="$R" LOG="$R/build/logs/android.log" DISP="${DISP:-167}"; OGB_KEYPASS="$(cat "$K/breath.pass")"; mkdir -p "$R/build/logs"
"$R/tools/lock.sh" "$R/tools/inside.sh" android BuildGame.Android -buildTarget Android "$@"; echo
A="$R/build/android/one-good-breath.apk"   # il2cpp writes source paths of this computer into its library; they go, and the file is aligned and signed again
if python3 -I "$R/tools/apkclean.py" "$A" "$A.raw"; then "$T/zipalign" -f -P 16 4 "$A.raw" "$A.new"; "$T/apksigner" sign --ks "$K/breath.keystore" --ks-key-alias breath --ks-pass "file:$K/breath.pass" "$A.new"; mv "$A.new" "$A"; rm -f "$A.raw" "$A.new.idsig"; fi
check "$R/build/android/one-good-breath.apk"
