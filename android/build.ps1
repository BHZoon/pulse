#requires -Version 7.3
param(
    [string]$Platform = "$env:ANDROID_HOME/platforms/android-35",
    [string]$Tools = "$env:ANDROID_HOME/build-tools/35.0.0",
    [string]$Keystore
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$Platform = (Resolve-Path $Platform).Path
$Tools = (Resolve-Path $Tools).Path
if ($Keystore) { $Keystore = (Resolve-Path $Keystore).Path }
$jar = "$Platform/android.jar"
$out = (New-Item -ItemType Directory -Force "$PSScriptRoot/../dist").FullName
$temp = [IO.Path]::GetRandomFileName()
$build = New-Item -ItemType Directory -Path (Join-Path $out "$temp.build")

Push-Location $build.FullName
try {
    New-Item -ItemType Directory generated,classes,dex | Out-Null
    & "$Tools/aapt.exe" package -f -m -J generated -M "$PSScriptRoot/AndroidManifest.xml" -S "$PSScriptRoot/res" -I $jar -F unsigned.apk
    javac -encoding UTF-8 -source 8 -target 8 -bootclasspath "$jar;$Tools/core-lambda-stubs.jar" -d classes "$PSScriptRoot/Main.java" "$PSScriptRoot/Monitor.java" "$PSScriptRoot/Wire.java" generated/app/pulse/codexmonitor/R.java
    jar cf mobile.jar -C classes .
    java -cp "$Tools/lib/d8.jar" com.android.tools.r8.D8 --lib $jar --min-api 26 --output dex mobile.jar
    jar uf unsigned.apk -C dex classes.dex
    & "$Tools/zipalign.exe" -f 4 unsigned.apk aligned.apk
    if ($Keystore) {
        java -jar "$Tools/lib/apksigner.jar" sign --ks $Keystore --out "$out/Pulse.apk" aligned.apk
        java -jar "$Tools/lib/apksigner.jar" verify --verbose "$out/Pulse.apk"
    } else {
        Copy-Item aligned.apk "$out/Pulse-unsigned.apk" -Force
    }
} finally {
    Pop-Location
    if ($build.Parent.FullName -eq (Get-Item $out).FullName -and $build.Name.EndsWith('.build')) {
        Remove-Item -LiteralPath $build.FullName -Recurse -Force
    }
}
