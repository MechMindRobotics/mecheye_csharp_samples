/*
With this sample, you can set the parameters in the "3D Parameters", "2D Parameters", and "ROI" categories.
*/

using System;
using System.Collections.Generic;
using MMind.Eye;

class SetScanningParameters
{
    static int Main()
    {
        // List all available cameras and connect to a camera by the displayed index.
        var camera = new Camera();
        using (camera)
        {
            if (!Utils.FindAndConnect(ref camera))
                return -1;

            // Obtain the basic information of the connected camera.
            CameraInfo cameraInfo = new CameraInfo();
            Utils.ShowError(camera.GetCameraInfo(ref cameraInfo));
            Utils.PrintCameraInfo(cameraInfo);

            var userSetManager = camera.UserSetManager();

            // Obtain the name of the currently selected user set.
            var currentUserSet = userSetManager.CurrentUserSet();
            Console.WriteLine("Current user set: {0}", currentUserSet.GetName());
            var availableParams = new List<string>();
            Utils.ShowError(currentUserSet.GetAvailableParameterNames(ref availableParams));

            // Set the exposure times for acquiring depth information.
            if (availableParams.Contains(MMind.Eye.Scanning3DSetting.ExposureCount.Name))
            {
                Utils.ShowError(currentUserSet.SetIntValue(MMind.Eye.Scanning3DSetting.ExposureCount.Name, 2));
                var exposureCount = new int();
                Utils.ShowError(currentUserSet.GetIntValue(MMind.Eye.Scanning3DSetting.ExposureCount.Name, ref exposureCount));
                Console.WriteLine("3D scanning exposure count : {0}.", exposureCount);
            }

            // Some models provide exposure group parameters. Use "GroupExposureSelector" to select the
            // target group, and then set the group exposure time, gain, and power level.
            // If HDR parameters can be set through the "GroupExposureSelector" method,
            // then you will not be able to set the 3D exposure time through the "ExposureSequence."
            if (availableParams.Contains(MMind.Eye.Scanning3DSetting.GroupExposureSelector.Name) &&
                availableParams.Contains(MMind.Eye.Scanning3DSetting.GroupExposureTime.Name) &&
                availableParams.Contains(MMind.Eye.Scanning3DSetting.GroupGain.Name) &&
                availableParams.Contains(MMind.Eye.Scanning3DSetting.GroupDlpPowerLevel.Name))
            {
                var groupExposureSelectorName = MMind.Eye.Scanning3DSetting.GroupExposureSelector.Name;
                var groupExposureTimeName = MMind.Eye.Scanning3DSetting.GroupExposureTime.Name;
                var groupGainName = MMind.Eye.Scanning3DSetting.GroupGain.Name;
                var groupDlpPowerLevelName = MMind.Eye.Scanning3DSetting.GroupDlpPowerLevel.Name;

                Utils.ShowError(currentUserSet.SetEnumValue(
                    groupExposureSelectorName,
                    (int)MMind.Eye.Scanning3DSetting.GroupExposureSelector.Value.Exposure1));
                Utils.ShowError(currentUserSet.SetFloatValue(groupExposureTimeName, 10));
                Utils.ShowError(currentUserSet.SetFloatValue(groupGainName, 2.0));
                Utils.ShowError(currentUserSet.SetIntValue(groupDlpPowerLevelName, 80));

                var groupExposureTime = new double();
                var groupGain = new double();
                var groupDlpPowerLevel = new int();
                Utils.ShowError(currentUserSet.GetFloatValue(groupExposureTimeName, ref groupExposureTime));
                Utils.ShowError(currentUserSet.GetFloatValue(groupGainName, ref groupGain));
                Utils.ShowError(currentUserSet.GetIntValue(groupDlpPowerLevelName, ref groupDlpPowerLevel));
                Console.WriteLine("Group Exposure1: exposure time {0} ms, gain {1} dB, DLP power level {2}.",
                    groupExposureTime, groupGain, groupDlpPowerLevel);

                Utils.ShowError(currentUserSet.SetEnumValue(
                    groupExposureSelectorName,
                    (int)MMind.Eye.Scanning3DSetting.GroupExposureSelector.Value.Exposure2));
                Utils.ShowError(currentUserSet.SetFloatValue(groupExposureTimeName, 5));
                Utils.ShowError(currentUserSet.SetFloatValue(groupGainName, 0.0));
                Utils.ShowError(currentUserSet.SetIntValue(groupDlpPowerLevelName, 60));

                Utils.ShowError(currentUserSet.GetFloatValue(groupExposureTimeName, ref groupExposureTime));
                Utils.ShowError(currentUserSet.GetFloatValue(groupGainName, ref groupGain));
                Utils.ShowError(currentUserSet.GetIntValue(groupDlpPowerLevelName, ref groupDlpPowerLevel));
                Console.WriteLine("Group Exposure2: exposure time {0} ms, gain {1} dB, DLP power level {2}.",
                    groupExposureTime, groupGain, groupDlpPowerLevel);
            }
            else if (availableParams.Contains(MMind.Eye.Scanning3DSetting.ExposureSequence.Name))
            {
                var exposure3DName = MMind.Eye.Scanning3DSetting.ExposureSequence.Name;
                Utils.ShowError(currentUserSet.SetFloatArrayValue(exposure3DName, new List<double> { 5 }));
                //Utils.ShowError(currentUserSet.SetFloatArrayValue(exposure3DName, new List<double> { 5, 10 }));

                // Obtain the current exposure times for acquiring depth information for checking.
                var exposureSequence = new List<double>();
                Utils.ShowError(currentUserSet.GetFloatArrayValue(exposure3DName, ref exposureSequence));
                Console.WriteLine("The 3D scanning exposure multiplier : {0}.", exposureSequence.Count);
                for (int i = 0; i < exposureSequence.Count; ++i)
                    Console.WriteLine("3D scanning exposure time {0} : {1} ms.", i + 1, exposureSequence[i]);
            }

            // Set the ROI for the depth map and point cloud, and then obtain the parameter values for
            // checking.
            var roi3DName = MMind.Eye.Scanning3DSetting.ROI.Name;
            var roi = new ROI(0, 0, 500, 500);
            Utils.ShowError(currentUserSet.SetRoiValue(roi3DName, roi));
            Utils.ShowError(currentUserSet.GetRoiValue(roi3DName, ref roi));
            Console.WriteLine("3D Scanning ROI topLeftX : {0}, topLeftY : {1}, width : {2}, height : {3}", roi.UpperLeftX, roi.UpperLeftY, roi.Width, roi.Height);

            // Set the exposure mode and exposure time for capturing the 2D image, and then obtain the
            // parameter values for checking.
            var exposureModeName = MMind.Eye.Scanning2DSetting.ExposureMode.Name;
            var exposureTime2DName = MMind.Eye.Scanning2DSetting.ExposureTime.Name;
            Utils.ShowError(currentUserSet.SetEnumValue(exposureModeName, (int)MMind.Eye.Scanning2DSetting.ExposureMode.Value.Timed));
            Utils.ShowError(currentUserSet.SetFloatValue(exposureTime2DName, 100));

            // The DEEP and LSR series also provide a "Scan2DPatternRoleExposureMode" parameter for
            // adjusting the exposure mode for acquiring the 2D images (depth source). Uncomment the
            // following lines to set this parameter to "Timed".
            //var depthSourceExposureModeName = MMind.Eye.Scanning2DSetting.DepthSourceExposureMode.Name;
            //Utils.ShowError(currentUserSet.SetEnumValue(depthSourceExposureModeName, (int)MMind.Eye.Scanning2DSetting.DepthSourceExposureMode.Value.Timed));

            // You can also use the projector for supplemental light when acquiring the 2D image / 2D images
            // (depth source).
            // Models other than the DEEP and LSR series: Uncomment the following lines to set the exposure
            // mode to "Flash" for supplemental light.
            //Utils.ShowError(currentUserSet.SetEnumValue(exposureModeName, (int)MMind.Eye.Scanning2DSetting.ExposureMode.Value.Flash));

            // DEEP and LSR series: Uncomment the following lines to set the exposure mode to "Flash" for
            // supplemental light.
            //Utils.ShowError(currentUserSet.SetEnumValue(depthSourceExposureModeName, (int)MMind.Eye.Scanning2DSetting.DepthSourceExposureMode.Value.Flash));

            // The following models also provide a "FlashAcquisitionMode" when using the flash exposure
            // mode: DEEP, DEEP-GL, LSR S/L/XL, LSR S-GL/L-GL/XL-GL, PRO XS/S/M, PRO XS-GL/S-GL/M-GL, NANO, NANO-GL, NANO ULTRA, NANO ULTRA-GL. Uncomment the following lines to set
            // the "FlashAcquisitionMode" parameter to "Responsive".
            //var flashAcquisitionModeName = MMind.Eye.Scanning2DSetting.FlashAcquisitionMode.Name;
            //Utils.ShowError(currentUserSet.SetEnumValue(flashAcquisitionModeName, (int)MMind.Eye.Scanning2DSetting.FlashAcquisitionMode.Value.Responsive));

            // When using the responsive acquisition mode, you can adjust the exposure time for the flash
            // exposure mode. Uncomment the following lines to set the exposure time to 20 ms.
            //var flashExposureTimeName = MMind.Eye.Scanning2DSetting.FlashExposureTime.Name;
            //Utils.ShowError(currentUserSet.SetFloatValue(flashExposureTimeName, 20));

            //Uncomment the following lines to check the values of the "FlashAcquisitionMode" and "FlashExposureTime" parameters.
            //var flashAcquisitionMode = new int();
            //double flashExposureTime = new double();
            //Utils.ShowError(currentUserSet.GetEnumValue(flashAcquisitionModeName, ref flashAcquisitionMode));
            //Utils.ShowError(currentUserSet.GetFloatValue(flashExposureTimeName, ref flashExposureTime));
            //Console.WriteLine("2D scanning flash acquisition mode : {0}, flash exposure time : {1} ms.", flashAcquisitionMode, flashExposureTime);

            //Uncomment the following line to set the camera gain when capturing 2D images.

            //For DEEP and LSR series cameras, the camera gain for capturing 2D images(texture) can be
            //adjusted by setting the "Scan2DGain" parameter.

            //For other camera series, the camera gain for capturing 2D images can be adjusted by
            //setting the "Scan2DGain" parameter when the exposure mode is set to fixed exposure, auto
            //exposure, HDR, or flash mode, and the flash acquisition mode is set to
            //responsive.

            //var scan2dGainName = MMind.Eye.Scanning2DSetting.Gain.Name;
            //Utils.ShowError(currentUserSet.SetFloatValue(scan2dGainName, 2.0));
            //double scan2dGain = new double();
            //Utils.ShowError(currentUserSet.GetFloatValue(scan2dGainName,ref scan2dGain));
            //Console.WriteLine("2D image gain: {0} dB.", scan2dGain);


            // The following parameters are only available on some models. Uncomment to set and read values.
            //var patternRoleGainName = MMind.Eye.Scanning2DSetting.PatternRoleGain.Name;
            //Utils.ShowError(currentUserSet.SetFloatValue(patternRoleGainName, 2.0));
            //double patternRoleGain = new double();
            //Utils.ShowError(currentUserSet.GetFloatValue(patternRoleGainName, ref patternRoleGain));
            //Console.WriteLine("2D pattern role gain: {0} dB.", patternRoleGain);
            //
            //var flashGainName = MMind.Eye.Scanning2DSetting.FlashGain.Name;
            //Utils.ShowError(currentUserSet.SetFloatValue(flashGainName, 2.0));
            //double flashGain = new double();
            //Utils.ShowError(currentUserSet.GetFloatValue(flashGainName, ref flashGain));
            //Console.WriteLine("2D flash gain: {0} dB.", flashGain);
            //
            //var flashPowerLevelName = MMind.Eye.Scanning2DSetting.FlashPowerLevel.Name;
            //Utils.ShowError(currentUserSet.SetIntValue(flashPowerLevelName, 80));
            //int flashPowerLevel = new int();
            //Utils.ShowError(currentUserSet.GetIntValue(flashPowerLevelName, ref flashPowerLevel));
            //Console.WriteLine("2D flash power level: {0} %.", flashPowerLevel);

            var exposureMode2D = new int();
            double scan2DExposureTime = new double();
            Utils.ShowError(currentUserSet.GetEnumValue(exposureModeName, ref exposureMode2D));
            Utils.ShowError(currentUserSet.GetFloatValue(exposureTime2DName, ref scan2DExposureTime));
            Console.WriteLine("2D scanning exposure mode enum : {0}, exposure time : {1} ms.", exposureMode2D, scan2DExposureTime);

            // Save all the parameter settings to the currently selected user set.
            var successMessage = "save the current parameter settings to the selected user set.";
            Utils.ShowError(currentUserSet.SaveAllParametersToDevice(), successMessage);

            camera.Disconnect();
            Console.WriteLine("Disconnected from the camera successfully.");
            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return 0;
        }
    }
}
