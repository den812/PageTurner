#!/bin/bash
# Builds PageTurner.apk without Gradle: only the tools of the Android SDK and a JDK. Usage: bash build.sh   Copyright (c) 2026 Denis Miroshnikov, MIT License
# Needs ANDROID_HOME (build-tools 30 or newer and one platform, android-34 or newer) and JAVA_HOME; they can also stand in a file local.sh next to this one.
set -eo pipefail; cd "$(dirname "$0")"; if [ -f local.sh ]; then . ./local.sh; fi
: "${ANDROID_HOME:?set ANDROID_HOME to the Android SDK}" "${JAVA_HOME:?set JAVA_HOME to a JDK}"
T=$(ls -d "$ANDROID_HOME"/build-tools/* | sort -V | tail -1); A=$(ls -d "$ANDROID_HOME"/platforms/android-* | sort -V | tail -1)/android.jar; L=$T/core-lambda-stubs.jar; J=$JAVA_HOME/bin; SEP=:
if command -v cygpath >/dev/null; then A=$(cygpath -m "$A"); L=$(cygpath -m "$L"); SEP=';'; export JAVA_HOME=$(cygpath -w "$JAVA_HOME"); sdk() { local t=$1; shift; cmd //c "$(cygpath -w "$T/$t.bat")" "$@"; }; else sdk() { local t=$1; shift; "$T/$t" "$@"; }; fi
mkdir -p out/gen out/classes; rm -f out/res.zip out/base.apk out/aligned.apk; find out/classes -name '*.class' -delete
"$T/aapt2" compile --dir res -o out/res.zip; "$T/aapt2" link out/res.zip -I "$A" --manifest AndroidManifest.xml --java out/gen -o out/base.apk --auto-add-overlay
"$J/javac" -nowarn -encoding UTF-8 -source 8 -target 8 -bootclasspath "$A$SEP$L" -d out/classes $(find src out/gen -name '*.java')
sdk d8 --release --min-api 26 --lib "$A" --output out $(find out/classes -name '*.class')
(cd out; "$J/jar" uf base.apk classes.dex); "$T/zipalign" -f 4 out/base.apk out/aligned.apk
# Your own key is made at the first build and stays on your computer: Android puts a new version over the old one only if both have the same key.
K=${KEY_PASS:-pageturner}; [ -f signing.keystore ] || "$J/keytool" -genkeypair -keystore signing.keystore -storepass "$K" -keypass "$K" -alias pageturner -keyalg RSA -keysize 2048 -validity 12000 -dname "CN=PageTurner" 2>/dev/null
sdk apksigner sign --ks signing.keystore --ks-pass "pass:$K" --out PageTurner.apk out/aligned.apk; ls -la PageTurner.apk | awk '{print $5,$9}'
