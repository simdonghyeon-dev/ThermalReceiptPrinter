namespace ThermalReceiptPrinter
{
    internal static class RasterCommand
    {
        public const int MaxWidthDots = 576;

        /// <summary>GS v 0 이미지 명령의 헤더와 데이터 영역을 만듭니다.</summary>
        public static byte[] Create(int widthBytes, int height)
        {
            byte[] command = new byte[8 + widthBytes * height];
            command[0] = 0x1D;
            command[1] = 0x76;
            command[2] = 0x30;
            command[4] = (byte)(widthBytes & 0xFF);
            command[5] = (byte)(widthBytes >> 8);
            command[6] = (byte)(height & 0xFF);
            command[7] = (byte)(height >> 8);
            return command;
        }
    }
}
