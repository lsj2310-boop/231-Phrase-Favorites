# 231 문장 즐겨찾기

자주 쓰는 문장을 등록해 두고, 누르면 복사하고 바로 닫히는 작은 Windows 프로그램입니다.

제작자: **Lee Sang Il**

## 사용 방법

1. [Releases](../../releases)에서 `231 문장 즐겨찾기.exe`를 받아 아무 폴더에 두고 실행합니다 (설치 필요 없음, 약 100KB).
2. 마우스 근처에 창이 뜨면 문장 이름을 누릅니다 → 등록한 문장이 복사되고 프로그램이 닫힙니다.
3. 원하는 곳에 `Ctrl+V`로 붙여넣습니다.

## 기능

- 문장 최대 **30개** 등록, 이름은 길게 써도 됨 (예: `번역 – PPT 전체 영어로`)
- 검색칸에 글자를 치면 이름·문장 내용으로 바로 걸러짐
- 키보드: 숫자 `1`~`9` 바로 복사, `↑` `↓` + `Enter`, `Esc` 닫기, `Ctrl+E` 편집
- 편집 창에서 추가·삭제·순서 바꾸기(▲▼)·저장(`Ctrl+S`)
- 문장은 `%APPDATA%\231 문장 즐겨찾기\phrases.json`에 저장 (exe를 옮겨도 유지)

## 동작 환경

Windows 10 / 11 (기본 포함된 .NET Framework 4.x 사용, 별도 설치 없음)

※ 서명되지 않은 프로그램이라 처음 실행 시 "PC 보호" 창이 뜨면 "추가 정보 → 실행"을 누르세요.

## 직접 빌드하기

C# WinForms 단일 파일(`src/App.cs`)입니다.

```bash
# Linux/macOS (Mono)
./build.sh

# Windows (.NET Framework에 포함된 csc)
csc -target:winexe -codepage:65001 -out:"231 문장 즐겨찾기.exe" -win32icon:assets\icon.ico -resource:assets\icon.ico,app.ico -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.Runtime.Serialization.dll src\App.cs
```
