using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace StompboxAPI
{
    class NativeApi
    {
        public const string STOMPBOX_LIB_NAME = StompboxLibrary.BaselineName;

        // Runs before the first import is called: from then on the resolver picks the build
        static NativeApi()
        {
            NativeLibrary.SetDllImportResolver(typeof(NativeApi).Assembly, StompboxLibrary.Resolve);
        }

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern uint GetStringVectorSize(IntPtr strVec);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetStringVectorValue(IntPtr strVec, uint index);

        // Paths are the engine's PATH_STR: UTF-16 (wchar_t) on Windows, UTF-8 (char) elsewhere, where wchar_t is 32 bits
        public static IntPtr CreateProcessor(string dataPath)
        {
            return OperatingSystem.IsWindows() ? CreateProcessorUtf16(dataPath) : CreateProcessorUtf8(dataPath);
        }

        [DllImport(STOMPBOX_LIB_NAME, EntryPoint = "CreateProcessor")]
        static extern IntPtr CreateProcessorUtf16([MarshalAs(UnmanagedType.LPWStr)] string dataPath);

        [DllImport(STOMPBOX_LIB_NAME, EntryPoint = "CreateProcessor")]
        static extern IntPtr CreateProcessorUtf8([MarshalAs(UnmanagedType.LPUTF8Str)] string dataPath);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void DeleteProcessor(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void InitProcessor(IntPtr processor, float sampleRate);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void SetMaxAudioBufferSize(IntPtr processor, uint numSamples);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void StartServer(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static unsafe extern void Process(IntPtr processor, float* input, float* output, uint bufferSize);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool IsPresetLoading(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void HandleCommand(IntPtr processor, [MarshalAs(UnmanagedType.LPUTF8Str)] string cmd);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool HandleMidiCommand(IntPtr processor, int midiCommand, int midiData1, int midiData2);

        // The engine keeps the string: read as a pointer, so the marshaller doesn't free it
        public static string GetDataPath(IntPtr processor)
        {
            IntPtr path = GetDataPathNative(processor);

            return (OperatingSystem.IsWindows() ? Marshal.PtrToStringUni(path) : Marshal.PtrToStringUTF8(path)) ?? "";
        }

        [DllImport(STOMPBOX_LIB_NAME, EntryPoint = "GetDataPath")]
        static extern IntPtr GetDataPathNative(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetAllPlugins(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.LPUTF8Str)]
        public static extern string GetGlobalChain(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginSlot(IntPtr processor, [MarshalAs(UnmanagedType.LPUTF8Str)] string slotName);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void SetPluginSlot(IntPtr processor, [MarshalAs(UnmanagedType.LPUTF8Str)] string slotName, [MarshalAs(UnmanagedType.LPUTF8Str)] string pluginID);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern uint GetPluginVectorSize(IntPtr plugVec);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginVectorValue(IntPtr plugVec, uint index);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetChainPlugins(IntPtr processor, [MarshalAs(UnmanagedType.LPUTF8Str)] string chainName);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr CreatePlugin(IntPtr processor, [MarshalAs(UnmanagedType.LPUTF8Str)] string id);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPresets(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetCurrentPreset(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void LoadPreset(IntPtr processor, [MarshalAs(UnmanagedType.LPUTF8Str)] string presetName);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.LPUTF8Str)]
        public static extern string DumpSettings(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.LPUTF8Str)]
        public static extern string DumpProgram(IntPtr processor);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginName(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginID(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginDescription(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginCategory(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginBackgroundColor(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginForegroundColor(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool GetPluginIsUserSelectable(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern bool GetPluginEnabled(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void SetPluginEnabled(IntPtr plugin, bool enabled);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern uint GetPluginNumParameters(IntPtr plugin);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetPluginParameter(IntPtr plugin, uint index);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern float GetParameterValue(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void SetParameterValue(IntPtr parameter, float value);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetParameterName(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetParameterDescription(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern float GetParameterMinValue(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern float GetParameterMaxValue(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern float GetParameterDefaultValue(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern float GetParameterRangePower(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern int GetParameterType(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetParameterEnumValues(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool GetParameterCanSyncToHostBPM(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern int GetParameterBPMSyncNumerator(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern int GetParameterBPMSyncDenominator(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void SetParameterBPMSyncNumerator(IntPtr parameter, int numerator);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern void SetParameterBPMSyncDenominator(IntPtr parameter, int denom);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool GetParameterIsAdvanced(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool GetParameterIsOutput(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetParameterFilePath(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetParameterFileExtensions(IntPtr parameter);

        [DllImport(STOMPBOX_LIB_NAME)]
        public static extern IntPtr GetParameterDisplayFormat(IntPtr parameter);



        // Empty for no vector
        public static List<string> GetListFromStringVector(IntPtr strVec)
        {
            List<string> list = new();

            if (strVec == IntPtr.Zero)
                return list;

            uint size = NativeApi.GetStringVectorSize(strVec);

            for (uint i = 0; i < size; i++)
            {
                list.Add(GetString(NativeApi.GetStringVectorValue(strVec, i)));
            }

            return list;
        }

        // A string the engine keeps (a name, a description; UTF-8, as all the engine's strings): empty for none
        public static string GetString(IntPtr str)
        {
            return Marshal.PtrToStringUTF8(str) ?? "";
        }
    }
}
