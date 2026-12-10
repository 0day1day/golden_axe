# syntax=docker/dockerfile:1
# Builds the Android APK with nothing installed on the host. From the repository root:
#   docker build -f GoldenAxe.Android/Dockerfile --output dist .
# Google ships the Android build tools and NDK for x86-64 Linux only.
FROM --platform=linux/amd64 mcr.microsoft.com/dotnet/sdk:10.0 AS toolchain
ENV ANDROID_HOME=/opt/android \
    ANDROID_NDK_HOME=/opt/android-ndk-r27c \
    JAVA_HOME=/usr/lib/jvm/java-21-openjdk-amd64 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
RUN apt-get update && apt-get install -y --no-install-recommends openjdk-21-jdk-headless unzip \
 && rm -rf /var/lib/apt/lists/* \
 && curl -fsSL -o /tmp/ndk.zip https://dl.google.com/android/repository/android-ndk-r27c-linux.zip \
 && unzip -q /tmp/ndk.zip -d /opt && rm /tmp/ndk.zip
RUN dotnet workload install android
# A throwaway app fetches the Android SDK parts this workload version wants. Building it also
# creates the debug signing key in this cached layer, so later APKs install over earlier ones.
# (The SDK installer refuses to run without a user name, and Docker sets none.)
RUN export USER=root && dotnet new android -o /tmp/app \
 && dotnet build /tmp/app -t:InstallAndroidDependencies -p:AndroidSdkDirectory=$ANDROID_HOME -p:AcceptAndroidSDKLicenses=True \
 && dotnet build /tmp/app -c Release && rm -rf /tmp/app
# Raylib-cs 7.0.2 binds raylib 5.5 and ships no Android build of it.
RUN git clone -q --depth 1 --branch 5.5 https://github.com/raysan5/raylib.git /opt/raylib

FROM toolchain AS build
WORKDIR /src
COPY . .
RUN --mount=type=cache,target=/root/.nuget/packages \
    mkdir GoldenAxe.Android/native/arm64-v8a && $ANDROID_NDK_HOME/toolchains/llvm/prebuilt/linux-x86_64/bin/clang --target=aarch64-linux-android30 \
      -shared -O2 -fPIC -Wl,--no-undefined -I/opt/raylib/src -o GoldenAxe.Android/native/arm64-v8a/libraylib.so \
      GoldenAxe.Android/native/raudio_android.c /opt/raylib/src/utils.c -lm -llog \
 && dotnet build GoldenAxe.Android -c Release \
 && cp GoldenAxe.Android/bin/Release/net10.0-android/android-arm64/*-Signed.apk /GoldenAxe.apk

FROM scratch
COPY --from=build /GoldenAxe.apk /
