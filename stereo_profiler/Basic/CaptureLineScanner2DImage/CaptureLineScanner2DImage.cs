// With this sample, you can obtain and save the 2D image of a swing line scanner.
// A callback function is registered to receive the frame at once.
using System;
using System.Runtime.InteropServices;
using System.Threading;
using Emgu.CV;
using Emgu.CV.CvEnum;
using MMind.Eye;

class CaptureLineScanner2DImage
{
    private static readonly Mutex mut = new Mutex();

    class FrameState
    {
        public FrameData Frame = new FrameData();
        public bool FrameArrived = false;
    }

    private static void CallbackFunc(FrameData frame, IntPtr pUser)
    {
        mut.WaitOne();
        var state = (FrameState)GCHandle.FromIntPtr(pUser).Target;
        state.Frame = new FrameData(frame);
        state.FrameArrived = true;
        mut.ReleaseMutex();
    }

    static bool StopAcquisition(LineScanner scanner)
    {
        Console.WriteLine("Stop data acquisition.");
        var status = scanner.StopAcquisition();
        if (!status.IsOK())
            Utils.ShowError(status);
        return status.IsOK();
    }

    static bool AcquireFrameUsingCallback(LineScanner scanner, out FrameData outFrame)
    {
        var state = new FrameState();
        GCHandle handle = GCHandle.Alloc(state);
        IntPtr param = (IntPtr)handle;

        // Register the callback function
        var status = scanner.RegisterAcquisitionCallback(CallbackFunc, param);
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            handle.Free();
            outFrame = state.Frame;
            return false;
        }

        // Call StartAcquisition() to enter the line scanner into the acquisition ready status
        Console.WriteLine("Start data acquisition.");
        status = scanner.StartAcquisition();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            handle.Free();
            outFrame = state.Frame;
            return false;
        }

        // Call TriggerSoftware() to start the data acquisition
        status = scanner.TriggerSoftware();
        if (!status.IsOK())
        {
            Utils.ShowError(status);
            StopAcquisition(scanner);
            handle.Free();
            outFrame = state.Frame;
            return false;
        }

        // Wait until the frame data is received
        while (true)
        {
            mut.WaitOne();
            bool arrived = state.FrameArrived;
            mut.ReleaseMutex();
            if (arrived)
                break;
            Thread.Sleep(500);
        }

        // An error frame is delivered as an empty FrameData carrying an error status.
        bool frameReady = !state.Frame.IsEmpty();
        if (!frameReady)
        {
            Console.WriteLine("The received frame data is empty.");
            Utils.ShowError(state.Frame.GetErrorStatus());
        }

        outFrame = state.Frame;
        bool stopOK = StopAcquisition(scanner);
        handle.Free();
        return frameReady && stopOK;
    }

    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            var userSet = scanner.CurrentUserSet();
            Utils.ShowError(userSet.SetEnumValue("WorkMode", "ScanMode"));
            // TextureOnly preset: the swing line scanner returns a texture 2D image
            Utils.ShowError(userSet.SetEnumValue("AcquisitionPreset", "TextureOnly"));

            if (!AcquireFrameUsingCallback(scanner, out var frame))
            {
                scanner.Disconnect();
                return;
            }

            // The frame and the object returned by GetFrame2D() own native memory
            // (transferred by %newobject); dispose them to release it immediately.
            using (frame)
            using (var frame2D = frame.GetFrame2D())
            {
                if (frame2D == null || frame2D.IsEmpty())
                {
                    Console.WriteLine("The captured 2D frame is empty.");
                    scanner.Disconnect();
                    return;
                }

                const string imageFile = "2DImage.png";

                if (frame2D.ColorType() == ColorTypeOf2DCamera.Monochrome)
                {
                    var grayImage = frame2D.GetGrayScaleImage();
                    using (var image = new Mat((int)grayImage.Height(), (int)grayImage.Width(),
                        DepthType.Cv8U, 1, grayImage.DataPtr(), (int)(grayImage.Width() * 1)))
                    {
                        CvInvoke.Imwrite(imageFile, image);
                    }
                    Console.WriteLine("Capture and save the 2D image: " + imageFile);
                }
                else if (frame2D.ColorType() == ColorTypeOf2DCamera.Color)
                {
                    var colorImage = frame2D.GetColorImage();
                    using (var image = new Mat((int)colorImage.Height(), (int)colorImage.Width(),
                        DepthType.Cv8U, 3, colorImage.DataPtr(), (int)(colorImage.Width() * 3)))
                    {
                        CvInvoke.Imwrite(imageFile, image);
                    }
                    Console.WriteLine("Capture and save the 2D image: " + imageFile);
                }
                else
                {
                    Console.WriteLine("Unknown 2D image color type.");
                    scanner.Disconnect();
                    return;
                }
            }

            // Disconnect from the line scanner
            scanner.Disconnect();
            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }
}
