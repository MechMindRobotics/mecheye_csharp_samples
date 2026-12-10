// With this sample, you can obtain and print the line scanner information, such as model,
// serial number, firmware version, and temperatures.
using System;
using MMind.Eye;

class PrintLineScannerInfo
{
    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            var scannerInfo = new LineScannerInfo();
            Utils.ShowError(scanner.GetLineScannerInfo(scannerInfo));
            Utils.PrintLineScannerInfo(scannerInfo);

            var temperature = new LineScannerTemperature();
            Utils.ShowError(scanner.GetTemperature(temperature));
            Utils.PrintLineScannerTemperature(temperature);

            scanner.Disconnect();
            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }
}
