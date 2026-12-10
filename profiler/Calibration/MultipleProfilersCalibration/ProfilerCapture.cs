using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MMind.Eye;

partial class MultiProfilerCalibration
{
  // Capture images from each profiler in the list
  public static bool CaptureImagesForEachProfiler(List<Profiler> profilerList,
                                                out ProfilerImage majorImage,
                                                out List<ImageWrapper> minorDepths,
                                                out List<ProfilerImage> minorImages)
  {
    majorImage = null;
    minorDepths = new List<ImageWrapper>();
    minorImages = new List<ProfilerImage>();

    // Validate the profiler list
    if (profilerList == null || profilerList.Count == 0)
    {
      Console.WriteLine("No profilers connected.");
      return false;
    }

    // Confirm capture with the user
    if (!MMind.Eye.Utils.ConfirmCapture())
    {
      foreach (var profiler in profilerList)
        profiler.Disconnect();
      return false;
    }

    var container = new List<Task<ProfilerImage>>();

    try
    {
      // Include startup in the protected scope: a later launch may fail after earlier tasks start.
      for (int i = 0; i < profilerList.Count; ++i)
      {
        int index = i;
        container.Add(Task.Run(() => CaptureAsync(profilerList[index])));
      }

      // Process the results.
      for (int i = 0; i < container.Count; ++i)
      {
        ProfilerImage result = container[i].Result;
        if (result == null)
        {
          Console.WriteLine("Capture failed: profiler image is null.");
          return false;
        }
        if (i == 0)
        {
          majorImage = new ProfilerImage();

          // Use clone to ensure data independence
          majorImage.Depth = result.Depth.Clone();

          // Use clone to ensure data independence
          majorImage.Intensity = result.Intensity.Clone();
        }
        else
        {
          ImageWrapper minorDepth = new ImageWrapper();
          minorDepth = result.Depth.Clone();
          minorDepths.Add(minorDepth);
          minorImages.Add(result);
        }
        profilerList[i].Disconnect();
      }
    }
    catch (Exception e)
    {
      Console.WriteLine($"Capture failed: {e.Message}");
      return false;
    }

    finally
    {
      // The caller owns and disposes the devices. Drain every started capture before it can do so,
      // even when a result is null, a task faults, or launching another task throws.
      try
      {
        Task.WaitAll(container.ToArray());
      }
      catch (AggregateException)
      {
        // WaitAll has observed all tasks and waited for them to finish; failure was reported above.
      }
    }

    return true;
  }
}
