// With this sample, you can save the virtual device file of a line scanner.
// Note: The virtual device file can be opened with Mech-Eye Viewer.
using System;
using MMind.Eye;

class SaveLineScannerVirtualDevice
{
    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            Console.WriteLine("Start saving the virtual device file. This may take up to a few minutes.");
            // Enter the name for the virtual device file. Please ensure that the file name is encoded in
            // UTF-8 format. You can add a path before the name to specify the path for saving the file.
            const string virtualFile = "LineScanner.mraw";
            Utils.ShowError(scanner.SaveVirtualDeviceFile(virtualFile),
                "The virtual device file has been saved.");

            scanner.Disconnect();
            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }
}
