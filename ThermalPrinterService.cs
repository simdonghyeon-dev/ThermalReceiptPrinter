using System;
using System.IO.Ports;
using System.Text;
using System.Windows.Media.Imaging;

namespace ThermalReceiptPrinter
{
    public class ThermalPrinterService
    {
        /// <summary>한글 코드 페이지 인코딩을 등록합니다.</summary>
        static ThermalPrinterService()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        /// <summary>
        /// 시리얼 포트를 오픈합니다.
        /// </summary>
        public static SerialPort OpenSerialPort(string portName, int baudRate = 9600)
        {
            SerialPort serialPort = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One)
            {
                ReadTimeout = 1500,
                WriteTimeout = 3000,
                DtrEnable = true,
                RtsEnable = true,
                Handshake = Handshake.None
            };

            serialPort.Open();
            return serialPort;
        }

        /// <summary>
        /// 영수증 본문 메모를 프린터로 출력하고 용지를 컷팅합니다.
        /// </summary>
        public void PrintReceipt(ReceiptPrintOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));

            var barcodeImage = string.IsNullOrEmpty(options.Barcode)
                ? null
                : BarcodePrinter.CreateCode128Image(options.Barcode);
            byte[]? qrCodeCommand = string.IsNullOrEmpty(options.QrCode)
                ? null
                : QrCodePrinter.GetPrintCommands(options.QrCode);
            var image = string.IsNullOrEmpty(options.ImagePath)
                ? null
                : ImagePrinter.LoadImage(options.ImagePath);
            string portName = options.PortName;
            int baudRate = options.BaudRate;

            SerialPort? serialPort = null;
            try
            {
                serialPort = OpenSerialPort(portName, baudRate);

                // 프린터 초기화
                serialPort.Write(PrinterCmd.InitializePrinter);

                // 좌측 정렬 및 기본 폰트 크기
                serialPort.Write(PrinterCmd.AlignLeft);
                serialPort.Write(PrinterCmd.ConvertFontSize(1, 1));
                serialPort.Write(PrinterCmd.BoldOff);

                // 본문 메모 출력
                if (!string.IsNullOrEmpty(options.Memo))
                {
                    string memo = ReceiptText.NormalizeLineEndings(options.Memo);
                    byte[] memoBytes = Encoding.GetEncoding("euc-kr").GetBytes(memo + "\n");
                    serialPort.Write(memoBytes, 0, memoBytes.Length);
                }

                if (image != null)
                    WriteImage(serialPort, image, baudRate);

                if (barcodeImage != null)
                    WriteImage(serialPort, barcodeImage, baudRate);

                if (qrCodeCommand != null)
                {
                    WriteRasterCommand(serialPort, qrCodeCommand, baudRate);
                }

                // 용지 여백 피드 및 커트
                serialPort.Write("\n\n\n\n");
                serialPort.Write(PrinterCmd.Cut);
            }
            finally
            {
                if (serialPort != null)
                {
                    try
                    {
                        if (serialPort.IsOpen)
                        {
                            serialPort.Close();
                        }
                    }
                    finally
                    {
                        serialPort.Dispose();
                    }
                }
            }
        }

        /// <summary>이미지를 래스터 조각으로 나누어 전송합니다.</summary>
        private static void WriteImage(SerialPort serialPort, BitmapSource image, int baudRate)
        {
            foreach (byte[] command in ImagePrinter.GetPrintCommands(image))
                WriteRasterCommand(serialPort, command, baudRate);
        }

        /// <summary>전송량에 맞춰 제한 시간을 조정한 뒤 래스터 명령을 보냅니다.</summary>
        private static void WriteRasterCommand(SerialPort serialPort, byte[] command, int baudRate)
        {
            int originalTimeout = serialPort.WriteTimeout;
            int timeout = (int)Math.Ceiling(command.Length * 20000.0 / baudRate) + 3000;
            try
            {
                serialPort.WriteTimeout = Math.Max(originalTimeout, timeout);
                serialPort.Write(command, 0, command.Length);
            }
            finally
            {
                serialPort.WriteTimeout = originalTimeout;
            }
        }
    }
}
