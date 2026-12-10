/*
With this sample, you can warm up a Mech-Eye camera by periodically performing image acquisition
over a specified duration to help the device reach stable operating conditions before use.
*/

using System;
using System.Threading;
using MMind.Eye;
class CapturePeriodically
{
    static int Main()
    {
        // Set the camera capture interval to 10 seconds and the total duration of image capturing to 5
        // minutes.
        TimeSpan captureTime = new TimeSpan(0, 5, 0);
        TimeSpan capturePeriod = new TimeSpan(0, 0, 10);

        var camera = new Camera();
        using (camera)
        {
            if (!Utils.FindAndConnect(ref camera))
                return -1;

            CameraInfo cameraInfo = new CameraInfo();
            Utils.ShowError(camera.GetCameraInfo(ref cameraInfo));
            Utils.PrintCameraInfo(cameraInfo);

            if (!Utils.ConfirmCapture3D())
            {
                camera.Disconnect();
                return 0;
            }
            Console.WriteLine("Starting capturing for {0} minutes.", captureTime.Minutes);

            DateTime start = DateTime.Now;

            // Perform image capturing periodically according to the set interval for the set total
            // duration.
            while (DateTime.Now - start < captureTime)
            {
                DateTime before = DateTime.Now;
                int time = (int)(before - start).TotalSeconds;

                Capture(camera, time.ToString());

                DateTime after = DateTime.Now;
                TimeSpan timeUsed = after - before;
                if (timeUsed < capturePeriod)
                    Thread.Sleep(capturePeriod - timeUsed);
                else
                    Console.WriteLine("The actual capture time is longer than the set capture interval. Please increase the capture interval.");
            }

            Console.WriteLine("Capturing for {0} minutes is completed.", captureTime.Minutes);

            camera.Disconnect();
            Console.WriteLine("Disconnected from the camera successfully.");
            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return 0;
        }
    }

    static void Capture(Camera camera, string suffix)
    {
        var colorFile = suffix.Length == 0 ? "2DImage.png" : "2DImage_" + suffix + ".png";
        var pointCloudPath = suffix.Length == 0 ? "PointCloud.ply" : "PointCloud_" + suffix + ".ply";
        var colorPointCloudPath = suffix.Length == 0 ? "TexturedPointCloud.ply" : "TexturedPointCloud_" + suffix + ".ply";

        var frame = new Frame2DAnd3D();
        var status = camera.Capture2DAnd3D(ref frame);
        Utils.ShowError(status);
        if (!status.IsOK())
            return;

        // Save the obtained data with the set filenames
        var color = frame.Frame2D().GetColorImage();
        color.Save(colorFile);
        Console.WriteLine("Capture and save the 2D image : {0}", colorFile);

        var successMessage = "Capture and save the untextured point cloud : " + pointCloudPath;
        Utils.ShowError(frame.Frame3D().SaveUntexturedPointCloud(FileFormat.PLY, pointCloudPath), successMessage);

        successMessage = "Capture and save the textured point cloud : " + colorPointCloudPath;
        Utils.ShowError(frame.SaveTexturedPointCloud(FileFormat.PLY, colorPointCloudPath), successMessage);
    }
}

