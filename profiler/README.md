# C# Samples for Mech-Eye 3D Laser Profiler

This documentation provides descriptions of Mech-Eye API C# samples for Mech-Eye 3D Laser Profiler and instructions for building the samples on Windows.

If you have any questions or have anything to share, feel free to post on the [Mech-Mind Online Community](https://community.mech-mind.com/). The community also contains a [specific category for development with Mech-Eye SDK](https://community.mech-mind.com/c/mech-eye-sdk-development/19).

## Device Lifetime

Since SDK 2.7.0, `Profiler` and `VirtualProfiler` implement `IDisposable`. Release every owned profiler with `using` or `Dispose()` before the application exits, including after connection failure, an early return, or an exception.

`Disconnect()` closes the connection; it does not destroy the native profiler object. Automatic garbage collection and finalizers do not guarantee cleanup before application exit.

Multi-device connection helpers own devices until they return: failed connections are disposed immediately, and an exception rolls back all devices not yet returned. The caller owns and must dispose every device in the returned list.

```csharp
var profiler = new Profiler();
using (profiler)
{
    try
    {
        if (!Utils.FindAndConnect(ref profiler))
            return;

        // Use the profiler here.
    }
    finally
    {
        profiler.Disconnect();
    }
} // Dispose runs here on normal return or an exception.
```

Finish acquisition, callback handling and application tasks before releasing the device. Do not use a disposed device. For multiple profilers, dispose each returned device in a `finally` block and wait for asynchronous work before leaving the application entry point.

## Sample List

Samples are divided into the following categories: **Basic**, **Advanced**, **Util**, and **Calibration**.

* **Basic** samples: Connect to the profiler and acquire data.
* **Advanced** samples: Acquire data in more complicated manners and set model-specific parameters.
* **Util** samples: Obtain profiler information and set common parameters.
* **Calibration** samples: perform multi profiler calibration through {product-eye-api}.

The projects for samples marked with `(OpenCV)` pin both [Emgu.CV](https://www.nuget.org/packages/Emgu.CV/4.9.0.5494) and [Emgu.CV.runtime.windows](https://www.nuget.org/packages/Emgu.CV.runtime.windows/4.9.0.5494) to version 4.9.0.5494. Restore the NuGet packages using the project references.

* **Basic**
  * [TriggerWithSoftwareAndFixedRate](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Basic/TriggerWithSoftwareAndFixedRate) `(OpenCV)`  
    Trigger data acquisition with the software + fixed rate method, and then retrieve and save the acquired data.
  * [TriggerWithExternalDeviceAndFixedRate](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Basic/TriggerWithExternalDeviceAndFixedRate) `(OpenCV)`  
    Trigger data acquisition with the external + fixed rate method, and then retrieve and save the acquired data.
  * [TriggerWithSoftwareAndEncoder](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Basic/TriggerWithSoftwareAndEncoder) `(OpenCV)`  
    Trigger data acquisition with the software + encoder method, and then retrieve and save the acquired data.
  * [TriggerWithExternalDeviceAndEncoder](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Basic/TriggerWithExternalDeviceAndEncoder) `(OpenCV)`  
    Trigger data acquisition with the external + encoder method, and then retrieve and save the acquired data.
  * [TriggerNonStopAcquisition](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Basic/TriggerNonStopAcquisition) `(OpenCV)`  
    Trigger a continuous scan of the target object, and then retrieve and save the acquired data.
* **Advanced**
  * [TriggerMultipleProfilersSimultaneously](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/TriggerMultipleProfilersSimultaneously) `(OpenCV)`  
    Trigger multiple laser profilers to acquire data asynchronously, and then retrieve and save the acquired data.
  * [BlindSpotFiltering](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/BlindSpotFiltering) `(OpenCV)`  
    Detect and remove the false data caused by blind spots and obtain the filtered profile data.
  * [NoiseRemoval](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/NoiseRemoval) `(OpenCV)`  
    Remove the noise in the depth data and obtain the filtered profile data.
  * [ProfileAlignment](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/ProfileAlignment) `(OpenCV)`  
    Correct the X-axis and Z-axis vibrations in the profiles (aligning the profiles) and obtain the corrected profile data.
  * [TransformPointCloud](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/TransformPointCloud)  
    Obtain and save the point clouds in the custom reference frame.
  * [RegisterProfilerEvent](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/RegisterProfilerEvent)  
    Define and register the callback function for monitoring laser profiler events.
  * [UseVirtualDevice](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/UseVirtualDevice) `(OpenCV)`  
    Acquire the profile data stored in a virtual device, generate the intensity image and depth map, and save the images.
  * [WarmUp](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Advanced/WarmUp) `(OpenCV)`  
    Warm up the device.
* **Util**
  * [RenderDepthMap](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Util/RenderDepthMap) `(OpenCV)`  
      Obtain and save the depth map rendered with the jet color scheme.
  * [ManageUserSets](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Util/ManageUserSets)  
    Manage parameter groups, such as obtaining the names of all parameter groups, adding a parameter group, switching the parameter group, and saving parameter settings to the parameter group.
  * [PrintProfilerStatus](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Util/PrintProfilerStatus)  
    Obtain and print the laser profiler's information, such as model, serial number, firmware version, and temperatures.
  * [HandleNanAndNegativeInDepth](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Util/HandleNanAndNegativeInDepth) `(OpenCV)`  
    Trigger data acquisition and handle NaN and negative values in depth data.
* **Calibration**
  * [MoveDirVecCalibration](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Calibration/MoveDirVecCalibration) `(OpenCV)`  
    Calibrate the movement direction vector for a single laser profiler, and output calibration results and alignment parameters for subsequent stitching.
  * [MultipleProfilersCalibration](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Calibration/MultipleProfilersCalibration) `(OpenCV)`  
    Calibrate multiple profilers that simultaneously scan the same target object, and output the calibration results and errors, stitching results, the stitched depth map, and the stitched point cloud.
  * [WidthExpansionCalibration](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/profiler/Calibration/WidthExpansionCalibration) `(OpenCV)`  
    Perform width-expansion calibration and stitching for a single laser profiler, and output calibration results and stitching results.

## Build the Samples

### Install Required Software

Please download and install the required software listed below.

* [Mech-Eye SDK (latest version)](https://downloads.mech-mind.com/?tab=tab-sdk)
* [Visual Studio (version 2017 or above)](https://visualstudio.microsoft.com/vs/community/)

  > Note: When installing, select the following workloads and individual component.
  >
  >* Workloads in the **Desktop & Mobile** category:
  >
  >   * **.NET desktop development**
  >   * **Desktop development with C++**
  >   * **Universal Windows Platform development**
  >
  >* Individual component: **.NET Framework 4.8 targeting pack**  
  > Caution: C# Mech-Eye API is developed based on .NET Framework 4.8. If .NET Framework 4.8 is not installed, the samples cannot be built.

* Emgu CV: The samples marked with `(OpenCV)` contains functions that depend on the OpenCV software libraries. Restore the pinned Emgu CV packages through NuGet in Visual Studio. For detailed instructions, refer to [the guide provided by Microsoft](https://learn.microsoft.com/en-us/nuget/consume-packages/install-use-packages-visual-studio).

### Instructions

1. Double-click **MechEyeCSharpSamples.sln** in the `profiler` folder.
2. In Visual Studio toolbar, change the solution configuration from **Debug** to **Release**.
3. In the menu bar, select **Build** > **Build Solution**. An EXE format executable file is generated for each sample. The executable files are saved to the `Build` folder, located in the `source` folder.
4. In the **Solution Explorer** panel, right-click a sample, and select **Set as Startup Project**.
5. Click the **Local Windows Debugger** button in the toolbar to run the sample.
6. Enter the index of the laser profiler to which you want to connect, and press the Enter key. The obtained files are saved to the `Build` folder.
