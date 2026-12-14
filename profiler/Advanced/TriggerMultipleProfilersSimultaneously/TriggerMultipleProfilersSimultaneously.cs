/*
With this sample, you can obtain and save intensity images, depth maps simultaneously from multiple profilers.
*/

using System;
using MMind.Eye;
using Emgu.CV;
using Emgu.CV.CvEnum;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class TriggerMultipleProfilersSimultaneously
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
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.LineScanTriggerSourceParameterName, "Encoder"));
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.EncoderTriggerDirectionParameterName,
            profilerType == ProfilerType.SPLIT_TYPE_PROFILER ? "Both" : "Motion"));
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.EncoderModeParameterName, "Multiple_1"));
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
        // Set the "Analog Gain" parameter models to "Gain_2"
        if (profilerType == ProfilerType.SPLIT_TYPE_PROFILER)
            Utils.ShowError(userSet.SetEnumValue(MMind.Eye.BrightnessSettings.AnalogGain.Name,
                (int)MMind.Eye.BrightnessSettings.AnalogGain.Value.Gain_2));
        else
            Utils.ShowError(userSet.SetEnumValue(MMind.Eye.BrightnessSettings.AnalogGain.Name,
                2));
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

        /* Set the "Gap Filling" parameter to 16, which controls the size of the gaps that can be filled in the profile. 
        When the number of consecutive data points in a gap in the profile is no greater than 16, this gap will be filled. */
        if (profilerType == ProfilerType.SPLIT_TYPE_PROFILER)
        {
            Utils.ShowError(userSet.SetIntValue(MMind.Eye.ProfileProcessing.GapFilling.Name, 16));
            Utils.ShowError(userSet.SetEnumValue(paramsInfo.FilterParameterName, "Mean"));
            Utils.ShowError(userSet.SetEnumValue(MMind.Eye.ProfileProcessing.MeanFilterWindowSize.Name, "WindowSize_2"));
        }

        Utils.SetAioWorkMode(userSet, profilerType, "ScanMode");
        // Set the "Data Acquisition Trigger Source" parameter to "Software"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.TriggerSourceParameterName, "Software"));

        // // Set the "Data Acquisition Trigger Source" parameter to "External"
        // Utils.ShowError(userSet.SetEnumValue(paramsInfo.TriggerSourceParameterName,
        //     Utils.IsSplitProfiler(profilerType) ? "External" : "Trigger_In"));

        // Set the "Line Scan Trigger Source" parameter to "Fixed rate"
        Utils.ShowError(userSet.SetEnumValue(paramsInfo.LineScanTriggerSourceParameterName, "FixedRate"));
        Utils.ShowError(userSet.SetFloatValue(paramsInfo.LineTriggerRateParameterName, 1000));

        // // Set the "Line Scan Trigger Source" parameter to "Encoder"
        // // Set the (encoder) "Trigger Direction" parameter to "Both"
        // // Set the (encoder) "Trigger Signal Counting Mode" parameter to "1×"
        // // Set the (encoder) "Trigger Interval" parameter to 10
        // SetEncoderTrigger(userSet, profilerType, 10);

        // Set the "Scan Line Count" parameter (the number of lines to be scanned) to 1600
        Utils.ShowError(
            userSet.SetIntValue(paramsInfo.LineCountParameterName, 1600));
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
        TriggerMultipleProfilersSimultaneouslyImpl().GetAwaiter().GetResult();
        Console.WriteLine("Press any key to exit ...");
        Console.ReadKey();
        return 0;
    }

    static async Task TriggerMultipleProfilersSimultaneouslyImpl()
    {
        var profilerList = Utils.FindAndConnectMultiProfiler();
        try
        {

            if (profilerList.Count == 0)
            {
                Console.WriteLine("No cameras connected.");
                return;
            }

            if (!Utils.ConfirmCapture())
            {
                foreach (var profiler in profilerList)
                    profiler.Disconnect();
                return;
            }

            var tasks = new List<Task>();
            foreach (var profiler in profilerList)
                tasks.Add(Capture(profiler));

            await Task.WhenAll(tasks);

            foreach (var profiler in profilerList)
                profiler.Disconnect();
        }
        finally
        {
            foreach (var profiler in profilerList)
                profiler.Dispose();
        }
    }

    private static async Task Capture(Profiler profiler)
    {
        var profilerInfo = new ProfilerInfo();
        Utils.ShowError(profiler.GetProfilerInfo(ref profilerInfo));
        var id = profilerInfo.SensorSN;

        var userSet = profiler.CurrentUserSet();
        var profilerType = new ProfilerType();
        profiler.GetProfilerType(ref profilerType);

        SetParameters(userSet, profilerType);

        if (!Utils.TryGetProfilerDimensions(userSet, profilerType, out int dataWidth, out int captureLineCount))
            return;

        // Define a ProfileBatch object to store the profile data
        var profileBatch = new ProfileBatch((ulong)dataWidth);

        if (!Utils.TryGetProfilerTriggerSource(userSet, profilerType, out int dataAcquisitionTriggerSource))
            return;
        bool isSoftwareTrigger = dataAcquisitionTriggerSource == 0;

        if (!Utils.TrySetCallbackRetrievalTimeout(userSet, profilerType, 60000))
            return;

        if (Utils.IsSplitProfiler(profilerType))
        {
            if (!AcquireProfileData(profiler, profileBatch, captureLineCount, dataWidth, isSoftwareTrigger))
                return;
        }
        else
        {
            var callbackBatch = new ProfileBatch((ulong)dataWidth);
            if (!AcquireProfileDataUsingCallback(profiler, profilerType, ref callbackBatch, isSoftwareTrigger))
                return;
            profileBatch = callbackBatch;
        }

        if (profileBatch.CheckFlag(ProfileBatch.BatchFlag.Incomplete))
            Console.WriteLine("Part of the batch's data is lost, the number of valid profiles is: {0}", profileBatch.ValidHeight());

        Console.WriteLine("Save the depth map and the intensity image.");
        SaveMap(profileBatch, "Depth_" + id + ".tiff");
        // profileBatch.GetDepthMap().Save("Depth_" + id + ".tiff"); // Using member function to save the depth map as 4-channels of 8 bits per pixel image.
        profileBatch.GetIntensityImage().Save("Intensity_" + id + ".png");
    }
}
