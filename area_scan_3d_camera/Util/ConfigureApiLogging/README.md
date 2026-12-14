# ConfigureApiLogging Sample

With this sample, you can set a writable root directory for Mech-Eye API logs, obtain the
effective log directory, export the generated logs, and query the log persistence status. The
sample does not require a camera.

The runtime data root must be set before any other API call that may initialize the Logger. A
relative path is accepted and normalized against the process working directory, but use an
absolute path in production applications so the result does not depend on how the process was
launched. `EyeApi.ini` and `eye_api_diag` remain at the default API configuration location and are
not moved by this sample.

## Build and run

**Step 1.** Install Mech-Eye SDK 2.7.0 or above, Visual Studio 2017 or above, and the .NET Framework 4.8
targeting pack.
**Step 2.** Open `MechEyeCSharpSamples.sln` in the `area_scan_3d_camera` directory.
**Step 3.** Restore NuGet packages and build the `ConfigureApiLogging` project for x64.
**Step 4.** Run the sample with one non-empty writable runtime data root (an absolute path is recommended):

```bat
Build\ConfigureApiLogging\ConfigureApiLogging.exe "D:\MechEyeRuntime\Mech-Mind"
```

Alternatively, set the same path in **Project Properties > Debug > Command line arguments** and
start the project from Visual Studio.

The sample creates API logs under:

```text
D:\MechEyeRuntime\Mech-Mind\eye_api_logs\ConfigureApiLogging\
```

It also exports a copy to:

```text
D:\MechEyeRuntime\Mech-Mind\exported_api_logs\
```

The program exits with code 0 only when the runtime data root is accepted, the logs are exported,
and the final log persistence state is healthy. It prints the API error code and description when
an operation fails.

If you have any questions or have anything to share, feel free to post on the
[Mech-Mind Online Community](https://community.mech-mind.com/). The community also contains a
[specific category for development with Mech-Eye SDK](https://community.mech-mind.com/c/mech-eye-sdk-development/19).
