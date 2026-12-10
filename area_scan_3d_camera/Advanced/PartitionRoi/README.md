# Partition ROI C# sample

For the standard SDK/CI build, set `MECHEYE_DIR` to the matching SDK install root;
the project reads `API/dll/net48/MechEyeApiNet.dll` beneath that directory.
An explicit `/p:MechEyeApiNetPath=ABSOLUTE_PATH_TO_NEW_MechEyeApiNet.dll` overrides
that default. Debug and Release configurations are supported by the solution entry point.
Use the matching native SDK build that introduces `PartitionRoiTool`; older NuGet releases
do not contain these types. The sample targets .NET Framework 4.8 / x64.

See the [shared three-language walkthrough](../../../../cpp/area_scan_3d_camera/Advanced/PartitionRoi/README.md)
for all CLI options and the reference-frame-to-canonical geometry flow. `--ip CAMERA_IP`
is read-only. Only `--apply` permits configuration writes and capture; `--save` additionally
requests persistence. The only switch is `Scan3DPartitionProjection`: `disable` turns it off and
keeps the ROIs; `clear` turns it off and removes the ROIs. `--help` does not initialize a camera
or load the native SDK.
