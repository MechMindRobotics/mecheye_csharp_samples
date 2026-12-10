# AlignDepthMapWithColorImage Sample

With this sample, you can register a depth map to the texture image plane for cameras that use a separate 2D camera for texturing (such as Mech-Eye LSR L, LSR XL, LSR S, DEEP, and ULTRA M), and then generate a textured point cloud organized by texture pixels.

The sample reports the depth-registration time, textured-point-cloud generation time, and end-to-end time. It saves `DepthRegisteredTexturedPointCloud.ply` in the working directory and prints the absolute output path. The PLY is saved in organized form, with one vertex for every texture pixel; invalid XYZ values remain as NaN placeholders.

The registered depth map has the same resolution as the texture image. Each valid value is `Zc`, the Z coordinate in the texture camera reference frame; it is not the original depth-camera `Zd`. Unmapped pixels contain NaN. The generated point cloud is also organized by texture pixels and defaults to XYZ expressed in the depth camera reference frame. Changing the output frame does not change the registered depth-map values or pixel organization.

If you have any questions or have anything to share, feel free to post on the [Mech-Mind Online Community](https://community.mech-mind.com/). The community also contains a [specific category for development with Mech-Eye SDK](https://community.mech-mind.com/c/mech-eye-sdk-development/19).

## Build the Sample

### Windows

#### Prerequisites

The following software are required to build this sample. Please download and install these software.

* [Mech-Eye SDK (latest version)](https://downloads.mech-mind.com/?tab=tab-sdk)
* [Visual Studio (version 2017 or above)](https://visualstudio.microsoft.com/vs/community/)

#### Instructions

1. Make sure that the sample is stored in a location with read and write permissions.
2. Open the solution file `MechEyeCSharpSamples.sln` in Visual Studio.
3. In the **Solution Explorer** panel, right-click the **AlignDepthMapWithColorImage** project, and select **Set as Startup Project**.
4. In Visual Studio toolbar, change the solution configuration from **Debug** to **Release**.
5. Click the **Start** button in the toolbar to run the sample.
6. Enter the index of the camera to which you want to connect, and press the Enter key. The obtained file is saved to the process working directory shown by the sample's absolute-path output.
