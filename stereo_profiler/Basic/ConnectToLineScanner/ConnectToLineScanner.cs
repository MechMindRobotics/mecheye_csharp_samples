// With this sample, you can connect to a line scanner.
using System;
using MMind.Eye;

class ConnectToLineScanner
{
    static int Main()
    {
        Console.WriteLine("Discovering all available line scanners...");
        var scannerInfoList = LineScanner.DiscoverLineScanners();

        if (scannerInfoList.Count == 0)
        {
            Console.WriteLine("No line scanners found.");
            return 1;
        }

        // Display the information of all available line scanners.
        for (int i = 0; i < scannerInfoList.Count; i++)
        {
            Console.WriteLine("Line scanner index: {0}", i);
            Utils.PrintLineScannerInfo(scannerInfoList[i]);
        }

        Console.WriteLine("Please enter the index of the line scanner that you want to connect: ");
        int inputIndex;

        // Enter the index of the line scanner to be connected and check if the index is valid.
        while (true)
        {
            string input = Console.ReadLine();
            if (int.TryParse(input, out inputIndex) && inputIndex >= 0 && inputIndex < scannerInfoList.Count)
                break;
            Console.WriteLine("Input invalid! Please enter the index of the line scanner that you want to " +
                              "connect: ");
        }

        var scanner = new LineScanner();
        using (scanner)
        {
            var connectStatus = scanner.Connect(scannerInfoList[inputIndex]);
            if (!connectStatus.IsOK())
            {
                Utils.ShowError(connectStatus);
                return 1;
            }
            Console.WriteLine("Connected to the line scanner successfully.");

            var disconnectStatus = scanner.Disconnect();
            if (!disconnectStatus.IsOK())
            {
                Utils.ShowError(disconnectStatus);
                return 1;
            }
            Console.WriteLine("Disconnected from the line scanner successfully.");
            return 0;
        }
    }
}
