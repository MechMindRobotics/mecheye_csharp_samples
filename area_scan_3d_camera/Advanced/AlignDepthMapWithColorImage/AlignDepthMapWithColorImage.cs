/*
With this sample, you can register a depth map to the texture image plane for cameras that use a
separate 2D camera for texturing (such as Mech-Eye LSR L, LSR XL, LSR S, DEEP, and ULTRA M). The
registered depth map stores texture-camera Z, and the textured point cloud is organized by texture
pixels.
*/

using System;
using System.Diagnostics;
using System.IO;
using MMind.Eye;

class AlignDepthMapWithColorImage
{
    static bool CheckStatus(ErrorStatus status)
    {
        Utils.ShowError(status);
        return status.IsOK();
    }

    static void PrintRegisteredDepthStats(DepthMap textureDepthMap)
    {
        ulong validCount = 0;
        float zMin = float.MaxValue;
        float zMax = float.MinValue;
        for (ulong r = 0; r < textureDepthMap.Height(); ++r)
        {
            for (ulong c = 0; c < textureDepthMap.Width(); ++c)
            {
                float z = textureDepthMap.At(r, c).Z;
                if (float.IsNaN(z))
                    continue;
                ++validCount;
                if (z < zMin) zMin = z;
                if (z > zMax) zMax = z;
            }
        }
        ulong total = textureDepthMap.Width() * textureDepthMap.Height();
        double coverage = total == 0 ? 0.0 : 100.0 * validCount / total;
        Console.WriteLine("Registered depth map resolution: {0} x {1}",
            textureDepthMap.Width(), textureDepthMap.Height());
        Console.WriteLine("Valid pixels: {0} / {1} ({2:F2}%)", validCount, total, coverage);
        if (validCount > 0)
            Console.WriteLine("Texture-camera Z range: [{0}, {1}]", zMin, zMax);
    }

    static int CaptureAndAlign(Camera camera)
    {
        if (!Utils.ConfirmCapture3D())
            return 0;

        var frame = new Frame2DAnd3D();
        if (!CheckStatus(camera.Capture2DAnd3D(ref frame)))
            return -1;
        var color = frame.Frame2D().GetColorImage();
        var depth = frame.Frame3D().GetDepthMap();
        if (color.IsEmpty() || depth.IsEmpty())
        {
            Console.WriteLine("The obtained data is empty. The program is terminated.");
            return -1;
        }

        var intrinsics = new CameraIntrinsics();
        if (!CheckStatus(camera.GetCameraIntrinsics(ref intrinsics)))
            return -1;
        Utils.PrintCameraIntrinsics(intrinsics);

        var endToEndWatch = Stopwatch.StartNew();
        var registrationWatch = Stopwatch.StartNew();
        var textureDepthMap = new DepthMap();
        var textureSize = new Size(color.Width(), color.Height());
        if (!CheckStatus(DepthRegistration.RegisterDepthMapToTexture(
                depth, textureSize, intrinsics, ref textureDepthMap)))
            return -1;
        registrationWatch.Stop();
        PrintRegisteredDepthStats(textureDepthMap);

        var pointCloudWatch = Stopwatch.StartNew();
        var texturedPointCloud = new TexturedPointCloud();
        if (!CheckStatus(DepthRegistration.GetTexturedPointCloudFromTextureDepth(
                textureDepthMap, color, intrinsics, ref texturedPointCloud,
                TextureDepthPointCloudFrame.DepthCamera)))
            return -1;
        pointCloudWatch.Stop();
        endToEndWatch.Stop();

        Console.WriteLine("Depth registration time: {0:F3} ms",
            registrationWatch.Elapsed.TotalMilliseconds);
        Console.WriteLine("Textured point cloud generation time: {0:F3} ms",
            pointCloudWatch.Elapsed.TotalMilliseconds);
        Console.WriteLine("Registration end-to-end time: {0:F3} ms",
            endToEndWatch.Elapsed.TotalMilliseconds);

        string pointCloudPath = Path.GetFullPath("DepthRegisteredTexturedPointCloud.ply");
        var saveStatus = Frame2DAnd3D.SaveTexturedPointCloud(
            ref texturedPointCloud, FileFormat.PLY, pointCloudPath, true);
        Utils.ShowError(saveStatus,
            "Saved the depth-registered textured point cloud to file: " + pointCloudPath);
        return saveStatus.IsOK() ? 0 : -1;
    }

    static int Main()
    {
        var camera = new Camera();
        using (camera)
        {
            if (!Utils.FindAndConnect(ref camera))
                return -1;

            int exitCode = -1;
            try
            {
                exitCode = CaptureAndAlign(camera);
            }
            finally
            {
                camera.Disconnect();
                Console.WriteLine("Disconnected from the camera successfully.");
            }

            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return exitCode;
        }
    }
}
