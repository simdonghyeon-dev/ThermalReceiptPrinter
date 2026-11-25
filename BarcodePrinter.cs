using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZXing.OneD;

namespace ThermalReceiptPrinter
{
    public static class BarcodePrinter
    {
        /// <summary>숫자 문자열을 CODE128 이미지로 만듭니다.</summary>
        public static BitmapSource CreateCode128Image(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 80)
                throw new ArgumentException("CODE128 번호는 1~80자리 숫자로 입력해 주세요.", nameof(value));

            foreach (char digit in value)
            {
                if (digit < '0' || digit > '9')
                    throw new ArgumentException("바코드 번호는 숫자만 입력해 주세요.", nameof(value));
            }

            bool[] modules = new Code128Writer().encode(value);
            const int moduleWidth = 2;
            const int quietZoneModules = 10;
            const int barHeight = 100;
            const int verticalMargin = 10;
            int width = (modules.Length + quietZoneModules * 2) * moduleWidth;
            if ((width + 7) / 8 * 8 > RasterCommand.MaxWidthDots)
                throw new ArgumentException("CODE128 바코드가 출력 가능 너비를 초과했습니다. 번호를 줄여 주세요.", nameof(value));

            int height = barHeight + verticalMargin * 2;
            int stride = width * 4;
            byte[] pixels = new byte[stride * height];
            Array.Fill(pixels, (byte)255);

            for (int x = 0; x < modules.Length; x++)
            {
                if (!modules[x])
                    continue;

                int left = (x + quietZoneModules) * moduleWidth;
                for (int y = verticalMargin; y < verticalMargin + barHeight; y++)
                {
                    for (int dx = 0; dx < moduleWidth; dx++)
                    {
                        int index = y * stride + (left + dx) * 4;
                        pixels[index] = pixels[index + 1] = pixels[index + 2] = 0;
                    }
                }
            }

            var image = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, stride);
            image.Freeze();
            return image;
        }
    }
}
