/*
With this sample, you can correct the X-axis and Z-axis vibrations in the profiles (aligning the
profiles) and obtain the corrected profile data.

NOTE: The profile alignment function can only be applied after all profiles have been retrieved.
Therefore, the profile data must be retrieved with a callback function instead of polling.
*/

using System;
using MMind.Eye;
using Emgu.CV;
using Emgu.CV.CvEnum;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class ProfileAlignment
{
    private static readonly Mutex mut = new Mutex();

    // Define the callback function for retrieving the profile data
    private static void CallbackFunc(ref ProfileBatch batch, IntPtr pUser)
    {
        mut.WaitOne();
        if (!batch.GetErrorStatus().IsOK())
        {
            Console.WriteLine("Error occurred during data acquisition");
            Utils.ShowError(batch.GetErrorStatus());
        }
        GCHandle handle = GCHandle.FromIntPtr(pUser);
        var outputBatch = (handle.Target as ProfileBatch);
        outputBatch.Append(batch);
        mut.ReleaseMutex();
    }

    private static bool AcquireProfileDataUsingCallback(Profiler profiler, ProfilerType profilerType, ref ProfileBatch profileBatch, bool isSoftwareTrigger)
    {
        profileBatch.Clear();

        if (!Utils.TrySetCallbackRetrievalTimeout(profiler.CurrentUserSet(), profilerType, 60000))
            return false;

        // Register the callback function
        GCHandle handle = GCHandle.Alloc(profileBatch);
        IntPtr param = (IntPtr)handle;
        var status = profiler.RegisterAcquisitionCallback(CallbackFunc, param);
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            return false;
        }

        // Call the startAcquisition to take the laser profiler into the data acquisition status
        // Start data acquisition
        Console.WriteLine("Start data acquisition!");
        {
            var _pt = new ProfilerType();
            profiler.GetProfilerType(ref _pt);
            if (Utils.IsAioProfiler(_pt))
                profiler.CurrentUserSet().SetEnumValue("WorkMode", "ScanMode");
        }
        status = profiler.StartAcquisition();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            return false;
        }


        // Call the triggerSoftware to start capturing a frame
        if (isSoftwareTrigger)
        {
            status = profiler.TriggerSoftware();
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                return false;
            }
        }

        while (true)
        {
            mut.WaitOne();
            if (profileBatch.Height() == 0)
            {
                mut.ReleaseMutex();
                Thread.Sleep(500);
            }
            else
            {
                mut.ReleaseMutex();
                break;
            }
        }

        Console.WriteLine("Stop data acquisition.");
        status = profiler.StopAcquisition();
        if (!status.IsOK())
            Utils.ShowError(status);
        return status.IsOK();
    }

    private static void SaveMap(MMind.Eye.ProfileBatch batch, string path)
    {
        if (batch.IsEmpty())
        {
            Console.WriteLine("The depth map cannot be saved because the batch does not contain any profile data.");
            return;
        }
        var depth = batch.GetDepthMap();
        Mat depth32F = new Mat(unchecked((int)depth.Height()), unchecked((int)depth.Width()), DepthType.Cv32F, 1, depth.Data(), unchecked((int)depth.Width()) * 4);
        CvInvoke.Imwrite(path, depth32F);
    }

    static int Main()
    {
        var profiler = new Profiler();
        using (profiler)
        {
            if (!Utils.FindAndConnect(ref profiler))
            {
                Console.ReadKey();
                return -1;
            }

            if (!Utils.ConfirmCapture())
            {
                profiler.Disconnect();
                Console.ReadKey();
                return 0;
            }

            var userSet = profiler.CurrentUserSet();
            var profilerType = new ProfilerType();
            profiler.GetProfilerType(ref profilerType);

            if (!Utils.TryGetProfilerDimensions(userSet, profilerType, out int dataWidth, out int captureLineCount))
                return -1;

            var paramsInfo = Utils.GetProfilerParams(profilerType);

            // Enable the Z-axis profile alignment function
            Utils.ShowError(userSet.SetBoolValue(paramsInfo.EnableXAxisAlignmentParameterName, true));
            // Enable the X-axis profile alignment function
            Utils.ShowError(userSet.SetBoolValue(paramsInfo.EnableZAxisAlignmentParameterName, true));

            // Define a ProfileBatch object to store the profile data
            var profileBatch = new ProfileBatch((ulong)dataWidth);

            if (!Utils.TryGetProfilerTriggerSource(userSet, profilerType, out int dataAcquisitionTriggerSource))
                return -1;
            bool isSoftwareTrigger = dataAcquisitionTriggerSource == 0;

            if (!Utils.TrySetCallbackRetrievalTimeout(userSet, profilerType, 60000))
                return -1;

            // Acquire the profile data using the callback function
            if (!AcquireProfileDataUsingCallback(profiler, profilerType, ref profileBatch, isSoftwareTrigger))
                return -1;

            if (profileBatch.CheckFlag(ProfileBatch.BatchFlag.Incomplete))
                Console.WriteLine("Part of the batch's data is lost, the number of valid profiles is: {0}", profileBatch.ValidHeight());

            Console.WriteLine("Save the depth map and the intensity image.");
            SaveMap(profileBatch, "Depth.tiff");
            profileBatch.GetIntensityImage().Save("Intensity.png");

            // Uncomment the following line to save a virtual device file using the ProfileBatch profileBatch
            // acquired.
            // Utils.ShowError(profiler.SaveVirtualDeviceFile(ref profileBatch, "test.mraw"));

            // Disconnect from the laser profiler
            profiler.Disconnect();
            Console.WriteLine("Disconnected from the profiler successfully.");
            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return 0;
        }
    }
}
