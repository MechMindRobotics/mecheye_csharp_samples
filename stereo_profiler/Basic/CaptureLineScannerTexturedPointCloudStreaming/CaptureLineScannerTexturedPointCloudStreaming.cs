// With this sample, you can obtain and save the textured point cloud of a swing line scanner
// using streaming acquisition. The acquired data is delivered in incremental batches via a
// registered callback, and the final batch (marked as the complete data) carries the full result.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using MMind.Eye;

class CaptureLineScannerTexturedPointCloudStreaming
{
    // Protects the streaming state shared between the acquisition callback and
    // the main thread. Monitor.Wait/Pulse on this object provides the bounded
    // wait for the complete data (equivalent to std::condition_variable::wait_for).
    private static readonly object frameLock = new object();

    // Holds the incremental acquisition state collected by the callback function.
    // The batch that reports complete data carries the full result of the
    // acquisition and is stored for later use.
    class StreamingState
    {
        public int BatchCount = 0;
        public FrameData FinalFrame = new FrameData();
        public bool ScanComplete = false;
    }

    // Define the callback function for retrieving the incremental batches
    private static void CallbackFunc(FrameData frame, IntPtr pUser)
    {
        var state = (StreamingState)GCHandle.FromIntPtr(pUser).Target;
        lock (frameLock)
        {
            ++state.BatchCount;
            if (frame.IsScanComplete())
            {
                // Make a C++ copy of the frame (increments the internal handle reference)
                // so the data stays valid after the callback returns.
                state.FinalFrame = new FrameData(frame);
                state.ScanComplete = true;
                Monitor.Pulse(frameLock);
                if (frame.GetErrorStatus().IsOK())
                    Console.WriteLine("Received the complete data (batch {0}).", state.BatchCount);
                else
                    Console.WriteLine("Warning: this scan has finished and all data has been returned, " +
                                      "but the data may be incomplete.");
            }
            else
            {
                Console.WriteLine("Received incremental batch {0}.", state.BatchCount);
            }
        }
    }

    static bool StopAcquisition(LineScanner scanner)
    {
        Console.WriteLine("Stop data acquisition.");
        var status = scanner.StopAcquisition();
        if (!status.IsOK())
            Utils.ShowError(status);
        return status.IsOK();
    }

    static bool AcquireFrameUsingStreamingCallback(LineScanner scanner, out FrameData outFrame)
    {
        var state = new StreamingState();
        GCHandle handle = GCHandle.Alloc(state);
        IntPtr param = (IntPtr)handle;

        // Register the callback function
        var status = scanner.RegisterAcquisitionCallback(CallbackFunc, param);
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            handle.Free();
            outFrame = state.FinalFrame;
            return false;
        }

        // Call StartAcquisition() to enter the line scanner into the acquisition ready status
        Console.WriteLine("Start data acquisition.");
        status = scanner.StartAcquisition();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            handle.Free();
            outFrame = state.FinalFrame;
            return false;
        }

        // Call TriggerSoftware() to start the data acquisition
        status = scanner.TriggerSoftware();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            StopAcquisition(scanner);
            handle.Free();
            outFrame = state.FinalFrame;
            return false;
        }

        // Wait until the complete data is received or timeout.
        bool acquired = false;
        lock (frameLock)
        {
            while (!state.ScanComplete)
            {
                if (!Monitor.Wait(frameLock, TimeSpan.FromSeconds(60)))
                {
                    Console.WriteLine("Timed out waiting for the acquisition to complete.");
                    break;
                }
            }
            acquired = state.ScanComplete;
        }

        outFrame = state.FinalFrame;
        // Stop the acquisition on every path once it has been started.
        bool stopOK = StopAcquisition(scanner);
        handle.Free();
        return acquired && stopOK;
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

            // Select streaming acquisition: incremental batches are delivered via the callback,
            // and the final batch is marked as the complete data of the acquisition.
            var status = scanner.SetStreamingAcquire();
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                scanner.Disconnect();
                return;
            }

            if (!AcquireFrameUsingStreamingCallback(scanner, out var frame))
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
