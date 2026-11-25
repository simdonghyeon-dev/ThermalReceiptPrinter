using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThermalReceiptPrinter
{
    public static class ImagePrinter
    {
        private const int BandHeight = 128;

        /// <summary>이미지의 첫 프레임을 출력 폭에 맞춰 읽습니다.</summary>
        public static BitmapSource LoadImage(string path)
        {
            using var stream = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            BitmapSource image = decoder.Frames[0];

            if (image.PixelWidth > RasterCommand.MaxWidthDots)
            {
                double scale = (double)RasterCommand.MaxWidthDots / image.PixelWidth;
                image = new TransformedBitmap(image, new ScaleTransform(scale, scale));
            }

            var converted = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
            converted.Freeze();
            return converted;
        }

        /// <summary>이미지를 최대 128도트 높이의 흑백 래스터 명령으로 변환합니다.</summary>
        public static IEnumerable<byte[]> GetPrintCommands(BitmapSource image)
        {
            int width = image.PixelWidth;
            int widthBytes = (width + 7) / 8;
            int stride = width * 4;

            for (int top = 0; top < image.PixelHeight;)
            {
                int height = Math.Min(BandHeight, image.PixelHeight - top);
                byte[] pixels = new byte[stride * height];
                image.CopyPixels(new Int32Rect(0, top, width, height), pixels, stride, 0);

                byte[] command = RasterCommand.Create(widthBytes, height);

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * stride + x * 4;
                        int brightness = (pixels[index + 2] * 299 + pixels[index + 1] * 587 + pixels[index] * 114) / 1000;
                        int alpha = pixels[index + 3];
                        brightness = (brightness * alpha + 255 * (255 - alpha)) / 255;
                        if (brightness < 128)
                            command[8 + y * widthBytes + x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }

                yield return command;
                top += height;
            }
        }
    }
}
