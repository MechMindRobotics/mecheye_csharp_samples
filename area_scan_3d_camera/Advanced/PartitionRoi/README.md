# Partition ROI C# sample

Restore NuGet packages and build through `MechEyeCSharpSamples.sln` (or build
`PartitionRoi.csproj` directly). The project references the `MechEyeApiNet` 2.7.0
NuGet package, which provides `PartitionRoiTool` and stages the matching native
runtime libraries into the build output directory (`Build/PartitionRoi` for Release,
`Build_debug/PartitionRoi` for Debug). Both Debug and Release configurations are
supported, targeting .NET Framework 4.8 / x64.

See the [shared three-language walkthrough](../../../../cpp/area_scan_3d_camera/Advanced/PartitionRoi/README.md)
for all CLI options and the reference-frame-to-canonical geometry flow. `--ip CAMERA_IP`
is read-only. Only `--apply` permits configuration writes and capture; `--save` additionally
requests persistence. The only switch is `Scan3DPartitionProjection`: `disable` turns it off and
keeps the ROIs; `clear` turns it off and removes the ROIs. `--help` does not initialize a camera
or load the native SDK.
