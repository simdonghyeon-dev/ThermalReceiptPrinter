using System;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ThoughtWorks.QRCode.Codec;

namespace ThermalReceiptPrinter
{
    public static class QrCodePrinter
    {
        /// <summary>QR 래스터 명령을 드라이버 출력용 이미지로 변환합니다.</summary>
        public static BitmapSource CreateImage(string text)
        {
            byte[] command = GetPrintCommands(text);
            int widthBytes = command[4] + (command[5] << 8);
            int width = widthBytes * 8;
            int height = command[6] + (command[7] << 8);
            byte[] pixels = new byte[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool black = (command[8 + y * widthBytes + x / 8] & (0x80 >> (x % 8))) != 0;
                    pixels[y * width + x] = black ? (byte)0 : (byte)255;
                }
            }
            var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Gray8, null, pixels, width);
            image.Freeze();
            return image;
        }

        /// <summary>문자열을 QR 코드로 인코딩해 GS v 0 명령을 만듭니다.</summary>
        public static byte[] GetPrintCommands(string text)
        {
            if (string.IsNullOrEmpty(text))
                throw new ArgumentException("QR 코드 내용을 입력해 주세요.", nameof(text));

            byte[] data = Encoding.UTF8.GetBytes(text);
            if (data.Length > 180)
                throw new ArgumentException("QR 코드 내용은 UTF-8 기준 180바이트 이내로 입력해 주세요.", nameof(text));

            var encoder = new QRCodeEncoder
            {
                QRCodeEncodeMode = QRCodeEncoder.ENCODE_MODE.BYTE,
                QRCodeErrorCorrect = QRCodeEncoder.ERROR_CORRECTION.M,
                QRCodeVersion = 0
            };
            bool[][] modules = encoder.calQrcode(data);

            const int scale = 8;
            const int quietZone = 4;
            int size = (modules.Length + quietZone * 2) * scale;
            int widthBytes = (size + 7) / 8;
            if (widthBytes * 8 > RasterCommand.MaxWidthDots)
                throw new ArgumentException("QR 코드가 출력 가능 너비를 초과했습니다. 내용을 줄여 주세요.", nameof(text));

            byte[] command = RasterCommand.Create(widthBytes, size);

            for (int y = 0; y < size; y++)
            {
                int moduleY = y / scale - quietZone;
                if (moduleY < 0 || moduleY >= modules.Length)
                    continue;

                for (int x = 0; x < size; x++)
                {
                    int moduleX = x / scale - quietZone;
                    if (moduleX >= 0 && moduleX < modules.Length && modules[moduleX][moduleY])
                        command[8 + y * widthBytes + x / 8] |= (byte)(0x80 >> (x % 8));
                }
            }

            return command;
        }
    }
}
