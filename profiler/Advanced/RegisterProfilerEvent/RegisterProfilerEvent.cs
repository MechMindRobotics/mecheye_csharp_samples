/*
With this sample, you can define and register the callback function for monitoring the profiler connection status.
*/

using System;
using System.Threading;
using System.Runtime.InteropServices;
using MMind.Eye;

class RegisterProfilerEvent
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

    // Define the callback function of event
    private static void CallbackFunc(ProfilerEvent.Event profilerEvent, IntPtr pUser)
    {
        Console.WriteLine("A profiler event has occurred. The event name is {0}", profilerEvent);
    }


    // Define the callback function for handling the events
    private static void ProfilerCallbackFuncWithPUser(ref ProfilerEvent.EventData eventData, ref ProfilerEvent.PayloadMember[] extraPayload, IntPtr pUser)
    {
        Console.WriteLine("A profiler event has occurred.");
        Console.WriteLine("\tThe event ID is {0}", eventData.eventId);
        Console.WriteLine("\tThe event name is {0}", eventData.eventName);
        DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime timestamp = epoch.AddMilliseconds(eventData.timestamp);
        Console.WriteLine("\tThe event timestamp is {0}", timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
        foreach (var member in extraPayload)
        {
            switch (member.Type)
            {
                case ProfilerEvent.PayloadMemberType._UInt32:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.UInt32Value);
                    break;
                case ProfilerEvent.PayloadMemberType._Int32:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.Int32Value);
                    break;
                case ProfilerEvent.PayloadMemberType._Int64:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.Int64Value);
                    break;
                case ProfilerEvent.PayloadMemberType._Float:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.FloatValue);
                    break;
                case ProfilerEvent.PayloadMemberType._Double:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.DoubleValue);
                    break;
                case ProfilerEvent.PayloadMemberType._Bool:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.BoolValue);
                    break;
                case ProfilerEvent.PayloadMemberType._String:
                    Console.WriteLine("\tThe event {0} is {1}", member.Name, member.Value.StringValue);
                    break;
            }
        }
    }
    private static bool AcquireProfileData(Profiler profiler, ProfileBatch totalBatch, int captureLineCount, int dataWidth, bool isSoftwareTrigger)
    {
        /* Call startAcquisition() to set the laser profiler to the acquisition-ready status, and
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

    static int Main()
    {
        var profiler = new Profiler();
        using (profiler)
        {
            if (!Utils.FindAndConnect(ref profiler))
            {
                Console.WriteLine("Press any key to exit ...");
                Console.ReadKey();
                return -1;
            }

            var profilerType = new ProfilerType();
            profiler.GetProfilerType(ref profilerType);

            // Set the heartbeat timeout to 2 seconds for the disconnect event.
            profiler.SetHeartbeatInterval(2000);

            var callbackFunc = new ProfilerEvent.ProfilerEventCallback((ref ProfilerEvent.EventData eventData, ref ProfilerEvent.PayloadMember[] extraPayload) => ProfilerCallbackFuncWithPUser(ref eventData, ref extraPayload, IntPtr.Zero));
            Utils.ShowError(ProfilerEvent.GetSupportedEvents(ref profiler, out ProfilerEvent.EventInfo[] supportedEvents));
            Console.WriteLine("\nEvents supported by this profiler:");
            foreach (var eventInfo in supportedEvents)
            {
                Console.WriteLine("\n{0}: {1}", eventInfo.EventName, eventInfo.EventId);
                Console.WriteLine("Register the callback function for the event {0}:", eventInfo.EventName);
                Utils.ShowError(ProfilerEvent.RegisterProfilerEventCallback(ref profiler, eventInfo.EventId, callbackFunc));
            }
            Console.WriteLine();

            // The program pauses for 20 seconds to allow the user to test if the profiler disconnection
            // event works properly. If the network cable is unplugged, the disconnection will be detected
            // and the callback function will be triggered.
            Console.WriteLine("Wait for 20 seconds for disconnection event.");
            Thread.Sleep(20000);

            if (!Utils.ConfirmCapture())
            {
                profiler.Disconnect();
                Console.WriteLine("Press any key to exit ...");
                Console.ReadKey();
                return 0;
            }

            var userSet = profiler.CurrentUserSet();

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
                if (!AcquireProfileData(profiler, profileBatch, captureLineCount, dataWidth, isSoftwareTrigger))
                    return -1;
            }
            else
            {
                if (!AcquireProfileDataUsingCallback(profiler, profilerType, ref profileBatch, isSoftwareTrigger))
                    return -1;
            }

            profiler.Disconnect();
            Console.WriteLine("Disconnected from the profiler successfully.");
            Console.WriteLine("Press any key to exit ...");
            Console.ReadKey();
            return 0;
        }
    }
}

