#!/usr/bin/env python3
"""Tek dosyalık Windows exe'sini üretir: cikti/ProjectOvercharge.exe

Gerekenler: .NET 8 SDK, Python 3.10+ ve `pip install -r requirements.txt`.
"""
import os, shutil, struct, subprocess, sys

H = os.path.dirname(os.path.abspath(__file__))
YAYIN, CIKTI = os.path.join(H, 'yayin'), os.path.join(H, 'cikti')
IMZA = 0x4B41504347524843  # src/Scene.cs, Pak.Try


def main():
    print('1/3 oyun verisi paketleniyor (ilk seferde birkaç dakika sürebilir)', flush=True)
    subprocess.run([sys.executable, os.path.join(H, 'pak.py')], check=True)

    print('2/3 program derleniyor', flush=True)
    shutil.rmtree(YAYIN, ignore_errors=True)
    subprocess.run(['dotnet', 'publish', os.path.join(H, 'Overcharge.csproj'), '-c', 'Release', '-r', 'win-x64',
                    '--self-contained', 'true', '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true',
                    '-p:EnableCompressionInSingleFile=true', '-p:PublishReadyToRun=true', '-o', YAYIN, '--nologo', '-v', 'q'], check=True)

    print('3/3 veri exe\'nin sonuna ekleniyor', flush=True)
    os.makedirs(CIKTI, exist_ok=True)
    hedef = os.path.join(CIKTI, 'ProjectOvercharge.exe')
    with open(os.path.join(YAYIN, 'ProjectOvercharge.exe'), 'rb') as f:
        exe = f.read()
    exe += b'\0' * (-len(exe) % 16)
    with open(hedef, 'wb') as o, open(os.path.join(H, 'oyun.pak'), 'rb') as p:
        o.write(exe)
        shutil.copyfileobj(p, o)
        o.write(struct.pack('<qq', len(exe), IMZA))
    print(hedef, round(os.path.getsize(hedef) / 1e6, 1), 'MB')


if __name__ == '__main__':
    main()
