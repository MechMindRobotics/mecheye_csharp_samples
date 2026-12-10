/*
Run one-shot auto tuning, export user sets, then capture one 3D frame.
The tuning call applies AND persists to the active user set. It is not a preview.
Auto tuning is unavailable while Partition Projection is active
(Scan3DPartitionProjection is true). Turn off Partition Projection and retry.
*/

using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using MMind.Eye;

class AutoTuning
{
    internal static int Main(string[] args)
    {
        if (args.Length == 1 && (args[0] == "--help" || args[0] == "-h"))
        {
            PrintHelp();
            return 0;
        }

        bool exposureOnly;
        uint timeoutMs;
        string cameraIp;
        if (!ParseArguments(args, out exposureOnly, out timeoutMs, out cameraIp))
        {
            PrintHelp();
            return 2;
        }

        Camera camera = null;
        try
        {
            camera = new Camera();
            if (cameraIp == null)
            {
                if (!Utils.FindAndConnect(ref camera))
                    return 1;
            }
            else
            {
                using (var status = camera.Connect(cameraIp, 10000))
                {
                    if (!status.IsOK())
                    {
                        Utils.ShowError(status);
                        return 1;
                    }
                }
            }

            using (var options = new AutoTuningOptions())
            {
                options.Workflow = exposureOnly ? AutoTuningWorkflow.AutoExposureOnly
                                                : AutoTuningWorkflow.FullAutoTuning;
                // The default empty ROI uses the full image. For a smaller area, set:
                // options.Roi = new ROI(200, 150, 800, 600);
                options.ExposureEffect = AutoTuningExposureEffect.ExposurePriority;
                // Ignored by the exposure-only workflow.
                options.PostProcessEffect = AutoTuningPostProcessEffect.Completeness;

                Console.WriteLine("Auto tuning will apply and persist the result to the active " +
                                  "user set. This is not a preview.");
                using (var status = camera.RunAutoTuning(options, timeoutMs))
                {
                    if (!status.IsOK())
                    {
                        Utils.ShowError(status);
                        Console.Error.WriteLine("On timeout or connection loss, the device result " +
                            "may be uncertain. Inspect the active user set before retrying.");
                        return 1;
                    }
                }
            }

            Console.WriteLine(exposureOnly
                ? "Auto exposure succeeded; coding mode and post-processing were preserved."
                : "Auto tuning succeeded; exposure, coding mode and post-processing were applied.");
            Console.WriteLine("The result is persisted in the active user set.");

            // The existing C# GetName binding returns a string without an ErrorStatus.
            // A valid parameter-group name is nonempty; stop if the getter failed.
            var currentUserSetName = camera.CurrentUserSet().GetName();
            if (string.IsNullOrEmpty(currentUserSetName))
            {
                Console.Error.WriteLine("Failed to read the active user-set name; tuning " +
                                        "has already been applied and persisted.");
                return 1;
            }
            const string exportFileName = "AutoTunedUserSets.json";
            Console.WriteLine("Exporting all user sets to \"" + exportFileName + "\".");
            using (var status = camera.UserSetManager().SaveToFile(exportFileName))
            {
                if (!status.IsOK())
                {
                    Utils.ShowError(status);
                    return 1;
                }
            }
            Console.WriteLine("The auto-tuned result is stored in the active user set " +
                              "(parameter group): " + currentUserSetName);
            Console.WriteLine("Exported all user sets to \"" + exportFileName +
                              "\". Read user set \"" + currentUserSetName +
                              "\" in that file for the auto-tuned parameters.");

            using (var frame = new Frame3D())
            using (var status = camera.Capture3D(frame, 10000))
            {
                if (!status.IsOK())
                {
                    Utils.ShowError(status);
                    Console.Error.WriteLine("Capture failed; the tuning result has already " +
                                            "been applied and persisted.");
                    return 1;
                }
            }
            Console.WriteLine("Captured a 3D frame using the auto-tuned parameters.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("Auto-tuning sample failed: " + error.Message +
                                   ". Inspect the active user set before retrying.");
            return 1;
        }
        finally
        {
            if (camera != null)
            {
                try { camera.Disconnect(); }
                finally { camera.Dispose(); }
            }
        }
    }

    static bool ParseArguments(string[] args, out bool exposureOnly, out uint timeoutMs,
                               out string cameraIp)
    {
        exposureOnly = false;
        timeoutMs = 120000;
        cameraIp = null;
        for (int i = 0; i < args.Length; ++i)
        {
            if (args[i] == "--exposure-only")
                exposureOnly = true;
            else if (args[i] == "--ip" && i + 1 < args.Length)
            {
                var addressText = args[++i];
                IPAddress address;
                if (!IPAddress.TryParse(addressText, out address) ||
                    address.AddressFamily != AddressFamily.InterNetwork ||
                    !string.Equals(addressText, address.ToString(), StringComparison.Ordinal))
                {
                    Console.Error.WriteLine("ip must be a canonical dotted-decimal IPv4 address.");
                    return false;
                }
                cameraIp = address.ToString();
            }
            else if (args[i] == "--timeout-ms" && i + 1 < args.Length)
            {
                int timeout;
                if (!int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture,
                                  out timeout) || timeout <= 0)
                {
                    Console.Error.WriteLine("timeout-ms must be an integer between 1 and 2147483647.");
                    return false;
                }
                timeoutMs = (uint)timeout;
            }
            else
            {
                Console.Error.WriteLine("Unknown or incomplete argument: " + args[i]);
                return false;
            }
        }
        return true;
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: AutoTuning [--ip ADDRESS] [--exposure-only] [--timeout-ms N]");
        Console.WriteLine("Run one-shot auto tuning, apply and persist to the active user set, " +
                          "export AutoTunedUserSets.json, then capture one 3D frame. " +
                          "This changes camera parameters. Unavailable while Partition " +
                          "Projection is active (Scan3DPartitionProjection is true).");
        Console.WriteLine("--ip ADDRESS     Connect directly to this IPv4 address without discovery.");
        Console.WriteLine("--exposure-only  Adjust exposure; preserve coding mode and post-processing.");
        Console.WriteLine("--timeout-ms N   Tuning timeout: 1..2147483647 ms; default: 120000.");
        Console.WriteLine("-h, --help       Show this help without discovering devices.");
    }
}
