using System;
using System.ComponentModel;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Printing;
using System.Security;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace ThermalReceiptPrinter
{
    public partial class MainWindow : Window
    {
        private readonly ThermalPrinterService _printerService = new();
        private readonly DriverPrinterService _driverPrinterService = new();

        /// <summary>화면과 출력 설정을 초기화합니다.</summary>
        public MainWindow()
        {
            InitializeComponent();
            InitializeSettings();
        }

        /// <summary>통신속도와 포트 목록의 초기값을 설정합니다.</summary>
        private void InitializeSettings()
        {
            int[] baudRates = { 9600, 19200, 38400, 57600, 115200 };
            foreach (int rate in baudRates)
                CmbBaudRate.Items.Add(rate);
            CmbBaudRate.SelectedItem = 115200;

            RefreshSerialPorts();
        }

        /// <summary>시리얼 포트 목록을 다시 읽고 선택 상태를 복원합니다.</summary>
        private void RefreshSerialPorts()
        {
            string? currentSelection = CmbPorts.SelectedItem?.ToString();
            CmbPorts.Items.Clear();

            string[] ports;
            try
            {
                ports = SerialPort.GetPortNames();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException || ex is Win32Exception)
            {
                MessageBox.Show($"COM 포트 목록을 가져오지 못했습니다:\n{ex.Message}",
                                "포트 탐색 오류", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var sortedPorts = ports.OrderBy(p =>
            {
                if (p.StartsWith("COM", StringComparison.OrdinalIgnoreCase) && int.TryParse(p.Substring(3), out int num))
                    return num;
                return int.MaxValue;
            }).ToArray();

            foreach (var port in sortedPorts)
            {
                CmbPorts.Items.Add(port);
            }

            if (!string.IsNullOrEmpty(currentSelection) && CmbPorts.Items.Contains(currentSelection))
            {
                CmbPorts.SelectedItem = currentSelection;
            }
            else if (CmbPorts.Items.Count > 0)
            {
                CmbPorts.SelectedIndex = 0;
            }
        }

        /// <summary>포트 목록을 열 때 연결 상태를 갱신합니다.</summary>
        private void CmbPorts_DropDownOpened(object sender, EventArgs e)
        {
            RefreshSerialPorts();
        }

        /// <summary>드라이버 모드를 선택하면 프린터 목록을 갱신합니다.</summary>
        private void PrintMode_Click(object sender, RoutedEventArgs e)
        {
            if (RbDriver.IsChecked == true)
            {
                RefreshPrinters();
            }
        }

        /// <summary>프린터 목록을 열 때 설치된 대기열을 다시 조회합니다.</summary>
        private void CmbPrinters_DropDownOpened(object sender, EventArgs e)
        {
            RefreshPrinters();
        }

        /// <summary>Windows 프린터 목록을 갱신하고 기존 선택을 유지합니다.</summary>
        private void RefreshPrinters()
        {
            string? currentSelection = CmbPrinters.SelectedItem as string;
            CmbPrinters.Items.Clear();

            try
            {
                using var server = new LocalPrintServer();
                using var queues = server.GetPrintQueues(new[]
                {
                    EnumeratedPrintQueueTypes.Local,
                    EnumeratedPrintQueueTypes.Connections
                });
                foreach (PrintQueue queue in queues)
                {
                    using (queue)
                    {
                        CmbPrinters.Items.Add(queue.FullName);
                    }
                }

                if (currentSelection != null && CmbPrinters.Items.Contains(currentSelection))
                    CmbPrinters.SelectedItem = currentSelection;
                else if (currentSelection == null && CmbPrinters.Items.Count > 0)
                    CmbPrinters.SelectedIndex = 0;
            }
            catch (Exception ex) when (ex is PrintSystemException || ex is Win32Exception || ex is UnauthorizedAccessException || ex is IOException || ex is SecurityException)
            {
                CmbPrinters.Items.Clear();
                MessageBox.Show($"프린터 목록을 가져오지 못했습니다:\n{ex.Message}",
                                "프린터 탐색 오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>출력할 이미지 파일을 선택합니다.</summary>
        private void BtnBrowseImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "이미지 선택",
                Filter = "이미지 파일|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff",
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) == true)
            {
                TxtImagePath.Text = dialog.FileName;
            }
        }

        /// <summary>선택한 이미지 경로를 지웁니다.</summary>
        private void BtnClearImage_Click(object sender, RoutedEventArgs e)
        {
            TxtImagePath.Clear();
        }

        /// <summary>선택한 출력 방식으로 영수증을 전송합니다.</summary>
        private async void BtnPrintReceipt_Click(object sender, RoutedEventArgs e)
        {
            bool useDriver = RbDriver.IsChecked == true;
            string? printerName = null;
            string? portName = null;
            int baudRate = 0;

            if (useDriver)
            {
                if (CmbPrinters.SelectedItem is not string selectedPrinter)
                {
                    MessageBox.Show("프린터를 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                printerName = selectedPrinter;
            }
            else
            {
                if (CmbPorts.SelectedItem is not string selectedPort)
                {
                    MessageBox.Show("사용 가능한 COM 포트가 없습니다. 연결 상태를 확인한 후 포트 목록을 다시 열어 주세요.",
                                    "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (CmbBaudRate.SelectedItem is not int selectedBaudRate)
                {
                    MessageBox.Show("통신속도를 선택해 주세요.", "알림", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                portName = selectedPort;
                baudRate = selectedBaudRate;
            }

            ReceiptPrintOptions options = CreatePrintOptions(portName, baudRate);

            SetUiBusy(true);

            try
            {
                if (printerName != null)
                    await _driverPrinterService.PrintReceiptAsync(printerName, options);
                else
                    await Task.Run(() => _printerService.PrintReceipt(options));

                MessageBox.Show("영수증이 프린터로 전송되었습니다. 실제 출력 상태는 프린터에서 확인해 주세요.", "전송 완료", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                string target = useDriver ? $"프린터({printerName})" : $"포트 번호({portName})";
                MessageBox.Show($"출력 중 오류가 발생했습니다:\n{ex.Message}\n\n* {target} 및 프린터 전원/연결 상태를 확인해주세요.",
                                "출력 오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetUiBusy(false);
            }
        }

        /// <summary>화면 입력값을 인쇄 옵션으로 변환합니다.</summary>
        private ReceiptPrintOptions CreatePrintOptions(string? portName, int baudRate)
        {
            string? barcode = null;
            string? qrCode = null;
            if (TxtBarcode.Text.Length > 0 && CmbBarcodeType.SelectedItem is ComboBoxItem selectedType)
            {
                if (selectedType.Content is "CODE128")
                    barcode = TxtBarcode.Text;
                else if (selectedType.Content is "QR")
                    qrCode = TxtBarcode.Text;
            }

            return new ReceiptPrintOptions
            {
                PortName = portName ?? string.Empty,
                BaudRate = baudRate,
                Memo = TxtMemo.Text,
                ImagePath = TxtImagePath.Text,
                Barcode = barcode,
                QrCode = qrCode
            };
        }

        /// <summary>출력 중 화면 입력을 잠그거나 다시 활성화합니다.</summary>
        private void SetUiBusy(bool isBusy)
        {
            BtnPrint.IsEnabled = !isBusy;
            RbComPort.IsEnabled = !isBusy;
            RbDriver.IsEnabled = !isBusy;
            CmbPrinters.IsEnabled = !isBusy;
            CmbPorts.IsEnabled = !isBusy;
            CmbBaudRate.IsEnabled = !isBusy;
            TxtMemo.IsEnabled = !isBusy;
            TxtBarcode.IsEnabled = !isBusy;
            CmbBarcodeType.IsEnabled = !isBusy;
            TxtImagePath.IsEnabled = !isBusy;
            BtnBrowseImage.IsEnabled = !isBusy;
            BtnClearImage.IsEnabled = !isBusy;
        }
    }
}
