# AutoTuning (C#)

Connect to a Mech-Eye Industrial 3D Camera, run the existing one-shot auto-tuning
API, report the active parameter-group name, export all user sets to
`AutoTunedUserSets.json`, and capture one 3D frame using the applied result. No OpenCV dependency is
required by this sample.

**Running this sample changes camera parameters. `RunAutoTuning` atomically applies
and persists the selected result to the active user set (parameter group). It is
not a preview.** The sample prints this side effect before calling the API. It
exports all user sets to a local JSON file after tuning, matching the C++ sample.
It does not call an additional device-parameter save, import or user-set switch.

## Build and run

Use the C# SDK package from the same release as the camera firmware. The package
must expose `AutoTuningOptions`, `AutoTuningWorkflow` and `Camera.RunAutoTuning`.
The connected camera/firmware must support the requested workflow; a matching SDK
version alone does not imply every model supports it. Unsupported firmware or
workflow errors are printed and returned without a fallback or automatic retry.
Auto tuning is unavailable while Partition Projection is active
(`Scan3DPartitionProjection` is true). Turn off Partition Projection and retry;
`RunAutoTuning` then returns that reason in `ErrorStatus`.

Install the .NET Framework 4.8 targeting pack and the MechEyeApiNet NuGet package
as described in the [C# sample build instructions](../../README.md). Open
`MechEyeCSharpSamples.sln`, select `AutoTuning` under `Advanced`, and build in
Release. The project targets x64 in both solution platform configurations.

From the `area_scan_3d_camera` directory:

```powershell
# Help performs no device discovery or connection.
.\Build\AutoTuning\AutoTuning.exe --help

# Complete workflow: exposure, coding-mode selection and post-processing.
.\Build\AutoTuning\AutoTuning.exe

# Exposure only: keep the existing coding mode and post-processing parameters.
.\Build\AutoTuning\AutoTuning.exe --exposure-only

# Allow more time for the one-shot tuning operation.
.\Build\AutoTuning\AutoTuning.exe --exposure-only --timeout-ms 240000

# Connect only to the explicitly selected camera, without subnet discovery.
.\Build\AutoTuning\AutoTuning.exe --ip 192.168.23.141 --exposure-only
```

Without `--ip`, choose the camera index when prompted by the standard SDK
connection helper. With `--ip`, the sample connects directly to that IPv4 address
with a 10000 ms connection timeout and does not run discovery.
Use four decimal octets without leading zeros; abbreviated, integer and
hexadecimal address forms are rejected to avoid connecting to an unintended device.
The default tuning timeout is 120000 ms. `--timeout-ms` accepts an integer from
1 through 2147483647 ms, matching the signed transport timeout range. The final
capture has its own 10000 ms timeout. Invalid arguments return exit code 2 before
creating a camera; SDK/connection/capture failures return 1; success returns 0.

## Options, results and cleanup

The sample selects exposure priority and, for full auto tuning, the completeness
post-processing strategy. The default empty ROI selects the full 2D ROI image.
To tune a smaller region, edit `options.Roi` using the commented ROI example in
the source; use coordinates belonging to the camera's 2D ROI image.

The one-shot call returns an `ErrorStatus`, not a parameter object. After success,
the selected result is in the printed active user set. As in C++, the sample
exports **all** parameter groups to `AutoTunedUserSets.json` in the working
directory, overwriting that file if it already exists. Read the printed group
name in that file for the tuned parameters. The following capture demonstrates
using the result without exporting a point-cloud file.

A name-read or JSON-export failure stops the sample before capture. The existing
C# `GetName()` binding returns a string rather than an `ErrorStatus`; the sample
treats an empty name as failure. The tuning result is already persisted at this
point, even if local JSON export fails.

If the final capture fails, tuning has already applied and persisted. A timeout
or lost connection can leave the device outcome uncertain: inspect its active
user set before retrying. Disconnecting or terminating the sample does not undo
an applied result. The sample makes one tuning attempt and disconnects in a
`finally` block on success, failure or a managed exception; forced process
termination cannot guarantee managed cleanup.

This sample uses only the existing one-shot API. It does not provide the
interactive Viewer wizard or an `AutoTuningSession` binding.
