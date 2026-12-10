/*
With this sample, you can acquire the profile data triggered with software and encoder, generate
and save the intensity image, depth map, and point cloud.
*/

using System;
using MMind.Eye;
using Emgu.CV;
using Emgu.CV.CvEnum;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class TriggerWithSoftwareAndEncoder
{
    private static readonly Mutex mut = new Mutex();

    private static void SetTimedExposure(UserSet userSet, int exposureTime)
    {
        // Set the "Exposure Mode" parameter to "Timed"
        Utils.ShowError(userSet.SetEnumValue(
            MMind.Eye.BrightnessSettings.ExposureMode.Name, "Timed"));

        // Set the "Exposure Time" parameter to {exposureTime} μs
        Utils.ShowError(
            userSet.SetIntValue(MMind.Eye.BrightnessSettings.ExposureTime.Name, exposureTime));
    }

    private static void SetHDRExposure(UserSet userSet, int exposureTime, double proportion1, double proportion2, double firstThreshold, double secondThreshold)
    {
        // Set the "Exposure Mode" parameter to "HDR"
        Utils.ShowError(userSet.SetEnumValue(
             MMind.Eye.BrightnessSettings.ExposureMode.Name,
             (int)(MMind.Eye.BrightnessSettings.ExposureMode.Value.HDR)));

        // Set the total exposure time to {exposureTime} μs
        Utils.ShowError(userSet.SetIntValue(MMind.Eye.BrightnessSettings.ExposureTime.Name,
        exposureTime));

        // Set the proportion of the first exposure phase to {proportion1}%
        Utils.ShowError(userSet.SetFloatValue(MMind.Eye.BrightnessSettings.HdrExposureTimeProportion1.Name, proportion1));

        // Set the proportion of the first + second exposure phases to {proportion2}% (that is, the
        // second exposure phase occupies {proportion2 - proportion1}%, and the third exposure phase
        // occupies {100 - proportion2}% of the total exposure time)
        Utils.ShowError(userSet.SetFloatValue(
             MMind.Eye.BrightnessSettings.HdrExposureTimeProportion2.Name, proportion2));

        // Set the first threshold to {firstThreshold}. This limits the maximum grayscale value to
        // {firstThreshold} after the first exposure phase is completed.
        Utils.ShowError(userSet.SetFloatValue(MMind.Eye.BrightnessSettings.HdrFirstThreshold​.Name,
        firstThreshold));

        // Set the second threshold to {secondThreshold}. This limits the maximum grayscale value to
        // {secondThreshold} after the second exposure phase is completed.
        Utils.ShowError(userSet.SetFloatValue(MMind.Eye.BrightnessSettings.HdrSecondThreshold.Name,
        secondThreshold));
    }

    private static void SetEncoderTrigger(UserSet userSet, ProfilerType profilerType, int triggerInterval)
    {
        var paramsInfo = Utils.GetProfilerParams(profilerType);

        // Set the "Line Scan Trigger Source" parameter to "Encoder"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.LineScanTriggerSourceParameterName, "Encoder"));

        // Set the (encoder) trigger direction / output mode
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.EncoderTriggerDirectionParameterName,
            profilerType == ProfilerType.SPLIT_TYPE_PROFILER ? "Both" : "Motion"));

        // Set the (encoder) "Trigger Signal Counting Mode" parameter to "1×"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.EncoderModeParameterName, "Multiple_1"));

        // Set the (encoder) "Trigger Interval" parameter to 10
        Utils.ShowError(userSet.SetIntValue(paramsInfo.EncoderTriggerIntervalParameterName, triggerInterval));
    }

    private static void SetParameters(UserSet userSet, ProfilerType profilerType)
    {
        var paramsInfo = Utils.GetProfilerParams(profilerType);

        Utils.SetAioWorkMode(userSet, profilerType, "PreviewMode");
        // Set the "Exposure Mode" parameter to "Timed"
        // Set the "Exposure Time" parameter to 100 μs
        SetTimedExposure(userSet, 100);

        /*You can also use the HDR exposure mode, in which the laser profiler exposes in three phases
        while acquiring one profile. In this mode, you need to set the total exposure time, the
        proportions of the three exposure phases, as well as the two thresholds of grayscale values. The
        code for setting the relevant parameters for the HDR exposure mode is given in the following
        comments.*/
        // // Set the "Exposure Mode" parameter to "HDR"
        // // Set the total exposure time to 100 μs
        // // Set the proportion of the first exposure phase to 40%
        // // Set the proportion of the first + second exposure phases to 80% (that is, the second
        // // exposure phase occupies 40%, and the third exposure phase occupies 20% of the total
        // // exposure
        // // Set the first threshold to 10. This limits the maximum grayscale value to 10 after the
        // // first exposure phase is completed.
        // // Set the second threshold to 60. This limits the maximum grayscale value to 60 after the
        // // second exposure phase is completed.
        // if (Utils.IsSplitProfiler(profilerType)) {
        //     SetHDRExposure(userSet, 100, 40, 80, 10, 60);
        // } else {
        //     // AIO HDR uses its own preset controls, not split-type HDR proportions.
        //     Utils.ShowError(userSet.SetEnumValue("ExposureMode", "HDR"));
        //     Utils.ShowError(userSet.SetIntValue("ExposureTime", 100));
        //     Utils.ShowError(userSet.SetEnumValue("MultiSlopeMode", "Preset1"));
        // }

        // // Enable outlier removal and adjust the outlier removal intensity.
        // // Set the "EnableOutlierRemoval" parameter to true
        // Utils.ShowError(
        //   userSet.SetBoolValue(MMind.Eye.ProfileProcessing.EnableOutlierRemoval.Name, true));
        // // Set the "OutlierRemovalIntensity" parameter to "VeryLow"
        // Utils.ShowError(userSet.SetEnumValue(MMind.Eye.ProfileProcessing.OutlierRemovalIntensity.Name,
        //    (int)MMind.Eye.ProfileProcessing.OutlierRemovalIntensity.Value.VeryLow));

        // Set the "Laser Power Auto Adjust" parameter to "Manual"
        if (Utils.IsAioProfiler(profilerType))
        {
            int exposureMode = 0;
            var exposureStatus = userSet.GetEnumValue("ExposureMode", ref exposureMode);
            Utils.ShowError(exposureStatus);
            // AIO Timed=0; HDR already forces manual laser power and hides this node.
            if (exposureStatus.IsOK() && exposureMode == 0)
                Utils.ShowError(userSet.SetEnumValue("LaserPowerAutoAdjust", "Manual"));
        }
        // Set the "Laser Power" parameter to 100
        Utils.ShowError(userSet.SetIntValue(MMind.Eye.BrightnessSettings.LaserPower.Name, 100));
        if (profilerType == ProfilerType.SPLIT_TYPE_PROFILER)
        {
            Utils.ShowError(userSet.SetEnumValue(MMind.Eye.BrightnessSettings.AnalogGain.Name,
                (int)MMind.Eye.BrightnessSettings.AnalogGain.Value.Gain_2));
        }
        else
        {
            Utils.ShowError(userSet.SetEnumValue(MMind.Eye.BrightnessSettings.AnalogGain.Name,
                2));
        }
        // Set the "Digital Gain" parameter to 1
        Utils.ShowError(userSet.SetIntValue(MMind.Eye.BrightnessSettings.DigitalGain.Name, 1));

        // Preserve multi-lane ROIs instead of writing inactive SingleLane parameters.
        bool configureSingleLane = true;
        if (Utils.IsAioProfiler(profilerType))
        {
            int laneMode = 0;
            var laneStatus = userSet.GetEnumValue("LaneMode", ref laneMode);
            Utils.ShowError(laneStatus);
            configureSingleLane = laneStatus.IsOK() && laneMode == 0;
        }
        if (configureSingleLane)
        {
            if (profilerType == ProfilerType.AIO_PROFILER)
                Utils.ShowError(userSet.SetEnumValue(Utils.GetDetectionSensitivityParameterName(profilerType), "Custom"));


            // Set the "Minimum Laser Line Width" parameter to 2
            Utils.ShowError(
                userSet.SetIntValue(Utils.GetMinLaserLineWidthParameterName(profilerType), 2));
            // Set the "Maximum Laser Line Width" parameter to 20
            Utils.ShowError(
                userSet.SetIntValue(Utils.GetMaxLaserLineWidthParameterName(profilerType), 20));
            // Set the "Spot Selection" parameter to "Strongest"
            Utils.ShowError(userSet.SetEnumValue(Utils.GetSpotSelectionParameterName(profilerType),
                profilerType == ProfilerType.SPLIT_TYPE_PROFILER ? "Strongest" : "Brightest"));

            // This parameter is only effective for firmware 2.2.1 and below. For firmware 2.3.0 and above,
            // adjustment of this parameter does not take effect.
            // Set the "Minimum Spot Intensity" parameter to 51
            Utils.ShowError(userSet.SetIntValue(paramsInfo.MinSpotIntensityParameterName, 51));
        }

        if (profilerType == ProfilerType.SPLIT_TYPE_PROFILER)
        {
            /* Set the "Gap Filling" parameter to 16, which controls the size of the gaps that can be filled in the profile. 
            When the number of consecutive data points in a gap in the profile is no greater than 16, this gap will be filled. */
            Utils.ShowError(userSet.SetIntValue(MMind.Eye.ProfileProcessing.GapFilling.Name, 16));
            /* Set the "Filter" parameter to "Mean". 
            The "Mean Filter Window Size" parameter needs to be set as well. 
            This parameter controls the window size of mean filter. 
            If the "Filter" parameter is set to "Median", the "Median Filter Window Size" parameter needs to be set. 
            This parameter controls the window size of median filter.*/
            Utils.ShowError(userSet.SetEnumValue(paramsInfo.FilterParameterName, "Mean"));
            // Set the "Mean Filter Window Size" parameter to 2
            Utils.ShowError(userSet.SetEnumValue(MMind.Eye.ProfileProcessing.MeanFilterWindowSize.Name, "WindowSize_2"));
        }

        Utils.SetAioWorkMode(userSet, profilerType, "ScanMode");
        // Set the "Data Acquisition Trigger Source" parameter to "Software"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.TriggerSourceParameterName, "Software"));

        // Set the "Line Scan Trigger Source" parameter to "Encoder"
        // Set the (encoder) "Trigger Direction" parameter to "Both"
        // Set the (encoder) "Trigger Signal Counting Mode" parameter to "1×"
        // Set the (encoder) "Trigger Interval" parameter to 10
        SetEncoderTrigger(userSet, profilerType, 10);

        // Set the "Scan Line Count" parameter (the number of lines to be scanned) to 1600
        Utils.ShowError(userSet.SetIntValue(paramsInfo.LineCountParameterName, 1600));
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
                // Split-type profiler: acquire profile data without using callback
                if (!AcquireProfileData(profiler, profileBatch, captureLineCount, dataWidth, isSoftwareTrigger))
                    return -1;
            }
            else
            {
                // AIO profiler: acquire the profile data using the callback function
                if (!AcquireProfileDataUsingCallback(profiler, profilerType, ref profileBatch, isSoftwareTrigger))
                    return -1;
            }

            if (profileBatch.CheckFlag(ProfileBatch.BatchFlag.Incomplete))
                Console.WriteLine("Part of the batch's data is lost, the number of valid profiles is: {0}", profileBatch.ValidHeight());

            Console.WriteLine("Save the depth map and the intensity image.");
            SaveMap(profileBatch, "Depth.tiff");
            // profileBatch.GetDepthMap().Save("Depth.tiff"); // Using member function to save the depth map as 4-channels of 8 bits per pixel image.
            profileBatch.GetIntensityImage().Save("Intensity.png");
            Utils.SavePointCloud(profileBatch, userSet, profilerType, isOrganized: true);

            // Uncomment the following line to save a virtual device file using the ProfileBatch profileBatch
            // acquired.
            // var filePath = "test.mraw";
            // byte[] utf16Bytes = Encoding.Unicode.GetBytes(filePath);
            // byte[] utf8Bytes = Encoding.Convert(Encoding.Unicode, Encoding.UTF8, utf16Bytes);
            // var utf8Path = Encoding.Default.GetString(utf8Bytes);
            // Utils.ShowError(profiler.SaveVirtualDeviceFile(ref profileBatch, utf8Path));

            // Disconnect from the laser profiler
            profiler.Disconnect();
            Console.WriteLine("Disconnected from the profiler successfully.");
            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return 0;
        }
    }
}
