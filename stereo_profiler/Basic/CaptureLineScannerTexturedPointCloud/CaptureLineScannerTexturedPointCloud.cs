// With this sample, you can obtain and save the textured point cloud of a swing line scanner.
// A callback function is registered to receive the frame at once.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using MMind.Eye;

class CaptureLineScannerTexturedPointCloud
{
    private static readonly Mutex mut = new Mutex();

    class FrameState
    {
        public FrameData Frame = new FrameData();
        public bool FrameArrived = false;
    }

    private static void CallbackFunc(FrameData frame, IntPtr pUser)
    {
        mut.WaitOne();
        var state = (FrameState)GCHandle.FromIntPtr(pUser).Target;
        // Make a C++ copy of the frame (increments the internal handle reference)
        // so the data stays valid after the callback returns.
        state.Frame = new FrameData(frame);
        state.FrameArrived = true;
        mut.ReleaseMutex();
    }

    static bool StopAcquisition(LineScanner scanner)
    {
        Console.WriteLine("Stop data acquisition.");
        var status = scanner.StopAcquisition();
        if (!status.IsOK())
            Utils.ShowError(status);
        return status.IsOK();
    }

    static bool AcquireFrameUsingCallback(LineScanner scanner, out FrameData outFrame)
    {
        var state = new FrameState();
        GCHandle handle = GCHandle.Alloc(state);
        IntPtr param = (IntPtr)handle;

        // Register the callback function
        var status = scanner.RegisterAcquisitionCallback(CallbackFunc, param);
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            handle.Free();
            outFrame = state.Frame;
            return false;
        }

        // Call StartAcquisition() to enter the line scanner into the acquisition ready status
        Console.WriteLine("Start data acquisition.");
        status = scanner.StartAcquisition();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            handle.Free();
            outFrame = state.Frame;
            return false;
        }

        // Call TriggerSoftware() to start the data acquisition
        status = scanner.TriggerSoftware();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            StopAcquisition(scanner);
            handle.Free();
            outFrame = state.Frame;
            return false;
        }

        // Wait until the frame data is received
        while (true)
        {
            mut.WaitOne();
            bool arrived = state.FrameArrived;
            mut.ReleaseMutex();
            if (arrived)
                break;
            Thread.Sleep(500);
        }

        // An error frame is delivered as an empty FrameData carrying an error status.
        bool frameReady = !state.Frame.IsEmpty();
        if (!frameReady)
        {
            Console.WriteLine("The received frame data is empty.");
            Utils.ShowError(state.Frame.GetErrorStatus());
        }

        outFrame = state.Frame;
        bool stopOK = StopAcquisition(scanner);
        handle.Free();
        return frameReady && stopOK;
    }

    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            var userSet = scanner.CurrentUserSet();
            // Select the preset that produces both 2D texture and 3D data
            Utils.ShowError(userSet.SetEnumValue("WorkMode", "ScanMode"));
            Utils.ShowError(userSet.SetEnumValue("AcquisitionPreset", "Data3DWithTexture"));

            Utils.ShowError(userSet.SetIntValue("ScanTime", 2000));
            Utils.ShowError(userSet.SetIntValue("ZNear", 1000));
            Utils.ShowError(userSet.SetIntValue("ZFar", 3000));

            // Select whole-frame acquisition: the complete frame is delivered at once
            var status = scanner.SetWholeAcquire();
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                scanner.Disconnect();
                return;
            }

            if (!AcquireFrameUsingCallback(scanner, out var frame))
            {
                scanner.Disconnect();
                return;
            }

            // The frame and the object returned by GetFrame2DAnd3D() own native memory
            // (transferred by %newobject); dispose them to release it immediately.
            using (frame)
            using (var frame2DAnd3D = frame.GetFrame2DAnd3D())
            {
                if (frame2DAnd3D == null || frame2DAnd3D.IsEmpty())
                {
                    Console.WriteLine("The captured 2D and 3D frame is empty.");
                    scanner.Disconnect();
                    return;
                }

                const string texturedPointCloudFile = "TexturedPointCloud.ply";
                Utils.ShowError(frame2DAnd3D.SaveTexturedAlignedPointCloud(FileFormat.PLY, texturedPointCloudFile),
                    "Capture and save the textured point cloud: " + texturedPointCloudFile);
            }

            // Disconnect from the line scanner
            scanner.Disconnect();
            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }
}
