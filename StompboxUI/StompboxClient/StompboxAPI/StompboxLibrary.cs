using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace StompboxAPI
{
    /// <summary>
    /// The native engine behind the API. Release packages have two x64 builds: stompbox-capi-avx2 (AVX2 and FMA) is
    /// loaded when the CPU has both, stompbox-capi otherwise. A local build usually has only stompbox-capi, which is
    /// loaded then. The choice is made once, at the first call into the engine.
    /// </summary>
    public static class StompboxLibrary
    {
        public const string BaselineName = "stompbox-capi";
        public const string Avx2Name = "stompbox-capi-avx2";

        /// <summary>
        /// The environment variable that, set to 1, makes the baseline build load whatever the CPU has
        /// </summary>
        public const string ForceBaselineVariable = "STOMPBOX_FORCE_BASELINE";

        /// <summary>
        /// The build that was loaded (BaselineName or Avx2Name), or null before the first call into the engine
        /// </summary>
        public static string? LoadedLibrary { get; private set; }

        // The resolver for this assembly's imports: picks the build for the CPU, falling back to the baseline one
        internal static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
        {
            if (libraryName != BaselineName)
                return IntPtr.Zero;

            bool forceBaseline = Environment.GetEnvironmentVariable(ForceBaselineVariable) == "1";

            if (!forceBaseline && Avx2.IsSupported && Fma.IsSupported &&
                NativeLibrary.TryLoad(Avx2Name, assembly, searchPath, out IntPtr avx2))
            {
                LoadedLibrary = Avx2Name;

                return avx2;
            }

            if (NativeLibrary.TryLoad(BaselineName, assembly, searchPath, out IntPtr baseline))
            {
                LoadedLibrary = BaselineName;

                return baseline;
            }

            // The runtime's own search, and its DllNotFoundException
            return IntPtr.Zero;
        }
    }
}
