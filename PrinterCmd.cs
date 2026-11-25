using System;
using System.Text;

namespace ThermalReceiptPrinter
{
    public class PrinterCmd
    {
        /// <summary>NUL</summary>
        public static string NUL = Convert.ToString((char)0);
        /// <summary>SOH</summary>
        public static string SOH = Convert.ToString((char)1);
        /// <summary>STX</summary>
        public static string STX = Convert.ToString((char)2);
        /// <summary>ETX</summary>
        public static string ETX = Convert.ToString((char)3);
        /// <summary>EOT</summary>
        public static string EOT = Convert.ToString((char)4);
        /// <summary>ENQ</summary>
        public static string ENQ = Convert.ToString((char)5);
        /// <summary>ACK</summary>
        public static string ACK = Convert.ToString((char)6);
        /// <summary>BEL</summary>
        public static string BEL = Convert.ToString((char)7);
        /// <summary>BS</summary>
        public static string BS = Convert.ToString((char)8);
        /// <summary>TAB</summary>
        public static string TAB = Convert.ToString((char)9);
        /// <summary>VT</summary>
        public static string VT = Convert.ToString((char)11);
        /// <summary>FF</summary>
        public static string FF = Convert.ToString((char)12);
        /// <summary>CR</summary>
        public static string CR = Convert.ToString((char)13);
        /// <summary>SO</summary>
        public static string SO = Convert.ToString((char)14);
        /// <summary>SI</summary>
        public static string SI = Convert.ToString((char)15);
        /// <summary>DLE</summary>
        public static string DLE = Convert.ToString((char)16);
        /// <summary>DC1</summary>
        public static string DC1 = Convert.ToString((char)17);
        /// <summary>DC2</summary>
        public static string DC2 = Convert.ToString((char)18);
        /// <summary>DC3</summary>
        public static string DC3 = Convert.ToString((char)19);
        /// <summary>DC4</summary>
        public static string DC4 = Convert.ToString((char)20);
        /// <summary>NAK</summary>
        public static string NAK = Convert.ToString((char)21);
        /// <summary>SYN</summary>
        public static string SYN = Convert.ToString((char)22);
        /// <summary>ETB</summary>
        public static string ETB = Convert.ToString((char)23);
        /// <summary>CAN</summary>
        public static string CAN = Convert.ToString((char)24);
        /// <summary>EM</summary>
        public static string EM = Convert.ToString((char)25);
        /// <summary>SUB</summary>
        public static string SUB = Convert.ToString((char)26);
        /// <summary>ESC</summary>
        public static string ESC = Convert.ToString((char)27);
        /// <summary>FS</summary>
        public static string FS = Convert.ToString((char)28);
        /// <summary>GS</summary>
        public static string GS = Convert.ToString((char)29);
        /// <summary>RS</summary>
        public static string RS = Convert.ToString((char)30);
        /// <summary>US</summary>
        public static string US = Convert.ToString((char)31);
        /// <summary>Space</summary>
        public static string Space = Convert.ToString((char)32);

        #region 기능 커맨드 모음
        /// <summary>프린터 초기화</summary>
        public static string InitializePrinter = ESC + "@";

        /// <summary>ASCII LF</summary>
        public static string NewLine = Convert.ToString((char)10);

        /// <summary>
        /// 라인피드
        /// </summary>
        /// <param name="val">라인피드시킬 줄 수</param>
        /// <returns>변환된 문자열</returns>
        public static string LineFeed(int val)
        {
            return PrinterCmd.ESC + "d" + PrinterCmd.DecimalToCharString(val);
        }

        /// <summary>볼드 On</summary>
        public static string BoldOn = ESC + "E" + PrinterCmd.DecimalToCharString(1);

        /// <summary>볼드 Off</summary>
        public static string BoldOff = ESC + "E" + PrinterCmd.DecimalToCharString(0);

        /// <summary>언더라인 On</summary>
        public static string UnderlineOn = ESC + "-" + PrinterCmd.DecimalToCharString(1);

        /// <summary>언더라인 Off</summary>
        public static string UnderlineOff = ESC + "-" + PrinterCmd.DecimalToCharString(0);

        /// <summary>흑백반전 On</summary>
        public static string ReverseOn = GS + "B" + PrinterCmd.DecimalToCharString(1);

        /// <summary>흑백반전 Off</summary>
        public static string ReverseOff = GS + "B" + PrinterCmd.DecimalToCharString(0);

        /// <summary>좌측정렬</summary>
        public static string AlignLeft = PrinterCmd.ESC + "a" + PrinterCmd.DecimalToCharString(0);

        /// <summary>가운데정렬</summary>
        public static string AlignCenter = PrinterCmd.ESC + "a" + PrinterCmd.DecimalToCharString(1);

        /// <summary>우측정렬</summary>
        public static string AlignRight = PrinterCmd.ESC + "a" + PrinterCmd.DecimalToCharString(2);

        /// <summary>커트 (전체 절단 또는 부분 절단)</summary>
        public static string Cut = PrinterCmd.GS + "V" + PrinterCmd.DecimalToCharString(1);

        /// <summary>용지 피드 후 부분 커트 (GS V 66 n)</summary>
        public static string CutWithFeed(int feedLines = 3)
        {
            return PrinterCmd.GS + "V" + PrinterCmd.DecimalToCharString(66) + PrinterCmd.DecimalToCharString(feedLines);
        }
        #endregion 기능 커맨드 모음 끝

        /// <summary>
        /// Decimal을 캐릭터 변환 후 스트링을 반환 합니다.
        /// </summary>
        /// <param name="val">커맨드 숫자</param>
        /// <returns>변환된 문자열</returns>
        public static string DecimalToCharString(decimal val)
        {
            string result = "";

            try
            {
                result = Convert.ToString((char)val);
            }
            catch { }

            return result;
        }

        /// <summary>
        /// 줄 간격 설정: ESC 3 n
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public static string SetLineSpacing(int value)
        {
            return ESC + "3" + DecimalToCharString(value);
        }

        /// <summary>
        /// 기본 줄 간격으로 복원: ESC 2
        /// </summary>
        public static string ResetLineSpacing = ESC + "2";

        /// <summary>
        /// 글자 크기 배율 설정 (ESC/POS: GS ! n)
        /// width: 가로 배율 (1 ~ 8)
        /// height: 세로 배율 (1 ~ 8)
        /// </summary>
        public static string ConvertFontSize(int width, int height)
        {
            int w = Math.Clamp(width, 1, 8) - 1;
            int h = Math.Clamp(height, 1, 8) - 1;
            int n = (w << 4) | h;
            return GS + "!" + DecimalToCharString(n);
        }

        /// <summary>숫자 CODE128 바코드 출력 명령어를 생성합니다.</summary>
        public static byte[] GetCode128Commands(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 253)
                throw new ArgumentException("바코드 번호는 1~253자리 숫자로 입력해 주세요.", nameof(value));

            foreach (char digit in value)
            {
                if (digit < '0' || digit > '9')
                    throw new ArgumentException("바코드 번호는 숫자만 입력해 주세요.", nameof(value));
            }

            byte[] command = new byte[value.Length + 6];
            command[0] = 0x1D;
            command[1] = 0x6B;
            command[2] = 0x49;
            command[3] = (byte)(value.Length + 2);
            command[4] = 0x7B;
            command[5] = 0x42;
            Encoding.ASCII.GetBytes(value, 0, value.Length, command, 6);
            return command;
        }

        /// <summary>
        /// ESC/POS 표준 네이티브 QR 코드 출력 명령어 생성
        /// 외부 이미지 인코더 없이 프린터 내장 QR 기능을 사용하여 출력합니다.
        /// </summary>
        public static byte[] GetNativeQrCodeCommands(string text, int moduleSize = 4)
        {
            if (string.IsNullOrEmpty(text)) return Array.Empty<byte>();

            byte[] textBytes = Encoding.ASCII.GetBytes(text);
            int len = textBytes.Length + 3;
            byte pL = (byte)(len % 256);
            byte pH = (byte)(len / 256);

            using var ms = new System.IO.MemoryStream();
            // 1. 모델 설정 (Model 2)
            ms.Write(new byte[] { 0x1D, 0x28, 0x6B, 0x04, 0x00, 0x31, 0x41, 0x32, 0x00 });
            // 2. 모듈(크기) 설정 (1~16 dot)
            ms.Write(new byte[] { 0x1D, 0x28, 0x6B, 0x03, 0x00, 0x31, 0x43, (byte)Math.Clamp(moduleSize, 1, 16) });
            // 3. 오류 정정 레벨 (L:48, M:49, Q:50, H:51)
            ms.Write(new byte[] { 0x1D, 0x28, 0x6B, 0x03, 0x00, 0x31, 0x45, 0x31 });
            // 4. 데이터 저장
            ms.Write(new byte[] { 0x1D, 0x28, 0x6B, pL, pH, 0x31, 0x50, 0x30 });
            ms.Write(textBytes, 0, textBytes.Length);
            // 5. QR 코드 인쇄
            ms.Write(new byte[] { 0x1D, 0x28, 0x6B, 0x03, 0x00, 0x31, 0x51, 0x30 });

            return ms.ToArray();
        }
    }
}
