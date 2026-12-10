#!/bin/sh
cd "$(dirname "$0")"
mcs -target:winexe -platform:anycpu -optimize+ -codepage:utf8 -out:"out/231 문장 즐겨찾기.exe" -win32icon:assets/icon.ico -resource:assets/icon.ico,app.ico -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Runtime.Serialization.dll -r:System.Xml.dll src/App.cs
