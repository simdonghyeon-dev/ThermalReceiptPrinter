using System;
using System.Printing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ThermalReceiptPrinter
{
    public class DriverPrinterService
    {
        /// <summary>STA 스레드에서 선택한 프린터로 인쇄합니다.</summary>
        public Task PrintReceiptAsync(string printerName, ReceiptPrintOptions options)
        {
            var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    PrintReceipt(printerName, options);
                    completion.SetResult();
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            return completion.Task;
        }

        /// <summary>프린터의 용지 설정을 확인하고 인쇄 작업을 전송합니다.</summary>
        private static void PrintReceipt(string printerName, ReceiptPrintOptions options)
        {
            using var server = new LocalPrintServer();
            using var queues = server.GetPrintQueues(new[]
            {
                EnumeratedPrintQueueTypes.Local,
                EnumeratedPrintQueueTypes.Connections
            });
            PrintQueue? selectedQueue = null;
            try
            {
                foreach (PrintQueue queue in queues)
                {
                    if (queue.FullName == printerName && selectedQueue == null)
                        selectedQueue = queue;
                    else
                        queue.Dispose();
                }

                if (selectedQueue == null)
                    throw new InvalidOperationException("선택한 프린터를 찾을 수 없습니다. 목록을 다시 확인해 주세요.");

                PrintTicket ticket = selectedQueue.UserPrintTicket ?? selectedQueue.DefaultPrintTicket;
                PrintCapabilities capabilities = selectedQueue.GetPrintCapabilities(ticket);
                PageImageableArea area = capabilities.PageImageableArea
                    ?? throw new InvalidOperationException("프린터의 인쇄 가능 영역을 확인할 수 없습니다. 드라이버의 용지 설정을 확인해 주세요.");
                double width = capabilities.OrientedPageMediaWidth ?? 0;
                double height = capabilities.OrientedPageMediaHeight ?? 0;
                if (width <= 0 || height <= 0 || area.ExtentWidth <= 0 || area.ExtentHeight <= 0 ||
                    area.OriginWidth < 0 || area.OriginHeight < 0 ||
                    area.OriginWidth + area.ExtentWidth > width || area.OriginHeight + area.ExtentHeight > height)
                    throw new InvalidOperationException("프린터의 용지 크기 또는 인쇄 가능 영역이 올바르지 않습니다.");

                var paginator = CreateDocument(options, new Size(width, height),
                    new Rect(area.OriginWidth, area.OriginHeight, area.ExtentWidth, area.ExtentHeight));
                var writer = PrintQueue.CreateXpsDocumentWriter(selectedQueue);
                writer.Write(paginator, ticket);
            }
            finally
            {
                selectedQueue?.Dispose();
            }
        }

        /// <summary>본문과 이미지로 인쇄 가능한 페이지 문서를 구성합니다.</summary>
        public static DocumentPaginator CreateDocument(ReceiptPrintOptions options, Size pageSize, Rect printableArea)
        {
            ArgumentNullException.ThrowIfNull(options);
            if (pageSize.Width <= 0 || pageSize.Height <= 0 || printableArea.IsEmpty ||
                printableArea.Width <= 0 || printableArea.Height <= 0 || printableArea.Left < 0 || printableArea.Top < 0 ||
                printableArea.Right > pageSize.Width || printableArea.Bottom > pageSize.Height)
                throw new ArgumentException("용지 크기 또는 인쇄 가능 영역이 올바르지 않습니다.");

            var document = new FlowDocument
            {
                PageWidth = pageSize.Width,
                PageHeight = pageSize.Height,
                PagePadding = new Thickness(printableArea.Left, printableArea.Top,
                    pageSize.Width - printableArea.Right, pageSize.Height - printableArea.Bottom),
                ColumnWidth = printableArea.Width,
                FontFamily = new FontFamily("Malgun Gothic"),
                FontSize = 12
            };

            if (!string.IsNullOrEmpty(options.Memo))
            {
                string memo = ReceiptText.NormalizeLineEndings(options.Memo);
                foreach (string line in memo.Split('\n'))
                    document.Blocks.Add(new Paragraph(new Run(line.Length == 0 ? "\u00A0" : line)) { Margin = new Thickness(0) });
            }

            if (!string.IsNullOrEmpty(options.ImagePath))
                AddImage(document, ImagePrinter.LoadImage(options.ImagePath), printableArea, false);
            if (!string.IsNullOrEmpty(options.Barcode))
                AddImage(document, BarcodePrinter.CreateCode128Image(options.Barcode), printableArea, true);
            if (!string.IsNullOrEmpty(options.QrCode))
                AddImage(document, QrCodePrinter.CreateImage(options.QrCode), printableArea, true);

            var paginator = ((IDocumentPaginatorSource)document).DocumentPaginator;
            paginator.PageSize = pageSize;
            return paginator;
        }

        /// <summary>이미지를 용지 영역에 맞게 배치하고 필요하면 페이지 단위로 나눕니다.</summary>
        private static void AddImage(FlowDocument document, BitmapSource image, Rect area, bool isCode)
        {
            double scale = Math.Min(1, area.Width / image.PixelWidth);
            if (scale > area.Height || (isCode && image.PixelHeight * scale > area.Height))
                throw new InvalidOperationException("이미지가 프린터의 인쇄 가능 영역보다 큽니다. 용지 설정을 확인해 주세요.");

            int bandHeight = isCode ? image.PixelHeight : Math.Max(1, (int)Math.Min(image.PixelHeight, Math.Floor(area.Height / scale)));
            for (int top = 0; top < image.PixelHeight;)
            {
                int height = Math.Min(bandHeight, image.PixelHeight - top);
                var cropped = new CroppedBitmap(image, new Int32Rect(0, top, image.PixelWidth, height));
                var control = new Image
                {
                    Source = cropped,
                    Width = image.PixelWidth * scale,
                    Height = height * scale,
                    Stretch = Stretch.Fill,
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                if (isCode)
                    RenderOptions.SetBitmapScalingMode(control, BitmapScalingMode.NearestNeighbor);
                document.Blocks.Add(new BlockUIContainer(control) { Margin = new Thickness(0), Padding = new Thickness(0) });
                top += height;
            }
        }
    }
}
