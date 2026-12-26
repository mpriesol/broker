#!/usr/bin/env bash
set -eu
: "${TOOLS:?Android SDK Build Tools 35}" "${PLATFORM:?android.jar}" "${ECJ:?ecj.jar}" "${KEYSTORE:?}" "${STOREPASS:?}"
mkdir -p out/classes
java -jar "$ECJ" -1.8 -proc:none -bootclasspath "$PLATFORM:$TOOLS/core-lambda-stubs.jar" -d out/classes Main.java Receiver.java
"$TOOLS/d8" --min-api 26 --lib "$PLATFORM" --output out out/classes/sk/biketrek/broker/*.class
"$TOOLS/aapt" package -f -M AndroidManifest.xml -I "$PLATFORM" -F out/raw.apk
(cd out && zip -q raw.apk classes.dex)
"$TOOLS/zipalign" -f 4 out/raw.apk out/aligned.apk
"$TOOLS/apksigner" sign --ks "$KEYSTORE" --ks-pass env:STOREPASS --out out/ServiceBroker.apk out/aligned.apk
"$TOOLS/apksigner" verify --verbose out/ServiceBroker.apk
