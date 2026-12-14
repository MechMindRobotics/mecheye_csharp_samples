/*
With this sample, you can retrieve point clouds in the custom reference frame.
*/

using System;
using MMind.Eye;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;


class TransformPointCloud
{
    private static void AcquisitionCallback(ref ProfileBatch batch, IntPtr pUser)
    {
        if (!batch.GetErrorStatus().IsOK())
        {
            Console.WriteLine("Error occurred during data acquisition");
            Utils.ShowError(batch.GetErrorStatus());
        }

        var handle = GCHandle.FromIntPtr(pUser);
        var outputBatch = handle.Target as ProfileBatch;
        lock (outputBatch)
        {
            outputBatch.Append(batch);
        }
    }

    private static bool AcquireProfileDataUsingCallback(Profiler profiler, ProfilerType profilerType,
                                                        ref ProfileBatch profileBatch,
                                                        bool isSoftwareTrigger)
    {
        profileBatch.Clear();

        if (!Utils.TrySetCallbackRetrievalTimeout(profiler.CurrentUserSet(), profilerType, 60000))
            return false;

        var handle = GCHandle.Alloc(profileBatch);
        try
        {
            var status = profiler.RegisterAcquisitionCallback(AcquisitionCallback, (IntPtr)handle);
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                return false;
            }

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
                lock (profileBatch)
                {
                    if (profileBatch.Height() != 0)
                        break;
                }
                Thread.Sleep(500);
            }

            Console.WriteLine("Stop data acquisition.");
            status = profiler.StopAcquisition();
            if (!status.IsOK())
                Utils.ShowError(status);
            return status.IsOK();
        }
        finally
        {
            handle.Free();
        }
    }

    private static bool AcquireProfileData(Profiler profiler, ProfileBatch totalBatch, int captureLineCount, int dataWidth, bool isSoftwareTrigger)
    {
        /* Call startAcquisition() to enter the laser profiler into the acquisition ready status, and
        then call triggerSoftware() to start the data acquisition (triggered by software).*/
        Console.WriteLine("Start data acquisition.");
        {
            var _pt = new ProfilerType();
            profiler.GetProfilerType(ref _pt);
            if (Utils.IsAioProfiler(_pt))
                profiler.CurrentUserSet().SetEnumValue("WorkMode", "ScanMode");
        }
        var status = profiler.StartAcquisition();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            return false;
        }

        if (isSoftwareTrigger)
        {
            status = profiler.TriggerSoftware();
            if (!status.IsOK())
            {
                Utils.ShowError(status);
                return false;
            }
        }

        totalBatch.Clear();
        totalBatch.Reserve((ulong)captureLineCount);
        while (totalBatch.Height() < (ulong)captureLineCount)
        {
            // Retrieve the profile data
            var batch = new ProfileBatch((ulong)dataWidth);
            status = profiler.RetrieveBatchData(ref batch);
            if (status.IsOK())
            {
                if (!totalBatch.Append(batch))
                    break;
                Thread.Sleep(200);
            }
            else
            {
                Utils.ShowError(status);
                return false;
            }
        }

        Console.WriteLine("Stop data acquisition.");
        status = profiler.StopAcquisition();
        if (!status.IsOK())
            Utils.ShowError(status);
        return status.IsOK();
    }


    private static void SetParameters(UserSet userSet, ProfilerType profilerType)
    {
        var paramsInfo = Utils.GetProfilerParams(profilerType);

        // Set the "Data Acquisition Trigger Source" parameter to "Software"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.TriggerSourceParameterName, "Software"));

        // Set the "Line Scan Trigger Source" parameter to "Fixed rate"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.LineScanTriggerSourceParameterName, "FixedRate"));

        // Set the fixed-rate scan speed to 1000 Hz
        Utils.ShowError(userSet.SetFloatValue(paramsInfo.LineTriggerRateParameterName, 1000));

        // Set the "Scan Line Count" parameter (the number of lines to be scanned) to 1600
        Utils.ShowError(userSet.SetIntValue(paramsInfo.LineCountParameterName, 1600));
    }

    /// Convert the profile data to an untextured point cloud in the custom reference frame and save it
    /// to a PLY file.
    private static void ConvertBatchToPointCloudWithTransformation(ProfileBatch batch, UserSet userSet, ProfilerType profilerType, FrameTransformation coordTransformation)
    {
        if (batch.IsEmpty())
            return;

        if (!Utils.TryGetProfilerResolution(userSet, profilerType, out double xResolution, out double yResolution))
            return;
        // Uncomment the following lines for custom Y Unit
        // // Prompt to enter the desired encoder resolution, which is the travel distance corresponding to
        // // one quadrature signal.
        // Console.WriteLine("Please enter the desired encoder resolution (integer, unit: μm, min: 1, max: 65535): ");
        // while (true)
        // {
        //     string str = Console.ReadLine();
        //     if (double.TryParse(str, out yResolution) && yResolution >= 1 && yResolution <= 65535)
        //         break;
        //     Console.WriteLine("Input invalid! Please enter the desired encoder resolution (integer, unit: μm, min: 1, max: 65535): ");
        // }

        if (!Utils.TryGetProfilerTriggerInfo(userSet, profilerType, out bool useEncoderValues, out int triggerInterval))
            return;

        Console.WriteLine("Save the transformed point cloud.");
        var transformedPointCloud = PointCloudTransformationForProfiler.TransformPointCloud(coordTransformation, batch.GetUntexturedPointCloud(xResolution, yResolution, useEncoderValues, triggerInterval));
        Utils.ShowError(ProfileBatch.SaveUntexturedPointCloud(ref transformedPointCloud, FileFormat.PLY, "PointCloud.ply"));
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
            SetParameters(userSet, profilerType);

            if (!Utils.TryGetProfilerDimensions(userSet, profilerType, out int dataWidth, out int captureLineCount))
                return -1;

            // Define a ProfileBatch object to store the profile data
            var profileBatch = new ProfileBatch((ulong)dataWidth);

            if (!Utils.TryGetProfilerTriggerSource(userSet, profilerType, out int dataAcquisitionTriggerSource))
                return -1;
            bool isSoftwareTrigger = dataAcquisitionTriggerSource == 0;

            if (!Utils.TrySetCallbackRetrievalTimeout(userSet, profilerType, 60000))
                return -1;

            if (Utils.IsSplitProfiler(profilerType))
            {
                if (!AcquireProfileData(profiler, profileBatch, captureLineCount, dataWidth, isSoftwareTrigger))
                    return -1;
            }
            else
            {
                if (!AcquireProfileDataUsingCallback(profiler, profilerType, ref profileBatch, isSoftwareTrigger))
                    return -1;
            }

            if (profileBatch.CheckFlag(ProfileBatch.BatchFlag.Incomplete))
                Console.WriteLine("Part of the batch's data is lost, the number of valid profiles is: {0}", profileBatch.ValidHeight());
            // Obtain the rigid body transformation from the camera reference frame to the custom reference
            // frame
            // The custom reference frame can be adjusted using the "Custom Reference Frame" tool in
            // Mech - Eye Viewer.The rigid body transformations are automatically calculated after the
            // settings in this tool have been applied
            var coordinateTransformation = PointCloudTransformationForProfiler.GetTransformationParams(profiler);
            if (!coordinateTransformation.IsValid())
            {
                Console.WriteLine("Transformation parameters are not set. Please configure the transformation parameters using the custom coordinate system tool in the client.");
            }
            // Transform the reference frame, generate the untextured point cloud, and save the point cloud
            ConvertBatchToPointCloudWithTransformation(profileBatch, userSet, profilerType, coordinateTransformation);

            // Disconnect from the laser profiler
            profiler.Disconnect();
            Console.WriteLine("Disconnected from the profiler successfully.");
            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return 0;
        }
    }
}
