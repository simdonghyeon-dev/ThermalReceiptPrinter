namespace ThermalReceiptPrinter
{
    internal static class ReceiptText
    {
        /// <summary>본문의 줄바꿈을 LF로 통일합니다.</summary>
        public static string NormalizeLineEndings(string text)
        {
            return text.Replace("\r\n", "\n").Replace("\r", "\n");
        }
    }
}
