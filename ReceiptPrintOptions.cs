namespace ThermalReceiptPrinter
{
    public class ReceiptPrintOptions
    {
        public string PortName { get; set; } = "COM1";
        public int BaudRate { get; set; } = 9600;
        public string Memo { get; set; } = "";
        public string? ImagePath { get; set; }
        public string? Barcode { get; set; }
        public string? QrCode { get; set; }
    }
}
