using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using MMind.Eye;

class PartitionRoiSample
{
    sealed class Options
    {
        public string Ip, Action, ReferenceFile = "partition_reference.pgm";
        public bool Apply, Save;
        public int X, Y, Width, Height;
        public double ZMin, ZMax;
    }

    static void Check(ErrorStatus status)
    {
        if (!status.IsOK()) throw new InvalidOperationException(status.ErrorDescription);
    }

    static Options Parse(string[] args)
    {
        var result = new Options();
        var values = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; ++i)
        {
            string key = args[i];
            if (key == "--apply") result.Apply = true;
            else if (key == "--save") result.Save = true;
            else if (key == "--ip" || key == "--action" || key == "--region" ||
                     key == "--z-min" || key == "--z-max" || key == "--reference-file")
            {
                if (++i == args.Length || values.ContainsKey(key))
                    throw new ArgumentException("Missing or repeated option: " + key);
                values.Add(key, args[i]);
            }
            else throw new ArgumentException("Unknown option: " + key);
        }
        values.TryGetValue("--ip", out result.Ip);
        values.TryGetValue("--action", out result.Action);
        if (values.ContainsKey("--reference-file")) result.ReferenceFile = values["--reference-file"];
        if (String.IsNullOrWhiteSpace(result.Ip)) throw new ArgumentException("--ip is required");
        if (result.Save && !result.Apply) throw new ArgumentException("--save requires --apply");
        if (!result.Apply && (result.Action != null || values.ContainsKey("--region") ||
                             values.ContainsKey("--z-min") || values.ContainsKey("--z-max")))
            throw new ArgumentException("Editing options require --apply");
        if (!result.Apply) return result;
        if (result.Action != "rectangle" && result.Action != "polygon" &&
            result.Action != "disable" && result.Action != "clear")
            throw new ArgumentException("--apply requires --action rectangle|polygon|disable|clear");
        if (result.Action == "disable" || result.Action == "clear") return result;
        if (!values.ContainsKey("--region")) throw new ArgumentException("--region is required");
        string[] region = values["--region"].Split(',');
        if (region.Length != 4 || !Int32.TryParse(region[0], out result.X) ||
            !Int32.TryParse(region[1], out result.Y) || !Int32.TryParse(region[2], out result.Width) ||
            !Int32.TryParse(region[3], out result.Height) || result.X < 0 || result.Y < 0 ||
            result.Width < 64 || result.Height < 64)
            throw new ArgumentException("--region requires int32 x,y,width,height; x,y >= 0, width,height >= 64");
        if (!values.ContainsKey("--z-min") || !values.ContainsKey("--z-max") ||
            !Double.TryParse(values["--z-min"], NumberStyles.Float, CultureInfo.InvariantCulture, out result.ZMin) ||
            !Double.TryParse(values["--z-max"], NumberStyles.Float, CultureInfo.InvariantCulture, out result.ZMax) ||
            !(0 < result.ZMin && result.ZMin < result.ZMax && result.ZMax <= 1000000))
            throw new ArgumentException("Explicit depths must satisfy 0 < z-min < z-max <= 1000000 mm");
        result.ZMin = Math.Round(result.ZMin * 1000, MidpointRounding.AwayFromZero) / 1000;
        result.ZMax = Math.Round(result.ZMax * 1000, MidpointRounding.AwayFromZero) / 1000;
        if (!(0 < result.ZMin && result.ZMin < result.ZMax))
            throw new ArgumentException("Depth interval collapses at 0.001 mm precision");
        return result;
    }

    static int CanonicalPixel(double value)
    {
        var rounded = Math.Round(value);
        if (Math.Abs(value - rounded) > 1e-6 || rounded < 0 || rounded > Int32.MaxValue)
            throw new InvalidOperationException("Boundary does not map to an integer canonical vertex");
        return (int)rounded;
    }

    static PartitionRoiVertex Point(PartitionRoiReferenceFrame frame, int x, int y)
    {
        using (var point = new PartitionRoiReferencePoint())
        {
            if (!frame.ImageBoundaryToCanonicalPoint(x, y, point))
                throw new InvalidOperationException("Region crosses the valid reference boundary");
            return new PartitionRoiVertex(CanonicalPixel(point.X), CanonicalPixel(point.Y));
        }
    }

    static bool Same(PartitionRoiConfiguration a, PartitionRoiConfiguration b)
    {
        if (a.Scan3DPartitionProjection != b.Scan3DPartitionProjection ||
            a.Rois.Count != b.Rois.Count) return false;
        for (int i = 0; i < a.Rois.Count; ++i)
        {
            var x = a.Rois[i]; var y = b.Rois[i];
            if (x.Shape != y.Shape || x.X != y.X || x.Y != y.Y || x.Width != y.Width ||
                x.Height != y.Height || x.ZMin != y.ZMin || x.ZMax != y.ZMax ||
                x.Vertices.Count != y.Vertices.Count) return false;
            for (int j = 0; j < x.Vertices.Count; ++j)
                if (x.Vertices[j].X != y.Vertices[j].X || x.Vertices[j].Y != y.Vertices[j].Y) return false;
        }
        return true;
    }

    static void Print(PartitionRoiConfiguration config)
    {
        Console.WriteLine("projection={0} roiCount={1}",
            config.Scan3DPartitionProjection, config.Rois.Count);
        foreach (var roi in config.Rois)
            Console.WriteLine("  bounds={0},{1},{2},{3} depth(mm)={4},{5} vertices={6}",
                roi.X, roi.Y, roi.Width, roi.Height, roi.ZMin, roi.ZMax, roi.Vertices.Count);
    }

    static void Run(Camera camera, Options options)
    {
        var tool = new PartitionRoiTool();
        var caps = new PartitionRoiCapabilities();
        Check(tool.GetCapabilities(camera, caps)); // Output object, not ref/out.
        Console.WriteLine("supported={0} shapeVersion={1} canonical={2}x{3} reference={4} {5}",
            caps.Supported, caps.ShapeVersion, caps.CanonicalWidth, caps.CanonicalHeight,
            caps.ReferenceSupported, caps.Reason);
        if (!caps.Supported)
        {
            if (options.Apply) throw new InvalidOperationException("Partition ROI unavailable: " + caps.Reason);
            return;
        }
        var config = new PartitionRoiConfiguration();
        Check(tool.GetConfiguration(camera, config));
        Print(config);
        if (!options.Apply) return;
        if (options.Action == "rectangle" || options.Action == "polygon")
        {
            if (!caps.ReferenceSupported || (options.Action == "polygon" && !caps.PolygonSupported))
                throw new InvalidOperationException("Required reference/shape capability is unavailable");
            var reference = new PartitionRoiReferenceFrame();
            Check(tool.CaptureReferenceFrame(camera, reference));
            if ((long)options.X + options.Width > reference.ImageWidth ||
                (long)options.Y + options.Height > reference.ImageHeight)
                throw new InvalidOperationException("Region exceeds this reference frame");
            // Save the exact reference image. No ordinary Capture2D substitution.
            var pixels = new byte[checked((int)((long)reference.ImageWidth * reference.ImageHeight))];
            using (var referenceImage = reference.Image)
                Marshal.Copy(new IntPtr(referenceImage.DataIntPtr()), pixels, 0, pixels.Length);
            using (var image = File.Create(options.ReferenceFile))
            {
                byte[] header = Encoding.ASCII.GetBytes(String.Format(CultureInfo.InvariantCulture,
                    "P5\n{0} {1}\n255\n", reference.ImageWidth, reference.ImageHeight));
                image.Write(header, 0, header.Length); image.Write(pixels, 0, pixels.Length);
            }
            var first = Point(reference, options.X, options.Y);
            var last = Point(reference, options.X + options.Width, options.Y + options.Height);
            var topRight = Point(reference, options.X + options.Width, options.Y);
            var bottomLeft = Point(reference, options.X, options.Y + options.Height);
            int left = Math.Min(Math.Min(first.X, topRight.X), Math.Min(last.X, bottomLeft.X));
            int top = Math.Min(Math.Min(first.Y, topRight.Y), Math.Min(last.Y, bottomLeft.Y));
            var roi = new PartitionRoi {
                Shape = PartitionRoiShape.Rectangle, X = left, Y = top,
                Width = Math.Max(Math.Max(first.X, topRight.X), Math.Max(last.X, bottomLeft.X)) - left,
                Height = Math.Max(Math.Max(first.Y, topRight.Y), Math.Max(last.Y, bottomLeft.Y)) - top,
                ZMin = options.ZMin, ZMax = options.ZMax
            };
            if (options.Action == "polygon")
            {
                roi.Shape = PartitionRoiShape.Polygon;
                int middleX = options.X + options.Width / 2, middleY = options.Y + options.Height / 2;
                var vertices = new VectorPartitionRoiVertex();
                vertices.Add(first);
                vertices.Add(Point(reference, options.X + options.Width, options.Y));
                vertices.Add(Point(reference, options.X + options.Width, middleY));
                vertices.Add(Point(reference, middleX, middleY));
                vertices.Add(Point(reference, middleX, options.Y + options.Height));
                vertices.Add(Point(reference, options.X, options.Y + options.Height));
                roi.Vertices = vertices;
            }
            var rois = new VectorPartitionRoi(); rois.Add(roi);
            config.Rois = rois; // Replace entire list with one rectangle or concave L.
            config.Scan3DPartitionProjection = true;
        }
        else
        {
            config.Scan3DPartitionProjection = false; // Preserve the configured ROIs.
            if (options.Action == "clear") config.Rois = new VectorPartitionRoi();
        }
        Check(tool.SetConfiguration(camera, config)); // One complete runtime snapshot.
        Console.WriteLine("Runtime configuration accepted; preparing patterns during Capture3D...");
        var frame = new Frame3D();
        Check(camera.Capture3D(ref frame));
        Console.WriteLine("3D capture succeeded.");
        if (options.Save)
        {
            Check(camera.CurrentUserSet().SaveAllParametersToDevice());
            Console.WriteLine("Current user set persisted.");
        }
        var actual = new PartitionRoiConfiguration();
        Check(tool.GetConfiguration(camera, actual));
        if (!Same(config, actual))
            throw new InvalidOperationException("Readback differs; another client/user-set switch may have intervened");
        Console.WriteLine("Readback verified."); Print(actual);
    }

    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine("PartitionRoi --ip IP [--apply --action rectangle|polygon|disable|clear]\n" +
                "  [--region x,y,width,height --z-min MM --z-max MM]\n" +
                "  [--save] [--reference-file FILE.pgm]\n" +
                "--ip alone queries only. Geometry actions require region and explicit depths.");
            return 0;
        }
        Options options;
        try { options = Parse(args); }
        catch (ArgumentException error) { Console.Error.WriteLine(error.Message); return 2; }
        using (var camera = new Camera())
        {
            try { Check(camera.Connect(options.Ip)); Run(camera, options); return 0; }
            catch (Exception error)
            {
                Console.Error.WriteLine(error.Message);
                Console.Error.WriteLine("Failure does not imply rollback; query before retrying.");
                return 1;
            }
            finally { camera.Disconnect(); }
        }
    }
}
