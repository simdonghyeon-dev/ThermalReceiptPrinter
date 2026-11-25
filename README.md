# 감열지 영수증 프린터 제어 프로그램 (WPF)

ESC/POS 시리얼 포트(RS-232 / USB-Serial) 또는 Windows 프린터 드라이버를 이용하여 영수증을 출력하는 C# WPF 프로그램입니다.

---

## 📌 구성 화면 및 기능

화면 구성과 기능은 다음과 같습니다:

- **출력 방식**: COM 포트 또는 드라이버 선택. 드라이버 선택 시 Windows에 설치된 로컬 및 연결된 프린터 목록을 표시하고 목록을 열 때 갱신함
- 드라이버 모드는 선택한 프린터의 기본 용지 설정으로 본문, 이미지, 바코드를 인쇄 대기열에 전송함. 인쇄 크기·여백과 자동 절단은 드라이버 및 프린터 설정에 따름

1. **COM 포트 (`CmbPorts`)**:
   - Windows에서 탐지한 시리얼 포트 목록 자동 탐색
   - 드롭다운 클릭 시 자동으로 최신 포트 목록 갱신; 포트가 없으면 목록이 비어 있음
2. **통신속도 (`CmbBaudRate`)**:
   - 고정 통신 속도 목록(9600, 19200, 38400, 57600, 115200) 선택 지원 (기본값: 115200)
3. **코드 내용 및 종류 (`TxtBarcode`, `CmbBarcodeType`)**:
   - CODE128 선택 시 숫자(0~9)를 ZXing.Net으로 이미지 생성. 최대 80자리이며 576도트 폭을 초과하면 오류 안내
   - QR 선택 시 입력 내용을 UTF-8로 인코딩하여 ThoughtWorks.QRCode로 이미지 생성 (최대 180바이트). 한글은 스캐너의 UTF-8 해석 지원 필요
   - 내용이 비어 있거나 사용 안 함을 선택하면 코드를 출력하지 않음
   - COM 모드에서는 `GS v 0` 명령으로 전송하며 실제 프린터 출력 가능 폭과 명령 지원 여부 확인 필요. QR 크기는 `QrCodePrinter.cs`의 `scale`로 조절 (현재 8)
   - 드라이버 모드에서는 용지의 인쇄 가능 폭에 맞춰 이미지가 축소될 수 있으므로 실제 출력 후 스캐너로 인식 여부 확인 필요
   - 기존 CODE128용 `GS k` 명령 생성 코드는 보존되지만 현재 출력에는 사용하지 않음
   - ThoughtWorks.QRCode 1.1.0은 .NET Framework용 패키지이므로 .NET 8 복원 시 호환성 경고가 발생할 수 있음
4. **이미지 경로 (`TxtImagePath`)**:
   - 찾아보기 버튼으로 이미지 파일을 선택하고 지우기 버튼으로 선택을 해제할 수 있음
   - 선택한 이미지의 첫 프레임을 본문과 바코드 사이에 출력하고, 너비가 576픽셀을 넘으면 비율을 유지해 축소
   - COM 모드에서는 흑백으로 변환하고 높이를 128도트씩 나누어 `GS v 0` 명령으로 전송 (실제 프린터 폭과 명령 지원 확인 필요)
   - 드라이버 모드에서는 인쇄 가능 영역에 맞추어 긴 이미지를 여러 페이지로 나누어 출력
5. **본문 메모 (`TxtMemo`)**:
   - 출력할 영수증 본문 텍스트를 자유롭게 입력 (다중 라인 지원)
6. **영수증 출력 버튼 (`BtnPrint`)**:
   - COM 모드에서는 한글 메모를 EUC-KR 바이트로 전송하고 용지 피드 및 자동 커팅(`GS V 1`) 명령을 전송 (프린터의 한글 인코딩 설정과 일치해야 함)
   - 드라이버 모드에서는 선택한 프린터의 용지 및 인쇄 설정에 따라 출력하며, 커팅은 드라이버와 프린터 설정에 따름
   - 전송 완료 메시지는 인쇄 작업 전송을 뜻하며 실제 출력 완료를 보장하지 않음

---

## 📂 프로젝트 구조

```
ThermalReceiptPrinter/
├── ThermalReceiptPrinter.csproj  # 프로젝트 설정 (.NET 8 WPF, System.IO.Ports, CodePages)
├── PrinterCmd.cs                 # ESC/POS 프린터 제어 커맨드 정의
├── BarcodePrinter.cs             # CODE128 이미지 생성
├── QrCodePrinter.cs              # QR 코드 생성 및 래스터 명령 변환
├── ImagePrinter.cs               # 이미지 변환 및 128도트 단위 래스터 출력
├── RasterCommand.cs              # 공통 GS v 0 헤더와 출력 폭 설정
├── ReceiptPrintOptions.cs        # 공통 영수증 출력 옵션
├── ReceiptText.cs                # 본문 줄바꿈 정규화
├── DriverPrinterService.cs       # Windows 프린터 드라이버를 통한 인쇄
├── ThermalPrinterService.cs      # 영수증 출력 및 SerialPort 한글 인코딩 처리
├── MainWindow.xaml               # 간소화된 직관적인 WPF UI (COM포트, 속도, 메모, 출력버튼)
├── MainWindow.xaml.cs            # 비동기 출력, 포트 탐색 및 이벤트 처리
└── App.xaml / App.xaml.cs        # WPF 애플리케이션 진입점
```

---

## 🚀 실행 방법

### Visual Studio에서 실행
1. Visual Studio에서 `ThermalReceiptPrinter.csproj`를 엽니다.
2. `F5` 키를 눌러 빌드 및 디버깅을 시작합니다.

### 터미널(CLI)에서 실행
```bash
dotnet run
```
