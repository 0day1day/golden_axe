#!/bin/sh
# Builds dist/GoldenAxe.apk in Docker on an x86-64 machine reached over ssh (the Android toolchain
# has no ARM build). Nothing is installed on this machine. Usage: GoldenAxe.Android/build.sh [ssh-host]
set -eu
cd "$(dirname "$0")/.."
host=${1:-lab}
rsync -a --delete --exclude .git --exclude dist ./ "$host:goldenaxe-build/"
ssh "$host" 'cd goldenaxe-build && docker build -q -f GoldenAxe.Android/Dockerfile --output dist .'
rsync -a "$host:goldenaxe-build/dist/" dist/
