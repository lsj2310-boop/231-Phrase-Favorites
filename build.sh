#!/bin/sh
# Windows .NET Framework 4.8 기준으로 빌드 (Mono 전용 메서드가 섞이지 않도록 참조 어셈블리 지정)
cd "$(dirname "$0")"
A=/usr/lib/mono/4.8-api
mkdir -p out
mcs -target:winexe -platform:anycpu -optimize+ -codepage:utf8 -nostdlib -noconfig \
  -r:$A/mscorlib.dll -r:$A/System.dll -r:$A/System.Core.dll -r:$A/System.Windows.Forms.dll \
  -r:$A/System.Drawing.dll -r:$A/System.Runtime.Serialization.dll -r:$A/System.Xml.dll \
  -win32icon:assets/icon.ico -resource:assets/icon.ico,app.ico \
  -out:"out/231 문장 즐겨찾기.exe" src/App.cs
