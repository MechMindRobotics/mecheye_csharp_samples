using System;
using System.Collections.Generic;
using MMind.Eye;

partial class MultiProfilerCalibration
{
    internal static List<Profiler> ConnectSelectedProfilers(IEnumerable<int> indices,
                                                          List<ProfilerInfo> infos)
    {
        return DeviceConnectionFactory.ConnectSelected(indices, () => new Profiler(),
            (profiler, index) =>
            {
                using (var status = profiler.Connect(infos[index]))
                {
                    if (status.IsOK()) return true;
                    Utils.ShowError(status);
                    return false;
                }
            });
    }

    // Sample-local implementation: installed samples cannot access SDK internals.
    // Own devices until the complete result is handed to the caller.
    internal static class DeviceConnectionFactory
    {
        internal static List<T> ConnectSelected<T>(IEnumerable<int> indices,
            Func<T> create, Func<T, int, bool> connect) where T : class, IDisposable
        {
            var result = new List<T>();
            T current = null;
            try
            {
                foreach (int index in indices)
                {
                    current = create();
                    if (connect(current, index))
                    {
                        result.Add(current);
                        current = null;
                    }
                    else
                    {
                        var failed = current;
                        current = null; // A throwing Dispose must not be called twice.
                        failed.Dispose();
                    }
                }
                return result;
            }
            catch
            {
                DisposeOnRollback(current);
                foreach (var device in result)
                    DisposeOnRollback(device);
                throw; // Preserve the original create/connect/cleanup exception.
            }
        }

        private static void DisposeOnRollback(IDisposable device)
        {
            try { device?.Dispose(); }
            catch (Exception) { /* Continue rollback without replacing the original exception. */ }
        }
    }
}
