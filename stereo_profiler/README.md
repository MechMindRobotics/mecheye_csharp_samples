# C# Samples for Mech-Eye Industrial Laser-Scanning 3D Camera

This documentation provides descriptions of Mech-Eye API C# samples for the Mech-Eye Industrial Laser-Scanning 3D Camera and instructions for building the samples on Windows.

If you have any questions or have anything to share, feel free to post on the [Mech-Mind Online Community](https://community.mech-mind.com/). The community also contains a [specific category for development with Mech-Eye SDK](https://community.mech-mind.com/c/mech-eye-sdk-development/19).

## Device Lifetime

Since SDK 2.7.0, `LineScanner` implements `IDisposable`. Release every owned scanner with `using` or `Dispose()` before the application exits, including after connection failure, an early return, or an exception.

`Disconnect()` closes the connection; it does not destroy the native scanner object. Automatic garbage collection and finalizers do not guarantee cleanup before application exit.

Multi-device connection helpers own devices until they return: failed connections are disposed immediately, and an exception rolls back all devices not yet returned. The caller owns and must dispose every device in the returned list.

```csharp
var scanner = new LineScanner();
using (scanner)
{
    try
    {
        if (!Utils.FindAndConnect(ref scanner))
            return;

        // Use the scanner here.
    }
    finally
    {
        scanner.Disconnect();
    }
} // Dispose runs here on normal return or an exception.
```

Finish acquisition, callback handling and application tasks before releasing the device. Do not use a disposed device. Wait for asynchronous work before leaving the application entry point.

## Sample List

Samples are divided into the following categories: **Basic** and **Util**.

* **Basic** samples: Connect to the line scanner and acquire data.
* **Util** samples: Obtain line scanner information and manage user sets.

The projects for samples marked with `(OpenCV)` pin both [Emgu.CV](https://www.nuget.org/packages/Emgu.CV/4.9.0.5494) and [Emgu.CV.runtime.windows](https://www.nuget.org/packages/Emgu.CV.runtime.windows/4.9.0.5494) to version 4.9.0.5494. Restore the NuGet packages using the project references.

* **Basic**
  * [ConnectToLineScanner](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/ConnectToLineScanner)  
    Connect to a line scanner.
  * [CaptureLineScanner2DImage](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/CaptureLineScanner2DImage) `(OpenCV)`  
    Obtain and save the 2D image of a swing line scanner with a registered acquisition callback.
  * [CaptureLineScannerPointCloud](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/CaptureLineScannerPointCloud)  
    Obtain and save the untextured point cloud of a swing line scanner in whole-frame acquisition mode.
  * [CaptureLineScannerPointCloudStreaming](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/CaptureLineScannerPointCloudStreaming)  
    Obtain and save the untextured point cloud of a swing line scanner in streaming acquisition mode.
  * [CaptureLineScannerPointCloudContinuous](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/CaptureLineScannerPointCloudContinuous)  
    Continuously acquire and save the untextured point clouds of a swing line scanner: the acquisition mode is set to "Continuous" with software trigger, and the next acquisition is triggered after all data of the current acquisition has been received.
  * [CaptureLineScannerTexturedPointCloud](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/CaptureLineScannerTexturedPointCloud)  
    Obtain and save the textured point cloud of a swing line scanner in whole-frame acquisition mode.
  * [CaptureLineScannerTexturedPointCloudStreaming](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/CaptureLineScannerTexturedPointCloudStreaming)  
    Obtain and save the textured point cloud of a swing line scanner in streaming acquisition mode.
  * [RegisterLineScannerEvent](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/RegisterLineScannerEvent)  
    Define and register the callback function for monitoring line scanner events.
  * [SaveLineScannerVirtualDevice](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Basic/SaveLineScannerVirtualDevice)  
    Save the virtual device file of a line scanner.
* **Util**
  * [PrintLineScannerInfo](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Util/PrintLineScannerInfo)  
    Obtain and print the line scanner's information, such as model, serial number, firmware version, and temperatures.
  * [ManageUserSets](https://github.com/MechMindRobotics/mecheye_csharp_samples/tree/master/stereo_profiler/Util/ManageUserSets)  
    Manage user sets, such as obtaining the names of all user sets, and saving parameter settings to the user set.

## Build the Samples

All samples are collected in the solution file **MechEyeCSharpSamples.sln**. Open the solution with Visual Studio 2019 or later, restore the NuGet packages ([MechEyeApiNet](https://www.nuget.org/packages/MechEyeApiNet) and the pinned Emgu CV packages for the `(OpenCV)` samples), and then build the solution.

> Note: The LineScanner API requires MechEyeApiNet 2.6.0 or later.

A single sample can also be built from the command line:

```sh
msbuild path\to\sample\SampleName.csproj /p:Configuration=Release /p:Platform=x64
```

## Run the Samples

1. Make sure the Mech-Eye SDK runtime DLLs are available (either installed with Mech-Eye SDK, or copied next to the sample executable).
2. Run the sample executable. Enter the index of the line scanner to which you want to connect, and press the Enter key. The obtained files are saved to the folder where the sample executable is located.
3. When a sample is run for the first time, allow the sample executable through the Windows Firewall prompt so that the camera data stream can be received.
