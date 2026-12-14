// With this sample, you can continuously acquire and save the untextured point clouds of a swing
// line scanner. The "AcquisitionMode" parameter is set to "Continuous" and the trigger source is
// software: after each software trigger, the sample waits until all data of the current
// acquisition has been received, and then triggers the next acquisition with software again.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using MMind.Eye;

class CaptureLineScannerPointCloudContinuous
{
    private const int AcquisitionCount = 3;

    private static readonly object frameLock = new object();

    class FrameState
    {
        public FrameData Frame = new FrameData();
        public bool FrameArrived = false;
    }

    private static void CallbackFunc(FrameData frame, IntPtr pUser)
    {
        var state = (FrameState)GCHandle.FromIntPtr(pUser).Target;
        lock (frameLock)
        {
            if (frame.IsScanComplete())
            {
                // Make a C++ copy of the frame (increments the internal handle reference)
                // so the data stays valid after the callback returns.
                state.Frame.Dispose();
                state.Frame = new FrameData(frame);
                state.FrameArrived = true;
                Monitor.Pulse(frameLock);
            }
        }
    }

    // Triggers one acquisition with software and waits until all data has been received.
    static bool TriggerOnceAndWaitForFrame(LineScanner scanner, FrameState state, out FrameData outFrame)
    {
        lock (frameLock)
        {
            // Dispose the wrapper being replaced: the frame data owns native memory,
            // and multiple copies share it via reference counting, so disposing here
            // only releases this reference.
            state.Frame.Dispose();
            state.Frame = new FrameData();
            state.FrameArrived = false;
        }

        // Call TriggerSoftware() to start one round of data acquisition
        var status = scanner.TriggerSoftware();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            outFrame = new FrameData();
            return false;
        }

        // Wait until all data of this acquisition is received or timeout.
        bool acquired = false;
        lock (frameLock)
        {
            while (!state.FrameArrived)
            {
                if (!Monitor.Wait(frameLock, TimeSpan.FromSeconds(60)))
                {
                    Console.WriteLine("Timed out waiting for the acquisition to complete.");
                    break;
                }
            }
            acquired = state.FrameArrived;
            outFrame = new FrameData(state.Frame);
        }
        if (!acquired)
            return false;

        // An error frame is delivered as an empty FrameData carrying an error status.
        bool frameReady = !outFrame.IsEmpty();
        if (!frameReady)
        {
            Console.WriteLine("The received frame data is empty.");
            Utils.ShowError(outFrame.GetErrorStatus());
        }

        return frameReady;
    }

    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            var userSet = scanner.CurrentUserSet();
            // Select the 3D-only preset to obtain a LineScannerFrame3D
            Utils.ShowError(userSet.SetEnumValue("WorkMode", "ScanMode"));
            Utils.ShowError(userSet.SetEnumValue("AcquisitionPreset", "Data3D"));

            // Save the original values of the persistent parameters modified below, so that
            // they can be restored before disconnecting.
            int originalAcquisitionMode = 0;
            var getModeStatus = userSet.GetEnumValue("AcquisitionMode", ref originalAcquisitionMode);
            int originalTriggerSource = 0;
            var getTriggerStatus = userSet.GetEnumValue("TriggerSource", ref originalTriggerSource);
            if (!getModeStatus.IsOK() || !getTriggerStatus.IsOK())
            {
                Utils.ShowError(getModeStatus);
                Utils.ShowError(getTriggerStatus);
                Console.WriteLine("Failed to read the original parameter values. "
                                  + "The sample will not modify any parameter.");
                scanner.Disconnect();
                return;
            }

            // Set the acquisition mode to "Continuous"
            Utils.ShowError(userSet.SetEnumValue("AcquisitionMode", "Continuous"));

            // Set the trigger source to software
            Utils.ShowError(userSet.SetEnumValue("TriggerSource", "Software"));

            Utils.ShowError(userSet.SetIntValue("ScanTime", 2000));
            Utils.ShowError(userSet.SetIntValue("ZNear", 1000));
            Utils.ShowError(userSet.SetIntValue("ZFar", 3000));

            // Select whole-frame acquisition: the complete frame of each acquisition is delivered at once
            var status = scanner.SetWholeAcquire();
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                RestoreModifiedParameters(userSet, originalAcquisitionMode, originalTriggerSource);
                scanner.Disconnect();
                return;
            }

            // Register the callback function
            var state = new FrameState();
            GCHandle handle = GCHandle.Alloc(state);
            IntPtr param = (IntPtr)handle;

            status = scanner.RegisterAcquisitionCallback(CallbackFunc, param);
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                handle.Free();
                RestoreModifiedParameters(userSet, originalAcquisitionMode, originalTriggerSource);
                scanner.Disconnect();
                return;
            }

            // Call StartAcquisition() to enter the line scanner into the acquisition ready status.
            // In continuous mode, StartAcquisition() is called only once.
            Console.WriteLine("Start data acquisition.");
            status = scanner.StartAcquisition();
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                handle.Free();
                RestoreModifiedParameters(userSet, originalAcquisitionMode, originalTriggerSource);
                scanner.Disconnect();
                return;
            }

            for (int i = 0; i < AcquisitionCount; ++i)
            {
                Console.WriteLine("Acquisition " + (i + 1) + " of " + AcquisitionCount + ": trigger with software.");

                // Trigger one acquisition and wait until all data has been received
                if (!TriggerOnceAndWaitForFrame(scanner, state, out var frame))
                {
                    StopAcquisition(scanner);
                    handle.Free();
                    RestoreModifiedParameters(userSet, originalAcquisitionMode, originalTriggerSource);
                    scanner.Disconnect();
                    return;
                }

                // The frame and the object returned by GetFrame3D() own native memory
                // (transferred by %newobject); dispose them to release it immediately.
                using (frame)
                using (var frame3D = frame.GetFrame3D())
                {
                    if (frame3D == null || frame3D.IsEmpty())
                    {
                        Console.WriteLine("The captured 3D frame is empty.");
                        continue;
                    }

                    string pointCloudFile = "PointCloud_" + (i + 1) + ".ply";
                    Utils.ShowError(
                        frame3D.SaveUntexturedAlignedPointCloud(FileFormat.PLY, pointCloudFile),
                        "Capture and save the untextured point cloud: " + pointCloudFile);
                }
            }

            StopAcquisition(scanner);
            handle.Free();

            // Restore the persistent parameters modified by this sample
            RestoreModifiedParameters(userSet, originalAcquisitionMode, originalTriggerSource);

            // Disconnect from the line scanner
            scanner.Disconnect();
            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }

    static void RestoreModifiedParameters(UserSet userSet, int originalAcquisitionMode,
                                          int originalTriggerSource)
    {
        Utils.ShowError(userSet.SetEnumValue("AcquisitionMode", originalAcquisitionMode));
        Utils.ShowError(userSet.SetEnumValue("TriggerSource", originalTriggerSource));
    }

    static bool StopAcquisition(LineScanner scanner)
    {
        Console.WriteLine("Stop data acquisition.");
        var status = scanner.StopAcquisition();
        if (!status.IsOK())
            Utils.ShowError(status);
        return status.IsOK();
    }
}
