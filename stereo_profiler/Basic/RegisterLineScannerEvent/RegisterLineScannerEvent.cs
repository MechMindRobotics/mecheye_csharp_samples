// With this sample, you can define and register the callback function for monitoring
// line scanner events, including device disconnection and event payload changes.
using System;
using System.Threading;
using MMind.Eye;
// Alias: "LineScannerPayloadMember.Type" is ambiguous in C# (the instance
// field "type" matches case-insensitively), so qualify via this alias.
using PayloadType = MMind.Eye.LineScannerPayloadMember.Type;

class RegisterLineScannerEvent
{
    static void PrintPayload(LineScannerPayload payload)
    {
        foreach (var member in payload)
        {
            Console.Write("\t{0} : ", member.Name);
            switch (member.type)
            {
                case PayloadType._UInt32:
                    Console.WriteLine(member.Value.Uint32Value);
                    break;
                case PayloadType._Int32:
                    Console.WriteLine(member.Value.Int32Value);
                    break;
                case PayloadType._Int64:
                    Console.WriteLine(member.Value.Int64Value);
                    break;
                case PayloadType._Float:
                    Console.WriteLine(member.Value.FloatValue);
                    break;
                case PayloadType._Double:
                    Console.WriteLine(member.Value.DoubleValue);
                    break;
                case PayloadType._Bool:
                    Console.WriteLine(member.Value.BoolValue);
                    break;
                case PayloadType._String:
                    Console.WriteLine(member.Value.StringValue);
                    break;
            }
        }
    }

    // Define the callback class for handling the events
    class CustomEventCallback : LineScannerEventCallbackBase
    {
        public bool Disconnected;
        private readonly LineScanner _scanner;

        public CustomEventCallback(LineScanner scanner)
        {
            _scanner = scanner;
        }

        public override void ProcessEvent(LineScannerEventData eventData, LineScannerPayload extraPayload)
        {
            Console.WriteLine("A line scanner event has occurred.");
            Console.WriteLine("\tEvent ID: {0}", eventData.EventId);
            Console.WriteLine("\tEvent Name: {0}", eventData.EventName);
            Console.WriteLine("\tTimestamp: {0}",
                DateTimeOffset.FromUnixTimeMilliseconds(eventData.Timestamp).LocalDateTime);
            Console.WriteLine("\tFrame ID: {0}", eventData.FrameId);

            // Event 0x0001 indicates that the line scanner has been disconnected.
            if (eventData.EventId == 0x0001)
            {
                Disconnected = true;
                _scanner.Disconnect();
            }

            PrintPayload(extraPayload);
        }
    }

    static void Main()
    {
        var scanner = new LineScanner();
        using (scanner)
        {
            if (!Utils.FindAndConnect(ref scanner))
                return;

            Utils.ShowError(scanner.SetHeartbeatInterval(2000));

            var supportedEvents = new LineScannerEventInfos();
            var getEventsStatus = LineScannerEvent.GetSupportedEvents(scanner, supportedEvents);
            Utils.ShowError(getEventsStatus);
            if (!getEventsStatus.IsOK())
            {
                scanner.Disconnect();
                return;
            }

            var callback = new CustomEventCallback(scanner);

            Console.WriteLine("\nEvents supported by this line scanner");
            foreach (var eventInfo in supportedEvents)
            {
                Console.WriteLine();
                Console.WriteLine("{0} : {1}", eventInfo.EventName, eventInfo.EventId);
                Console.WriteLine("Register the callback function for the event {0}:", eventInfo.EventName);
                Utils.ShowError(LineScannerEvent.RegisterLineScannerEventCallback(
                    scanner, eventInfo.EventId, callback));
            }
            Console.WriteLine();

            Console.WriteLine("The program pauses for 20 seconds so you can trigger line scanner events.");
            Thread.Sleep(20000);

            if (!callback.Disconnected)
            {
                foreach (var eventInfo in supportedEvents)
                {
                    Console.WriteLine("Unregister the callback function for the event: {0}", eventInfo.EventName);
                    Utils.ShowError(LineScannerEvent.UnregisterLineScannerEventCallback(
                        scanner, eventInfo.EventId));
                }
                scanner.Disconnect();
            }

            Console.WriteLine("Disconnected from the line scanner successfully.");
        }
    }
}
