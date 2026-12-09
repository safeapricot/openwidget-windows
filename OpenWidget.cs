using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using System.Management;

namespace OpenWidget
{
    // CoreAudio COM Interfaces for Native Windows Microphone Control
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        int RegisterControlChangeNotify(IntPtr pNotify);
        int UnregisterControlChangeNotify(IntPtr pNotify);
        int GetChannelCount(out int pnChannelCount);
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
        int GetMasterVolumeLevel(out float pfLevelDB);
        int GetMasterVolumeLevelScalar(out float pfLevel);
        int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
        int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
        int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
        int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
        int GetMute(out bool pbMute);
    }

    [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        int Activate(ref Guid id, int clsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
    }

    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IntPtr ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumeratorComObject { }

    // Direct C-API Interop for NVIDIA Management Library (nvml.dll) - Zero Subprocess Overhead
    internal static class NvmlNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct nvmlUtilization_t
        {
            public uint gpu;
            public uint memory;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct nvmlMemory_t
        {
            public ulong total;
            public ulong free;
            public ulong used;
        }

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int nvmlInit_v2();

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int nvmlShutdown();

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out nvmlUtilization_t util);

        [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
        public static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out nvmlMemory_t mem);
    }

    public class WirelessDeviceReading
    {
        public string IdKey;
        public string Icon;
        public string Name;
        public string Detail;
        public string PctText;
        public int BarPct;
        public bool HasBatteryPct = true;
        public bool IsCharging;
        public bool IsAsleep;
    }

    // Universal Zero-Bloat Wireless Peripherals Detector & Battery Reader (HID, PnP Bluetooth/BLE, XInput, WinMM)
    internal static class WirelessBatteryNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA
        {
            public int cbSize;
            public Guid InterfaceClassGuid;
            public int Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DEVPROPKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NativeOverlapped
        {
            public IntPtr InternalLow;
            public IntPtr InternalHigh;
            public int OffsetLow;
            public int OffsetHigh;
            public IntPtr EventHandle;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XINPUT_BATTERY_INFORMATION
        {
            public byte BatteryType;
            public byte BatteryLevel;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 12)]
            public byte[] Gamepad;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct JOYINFOEX
        {
            public int dwSize;
            public int dwFlags;
            public int dwXpos;
            public int dwYpos;
            public int dwZpos;
            public int dwRpos;
            public int dwUpos;
            public int dwVpos;
            public int dwButtons;
            public int dwButtonNumber;
            public int dwPOV;
            public int dwReserved1;
            public int dwReserved2;
        }

        [DllImport("xinput1_4.dll")]
        public static extern uint XInputGetState(uint dwUserIndex, out XINPUT_STATE pState);

        [DllImport("xinput1_4.dll")]
        public static extern uint XInputGetBatteryInformation(uint dwUserIndex, byte devType, out XINPUT_BATTERY_INFORMATION pBatteryInformation);

        [DllImport("winmm.dll")]
        public static extern int joyGetNumDevs();

        [DllImport("winmm.dll")]
        public static extern int joyGetPosEx(int uJoyID, ref JOYINFOEX pji);

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES
        {
            public int Size;
            public ushort VendorID;
            public ushort ProductID;
            public ushort VersionNumber;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage;
            public ushort UsagePage;
            public ushort InputReportByteLength;
            public ushort OutputReportByteLength;
            public ushort FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)]
            public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes;
            public ushort NumberInputButtonCaps;
            public ushort NumberInputValueCaps;
            public ushort NumberInputDataIndices;
            public ushort NumberOutputButtonCaps;
            public ushort NumberOutputValueCaps;
            public ushort NumberOutputDataIndices;
            public ushort NumberFeatureButtonCaps;
            public ushort NumberFeatureValueCaps;
            public ushort NumberFeatureDataIndices;
        }

        [StructLayout(LayoutKind.Explicit, Size = 72)]
        public struct HIDP_VALUE_CAPS
        {
            [FieldOffset(0)] public ushort UsagePage;
            [FieldOffset(2)] public byte ReportID;
            [FieldOffset(3)] public byte IsAlias;
            [FieldOffset(4)] public ushort BitField;
            [FieldOffset(6)] public ushort LinkCollection;
            [FieldOffset(8)] public ushort LinkUsage;
            [FieldOffset(10)] public ushort LinkUsagePage;
            [FieldOffset(12)] public byte IsRange;
            [FieldOffset(13)] public byte IsStringRange;
            [FieldOffset(14)] public byte IsDesignatorRange;
            [FieldOffset(15)] public byte IsAbsolute;
            [FieldOffset(16)] public byte HasNull;
            [FieldOffset(17)] public byte Reserved;
            [FieldOffset(18)] public ushort BitSize;
            [FieldOffset(20)] public ushort ReportCount;
            [FieldOffset(32)] public uint UnitsExp;
            [FieldOffset(36)] public uint Units;
            [FieldOffset(40)] public int LogicalMin;
            [FieldOffset(44)] public int LogicalMax;
            [FieldOffset(48)] public int PhysicalMin;
            [FieldOffset(52)] public int PhysicalMax;
            [FieldOffset(56)] public ushort UsageMin;
            [FieldOffset(58)] public ushort UsageMax;
        }

        [DllImport("hid.dll")]
        public static extern void HidD_GetHidGuid(out Guid hidGuid);

        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        public static extern bool HidD_GetProductString(IntPtr HidDeviceObject, StringBuilder Buffer, int BufferLength);

        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        public static extern bool HidD_GetManufacturerString(IntPtr HidDeviceObject, StringBuilder Buffer, int BufferLength);

        [DllImport("hid.dll")]
        public static extern bool HidD_GetAttributes(IntPtr HidDeviceObject, ref HIDD_ATTRIBUTES Attributes);

        [DllImport("hid.dll")]
        public static extern bool HidD_GetPreparsedData(IntPtr HidDeviceObject, out IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern bool HidD_FreePreparsedData(IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern int HidP_GetCaps(IntPtr PreparsedData, out HIDP_CAPS Capabilities);

        [DllImport("hid.dll")]
        public static extern int HidP_GetValueCaps(int ReportType, [Out] HIDP_VALUE_CAPS[] ValueCaps, ref ushort ValueCapsLength, IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern int HidP_GetUsageValue(int ReportType, ushort UsagePage, ushort LinkCollection, ushort Usage, out uint UsageValue, IntPtr PreparsedData, byte[] Report, uint ReportLength);

        [DllImport("hid.dll")]
        public static extern uint HidP_MaxUsageListLength(int ReportType, ushort UsagePage, IntPtr PreparsedData);

        [DllImport("hid.dll")]
        public static extern int HidP_GetUsages(int ReportType, ushort UsagePage, ushort LinkCollection, [Out] ushort[] UsageList, ref uint UsageLength, IntPtr PreparsedData, byte[] Report, uint ReportLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetFeature(IntPtr HidDeviceObject, [Out] byte[] ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_SetFeature(IntPtr HidDeviceObject, byte[] ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_GetInputReport(IntPtr HidDeviceObject, [Out] byte[] ReportBuffer, uint ReportBufferLength);

        [DllImport("hid.dll", SetLastError = true)]
        public static extern bool HidD_FlushQueue(IntPtr HidDeviceObject);

        [DllImport("kernel32.dll")]
        public static extern bool ResetEvent(IntPtr hEvent);

        [DllImport("combase.dll")]
        private static extern int RoInitialize(int initType);

        [DllImport("combase.dll")]
        private static extern void RoUninitialize();

        [DllImport("combase.dll")]
        private static extern int RoGetActivationFactory(IntPtr activatableClassId, ref Guid iid, out IntPtr factory);

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        private static extern int WindowsCreateString(string sourceString, int length, out IntPtr hstring);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(IntPtr hstring);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, int Flags);

        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevs", SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevsAll(IntPtr ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, int MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, int DeviceInterfaceDetailDataSize, out int RequiredSize, IntPtr DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, int DeviceInterfaceDetailDataSize, out int RequiredSize, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInfo(IntPtr DeviceInfoSet, uint MemberIndex, ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDevicePropertyW(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, ref DEVPROPKEY PropertyKey, out uint PropertyType, byte[] PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize, uint Flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern bool SetupDiGetDeviceRegistryProperty(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, uint Property, out uint PropertyRegDataType, StringBuilder PropertyBuffer, uint PropertyBufferSize, out uint RequiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInstanceIdW(IntPtr DeviceInfoSet, ref SP_DEVINFO_DATA DeviceInfoData, StringBuilder DeviceInstanceId, int DeviceInstanceIdSize, out int RequiredSize);

        [DllImport("setupapi.dll")]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("cfgmgr32.dll")]
        public static extern uint CM_Get_DevNode_Status(out uint pulStatus, out uint pulProblemNumber, uint dnDevInst, uint ulFlags);

        [StructLayout(LayoutKind.Sequential)]
        public struct BLUETOOTH_DEVICE_SEARCH_PARAMS
        {
            public uint dwSize;
            public int fReturnAuthenticated;
            public int fReturnRemembered;
            public int fReturnUnknown;
            public int fReturnConnected;
            public int fIssueInquiry;
            public byte cTimeoutMultiplier;
            public IntPtr hRadio;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct BLUETOOTH_SYSTEMTIME
        {
            public ushort wYear, wMonth, wDayOfWeek, wDay, wHour, wMinute, wSecond, wMilliseconds;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct BLUETOOTH_DEVICE_INFO
        {
            public uint dwSize;
            public ulong Address;
            public uint ulClassofDevice;
            [MarshalAs(UnmanagedType.Bool)] public bool fConnected;
            [MarshalAs(UnmanagedType.Bool)] public bool fRemembered;
            [MarshalAs(UnmanagedType.Bool)] public bool fAuthenticated;
            public BLUETOOTH_SYSTEMTIME stLastSeen;
            public BLUETOOTH_SYSTEMTIME stLastUsed;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
            public string szName;
        }

        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern IntPtr BluetoothFindFirstDevice(ref BLUETOOTH_DEVICE_SEARCH_PARAMS pbtsp, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern bool BluetoothFindNextDevice(IntPtr hFind, ref BLUETOOTH_DEVICE_INFO pbtdi);

        [DllImport("bthprops.cpl", SetLastError = true)]
        public static extern bool BluetoothFindDeviceClose(IntPtr hFind);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, int dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool WriteFile(IntPtr hFile, IntPtr lpBuffer, uint nNumberOfBytesToWrite, out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool ReadFile(IntPtr hFile, IntPtr lpBuffer, uint nNumberOfBytesToRead, out uint lpNumberOfBytesRead, IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetOverlappedResult(IntPtr hFile, IntPtr lpOverlapped, out uint lpNumberOfBytesTransferred, bool bWait);

        [DllImport("kernel32.dll")]
        public static extern IntPtr CreateEvent(IntPtr lpEventAttributes, bool bManualReset, bool bInitialState, string lpName);

        [DllImport("kernel32.dll")]
        public static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll")]
        public static extern bool CancelIo(IntPtr hFile);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr hObject);

        public static bool OverlappedHidQuery(IntPtr hFile, byte[] tx, out byte[] rx, int len, uint timeoutMs)
        {
            rx = new byte[len];
            IntPtr evW = CreateEvent(IntPtr.Zero, true, false, null);
            IntPtr evR = CreateEvent(IntPtr.Zero, true, false, null);
            int ovSize = Marshal.SizeOf(typeof(NativeOverlapped));
            IntPtr pOvW = Marshal.AllocHGlobal(ovSize);
            IntPtr pOvR = Marshal.AllocHGlobal(ovSize);
            IntPtr pTx = Marshal.AllocHGlobal(len);
            IntPtr pRx = Marshal.AllocHGlobal(len);
            try
            {
                Marshal.Copy(tx, 0, pTx, len);
                for (int i = 0; i < len; i++) Marshal.WriteByte(pRx, i, 0);

                NativeOverlapped ovW = new NativeOverlapped { EventHandle = evW };
                Marshal.StructureToPtr(ovW, pOvW, false);
                uint wBytes;
                if (!WriteFile(hFile, pTx, (uint)len, out wBytes, pOvW))
                {
                    if (WaitForSingleObject(evW, timeoutMs) != 0)
                    {
                        CancelIo(hFile);
                        uint dummyW;
                        GetOverlappedResult(hFile, pOvW, out dummyW, true);
                        return false;
                    }
                }

                Thread.Sleep(20);

                NativeOverlapped ovR = new NativeOverlapped { EventHandle = evR };
                Marshal.StructureToPtr(ovR, pOvR, false);
                uint rBytes;
                if (ReadFile(hFile, pRx, (uint)len, out rBytes, pOvR))
                {
                    Marshal.Copy(pRx, rx, 0, len);
                    return rBytes > 0;
                }
                uint waitRes = WaitForSingleObject(evR, timeoutMs);
                if (waitRes == 0)
                {
                    uint transferred;
                    GetOverlappedResult(hFile, pOvR, out transferred, false);
                    Marshal.Copy(pRx, rx, 0, len);
                    return transferred > 0;
                }
                else
                {
                    CancelIo(hFile);
                    uint dummyR;
                    GetOverlappedResult(hFile, pOvR, out dummyR, true);
                    return false;
                }
            }
            catch
            {
                return false;
            }
            finally
            {
                Marshal.FreeHGlobal(pTx);
                Marshal.FreeHGlobal(pRx);
                Marshal.FreeHGlobal(pOvW);
                Marshal.FreeHGlobal(pOvR);
                if (evW != IntPtr.Zero) CloseHandle(evW);
                if (evR != IntPtr.Zero) CloseHandle(evR);
            }
        }

        private static readonly Dictionary<string, string> usbProdNameCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static string ReadUsbProductName(string hidPath, string fallback)
        {
            string cached;
            if (usbProdNameCache.TryGetValue(hidPath, out cached)) return cached;
            try
            {
                IntPtr h = CreateFile(hidPath, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h != IntPtr.Zero && h != new IntPtr(-1))
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder(128);
                        if (HidD_GetProductString(h, sb, 256))
                        {
                            string s = sb.ToString().Trim();
                            if (!string.IsNullOrEmpty(s))
                            {
                                usbProdNameCache[hidPath] = s;
                                return s;
                            }
                        }
                    }
                    finally
                    {
                        CloseHandle(h);
                    }
                }
            }
            catch { }
            return fallback;
        }

        private static readonly Dictionary<string, string> usbMfgNameCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static string ReadUsbManufacturerName(string hidPath)
        {
            string cached;
            if (usbMfgNameCache.TryGetValue(hidPath, out cached)) return cached;
            try
            {
                IntPtr h = CreateFile(hidPath, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                if (h != IntPtr.Zero && h != new IntPtr(-1))
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder(128);
                        if (HidD_GetManufacturerString(h, sb, 256))
                        {
                            string s = sb.ToString().Trim();
                            if (!string.IsNullOrEmpty(s))
                            {
                                usbMfgNameCache[hidPath] = s;
                                return s;
                            }
                        }
                    }
                    finally { CloseHandle(h); }
                }
            }
            catch { }
            return "";
        }

        private static bool OverlappedHidReadSingle(IntPtr hFile, int rxLen, out byte[] rx, uint timeoutMs)
        {
            rx = null;
            if (hFile == IntPtr.Zero || hFile == new IntPtr(-1) || rxLen <= 0) return false;
            IntPtr evR = CreateEvent(IntPtr.Zero, true, false, null);
            int ovSize = Marshal.SizeOf(typeof(NativeOverlapped));
            IntPtr pOvR = Marshal.AllocHGlobal(ovSize);
            IntPtr pRx = Marshal.AllocHGlobal(rxLen);
            try
            {
                for (int i = 0; i < rxLen; i++) Marshal.WriteByte(pRx, i, 0);
                NativeOverlapped ovR = new NativeOverlapped { EventHandle = evR };
                Marshal.StructureToPtr(ovR, pOvR, false);
                uint rBytes = 0;
                bool got = false;
                if (ReadFile(hFile, pRx, (uint)rxLen, out rBytes, pOvR))
                {
                    got = rBytes > 0;
                }
                else
                {
                    if (WaitForSingleObject(evR, timeoutMs) == 0)
                    {
                        if (GetOverlappedResult(hFile, pOvR, out rBytes, false)) got = rBytes > 0;
                    }
                    else
                    {
                        CancelIo(hFile);
                        uint dummyR;
                        GetOverlappedResult(hFile, pOvR, out dummyR, true);
                        return false;
                    }
                }
                if (got && rBytes > 0)
                {
                    int copyLen = (int)Math.Min(rBytes, (uint)rxLen);
                    rx = new byte[copyLen];
                    Marshal.Copy(pRx, rx, 0, copyLen);
                    return true;
                }
                return false;
            }
            catch { return false; }
            finally
            {
                Marshal.FreeHGlobal(pRx);
                Marshal.FreeHGlobal(pOvR);
                if (evR != IntPtr.Zero) CloseHandle(evR);
            }
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int WgiGetPtrDel(IntPtr self, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int WgiGetAtDel(IntPtr self, uint index, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int WgiGetUIntDel(IntPtr self, out uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int WgiGetUShortDel(IntPtr self, out ushort value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int WgiGetIntDel(IntPtr self, out int value);

        private static Delegate WgiSlot(IntPtr obj, int index, Type delType)
        {
            IntPtr vtbl = Marshal.ReadIntPtr(obj);
            IntPtr fnPtr = Marshal.ReadIntPtr(vtbl, index * IntPtr.Size);
            return Marshal.GetDelegateForFunctionPointer(fnPtr, delType);
        }

        private static int? WgiReadBoxedInt(IntPtr report, int slot)
        {
            IntPtr box;
            int hr = ((WgiGetPtrDel)WgiSlot(report, slot, typeof(WgiGetPtrDel)))(report, out box);
            if (hr < 0 || box == IntPtr.Zero) return null;
            try
            {
                int val;
                if (((WgiGetIntDel)WgiSlot(box, 6, typeof(WgiGetIntDel)))(box, out val) >= 0) return val;
                return null;
            }
            finally { Marshal.Release(box); }
        }

        public static bool TryReadWgiGamepadBattery(byte xinputBatteryType, out int pct, out bool isCharging)
        {
            pct = 0;
            isCharging = false;
            int ro = -1;
            try
            {
                ro = RoInitialize(1);
                IntPtr clsStr = IntPtr.Zero;
                IntPtr statics = IntPtr.Zero;
                try
                {
                    if (WindowsCreateString("Windows.Gaming.Input.RawGameController", 38, out clsStr) < 0 || clsStr == IntPtr.Zero)
                        return false;
                    Guid rawStaticsIid = new Guid("EB8D0792-E95A-4B19-AFC7-0A59F8BF759E");
                    if (RoGetActivationFactory(clsStr, ref rawStaticsIid, out statics) < 0 || statics == IntPtr.Zero)
                        return false;
                }
                finally
                {
                    if (clsStr != IntPtr.Zero) WindowsDeleteString(clsStr);
                }

                try
                {
                    IntPtr view;
                    if (((WgiGetPtrDel)WgiSlot(statics, 10, typeof(WgiGetPtrDel)))(statics, out view) < 0 || view == IntPtr.Zero)
                        return false;
                    try
                    {
                        uint count = 0;
                        if (((WgiGetUIntDel)WgiSlot(view, 7, typeof(WgiGetUIntDel)))(view, out count) < 0 || count == 0)
                            return false;

                        Guid rawCtrlIid = new Guid("7CAD6D91-A7E1-4F71-9A78-33E9C5DFEA62");
                        Guid batInfoIid = new Guid("DCECC681-3963-4DA6-955D-553F3B6F6161");

                        for (uint idx = 0; idx < count; idx++)
                        {
                            IntPtr item;
                            if (((WgiGetAtDel)WgiSlot(view, 6, typeof(WgiGetAtDel)))(view, idx, out item) < 0 || item == IntPtr.Zero)
                                continue;
                            try
                            {
                                ushort vid = 0, pid = 0;
                                IntPtr pRaw;
                                if (Marshal.QueryInterface(item, ref rawCtrlIid, out pRaw) >= 0 && pRaw != IntPtr.Zero)
                                {
                                    try
                                    {
                                        ((WgiGetUShortDel)WgiSlot(pRaw, 9, typeof(WgiGetUShortDel)))(pRaw, out pid);
                                        ((WgiGetUShortDel)WgiSlot(pRaw, 10, typeof(WgiGetUShortDel)))(pRaw, out vid);
                                    }
                                    finally { Marshal.Release(pRaw); }
                                }

                                if ((vid == 0x413D && pid == 0x2131) || (vid == 0x1A34 && pid == 0xF517)) continue;

                                IntPtr pBatInfo;
                                if (Marshal.QueryInterface(item, ref batInfoIid, out pBatInfo) < 0 || pBatInfo == IntPtr.Zero)
                                    continue;
                                try
                                {
                                    IntPtr report;
                                    if (((WgiGetPtrDel)WgiSlot(pBatInfo, 6, typeof(WgiGetPtrDel)))(pBatInfo, out report) < 0 || report == IntPtr.Zero)
                                        continue;
                                    try
                                    {
                                        int status = 0;
                                        if (((WgiGetIntDel)WgiSlot(report, 10, typeof(WgiGetIntDel)))(report, out status) < 0)
                                            continue;
                                        if (status == 0) continue;

                                        int? full = WgiReadBoxedInt(report, 8);
                                        int? rem = WgiReadBoxedInt(report, 9);
                                        if (!full.HasValue || full.Value <= 0 || !rem.HasValue || rem.Value < 0) continue;

                                        if (full.Value == 1000)
                                        {
                                            // xusb22.sys (BatteryType=1 -> 1000/1000) and xinputhid.sys (BatteryType=0 -> 100/1000 on 3rd-party 045E:02FD BT pads)
                                            // report synthetic Full=1000 placeholders unless XInput confirms real Alkaline(2)/NiMH(3) battery packets or active GIP Charging(3).
                                            if (status != 3 && xinputBatteryType != 2 && xinputBatteryType != 3) continue;
                                        }
                                        else
                                        {
                                            if (xinputBatteryType == 1 && status != 3) continue;
                                        }

                                        if (status == 3 || status == 1 || status == 2)
                                        {
                                            pct = Math.Max(1, Math.Min(100, (int)Math.Round(100.0 * rem.Value / full.Value)));
                                            isCharging = (status == 3);
                                            return true;
                                        }
                                    }
                                    finally { Marshal.Release(report); }
                                }
                                finally { Marshal.Release(pBatInfo); }
                            }
                            finally { Marshal.Release(item); }
                        }
                    }
                    finally { Marshal.Release(view); }
                }
                finally { Marshal.Release(statics); }
            }
            catch { }
            finally
            {
                if (ro >= 0) { try { RoUninitialize(); } catch { } }
            }
            return false;
        }

        private static string DetectActiveGamepadTransport(List<HidCollectionInfo> colls)
        {
            if (colls == null) return "";
            HashSet<ushort> activePadVids = new HashSet<ushort>();

            // Pass 1: Active Bluetooth gamepad interface takes priority over an idle plugged-in 2.4GHz USB dongle
            for (int i = 0; i < colls.Count; i++)
            {
                HidCollectionInfo c = colls[i];
                if (c.UsagePage == 0x0001 && (c.Usage == 0x0005 || c.Usage == 0x0004))
                {
                    string lp = (c.Path ?? "").ToLowerInvariant();
                    if (lp.IndexOf("{00001124-", StringComparison.Ordinal) >= 0 ||
                        lp.IndexOf("{00001812-", StringComparison.Ordinal) >= 0 ||
                        lp.IndexOf("bthenum", StringComparison.Ordinal) >= 0 ||
                        lp.IndexOf("bthle", StringComparison.Ordinal) >= 0)
                    {
                        return "Bluetooth";
                    }
                    activePadVids.Add(c.Vid);
                }
            }

            // Pass 2: Active 2.4GHz USB gamepad receiver
            for (int i = 0; i < colls.Count; i++)
            {
                HidCollectionInfo c = colls[i];
                if ((c.Vid == 0x413D && c.Pid == 0x2131) ||
                    (c.Vid == 0x045E && (c.Pid == 0x0719 || c.Pid == 0x0291 || c.Pid == 0x02FE || c.Pid == 0x02E6 || c.Pid == 0x0B12)))
                {
                    return "2.4GHz";
                }
                if (activePadVids.Contains(c.Vid) &&
                    (c.Vid == 0x2345 || c.Vid == 0x2DC8 || c.Vid == 0x3537 || c.Vid == 0x2F24 || (c.Vid == 0x1A34 && c.Pid == 0xF517)))
                {
                    return "2.4GHz";
                }
                if (!activePadVids.Contains(c.Vid)) continue;
                if (c.Vid == 0x3554 || c.Vid == 0x373B || c.Vid == 0x03F0 || c.Vid == 0x0951 ||
                    c.Vid == 0x046D || c.Vid == 0x1532 || c.Vid == 0x1B1C || c.Vid == 0x1038)
                    continue;

                if ((c.UsagePage == 0x0001 && (c.Usage == 0x0005 || c.Usage == 0x0004)) || c.UsagePage >= 0xFF00)
                {
                    string prod = ReadUsbProductName(c.Path, "");
                    string combined = (ReadUsbManufacturerName(c.Path) + " " + prod).ToLowerInvariant();
                    if (combined.Contains("receiver update")) continue;
                    if (combined.Contains("zhixu") || combined.Contains("2.4g") || combined.Contains("receiver") ||
                        combined.Contains("dongle") || combined.Contains("easysmx") || combined.Contains("8bitdo") ||
                        combined.Contains("gamesir") || combined.Contains("flydigi") || combined.Contains("machenike") ||
                        combined.Contains("fantech") || combined.Contains("gulikit") || combined.Contains("thunderobot") ||
                        combined.Contains("secuzi"))
                    {
                        return "2.4GHz";
                    }
                }
            }
            return "";
        }

        private static void PollSonyGamepadsHid(
            List<HidCollectionInfo> colls,
            bool isEn,
            HashSet<uint> claimedVidPids,
            Action<ushort, ushort, Guid> claimDev,
            HashSet<string> addedNames,
            List<WirelessDeviceReading> results)
        {
            if (colls == null) return;
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x054C) continue;
                if (c.UsagePage != 0x0001 || c.Usage != 0x0005 || c.InLen < 64) continue;
                if (claimedVidPids.Contains(((uint)c.Vid << 16) | c.Pid)) continue;

                bool isDualSense = (c.Pid == 0x0CE6 || c.Pid == 0x0DF2);
                bool isDs4 = (c.Pid == 0x05C4 || c.Pid == 0x09CC || c.Pid == 0x0BA0);
                if (!isDualSense && !isDs4) continue;

                IntPtr h = CreateFile(c.Path, 0x80000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                if (h == IntPtr.Zero || h == new IntPtr(-1)) continue;
                try
                {
                    byte[] rx;
                    if (!OverlappedHidReadSingle(h, c.InLen, out rx, 70) || rx == null) continue;

                    int pct = 0;
                    bool charging = false;
                    bool isBt = false;

                    if (isDualSense)
                    {
                        int idx = -1;
                        if (rx[0] == 0x01 && rx.Length >= 55) { idx = 53; isBt = false; }
                        else if (rx[0] == 0x31 && rx.Length >= 56) { idx = 54; isBt = true; }
                        if (idx >= 0)
                        {
                            byte b = rx[idx];
                            int st = (b >> 4) & 0x0F;
                            int raw = b & 0x0F;
                            if (st == 0x00) { pct = Math.Min(100, raw * 10 + 5); charging = false; }
                            else if (st == 0x01) { pct = Math.Min(100, raw * 10 + 5); charging = true; }
                            else if (st == 0x02) { pct = 100; charging = false; }
                        }
                    }
                    else if (isDs4)
                    {
                        int idx = -1;
                        if (rx[0] == 0x01 && rx.Length >= 32)
                        {
                            if (c.Pid == 0x0BA0 && (rx[31] & 0x04) != 0) continue;
                            idx = 30;
                            isBt = false;
                        }
                        else if (rx[0] == 0x11 && rx.Length >= 33)
                        {
                            idx = 32;
                            isBt = true;
                        }
                        if (idx >= 0)
                        {
                            byte b = rx[idx];
                            bool cable = (b & 0x10) != 0;
                            int raw = b & 0x0F;
                            if (cable)
                            {
                                if (raw <= 10)
                                {
                                    pct = Math.Max(5, Math.Min(100, raw * 10));
                                    charging = true;
                                }
                                else if (raw == 11)
                                {
                                    pct = 100;
                                    charging = false;
                                }
                            }
                            else
                            {
                                pct = Math.Min(100, raw * 10 + 5);
                                charging = false;
                            }
                        }
                    }

                    if (pct > 0 && pct <= 100)
                    {
                        claimDev(c.Vid, c.Pid, c.ContainerId);
                        string fallback = isDualSense ? (c.Pid == 0x0DF2 ? "DualSense Edge" : "DualSense") : "DualShock 4";
                        string cleanName = ReadUsbProductName(c.Path, fallback);
                        if (string.IsNullOrEmpty(cleanName) || cleanName.IndexOf("Wireless Controller", StringComparison.OrdinalIgnoreCase) >= 0)
                            cleanName = fallback;
                        if (!addedNames.Contains(cleanName))
                        {
                            string typeLabel = isEn ? "Controller" : "Kumanda";
                            string proto = isBt ? "Bluetooth" : "USB";
                            results.Add(new WirelessDeviceReading
                            {
                                IdKey = string.Format("HID_{0:X4}_{1:X4}", c.Vid, c.Pid),
                                Icon = "🎮",
                                Name = cleanName,
                                Detail = charging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + " • " + proto),
                                PctText = isEn ? (pct + "%") : ("%" + pct),
                                BarPct = pct,
                                HasBatteryPct = true,
                                IsCharging = charging
                            });
                            addedNames.Add(cleanName);
                        }
                    }
                }
                finally { CloseHandle(h); }
            }
        }

        private static void PollSwitchGamepadsHid(
            List<HidCollectionInfo> colls,
            bool isEn,
            HashSet<uint> claimedVidPids,
            Action<ushort, ushort, Guid> claimDev,
            HashSet<string> addedNames,
            List<WirelessDeviceReading> results)
        {
            if (colls == null) return;
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x057E || c.Pid != 0x2009) continue;
                if (c.UsagePage != 0x0001 || (c.Usage != 0x0005 && c.Usage != 0x0004) || c.InLen < 12) continue;
                if (claimedVidPids.Contains(((uint)c.Vid << 16) | c.Pid)) continue;

                IntPtr h = CreateFile(c.Path, 0x80000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                if (h == IntPtr.Zero || h == new IntPtr(-1)) continue;
                try
                {
                    byte[] rx;
                    if (!OverlappedHidReadSingle(h, c.InLen, out rx, 70) || rx == null || rx.Length < 12) continue;
                    if (rx[0] != 0x30 && rx[0] != 0x21 && rx[0] != 0x31) continue;

                    int nib = (rx[2] >> 4) & 0x0F;
                    bool charging = (nib & 0x01) != 0;
                    int lvl = nib >> 1;
                    int pct = 0;
                    if (lvl >= 4) pct = 100;
                    else if (lvl == 3) pct = 70;
                    else if (lvl == 2) pct = 35;
                    else if (lvl == 1) pct = 10;
                    else if (lvl == 0 && charging) pct = 10;

                    if (pct > 0 && pct <= 100)
                    {
                        claimDev(c.Vid, c.Pid, c.ContainerId);
                        string cleanName = ReadUsbProductName(c.Path, "Switch Pro Controller");
                        if (string.IsNullOrEmpty(cleanName) || cleanName.Equals("Pro Controller", StringComparison.OrdinalIgnoreCase))
                            cleanName = "Switch Pro Controller";
                        if (!addedNames.Contains(cleanName))
                        {
                            string lp = (c.Path ?? "").ToLowerInvariant();
                            bool isBt = lp.IndexOf("bthenum", StringComparison.Ordinal) >= 0 || lp.IndexOf("{00001124-", StringComparison.Ordinal) >= 0;
                            string typeLabel = isEn ? "Controller" : "Kumanda";
                            results.Add(new WirelessDeviceReading
                            {
                                IdKey = "HID_057E_2009",
                                Icon = "🎮",
                                Name = cleanName,
                                Detail = charging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + " • " + (isBt ? "Bluetooth" : "USB")),
                                PctText = isEn ? (pct + "%") : ("%" + pct),
                                BarPct = pct,
                                HasBatteryPct = true,
                                IsCharging = charging
                            });
                            addedNames.Add(cleanName);
                        }
                    }
                }
                finally { CloseHandle(h); }
            }
        }

        private static bool IsGenericBluetoothNodeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return true;
            string n = name.Trim();
            return n.Equals("Bluetooth Device", StringComparison.OrdinalIgnoreCase) ||
                   n.Equals("Bluetooth Low Energy GATT compliant HID device", StringComparison.OrdinalIgnoreCase) ||
                   n.Equals("Microsoft Bluetooth Hands-Free Profile AudioGateway role", StringComparison.OrdinalIgnoreCase) ||
                   n.Equals("HID-compliant consumer control device", StringComparison.OrdinalIgnoreCase) ||
                   n.Equals("HID-compliant headset", StringComparison.OrdinalIgnoreCase) ||
                   n.Equals("Microsoft Bluetooth A2dp Source", StringComparison.OrdinalIgnoreCase) ||
                   n.IndexOf("RFCOMM Protocol TDI", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string CleanWirelessDeviceName(string rawName, string fallbackBaseName)
        {
            string cleanedRaw = StripAudioProfileSuffixes(rawName);
            string cleanedBase = StripAudioProfileSuffixes(fallbackBaseName);

            if (!string.IsNullOrEmpty(cleanedBase) && !IsGenericBluetoothNodeName(cleanedBase))
            {
                if (string.IsNullOrEmpty(cleanedRaw) || IsGenericBluetoothNodeName(cleanedRaw) ||
                    cleanedBase.Length <= cleanedRaw.Length)
                {
                    return cleanedBase;
                }
            }
            if (!string.IsNullOrEmpty(cleanedRaw)) return cleanedRaw;
            return !string.IsNullOrEmpty(cleanedBase) ? cleanedBase : (rawName ?? "").Trim();
        }

        private static string StripAudioProfileSuffixes(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            string s = Regex.Replace(name.Trim(), @"\s+", " ");
            string prev;
            do
            {
                prev = s;
                s = Regex.Replace(
                    s,
                    @"(?i)[\s\-–—_]*(?:\(\s*)?(?:hands[\s\-]*free(?:\s+ag)?(?:\s+audio)?|hfp(?:\s+ag)?|stereo(?:\s+audio)?|avrcp\s+transport|a2dp(?:\s+snk)?|audio\s+gateway|audio\s+sink|headset\s+earphone|le\s+audio)(?:\s*\))?\s*$",
                    "").Trim();
                s = s.TrimEnd('-', '–', '—', '_', ' ');
            } while (s != prev && s.Length > 0);
            return s;
        }

        public static bool IsBluetoothTransport(string enumerator, string instanceId, string hardwareIds)
        {
            string en = (enumerator ?? "").Trim();
            string id = (instanceId ?? "").Trim();
            string hw = (hardwareIds ?? "").Trim();

            if (en.StartsWith("BTH", StringComparison.OrdinalIgnoreCase)) return true;
            if (id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase)) return true;
            if (id.IndexOf("BTHENUM", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("BTHLE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("{00001812-", StringComparison.OrdinalIgnoreCase) >= 0 ||
                id.IndexOf("{0000180F-", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (hw.IndexOf("BTHENUM", StringComparison.OrdinalIgnoreCase) >= 0 ||
                hw.IndexOf("BTHLE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                hw.IndexOf("{00001812-", StringComparison.OrdinalIgnoreCase) >= 0 ||
                hw.IndexOf("{0000180F-", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return false;
        }

        private static string ExtractBtMacFromInstanceId(string instanceId)
        {
            if (string.IsNullOrEmpty(instanceId)) return "";
            Match m = Regex.Match(instanceId, @"(?i)(?:DEV_|&|_)([0-9A-F]{12})(?:_|&|\\|$)");
            return m.Success ? m.Groups[1].Value.ToUpperInvariant() : "";
        }

        private static void QueryClassicBluetoothStates(out Dictionary<string, bool> connectedByMac, out Dictionary<string, bool> connectedByName)
        {
            connectedByMac = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            connectedByName = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            try
            {
                BLUETOOTH_DEVICE_SEARCH_PARAMS sp = new BLUETOOTH_DEVICE_SEARCH_PARAMS
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_SEARCH_PARAMS)),
                    fReturnAuthenticated = 1,
                    fReturnRemembered = 1,
                    fReturnUnknown = 0,
                    fReturnConnected = 1,
                    fIssueInquiry = 0,
                    cTimeoutMultiplier = 0,
                    hRadio = IntPtr.Zero
                };
                BLUETOOTH_DEVICE_INFO info = new BLUETOOTH_DEVICE_INFO
                {
                    dwSize = (uint)Marshal.SizeOf(typeof(BLUETOOTH_DEVICE_INFO))
                };

                IntPtr hFind = BluetoothFindFirstDevice(ref sp, ref info);
                if (hFind != IntPtr.Zero)
                {
                    try
                    {
                        do
                        {
                            string mac = info.Address.ToString("X12");
                            bool prevMac;
                            if (!connectedByMac.TryGetValue(mac, out prevMac) || info.fConnected)
                                connectedByMac[mac] = info.fConnected;

                            string cleanName = StripAudioProfileSuffixes(info.szName);
                            if (!string.IsNullOrEmpty(cleanName))
                            {
                                bool prevNm;
                                if (!connectedByName.TryGetValue(cleanName, out prevNm) || info.fConnected)
                                    connectedByName[cleanName] = info.fConnected;
                            }
                        }
                        while (BluetoothFindNextDevice(hFind, ref info));
                    }
                    finally
                    {
                        BluetoothFindDeviceClose(hFind);
                    }
                }
            }
            catch { }
        }

        private class HidCollectionInfo
        {
            public string Path;
            public ushort Vid;
            public ushort Pid;
            public ushort UsagePage;
            public ushort Usage;
            public ushort InLen;
            public ushort OutLen;
            public ushort FeatLen;
            public ushort NumInputValueCaps;
            public ushort NumFeatureValueCaps;
            public Guid ContainerId;
        }

        private class PnpBatteryCandidate
        {
            public string RawName;
            public string DevClass;
            public string InstanceId;
            public string Enumerator;
            public string HardwareIds;
            public Guid ContainerId;
            public int Pct;
            public bool IsConnected;
        }

        private static bool OverlappedHidWriteOnly(IntPtr hFile, byte[] tx, int timeoutMs)
        {
            if (hFile == IntPtr.Zero || hFile == new IntPtr(-1) || tx == null || tx.Length == 0) return false;
            IntPtr evW = CreateEvent(IntPtr.Zero, true, false, null);
            int ovSize = Marshal.SizeOf(typeof(NativeOverlapped));
            IntPtr pOvW = Marshal.AllocHGlobal(ovSize);
            IntPtr pTx = Marshal.AllocHGlobal(tx.Length);
            try
            {
                Marshal.Copy(tx, 0, pTx, tx.Length);
                NativeOverlapped ovW = new NativeOverlapped { EventHandle = evW };
                Marshal.StructureToPtr(ovW, pOvW, false);
                uint wBytes;
                if (WriteFile(hFile, pTx, (uint)tx.Length, out wBytes, pOvW)) return true;
                if (WaitForSingleObject(evW, (uint)Math.Max(50, timeoutMs)) == 0)
                {
                    return GetOverlappedResult(hFile, pOvW, out wBytes, false);
                }
                CancelIo(hFile);
                uint dummyW;
                GetOverlappedResult(hFile, pOvW, out dummyW, true);
                return false;
            }
            catch { return false; }
            finally
            {
                Marshal.FreeHGlobal(pTx);
                Marshal.FreeHGlobal(pOvW);
                if (evW != IntPtr.Zero) CloseHandle(evW);
            }
        }

        private static int OverlappedHidReadOne(IntPtr hFile, int rxLen, out byte[] rxOut, int timeoutMs, bool stripLeadingZero)
        {
            rxOut = null;
            if (hFile == IntPtr.Zero || hFile == new IntPtr(-1) || rxLen <= 0) return -1;
            IntPtr evR = CreateEvent(IntPtr.Zero, true, false, null);
            int ovSize = Marshal.SizeOf(typeof(NativeOverlapped));
            IntPtr pOvR = Marshal.AllocHGlobal(ovSize);
            IntPtr pRx = Marshal.AllocHGlobal(rxLen);
            try
            {
                for (int i = 0; i < rxLen; i++) Marshal.WriteByte(pRx, i, 0);
                NativeOverlapped ovR = new NativeOverlapped { EventHandle = evR };
                Marshal.StructureToPtr(ovR, pOvR, false);
                uint rBytes = 0;
                bool got = false;
                if (ReadFile(hFile, pRx, (uint)rxLen, out rBytes, pOvR))
                {
                    got = rBytes > 0;
                }
                else
                {
                    uint waitRes = WaitForSingleObject(evR, (uint)Math.Max(1, timeoutMs));
                    if (waitRes == 0)
                    {
                        if (GetOverlappedResult(hFile, pOvR, out rBytes, false)) got = rBytes > 0;
                    }
                    else
                    {
                        CancelIo(hFile);
                        uint dummyR;
                        GetOverlappedResult(hFile, pOvR, out dummyR, true);
                        return 0;
                    }
                }
                if (got)
                {
                    int copyLen = (int)Math.Min(rBytes, (uint)rxLen);
                    if (copyLen > 0)
                    {
                        byte[] buf = new byte[copyLen];
                        Marshal.Copy(pRx, buf, 0, copyLen);
                        int offset = (stripLeadingZero && copyLen > 1 && buf[0] == 0x00) ? 1 : 0;
                        byte[] payload = new byte[copyLen - offset];
                        Array.Copy(buf, offset, payload, 0, payload.Length);
                        rxOut = payload;
                        return payload.Length;
                    }
                }
                return 0;
            }
            catch { return -1; }
            finally
            {
                Marshal.FreeHGlobal(pRx);
                Marshal.FreeHGlobal(pOvR);
                if (evR != IntPtr.Zero) CloseHandle(evR);
            }
        }

        private static int InterpolateBatteryCurve(int mv, int[] v, int[] p)
        {
            if (v == null || p == null || v.Length == 0 || v.Length != p.Length) return 0;
            if (mv >= v[0]) return p[0];
            int last = v.Length - 1;
            if (mv <= v[last]) return p[last];
            for (int i = 0; i < last; i++)
            {
                if (mv <= v[i] && mv >= v[i + 1])
                {
                    int span = v[i] - v[i + 1];
                    if (span <= 0) return p[i];
                    double ratio = (double)(mv - v[i + 1]) / span;
                    return Math.Max(0, Math.Min(100, (int)Math.Round(p[i + 1] + ratio * (p[i] - p[i + 1]))));
                }
            }
            return p[last];
        }

        private static int LogitechLiIonPercent(int mv)
        {
            int[] v = { 4186, 4067, 3989, 3922, 3859, 3811, 3778, 3751, 3717, 3671, 3646, 3579, 3500 };
            int[] p = { 100, 90, 80, 70, 60, 50, 40, 30, 20, 10, 5, 2, 0 };
            return InterpolateBatteryCurve(mv, v, p);
        }

        private static int LogitechHeadsetPercent(ushort pid, int mv)
        {
            int[] g533v = { 4200, 3850, 3790, 3750, 3680, 3330 }, g533p = { 100, 50, 30, 20, 5, 0 };
            int[] g535v = { 4175, 3817, 3766, 3730, 3664, 3310 }, g535p = { 100, 50, 30, 20, 5, 0 };
            int[] g633v = { 4100, 3950, 3850, 3750, 3650, 3500, 3300, 3150 }, g633p = { 100, 80, 60, 40, 20, 10, 5, 0 };
            int[] g733v = { 4175, 4127, 4086, 4054, 4001, 3968, 3944, 3914, 3875, 3840, 3818, 3800, 3783, 3771, 3759, 3744, 3725, 3695, 3675, 3630, 3341 };
            int[] g733p = { 100, 95, 90, 85, 80, 75, 70, 65, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 5, 0 };
            int[] gprov = { 4150, 3830, 3780, 3740, 3670, 3320 }, gprop = { 100, 50, 30, 20, 5, 0 };
            int[] proxv = { 4102, 4046, 3993, 3950, 3915, 3877, 3838, 3809, 3789, 3772, 3758, 3747, 3736, 3722, 3707, 3687, 3661, 3644, 3548, 3426, 3293 };
            int[] proxp = { 100, 95, 90, 85, 80, 75, 70, 65, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 5, 0 };
            int[] defv = { 4100, 3850, 3780, 3730, 3650, 3300 }, defp = { 100, 50, 30, 20, 5, 0 };
            switch (pid)
            {
                case 0x0A66: return InterpolateBatteryCurve(mv, g533v, g533p);
                case 0x0AC4: return InterpolateBatteryCurve(mv, g535v, g535p);
                case 0x0A5C: case 0x0A89: case 0x0A5B: case 0x0A87: case 0x0AFE: return InterpolateBatteryCurve(mv, g633v, g633p);
                case 0x0AB5: return InterpolateBatteryCurve(mv, g733v, g733p);
                case 0x0AAA: case 0x0ABA: return InterpolateBatteryCurve(mv, proxv, proxp);
                case 0x0AA7: case 0x0AFB: return InterpolateBatteryCurve(mv, gprov, gprop);
                default: return InterpolateBatteryCurve(mv, defv, defp);
            }
        }

        private static string GetHidPhysicalKey(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string p = path.ToLowerInvariant();
            int a = p.IndexOf('#');
            int b = a < 0 ? -1 : p.IndexOf('#', a + 1);
            int e = b < 0 ? -1 : p.IndexOf('#', b + 1);
            if (e < 0) return "";
            string hw = p.Substring(a + 1, b - a - 1);
            string inst = p.Substring(b + 1, e - b - 1);
            int col = hw.IndexOf("&col", StringComparison.Ordinal);
            if (col >= 0 && col + 6 <= hw.Length) hw = hw.Remove(col, 6);
            int amp = inst.LastIndexOf('&');
            if (amp >= 0) inst = inst.Substring(0, amp);
            return hw + "#" + inst;
        }

        private static int HidppRequest(IntPtr hShort, IntPtr hLong, byte idx, byte b2, byte b3, byte[] prms, out byte[] replyParams, out byte err, bool forceShort, int timeoutMs)
        {
            replyParams = null;
            err = 0;
            bool hasLong = hLong != IntPtr.Zero && hLong != new IntPtr(-1);
            bool hasShort = hShort != IntPtr.Zero && hShort != new IntPtr(-1);
            bool useLong = hasLong && !forceShort;
            if (!useLong && !hasShort) return -1;

            byte[] msg = new byte[useLong ? 20 : 7];
            msg[0] = (byte)(useLong ? 0x11 : 0x10);
            msg[1] = idx;
            msg[2] = b2;
            msg[3] = b3;
            if (prms != null)
            {
                for (int i = 0; i < prms.Length && (4 + i) < msg.Length; i++) msg[4 + i] = prms[i];
            }

            if (hasLong) HidD_FlushQueue(hLong);
            if (hasShort) HidD_FlushQueue(hShort);
            if (!OverlappedHidWriteOnly(useLong ? hLong : hShort, msg, 120)) return -1;

            Stopwatch sw = Stopwatch.StartNew();
            IntPtr[] handles = new IntPtr[] { hLong, hShort };
            int[] rxLens = new int[] { 20, 7 };
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                for (int hi = 0; hi < 2; hi++)
                {
                    IntPtr h = handles[hi];
                    if (h == IntPtr.Zero || h == new IntPtr(-1)) continue;
                    while (sw.ElapsedMilliseconds < timeoutMs)
                    {
                        int left = Math.Min(20, Math.Max(5, (int)(timeoutMs - sw.ElapsedMilliseconds)));
                        byte[] r;
                        int n = OverlappedHidReadOne(h, rxLens[hi], out r, left, false);
                        if (n < 7 || r == null) break;
                        if ((r[0] != 0x10 && r[0] != 0x11) || r[1] != idx) continue;
                        if (r[2] == b2 && r[3] == b3)
                        {
                            replyParams = new byte[r.Length - 4];
                            Array.Copy(r, 4, replyParams, 0, replyParams.Length);
                            return 1;
                        }
                        if ((r[2] == 0xFF || r[2] == 0x8F) && r[3] == b2 && r[4] == b3)
                        {
                            err = r.Length > 5 ? r[5] : (byte)0;
                            return 0;
                        }
                    }
                }
            }
            return -1;
        }

        private static bool HidppCall20(IntPtr hShort, IntPtr hLong, byte idx, byte feature, byte fn, byte[] prms, out byte[] replyParams)
        {
            byte err;
            return HidppRequest(hShort, hLong, idx, feature, (byte)((fn << 4) | 0x0D), prms, out replyParams, out err, false, 450) == 1 && replyParams != null;
        }

        private static byte HidppFeatureIndex(IntPtr hShort, IntPtr hLong, byte idx, ushort featureId)
        {
            byte[] p;
            if (HidppCall20(hShort, hLong, idx, 0x00, 0, new byte[] { (byte)(featureId >> 8), (byte)(featureId & 0xFF) }, out p) && p.Length > 0)
                return p[0];
            return 0;
        }

        private static void PollLogitechHidpp(
            List<HidCollectionInfo> colls,
            bool isEn,
            HashSet<uint> claimedVidPids,
            Action<ushort, ushort, Guid> claimDev,
            Dictionary<string, int> lastKnownPcts,
            HashSet<string> addedNames,
            List<WirelessDeviceReading> results)
        {
            Dictionary<ushort, List<HidCollectionInfo>> byPid = new Dictionary<ushort, List<HidCollectionInfo>>();
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x046D) continue;
                List<HidCollectionInfo> list;
                if (!byPid.TryGetValue(c.Pid, out list)) { list = new List<HidCollectionInfo>(); byPid[c.Pid] = list; }
                list.Add(c);
            }

            HashSet<string> seenUnitIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var kv in byPid)
            {
                ushort pid = kv.Key;
                uint vpk = ((uint)0x046D << 16) | pid;
                if (claimedVidPids.Contains(vpk)) continue;

                bool passthrough = (pid == 0xC54F); // PRO X3 SUPERSTRIKE passthrough dongle
                List<HidCollectionInfo> allShorts = new List<HidCollectionInfo>();
                List<HidCollectionInfo> allLongs = new List<HidCollectionInfo>();
                foreach (HidCollectionInfo c in kv.Value)
                {
                    if (c.OutLen == 7 && ((c.UsagePage == 0xFF00 && c.Usage == 0x0001) || (passthrough && c.UsagePage == 0xFF43 && c.Usage == 0x0301)))
                        allShorts.Add(c);
                    else if (c.OutLen == 20 && ((c.UsagePage == 0xFF00 && c.Usage == 0x0002) || (c.UsagePage == 0xFF43 && (c.Usage == 0x0202 || (passthrough && c.Usage == 0x0302)))))
                        allLongs.Add(c);
                }
                if (allShorts.Count == 0 && allLongs.Count == 0) continue;

                List<string> groups = new List<string>();
                foreach (HidCollectionInfo c in allLongs) { string k = GetHidPhysicalKey(c.Path); if (!groups.Contains(k)) groups.Add(k); }
                foreach (HidCollectionInfo c in allShorts) { string k = GetHidPhysicalKey(c.Path); if (!groups.Contains(k)) groups.Add(k); }

                bool anyFoundForPid = false;
                for (int gi = 0; gi < groups.Count; gi++)
                {
                    string gk = groups[gi];
                    HidCollectionInfo shortC = null, longC = null;
                    foreach (HidCollectionInfo c in allShorts) if (GetHidPhysicalKey(c.Path) == gk) { shortC = c; break; }
                    foreach (HidCollectionInfo c in allLongs) if (GetHidPhysicalKey(c.Path) == gk) { longC = c; break; }

                    IntPtr hShort = (shortC != null) ? CreateFile(shortC.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero) : IntPtr.Zero;
                    IntPtr hLong = (longC != null) ? CreateFile(longC.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero) : IntPtr.Zero;
                    if (hShort == new IntPtr(-1)) hShort = IntPtr.Zero;
                    if (hLong == new IntPtr(-1)) hLong = IntPtr.Zero;
                    if (hShort == IntPtr.Zero && hLong == IntPtr.Zero) continue;

                    try
                    {
                        HidCollectionInfo refC = longC ?? shortC;
                        string product = ReadUsbProductName(refC.Path, "");
                        bool isReceiver = product.IndexOf("Receiver", StringComparison.OrdinalIgnoreCase) >= 0;
                        string lowPath = (refC.Path ?? "").ToLowerInvariant();
                        bool isBt = lowPath.IndexOf("{00001812-", StringComparison.Ordinal) >= 0 || lowPath.IndexOf("{00001124-", StringComparison.Ordinal) >= 0;

                        byte[] indices;
                        byte[] pingP;
                        byte pingErr;
                        if (passthrough)
                            indices = new byte[] { 1 };
                        else if (isBt || (!isReceiver && HidppRequest(hShort, hLong, 0xFF, 0x00, 0x1D, new byte[] { 0, 0, 0x5A }, out pingP, out pingErr, false, 350) == 1 && pingP != null && pingP.Length >= 3 && pingP[0] >= 2))
                            indices = new byte[] { 0xFF };
                        else
                            indices = new byte[] { 1, 2, 3, 4, 5, 6 };

                        for (int ii = 0; ii < indices.Length; ii++)
                        {
                            byte idx = indices[ii];
                            string cacheKey = string.Format("LOGI_{0:X4}_{1}_{2}", pid, gi, idx);
                            int pingTimeout = (idx == 0xFF) ? 350 : 600;
                            byte[] p;
                            byte err;
                            int r = HidppRequest(hShort, hLong, idx, 0x00, 0x1D, new byte[] { 0, 0, 0x5A }, out p, out err, false, pingTimeout);

                            int pct = -1;
                            bool charging = false;
                            int mv = 0;
                            string devName = (idx == 0xFF && !string.IsNullOrEmpty(product)) ? product : "Logitech Wireless";
                            string kindHint = passthrough ? "Mouse" : "";
                            string unitId = "";
                            bool found = false;

                            if (r == 1 && p != null && p.Length >= 3 && p[0] >= 2)
                            {
                                // Name & Type (0x0005)
                                byte fName = HidppFeatureIndex(hShort, hLong, idx, 0x0005);
                                if (fName != 0)
                                {
                                    byte[] np;
                                    if (HidppCall20(hShort, hLong, idx, fName, 0, null, out np) && np.Length > 0)
                                    {
                                        int nameLen = Math.Min(64, (int)np[0]);
                                        StringBuilder nsb = new StringBuilder(nameLen);
                                        while (nsb.Length < nameLen)
                                        {
                                            byte[] chunk;
                                            if (!HidppCall20(hShort, hLong, idx, fName, 1, new byte[] { (byte)nsb.Length }, out chunk) || chunk.Length == 0) break;
                                            int before = nsb.Length;
                                            for (int ci = 0; ci < chunk.Length && nsb.Length < nameLen; ci++)
                                            {
                                                if (chunk[ci] == 0) break;
                                                nsb.Append((char)chunk[ci]);
                                            }
                                            if (nsb.Length == before) break;
                                        }
                                        string nStr = nsb.ToString().Trim();
                                        if (!string.IsNullOrEmpty(nStr))
                                        {
                                            devName = (nStr.StartsWith("Logitech", StringComparison.OrdinalIgnoreCase) ||
                                                       nStr.StartsWith("G ", StringComparison.OrdinalIgnoreCase) ||
                                                       nStr.StartsWith("MX", StringComparison.OrdinalIgnoreCase) ||
                                                       nStr.StartsWith("PRO", StringComparison.OrdinalIgnoreCase))
                                                ? nStr : ("Logitech " + nStr);
                                        }
                                    }
                                    if (HidppCall20(hShort, hLong, idx, fName, 2, null, out np) && np.Length > 0)
                                    {
                                        byte t = np[0];
                                        if (t == 0x00 || t == 0x02) kindHint = "Keyboard";
                                        else if (t == 0x03 || t == 0x04 || t == 0x05) kindHint = "Mouse";
                                        else if (t == 0x08) kindHint = "Headset";
                                        else if (t == 0x0B || t == 0x0C) kindHint = "Gamepad";
                                    }
                                }

                                // Battery: 0x1004 (Unified), 0x1000 (Status), 0x1001 (Voltage), 0x1F20 (Headset ADC)
                                byte[] bp;
                                byte fBat;
                                if ((fBat = HidppFeatureIndex(hShort, hLong, idx, 0x1004)) != 0 && HidppCall20(hShort, hLong, idx, fBat, 1, null, out bp) && bp.Length >= 3)
                                {
                                    int soc = bp[0], lvl = bp[1], st = bp[2];
                                    if (soc > 0 && soc <= 100) pct = soc;
                                    else if (lvl != 0) pct = (lvl & 8) != 0 ? 100 : ((lvl & 4) != 0 ? 60 : ((lvl & 2) != 0 ? 20 : 5));
                                    charging = (st == 1 || st == 2 || st == 3);
                                    found = (pct > 0);
                                }
                                else if ((fBat = HidppFeatureIndex(hShort, hLong, idx, 0x1000)) != 0 && HidppCall20(hShort, hLong, idx, fBat, 0, null, out bp) && bp.Length >= 3)
                                {
                                    int st = bp[2];
                                    charging = (st >= 1 && st <= 4);
                                    pct = bp[0] <= 100 ? (int)bp[0] : -1;
                                    if (pct == 0 && st == 3) pct = 100;
                                    found = (pct > 0);
                                }
                                else if ((fBat = HidppFeatureIndex(hShort, hLong, idx, 0x1001)) != 0 && HidppCall20(hShort, hLong, idx, fBat, 0, null, out bp) && bp.Length >= 3)
                                {
                                    mv = (bp[0] << 8) | bp[1];
                                    charging = (bp[2] & 0x80) != 0;
                                    if (mv > 0) { pct = LogitechLiIonPercent(mv); found = true; }
                                }
                                else if ((fBat = HidppFeatureIndex(hShort, hLong, idx, 0x1F20)) != 0 && HidppCall20(hShort, hLong, idx, fBat, 0, null, out bp) && bp.Length >= 3)
                                {
                                    mv = (bp[0] << 8) | bp[1];
                                    charging = (bp[2] == 0x03);
                                    if (mv > 0) { pct = LogitechHeadsetPercent(pid, mv); found = true; }
                                    if (string.IsNullOrEmpty(kindHint)) kindHint = "Headset";
                                }

                                if (found)
                                {
                                    byte fInfo = HidppFeatureIndex(hShort, hLong, idx, 0x0003);
                                    byte[] ip;
                                    if (fInfo != 0 && HidppCall20(hShort, hLong, idx, fInfo, 0, null, out ip) && ip.Length >= 5 && (ip[1] != 0 || ip[2] != 0 || ip[3] != 0 || ip[4] != 0))
                                        unitId = string.Format("{0:X2}{1:X2}{2:X2}{3:X2}", ip[1], ip[2], ip[3], ip[4]);
                                    if (string.IsNullOrEmpty(kindHint) && longC != null && longC.UsagePage == 0xFF43)
                                        kindHint = "Headset";
                                }
                            }
                            else if (r == 0 && err == 0x01)
                            {
                                // HID++ 1.0 fallback (registers 0x0D and 0x07)
                                byte[] bp;
                                byte bErr;
                                if (HidppRequest(hShort, hLong, idx, 0x81, 0x0D, null, out bp, out bErr, true, 350) == 1 && bp != null && bp.Length >= 3 && bp[0] > 0 && bp[0] <= 100)
                                {
                                    pct = bp[0];
                                    charging = (bp[2] >= 0x21 && bp[2] <= 0x26);
                                    found = true;
                                }
                                else if (HidppRequest(hShort, hLong, idx, 0x81, 0x07, null, out bp, out bErr, true, 350) == 1 && bp != null && bp.Length >= 2 && bp[0] > 0)
                                {
                                    int[] lvlPct = { 0, 5, 10, 20, 35, 50, 75, 100 };
                                    pct = lvlPct[bp[0] > 7 ? 7 : bp[0]];
                                    charging = (bp[1] >= 0x21 && bp[1] <= 0x26);
                                    found = true;
                                }
                            }

                            if (found && pct > 0 && pct <= 100)
                            {
                                anyFoundForPid = true;
                                if (!string.IsNullOrEmpty(unitId) && !seenUnitIds.Add(unitId)) continue;
                                if (addedNames.Contains(devName)) continue;
                                lastKnownPcts[cacheKey] = pct;

                                string icon, typeLabel;
                                ClassifyDeviceTypeAndIcon(devName, kindHint, isEn, out icon, out typeLabel);
                                string linkText = isBt ? "Bluetooth" : (idx == 0xFF ? "USB" : "2.4GHz");
                                string detail = charging
                                    ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda"))
                                    : (mv > 3000 && mv < 4500 ? string.Format("{0} • {1:0.00}V", typeLabel, mv / 1000.0) : (typeLabel + " • " + linkText));
                                results.Add(new WirelessDeviceReading
                                {
                                    IdKey = !string.IsNullOrEmpty(unitId) ? ("LOGI_UNIT_" + unitId) : cacheKey,
                                    Icon = icon,
                                    Name = devName,
                                    Detail = detail,
                                    PctText = isEn ? (pct + "%") : ("%" + pct),
                                    BarPct = pct,
                                    IsCharging = charging
                                });
                                addedNames.Add(devName);
                            }
                        }
                    }
                    finally
                    {
                        if (hShort != IntPtr.Zero) CloseHandle(hShort);
                        if (hLong != IntPtr.Zero) CloseHandle(hLong);
                    }
                }

                if (anyFoundForPid)
                {
                    foreach (HidCollectionInfo c in kv.Value) claimDev(c.Vid, c.Pid, c.ContainerId);
                }
            }
        }

        private static byte RazerKeyboardTid(ushort pid)
        {
            switch (pid)
            {
                case 0x025C: case 0x0271: case 0x0290: case 0x0296:
                case 0x02BA: case 0x02C9: case 0x02D2: case 0x02D5: return 0x9F;
                case 0x0258: case 0x0292: case 0x0298: case 0x02B9:
                case 0x02CD: case 0x02D4: case 0x02D7: return 0x1F;
                case 0x025A: return 0x3F;
                default: return 0;
            }
        }

        // Returns: 1 = Ok, 2 = Offline, 0 = Unsupported/NoReply
        private static int RazerFeatureCommand(IntPtr hDev, byte tid, byte cls, byte id, byte size, out byte[] args, byte firstArg, bool fastSlotQuery)
        {
            args = null;
            byte[] rep = new byte[91];
            rep[0] = 0x00;
            rep[1 + 1] = tid;
            rep[1 + 5] = size;
            rep[1 + 6] = cls;
            rep[1 + 7] = id;
            rep[1 + 8] = firstArg;
            byte crc = 0;
            for (int i = 2; i < 88; i++) crc ^= rep[1 + i];
            rep[1 + 88] = crc;

            byte[] resp = new byte[91];
            bool send = true;
            int res = 0;
            int maxAttempts = fastSlotQuery ? 4 : 6;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                if (send && !HidD_SetFeature(hDev, rep, (uint)rep.Length)) return 0;
                System.Threading.Thread.Sleep(fastSlotQuery ? 6 : (attempt == 0 ? 15 : 30));
                send = true;
                Array.Clear(resp, 0, resp.Length);
                resp[0] = 0x00;
                if (!HidD_GetFeature(hDev, resp, (uint)resp.Length)) continue;

                byte replyCrc = 0;
                for (int i = 2; i < 88; i++) replyCrc ^= resp[1 + i];
                if (resp[1 + 1] != tid || resp[1 + 2] != 0 || resp[1 + 3] != 0 || resp[1 + 4] != 0 ||
                    resp[1 + 5] != size || resp[1 + 6] != cls || resp[1 + 7] != id || resp[1 + 88] != replyCrc)
                    continue;

                byte st = resp[1 + 0];
                if (st == 0x01) { send = false; continue; } // busy
                if (st == 0x02)
                {
                    args = new byte[80];
                    Array.Copy(resp, 1 + 8, args, 0, 80);
                    return 1;
                }
                if (st == 0x04) { res = 2; continue; } // offline/timeout
                if (st == 0x03 || st == 0x05) return 0; // failed / unsupported
            }
            return res;
        }

        private static string CleanRazerName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Razer Device";
            string n = Regex.Replace(raw.Trim(), "(?i)\\s*(hyperspeed\\s*dongle|wireless\\s*receiver|dongle|receiver|\\(wired\\)|\\(wireless\\))$", "").Trim();
            return string.IsNullOrEmpty(n) ? "Razer Device" : n;
        }

        private static void PollRazerHid(
            List<HidCollectionInfo> colls,
            bool isEn,
            HashSet<uint> claimedVidPids,
            Action<ushort, ushort, Guid> claimDev,
            Dictionary<string, int> lastKnownPcts,
            HashSet<string> addedNames,
            List<WirelessDeviceReading> results)
        {
            Dictionary<ushort, List<HidCollectionInfo>> byPid = new Dictionary<ushort, List<HidCollectionInfo>>();
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x1532) continue;
                List<HidCollectionInfo> list;
                if (!byPid.TryGetValue(c.Pid, out list)) { list = new List<HidCollectionInfo>(); byPid[c.Pid] = list; }
                list.Add(c);
            }

            foreach (var kv in byPid)
            {
                ushort pid = kv.Key;
                uint vpk = ((uint)0x1532 << 16) | pid;
                if (claimedVidPids.Contains(vpk)) continue;

                // 1F-A: Razer BlackShark V2 HyperSpeed (1532:0565, MediaTek 64-byte Report 0x02)
                if (pid == 0x0565)
                {
                    HidCollectionInfo targetC = null;
                    foreach (HidCollectionInfo c in kv.Value)
                        if (c.UsagePage == 0xFF14 && c.Usage == 0x01 && c.OutLen >= 64 && c.InLen >= 64) { targetC = c; break; }
                    if (targetC == null)
                        foreach (HidCollectionInfo c in kv.Value)
                            if (c.UsagePage == 0xFF00 && c.Usage == 0x01 && c.OutLen >= 64 && c.InLen >= 64) { targetC = c; break; }

                    if (targetC != null)
                    {
                        IntPtr hBs = CreateFile(targetC.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                        if (hBs != IntPtr.Zero && hBs != new IntPtr(-1))
                        {
                            try
                            {
                                Func<byte, byte, int> queryBs = (cmd, seq) =>
                                {
                                    byte[] tx = new byte[64];
                                    tx[0] = 0x02; tx[2] = seq; tx[6] = 0x04; tx[9] = 0x80; tx[10] = cmd;
                                    byte xor = 0;
                                    for (int i = 0; i < 62; i++) xor ^= tx[i];
                                    tx[62] = xor;
                                    HidD_FlushQueue(hBs);
                                    byte[] rx;
                                    if (OverlappedHidReadWithRetry(hBs, tx, targetC.InLen, out rx, r =>
                                    {
                                        if (r.Length < 64 || r[0] != 0x02 || r[2] != seq || r[10] != cmd || r[12] < 1) return false;
                                        byte csum = 0;
                                        for (int i = 1; i < 62; i++) csum ^= r[i];
                                        return csum == r[62];
                                    }, 500))
                                    {
                                        return rx[13];
                                    }
                                    return -1;
                                };
                                int pct = queryBs(0x21, 0x61);
                                if (pct > 0 && pct <= 100)
                                {
                                    int chg = queryBs(0x2A, 0x62);
                                    bool charging = chg > 0;
                                    string name = "Razer BlackShark V2 HyperSpeed";
                                    if (!addedNames.Contains(name))
                                    {
                                        results.Add(new WirelessDeviceReading
                                        {
                                            IdKey = "RAZER_BS_0565",
                                            Icon = "🎧",
                                            Name = name,
                                            Detail = charging ? (isEn ? "Headset • ⚡ Charging" : "Kulaklık • ⚡ Şarjda") : (isEn ? "Headset • 2.4GHz" : "Kulaklık • 2.4GHz"),
                                            PctText = isEn ? (pct + "%") : ("%" + pct),
                                            BarPct = pct,
                                            IsCharging = charging
                                        });
                                        addedNames.Add(name);
                                    }
                                    foreach (HidCollectionInfo c in kv.Value) claimDev(c.Vid, c.Pid, c.ContainerId);
                                    continue;
                                }
                            }
                            finally { CloseHandle(hBs); }
                        }
                    }
                }

                // 1F-B: Standard Razer 90-byte Feature Report protocol (mice, keyboards, HyperSpeed dongles)
                foreach (HidCollectionInfo c in kv.Value)
                {
                    if (c.FeatLen != 91) continue;
                    // Open with access=0 (feature-only) so we never interfere with mouse/keyboard input or Synapse
                    IntPtr hRz = CreateFile(c.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (hRz == IntPtr.Zero || hRz == new IntPtr(-1)) continue;
                    try
                    {
                        // Check HyperSpeed Multi-Device dongle slots first (cls 0x00, id 0xBF)
                        byte[] slotArgs;
                        if (RazerFeatureCommand(hRz, 0x1F, 0x00, 0xBF, 0x31, out slotArgs, 0x10, true) == 1 &&
                            slotArgs != null && slotArgs[0] == 2 && slotArgs[1] <= 1 && slotArgs[4] <= 1)
                        {
                            ushort s0Pid = (ushort)((slotArgs[2] << 8) | slotArgs[3]);
                            ushort s1Pid = (ushort)((slotArgs[5] << 8) | slotArgs[6]);
                            if (s0Pid != 0 && s0Pid != 0xFFFF && s1Pid != 0 && s1Pid != 0xFFFF && s0Pid != s1Pid)
                            {
                                ushort[] sPids = { s0Pid, s1Pid };
                                byte[] sTids = { 0x1F, 0x9F };
                                bool[] sAct = { slotArgs[1] == 1, slotArgs[4] == 1 };
                                string[] sKinds = { "Mouse", "Keyboard" };
                                for (int si = 0; si < 2; si++)
                                {
                                    if (!sAct[si]) continue;
                                    byte[] batArgs;
                                    if (RazerFeatureCommand(hRz, sTids[si], 0x07, 0x80, 0x02, out batArgs, 0, false) == 1 && batArgs != null)
                                    {
                                        int pct = Math.Max(0, Math.Min(100, (batArgs[1] * 100 + 127) / 255));
                                        if (pct <= 0) continue;
                                        byte[] chArgs;
                                        bool charging = RazerFeatureCommand(hRz, sTids[si], 0x07, 0x84, 0x02, out chArgs, 0, false) == 1 && chArgs != null && chArgs[1] == 1;
                                        string sName = (sKinds[si] == "Mouse" ? "Razer Mouse (" : "Razer Keyboard (") + sPids[si].ToString("X4") + ")";
                                        if (sPids[si] == 0x00A8) sName = "Razer Naga V2 Pro";
                                        else if (sPids[si] == 0x00DF) sName = "Razer Viper V3 Pro SE";
                                        else if (sPids[si] == 0x0296) sName = "Razer DeathStalker V2 Pro TKL";
                                        else if (sPids[si] == 0x02D5) sName = "Razer BlackWidow V4 TKL HyperSpeed";
                                        if (addedNames.Contains(sName)) continue;
                                        string slotIcon, slotTypeLabel;
                                        ClassifyDeviceTypeAndIcon(sName, sKinds[si], isEn, out slotIcon, out slotTypeLabel);
                                        results.Add(new WirelessDeviceReading
                                        {
                                            IdKey = "RAZER_" + sPids[si].ToString("X4"),
                                            Icon = slotIcon,
                                            Name = sName,
                                            Detail = charging ? (slotTypeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (slotTypeLabel + " • 2.4GHz"),
                                            PctText = isEn ? (pct + "%") : ("%" + pct),
                                            BarPct = pct,
                                            IsCharging = charging
                                        });
                                        addedNames.Add(sName);
                                    }
                                }
                                foreach (HidCollectionInfo cc in kv.Value) claimDev(cc.Vid, cc.Pid, cc.ContainerId);
                                break;
                            }
                        }

                        // Single-device battery probe across documented Razer transaction IDs
                        byte kbdTid = RazerKeyboardTid(pid);
                        byte[] tids = kbdTid != 0 ? new byte[] { kbdTid } : new byte[] { 0x1F, 0x3F, 0xFF, 0x08, 0x9F };
                        byte matchedTid = 0;
                        byte[] bArgs = null;
                        int rRes = 0;
                        bool sawOffline = false;
                        for (int ti = 0; ti < tids.Length; ti++)
                        {
                            byte[] tmpArgs;
                            int rr = RazerFeatureCommand(hRz, tids[ti], 0x07, 0x80, 0x02, out tmpArgs, 0, false);
                            if (rr == 1) { rRes = 1; matchedTid = tids[ti]; bArgs = tmpArgs; break; }
                            if (rr == 2) sawOffline = true;
                        }
                        if (rRes != 1 && !sawOffline) continue;

                        string cleanName = CleanRazerName(ReadUsbProductName(c.Path, "Razer Wireless"));
                        string idKey = (pid == 0x00A5 || pid == 0x00A6) ? "RAZER_00A6" : ("RAZER_" + pid.ToString("X4"));
                        string kindHint = (kbdTid != 0 || (pid >= 0x0200 && pid <= 0x02FF)) ? "Keyboard" : "Mouse";
                        string icon, typeLabel;
                        ClassifyDeviceTypeAndIcon(cleanName, kindHint, isEn, out icon, out typeLabel);

                        if (rRes == 1 && bArgs != null)
                        {
                            int pct = Math.Max(0, Math.Min(100, (bArgs[1] * 100 + 127) / 255));
                            if (pct > 0 && !addedNames.Contains(cleanName))
                            {
                                byte[] chArgs;
                                bool charging = RazerFeatureCommand(hRz, matchedTid, 0x07, 0x84, 0x02, out chArgs, 0, false) == 1 && chArgs != null && chArgs[1] == 1;
                                lastKnownPcts[idKey] = pct;
                                results.Add(new WirelessDeviceReading
                                {
                                    IdKey = idKey,
                                    Icon = icon,
                                    Name = cleanName,
                                    Detail = charging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + " • " + (pid == 0x00A5 ? "USB" : "2.4GHz")),
                                    PctText = isEn ? (pct + "%") : ("%" + pct),
                                    BarPct = pct,
                                    IsCharging = charging
                                });
                                addedNames.Add(cleanName);
                            }
                            foreach (HidCollectionInfo cc in kv.Value) claimDev(cc.Vid, cc.Pid, cc.ContainerId);
                            break;
                        }
                        else if (sawOffline && lastKnownPcts.ContainsKey(idKey) && lastKnownPcts[idKey] > 0 && !addedNames.Contains(cleanName))
                        {
                            int lastPct = lastKnownPcts[idKey];
                            results.Add(new WirelessDeviceReading
                            {
                                IdKey = idKey,
                                Icon = icon,
                                Name = cleanName,
                                Detail = typeLabel + " • " + (isEn ? "Sleep" : "Uyku"),
                                PctText = isEn ? (lastPct + "%") : ("%" + lastPct),
                                BarPct = lastPct,
                                IsCharging = false,
                                IsAsleep = true
                            });
                            addedNames.Add(cleanName);
                            foreach (HidCollectionInfo cc in kv.Value) claimDev(cc.Vid, cc.Pid, cc.ContainerId);
                            break;
                        }
                    }
                    finally { CloseHandle(hRz); }
                }
            }
        }

        private static bool BragiGetProperty(IntPtr hDev, bool numbered, int outLen, int inLen, ref int mode, byte target, byte prop, out uint value)
        {
            value = 0;
            // mode: 0 = unknown, 1 = prefixed, 2 = plain
            int[] tryModes = mode == 1 ? new int[] { 1 } : (mode == 2 ? new int[] { 2 } : new int[] { 1, 2 });
            byte source = (byte)(target & 0x07);
            for (int mi = 0; mi < tryModes.Length; mi++)
            {
                bool plain = (tryModes[mi] == 2);
                byte[] tx = new byte[Math.Max(64, outLen)];
                if (plain)
                {
                    tx[0] = 0x00; tx[1] = target; tx[2] = 0x02; tx[3] = prop;
                }
                else if (numbered)
                {
                    tx[0] = 0x02; tx[1] = target; tx[2] = 0x02; tx[3] = prop;
                }
                else
                {
                    tx[0] = 0x00; tx[1] = 0x02; tx[2] = target; tx[3] = 0x02; tx[4] = prop;
                }
                int o = plain ? 0 : 1;
                HidD_FlushQueue(hDev);
                byte[] rx;
                if (OverlappedHidReadWithRetry(hDev, tx, inLen, out rx, r => r.Length >= o + 7 && r[o] == source && r[o + 1] == 0x02, 280))
                {
                    if (rx[o + 2] == 0x00)
                    {
                        value = (uint)(rx[o + 3] | (rx[o + 4] << 8) | (rx[o + 5] << 16) | (rx[o + 6] << 24));
                        mode = tryModes[mi];
                        return true;
                    }
                    // Device explicitly answered with non-zero status (e.g. property unsupported) -> framing is valid
                    mode = tryModes[mi];
                    return false;
                }
            }
            return false;
        }

        private static void PollCorsairHid(
            List<HidCollectionInfo> colls,
            bool isEn,
            HashSet<uint> claimedVidPids,
            Action<ushort, ushort, Guid> claimDev,
            HashSet<string> addedNames,
            List<WirelessDeviceReading> results)
        {
            HashSet<ushort> voidPids = new HashSet<ushort>
            {
                0x1B1C, 0x1B27, 0x0A14, 0x0A16, 0x0A17, 0x0A1D, 0x0A1A, 0x1B2A, 0x1B23,
                0x1B29, 0x0A55, 0x0A51, 0x0A52, 0x0A38, 0x0A4F, 0x0A2B, 0x0A75, 0x0A56
            };
            HashSet<ushort> bragiPids = new HashSet<ushort>
            {
                0x2A08, 0x2A02, 0x0A97, 0x0A64, 0x0A62, 0x0A3E, 0x0A3D, 0x2B00
            };

            Dictionary<ushort, List<HidCollectionInfo>> byPid = new Dictionary<ushort, List<HidCollectionInfo>>();
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x1B1C) continue;
                List<HidCollectionInfo> list;
                if (!byPid.TryGetValue(c.Pid, out list)) { list = new List<HidCollectionInfo>(); byPid[c.Pid] = list; }
                list.Add(c);
            }

            foreach (var kv in byPid)
            {
                ushort pid = kv.Key;
                uint vpk = ((uint)0x1B1C << 16) | pid;
                if (claimedVidPids.Contains(vpk)) continue;

                // 1G-A: Corsair Void / Void Pro / Void Elite / HS70 / HS80 legacy headsets (0xC9 0x64)
                if (voidPids.Contains(pid))
                {
                    foreach (HidCollectionInfo c in kv.Value)
                    {
                        if ((c.UsagePage != 0xFFC5 && c.UsagePage != 0xFF00) || c.OutLen <= 0 || c.InLen < 5) continue;
                        IntPtr hVoid = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                        if (hVoid == IntPtr.Zero || hVoid == new IntPtr(-1)) continue;
                        try
                        {
                            byte[] tx = new byte[Math.Max(2, (int)c.OutLen)];
                            tx[0] = 0xC9; tx[1] = 0x64;
                            HidD_FlushQueue(hVoid);
                            byte[] rx;
                            if (OverlappedHidReadWithRetry(hVoid, tx, c.InLen, out rx, r => r.Length >= 5, 600))
                            {
                                byte st = rx[4];
                                bool connected = st != 0;
                                bool charging = (st == 4 || st == 5);
                                int pct = (st == 1 || st == 2 || charging) ? Math.Max(0, Math.Min(100, rx[2] & 0x7F)) : 0;
                                foreach (HidCollectionInfo cc in kv.Value) claimDev(cc.Vid, cc.Pid, cc.ContainerId);
                                if (connected && pct > 0)
                                {
                                    string name = ReadUsbProductName(c.Path, "Corsair Wireless Headset");
                                    if (!addedNames.Contains(name))
                                    {
                                        results.Add(new WirelessDeviceReading
                                        {
                                            IdKey = "CORSAIR_" + pid.ToString("X4"),
                                            Icon = "🎧",
                                            Name = name,
                                            Detail = charging ? (isEn ? "Headset • ⚡ Charging" : "Kulaklık • ⚡ Şarjda") : (isEn ? "Headset • 2.4GHz" : "Kulaklık • 2.4GHz"),
                                            PctText = isEn ? (pct + "%") : ("%" + pct),
                                            BarPct = pct,
                                            IsCharging = charging
                                        });
                                        addedNames.Add(name);
                                    }
                                }
                                break;
                            }
                        }
                        finally { CloseHandle(hVoid); }
                    }
                    continue;
                }

                // 1G-B: Corsair CompX mice (Sabre V2 Pro Ultralight 2B2A / MG 2B34)
                if (pid == 0x2B2A || pid == 0x2B34)
                {
                    foreach (HidCollectionInfo c in kv.Value)
                    {
                        if (c.UsagePage != 0xFF02 || c.Usage != 0x0002 || c.OutLen < 17 || c.InLen < 17) continue;
                        IntPtr hCx = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                        if (hCx == IntPtr.Zero || hCx == new IntPtr(-1)) continue;
                        try
                        {
                            byte[] tx = new byte[17];
                            tx[0] = 0x08; tx[1] = 0x04; tx[16] = 0x49;
                            byte[] rx;
                            if (OverlappedHidQuery(hCx, tx, out rx, 17, 150) && rx[0] == 0x08 && rx[1] == 0x04)
                            {
                                int pct = rx[6];
                                bool charging = rx[7] != 0;
                                int mv = (rx[8] << 8) | rx[9];
                                foreach (HidCollectionInfo cc in kv.Value) claimDev(cc.Vid, cc.Pid, cc.ContainerId);
                                if (pct > 0 && pct <= 100)
                                {
                                    string name = pid == 0x2B2A ? "Corsair Sabre V2 Pro Ultralight" : "Corsair Sabre V2 Pro MG";
                                    if (!addedNames.Contains(name))
                                    {
                                        results.Add(new WirelessDeviceReading
                                        {
                                            IdKey = "CORSAIR_" + pid.ToString("X4"),
                                            Icon = "🖱",
                                            Name = name,
                                            Detail = charging ? (isEn ? "Mouse • ⚡ Charging" : "Fare • ⚡ Şarjda")
                                                : (mv > 3000 && mv < 4500 ? string.Format("{0} • {1:0.00}V", isEn ? "Mouse" : "Fare", mv / 1000.0) : (isEn ? "Mouse • 2.4GHz" : "Fare • 2.4GHz")),
                                            PctText = isEn ? (pct + "%") : ("%" + pct),
                                            BarPct = pct,
                                            IsCharging = charging
                                        });
                                        addedNames.Add(name);
                                    }
                                }
                                break;
                            }
                        }
                        finally { CloseHandle(hCx); }
                    }
                    continue;
                }

                // 1G-C: Corsair Bragi / Slipstream protocol (Virtuoso, HS80 MAX, Void V2, Slipstream mice/keyboards)
                bool knownBragi = bragiPids.Contains(pid);
                foreach (HidCollectionInfo c in kv.Value)
                {
                    bool sizes = (c.OutLen == 64 || c.OutLen == 65) && (c.InLen == 64 || c.InLen == 65);
                    if (!sizes) continue;
                    if (!(c.UsagePage == 0xFF42 || (knownBragi && c.UsagePage >= 0xFF00))) continue;

                    IntPtr hBr = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                    if (hBr == IntPtr.Zero || hBr == new IntPtr(-1)) continue;
                    try
                    {
                        bool numbered = (c.OutLen == 64);
                        int brMode = 0;
                        bool any = false;
                        string product = ReadUsbProductName(c.Path, "Corsair Wireless");
                        byte[] targets = new byte[] { 0x09, 0x0A, 0x0B, 0x08 };
                        for (int ti = 0; ti < targets.Length; ti++)
                        {
                            byte target = targets[ti];
                            if (target == 0x08 && any) break;
                            uint level;
                            bool ok = BragiGetProperty(hBr, numbered, c.OutLen, c.InLen, ref brMode, target, 0x0F, out level);
                            for (int retry = 0; ok && (level == 0 || level > 1000) && retry < 2; retry++)
                                ok = BragiGetProperty(hBr, numbered, c.OutLen, c.InLen, ref brMode, target, 0x0F, out level);
                            if (!ok || level == 0 || level > 1000) continue;

                            int pct = Math.Max(0, Math.Min(100, (int)((level + 5) / 10)));
                            if (pct <= 0) continue;
                            uint chVal;
                            bool charging = BragiGetProperty(hBr, numbered, c.OutLen, c.InLen, ref brMode, target, 0x10, out chVal) && (chVal == 1 || chVal == 3);

                            string devName = Regex.Replace(product, "(?i)\\s*(slipstream|wireless)?\\s*(gaming)?\\s*(receiver|dongle)$", "").Trim();
                            if (string.IsNullOrEmpty(devName)) devName = "Corsair Wireless";
                            string kindHint = ((pid >> 8) == 0x0A) ? "Headset" : "";

                            uint pairedPid;
                            if (target != 0x08 && BragiGetProperty(hBr, numbered, c.OutLen, c.InLen, ref brMode, target, 0x12, out pairedPid))
                            {
                                if (pairedPid == 0x1B7E) { devName = "Corsair Dark Core RGB Pro SE"; kindHint = "Mouse"; }
                                else if ((pairedPid >> 8) == 0x0A)
                                {
                                    kindHint = "Headset";
                                    if (product.IndexOf("Receiver", StringComparison.OrdinalIgnoreCase) >= 0) devName = "Corsair Wireless Headset";
                                }
                            }

                            if (!addedNames.Contains(devName))
                            {
                                string icon, typeLabel;
                                ClassifyDeviceTypeAndIcon(devName, kindHint, isEn, out icon, out typeLabel);
                                results.Add(new WirelessDeviceReading
                                {
                                    IdKey = string.Format("CORSAIR_{0:X4}_{1:X2}", pid, target),
                                    Icon = icon,
                                    Name = devName,
                                    Detail = charging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + " • " + (target == 0x08 ? "USB" : "2.4GHz")),
                                    PctText = isEn ? (pct + "%") : ("%" + pct),
                                    BarPct = pct,
                                    IsCharging = charging
                                });
                                addedNames.Add(devName);
                            }
                            any = true;
                        }
                        if (any)
                        {
                            foreach (HidCollectionInfo cc in kv.Value) claimDev(cc.Vid, cc.Pid, cc.ContainerId);
                            break;
                        }
                    }
                    finally { CloseHandle(hBr); }
                }
            }
        }

        private static bool OverlappedHidReadWithRetry(IntPtr hFile, byte[] tx, int rxLen, out byte[] rxOut, Func<byte[], bool> matcher, int timeoutMs)
        {
            rxOut = null;
            if (rxLen <= 0) return false;
            IntPtr evW = CreateEvent(IntPtr.Zero, true, false, null);
            IntPtr evR = CreateEvent(IntPtr.Zero, true, false, null);
            int ovSize = Marshal.SizeOf(typeof(NativeOverlapped));
            IntPtr pOvW = Marshal.AllocHGlobal(ovSize);
            IntPtr pOvR = Marshal.AllocHGlobal(ovSize);
            IntPtr pTx = (tx != null && tx.Length > 0) ? Marshal.AllocHGlobal(tx.Length) : IntPtr.Zero;
            IntPtr pRx = Marshal.AllocHGlobal(rxLen);
            try
            {
                if (pTx != IntPtr.Zero)
                {
                    Marshal.Copy(tx, 0, pTx, tx.Length);
                    NativeOverlapped ovW = new NativeOverlapped { EventHandle = evW };
                    Marshal.StructureToPtr(ovW, pOvW, false);
                    uint wBytes;
                    if (!WriteFile(hFile, pTx, (uint)tx.Length, out wBytes, pOvW))
                    {
                        if (WaitForSingleObject(evW, (uint)Math.Max(80, timeoutMs)) != 0)
                        {
                            CancelIo(hFile);
                            uint dummyW;
                            GetOverlappedResult(hFile, pOvW, out dummyW, true);
                            return false;
                        }
                    }
                }

                Stopwatch sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < timeoutMs)
                {
                    int remaining = (int)(timeoutMs - sw.ElapsedMilliseconds);
                    if (remaining <= 0) break;

                    ResetEvent(evR);
                    for (int i = 0; i < rxLen; i++) Marshal.WriteByte(pRx, i, 0);
                    NativeOverlapped ovR = new NativeOverlapped { EventHandle = evR };
                    Marshal.StructureToPtr(ovR, pOvR, false);

                    uint rBytes = 0;
                    bool got = false;
                    if (ReadFile(hFile, pRx, (uint)rxLen, out rBytes, pOvR))
                    {
                        got = rBytes > 0;
                    }
                    else
                    {
                        uint waitRes = WaitForSingleObject(evR, (uint)remaining);
                        if (waitRes == 0)
                        {
                            if (GetOverlappedResult(hFile, pOvR, out rBytes, false)) got = rBytes > 0;
                        }
                        else
                        {
                            CancelIo(hFile);
                            uint dummyR;
                            GetOverlappedResult(hFile, pOvR, out dummyR, true);
                            break;
                        }
                    }

                    if (got)
                    {
                        int copyLen = (int)Math.Min(rBytes, (uint)rxLen);
                        if (copyLen > 0)
                        {
                            byte[] buf = new byte[copyLen];
                            Marshal.Copy(pRx, buf, 0, copyLen);
                            int offset = (copyLen > 1 && buf[0] == 0x00) ? 1 : 0;
                            byte[] payload = new byte[copyLen - offset];
                            Array.Copy(buf, offset, payload, 0, payload.Length);
                            if (matcher == null || matcher(payload))
                            {
                                rxOut = payload;
                                return true;
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                if (pTx != IntPtr.Zero) Marshal.FreeHGlobal(pTx);
                Marshal.FreeHGlobal(pRx);
                Marshal.FreeHGlobal(pOvW);
                Marshal.FreeHGlobal(pOvR);
                if (evW != IntPtr.Zero) CloseHandle(evW);
                if (evR != IntPtr.Zero) CloseHandle(evR);
            }
            return false;
        }

        private static List<HidCollectionInfo> EnumHidCollections()
        {
            List<HidCollectionInfo> list = new List<HidCollectionInfo>();
            try
            {
                Guid hidGuid;
                HidD_GetHidGuid(out hidGuid);
                IntPtr hDevInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, 0x12);
                if (hDevInfo == IntPtr.Zero || hDevInfo == new IntPtr(-1)) return list;
                try
                {
                    DEVPROPKEY containerKey = new DEVPROPKEY { fmtid = new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"), pid = 2 };
                    byte[] cBuf = new byte[16];
                    int index = 0;
                    SP_DEVICE_INTERFACE_DATA devData = new SP_DEVICE_INTERFACE_DATA();
                    devData.cbSize = Marshal.SizeOf(devData);
                    while (SetupDiEnumDeviceInterfaces(hDevInfo, IntPtr.Zero, ref hidGuid, index, ref devData))
                    {
                        index++;
                        int reqSize;
                        SetupDiGetDeviceInterfaceDetail(hDevInfo, ref devData, IntPtr.Zero, 0, out reqSize, IntPtr.Zero);
                        if (reqSize <= 0) continue;

                        IntPtr detailBuf = Marshal.AllocHGlobal(reqSize);
                        try
                        {
                            Marshal.WriteInt32(detailBuf, IntPtr.Size == 8 ? 8 : 6);
                            SP_DEVINFO_DATA devInfo = new SP_DEVINFO_DATA();
                            devInfo.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                            if (!SetupDiGetDeviceInterfaceDetail(hDevInfo, ref devData, detailBuf, reqSize, out reqSize, ref devInfo)) continue;

                            string p = Marshal.PtrToStringAuto(new IntPtr(detailBuf.ToInt64() + 4));
                            if (string.IsNullOrEmpty(p)) continue;

                            Guid cid = Guid.Empty;
                            uint pType, pReq;
                            if (SetupDiGetDevicePropertyW(hDevInfo, ref devInfo, ref containerKey, out pType, cBuf, 16, out pReq, 0) && pReq >= 16)
                            {
                                cid = new Guid(cBuf);
                            }

                            IntPtr h = CreateFile(p, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                            if (h == IntPtr.Zero || h == new IntPtr(-1)) continue;
                            try
                            {
                                HIDD_ATTRIBUTES attr = new HIDD_ATTRIBUTES { Size = Marshal.SizeOf(typeof(HIDD_ATTRIBUTES)) };
                                if (!HidD_GetAttributes(h, ref attr)) continue;

                                IntPtr pp;
                                if (!HidD_GetPreparsedData(h, out pp) || pp == IntPtr.Zero) continue;
                                try
                                {
                                    HIDP_CAPS caps;
                                    if (HidP_GetCaps(pp, out caps) == 0x00110000)
                                    {
                                        list.Add(new HidCollectionInfo
                                        {
                                            Path = p,
                                            Vid = attr.VendorID,
                                            Pid = attr.ProductID,
                                            UsagePage = caps.UsagePage,
                                            Usage = caps.Usage,
                                            InLen = caps.InputReportByteLength,
                                            OutLen = caps.OutputReportByteLength,
                                            FeatLen = caps.FeatureReportByteLength,
                                            NumInputValueCaps = caps.NumberInputValueCaps,
                                            NumFeatureValueCaps = caps.NumberFeatureValueCaps,
                                            ContainerId = cid
                                        });
                                    }
                                }
                                finally
                                {
                                    HidD_FreePreparsedData(pp);
                                }
                            }
                            finally
                            {
                                CloseHandle(h);
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(detailBuf);
                        }
                    }
                }
                finally
                {
                    SetupDiDestroyDeviceInfoList(hDevInfo);
                }
            }
            catch { }
            return list;
        }

        private static bool KindFromClassOfDevice(uint cod, bool isEn, out string icon, out string typeLabel)
        {
            uint major = (cod >> 8) & 0x1Fu;
            uint minor = (cod >> 2) & 0x3Fu;
            if (major == 0x04u)
            {
                icon = "🎧";
                typeLabel = isEn ? "Headset" : "Kulaklık";
                return true;
            }
            if (major == 0x05u)
            {
                if ((minor & 0x0Fu) == 0x01u || (minor & 0x0Fu) == 0x02u)
                {
                    icon = "🎮";
                    typeLabel = isEn ? "Controller" : "Kumanda";
                    return true;
                }
                if ((minor >> 4) == 1u)
                {
                    icon = "⌨";
                    typeLabel = isEn ? "Keyboard" : "Klavye";
                    return true;
                }
                if ((minor >> 4) == 2u)
                {
                    icon = "🖱";
                    typeLabel = isEn ? "Mouse" : "Fare";
                    return true;
                }
            }
            icon = "";
            typeLabel = "";
            return false;
        }

        public static void ClassifyDeviceTypeAndIcon(string rawName, string devClass, bool isEn, out string icon, out string typeLabel)
        {
            string lower = ((rawName ?? "") + " " + (devClass ?? "")).ToLowerInvariant();
            if (lower.Contains("keyboard") || lower.Contains("klavye") || lower.Contains("kbd") || lower.Contains("keychron") || lower.Contains("mx keys"))
            {
                icon = "⌨";
                typeLabel = isEn ? "Keyboard" : "Klavye";
            }
            else if (lower.Contains("headset") || lower.Contains("headphone") || lower.Contains("kulaklık") || lower.Contains("airpods") ||
                     lower.Contains("buds") || lower.Contains("cloud") || lower.Contains("arctis") || lower.Contains("nova") ||
                     lower.Contains("steelseries") || lower.Contains("kraken") || lower.Contains("blackshark") || lower.Contains("barracuda") ||
                     lower.Contains("wh-1000") || lower.Contains("wf-1000") || lower.Contains("soundcore") || lower.Contains("jbl") ||
                     lower.Contains("tune") || lower.Contains("quantum") || lower.Contains("sennheiser") || lower.Contains("audio"))
            {
                icon = "🎧";
                typeLabel = isEn ? "Headset" : "Kulaklık";
            }
            else if (lower.Contains("controller") || lower.Contains("gamepad") || lower.Contains("kumanda") || lower.Contains("xbox") ||
                     lower.Contains("dualshock") || lower.Contains("dualsense") || lower.Contains("8bitdo") || lower.Contains("gamesir") ||
                     lower.Contains("flydigi") || lower.Contains("joystick"))
            {
                icon = "🎮";
                typeLabel = isEn ? "Controller" : "Kumanda";
            }
            else
            {
                icon = "🖱";
                typeLabel = isEn ? "Mouse" : "Fare";
            }
        }

        private static int QueryAtkBitmouse(IntPtr hDev, byte cmd, bool isZeroCable)
        {
            byte[] req = new byte[64];
            req[0] = 0x08;
            req[2] = 0x72;
            req[3] = 0x02;
            req[5] = isZeroCable ? (byte)0x00 : (byte)0x01;
            req[6] = cmd;
            req[7] = 0x01;
            if (isZeroCable)
            {
                req[1] = 0x7D;
            }
            else
            {
                int sum = 0;
                for (int i = 2; i < req.Length; i++) sum += req[i];
                req[1] = (byte)(sum & 0xFF);
            }
            byte[] rx;
            if (OverlappedHidReadWithRetry(hDev, req, 64, out rx, r =>
                r.Length >= 8 && r[0] == 0x08 && r[1] == 0x72 && r[5] == cmd && (!isZeroCable || r[6] == 0x01), 600))
            {
                if (isZeroCable ? (rx[2] != 0x00) : (rx[2] == 0xFF)) return -1;
                return rx[7];
            }
            return -1;
        }

        public static string ResolveGenericDongleFriendlyName(ushort vid, string cleanedUsbName, Guid containerId, IEnumerable<string> knownPnpNames)
        {
            string trimmed = (cleanedUsbName ?? "").Trim();
            bool isGeneric = string.IsNullOrEmpty(trimmed) || Regex.IsMatch(
                trimmed,
                @"(?i)^(?:nk\s*mouse(?:\s*nano)?|wireless\s*mouse|2\.4g(?:\s*wireless)?(?:\s*mouse)?|usb\s*receiver|gaming\s*mouse|atk\s*(?:wireless\s*)?(?:dongle|mouse)|vgn\s*dongle)$");
            if (!isGeneric) return trimmed;

            if (vid == 0x373B || vid == 0x3554)
            {
                if (knownPnpNames != null)
                {
                    foreach (string rawCandidate in knownPnpNames)
                    {
                        if (string.IsNullOrWhiteSpace(rawCandidate)) continue;
                        string cand = StripAudioProfileSuffixes(rawCandidate);
                        string lc = cand.ToLowerInvariant();
                        if (lc.Contains("headset") || lc.Contains("headphone") || lc.Contains("kulaklık") ||
                            lc.Contains("keyboard") || lc.Contains("klavye") || lc.Contains("arctis") || lc.Contains("jbl"))
                            continue;
                        if (lc.Contains("nearlink") || lc.Contains("atk") || lc.Contains("vxe") || lc.Contains("vgn"))
                            return cand;
                    }
                }
                if (trimmed.IndexOf("nk mouse", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "ATK NearLink Mouse";
                if (vid == 0x373B)
                    return "ATK Wireless Mouse";
            }
            return string.IsNullOrEmpty(trimmed) ? "Wireless Mouse" : trimmed;
        }

        private static List<string> CollectKnownWirelessPnpNames()
        {
            List<string> names = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Action<string> addName = (n) =>
            {
                if (string.IsNullOrWhiteSpace(n)) return;
                string s = StripAudioProfileSuffixes(n);
                if (!string.IsNullOrEmpty(s) && !IsGenericBluetoothNodeName(s) && seen.Add(s))
                    names.Add(s);
            };

            try
            {
                Dictionary<string, bool> btMac, btName;
                QueryClassicBluetoothStates(out btMac, out btName);
                foreach (string k in btName.Keys) addName(k);
            }
            catch { }

            try
            {
                IntPtr hPnp = SetupDiGetClassDevsAll(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0x04);
                if (hPnp != IntPtr.Zero && hPnp != new IntPtr(-1))
                {
                    try
                    {
                        SP_DEVINFO_DATA devInfo = new SP_DEVINFO_DATA { cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA)) };
                        StringBuilder sbInst = new StringBuilder(256);
                        StringBuilder sbName = new StringBuilder(256);
                        uint idx = 0;
                        while (SetupDiEnumDeviceInfo(hPnp, idx, ref devInfo))
                        {
                            idx++;
                            sbInst.Clear();
                            int req;
                            SetupDiGetDeviceInstanceIdW(hPnp, ref devInfo, sbInst, sbInst.Capacity, out req);
                            string id = sbInst.ToString();
                            if (!id.StartsWith("BTH", StringComparison.OrdinalIgnoreCase) &&
                                id.IndexOf("VID_373B", StringComparison.OrdinalIgnoreCase) < 0 &&
                                id.IndexOf("VID_3554", StringComparison.OrdinalIgnoreCase) < 0)
                                continue;

                            sbName.Clear();
                            uint rType, rReq;
                            if (SetupDiGetDeviceRegistryProperty(hPnp, ref devInfo, 0x0C, out rType, sbName, (uint)sbName.Capacity, out rReq) && sbName.Length > 0)
                            {
                                addName(sbName.ToString());
                            }
                        }
                    }
                    finally { SetupDiDestroyDeviceInfoList(hPnp); }
                }
            }
            catch { }
            return names;
        }

        private static bool IsGenericHidBatteryUsage(ushort page, ushort usage)
        {
            return (page == 0x06 && usage == 0x20) || (page == 0x85 && (usage == 0x65 || usage == 0x66));
        }

        public static List<WirelessDeviceReading> ScanActiveWirelessDevices(bool isEn, Dictionary<string, int> lastKnownPcts, Dictionary<string, string> lastKnownHz)
        {
            List<WirelessDeviceReading> results = new List<WirelessDeviceReading>();
            HashSet<string> addedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<uint> claimedVidPids = new HashSet<uint>();
            HashSet<Guid> claimedContainers = new HashSet<Guid>();

            Func<ushort, ushort, uint> vpKey = (v, p) => ((uint)v << 16) | p;
            Action<ushort, ushort, Guid> claimDev = (v, p, cid) =>
            {
                claimedVidPids.Add(vpKey(v, p));
                if (cid != Guid.Empty) claimedContainers.Add(cid);
            };

            List<HidCollectionInfo> colls = EnumHidCollections();
            List<string> knownPnpNames = CollectKnownWirelessPnpNames();

            // 1A. ATK NearLink BITMOUSE (373B:1216/124C/1154/124F/1155) & 8K Nano Dongle (373B:1178)
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x373B) continue;
                bool isBitmouse = (c.Pid == 0x1216 || c.Pid == 0x124C || c.Pid == 0x1154 || c.Pid == 0x124F || c.Pid == 0x1155);
                if (isBitmouse && c.UsagePage == 0xFF05 && c.Usage == 0x0001 && c.OutLen == 64 && c.InLen == 64 && !claimedVidPids.Contains(vpKey(c.Vid, c.Pid)))
                {
                    claimDev(c.Vid, c.Pid, c.ContainerId);
                    IntPtr hDev = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                    if (hDev != IntPtr.Zero && hDev != new IntPtr(-1))
                    {
                        try
                        {
                            bool isZero = (c.Pid == 0x1154 || c.Pid == 0x124F || c.Pid == 0x1155);
                            bool isZeroCable = (c.Pid == 0x1154);
                            int level = QueryAtkBitmouse(hDev, 0x07, isZeroCable);
                            if (level >= 1 && level <= 100)
                            {
                                bool isCharging = isZero
                                    ? (isZeroCable && QueryAtkBitmouse(hDev, 0x08, true) == 0x02)
                                    : (c.Pid == 0x124C || QueryAtkBitmouse(hDev, 0x0F, false) == 1);

                                string rawProd = ReadUsbProductName(c.Path, isZero ? "ATK Zero" : "ATK Wireless Mouse");
                                string cleanName = Regex.Replace(rawProd, "(?i)\\s*(8k|4k|1k)?\\s*(nano|wireless)?\\s*(dongle|receiver)", "").Trim();
                                cleanName = ResolveGenericDongleFriendlyName(c.Vid, cleanName, c.ContainerId, knownPnpNames);

                                string icon, typeLabel;
                                ClassifyDeviceTypeAndIcon(cleanName, "Mouse", isEn, out icon, out typeLabel);
                                string proto = (c.Pid == 0x124C || isZeroCable) ? "USB" : "2.4GHz";
                                string det = isCharging
                                    ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda"))
                                    : (typeLabel + " • " + proto);

                                string idKey = "HID_373B_" + c.Pid.ToString("X4");
                                results.Add(new WirelessDeviceReading
                                {
                                    IdKey = idKey,
                                    Icon = icon,
                                    Name = cleanName,
                                    Detail = det,
                                    PctText = isEn ? (level + "%") : ("%" + level),
                                    BarPct = level,
                                    IsCharging = isCharging
                                });
                                addedNames.Add(cleanName);
                            }
                        }
                        finally { CloseHandle(hDev); }
                    }
                }
                else if (c.Pid == 0x1178 && c.UsagePage == 0xFF10 && c.Usage == 0x0001 && c.FeatLen >= 9 && c.InLen >= 11 && !claimedVidPids.Contains(vpKey(c.Vid, c.Pid)))
                {
                    claimDev(c.Vid, c.Pid, c.ContainerId);
                    IntPtr hDev = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                    if (hDev != IntPtr.Zero && hDev != new IntPtr(-1))
                    {
                        try
                        {
                            byte[] feat = new byte[c.FeatLen];
                            feat[0] = 0x00;
                            feat[1] = 0x82;
                            if (HidD_SetFeature(hDev, feat, (uint)feat.Length))
                            {
                                byte[] rx;
                                if (OverlappedHidReadWithRetry(hDev, null, c.InLen, out rx, r => r.Length >= 10 && r[0] == 0x82, 600) && rx[9] != 0)
                                {
                                    int level = rx[8] & 0x7F;
                                    bool isCharging = (rx[8] & 0x80) != 0;
                                    if (level >= 1 && level <= 100)
                                    {
                                        string rawProd = ReadUsbProductName(c.Path, "ATK 8K Mouse");
                                        string cleanName = Regex.Replace(rawProd, "(?i)\\s*(8k|4k|1k)?\\s*(nano|wireless)?\\s*(dongle|receiver)", "").Trim();
                                        cleanName = ResolveGenericDongleFriendlyName(c.Vid, cleanName, c.ContainerId, knownPnpNames);

                                        string icon, typeLabel;
                                        ClassifyDeviceTypeAndIcon(cleanName, "Mouse", isEn, out icon, out typeLabel);
                                        results.Add(new WirelessDeviceReading
                                        {
                                            IdKey = "HID_373B_1178",
                                            Icon = icon,
                                            Name = cleanName,
                                            Detail = isCharging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + " • 2.4GHz"),
                                            PctText = isEn ? (level + "%") : ("%" + level),
                                            BarPct = level,
                                            IsCharging = isCharging
                                        });
                                        addedNames.Add(cleanName);
                                    }
                                }
                            }
                        }
                        finally { CloseHandle(hDev); }
                    }
                }
            }

            // 1B. CompX 17-byte Wireless Mice (Scyrox, VXE, ATK, Kysona, Pulsar, Redragon)
            foreach (HidCollectionInfo c in colls)
            {
                bool isCompxVendor = (c.Vid == 0x3554 || c.Vid == 0x373B || c.Vid == 0x3710 || c.Vid == 0x3770 || c.Vid == 0x33E4 || c.Vid == 0x35BB);
                if (!isCompxVendor) continue;
                if (claimedVidPids.Contains(vpKey(c.Vid, c.Pid))) continue;
                if (c.Vid == 0x373B && (c.Pid == 0x11CA || c.Pid == 0x11CB || c.Pid == 0x1203 || c.Pid == 0x1204 || c.Pid == 0x1178)) continue;
                if (c.Vid == 0x3554 && c.Pid == 0xFA09) continue;

                bool isCompxColl = (c.OutLen == 17 && c.InLen == 17 &&
                    ((c.UsagePage == 0xFF02 && c.Usage == 0x0002) ||
                     (c.Vid == 0x3554 && c.Path.IndexOf("&col05", StringComparison.OrdinalIgnoreCase) >= 0)));
                if (!isCompxColl) continue;

                claimDev(c.Vid, c.Pid, c.ContainerId);
                string rawProd = ReadUsbProductName(c.Path, c.Vid == 0x373B ? "ATK Wireless Mouse" : "Wireless Mouse");
                string cleanName = rawProd;
                if ((c.Vid == 0x3554 && c.Pid == 0xF5F7) || rawProd.IndexOf("SCYROX", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    cleanName = "Scyrox V8";
                }
                else
                {
                    cleanName = Regex.Replace(rawProd, "(?i)\\s*(8k|4k|1k)?\\s*(wireless)?\\s*(dongle|receiver)", "").Trim();
                    cleanName = ResolveGenericDongleFriendlyName(c.Vid, cleanName, c.ContainerId, knownPnpNames);
                }

                string icon, typeLabel;
                ClassifyDeviceTypeAndIcon(cleanName, "Mouse", isEn, out icon, out typeLabel);

                IntPtr hDev = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                if (hDev != IntPtr.Zero && hDev != new IntPtr(-1))
                {
                    try
                    {
                        string hzText = lastKnownHz.ContainsKey(c.Path) ? lastKnownHz[c.Path] : "1000 Hz";
                        byte[] txHz = new byte[17];
                        txHz[0] = 0x08; txHz[1] = 0x08; txHz[5] = 0x02; txHz[16] = 0x43;
                        byte[] rxHz;
                        if (OverlappedHidQuery(hDev, txHz, out rxHz, 17, 100) && rxHz[0] == 0x08 && rxHz[1] == 0x08)
                        {
                            byte rc = rxHz[6];
                            if (rc == 0x01) hzText = "1000 Hz";
                            else if (rc == 0x02) hzText = "500 Hz";
                            else if (rc == 0x04) hzText = "250 Hz";
                            else if (rc == 0x08) hzText = "125 Hz";
                            else if (rc == 0x10) hzText = "2000 Hz";
                            else if (rc == 0x20) hzText = "4000 Hz";
                            else if (rc == 0x40) hzText = "8000 Hz";
                            lastKnownHz[c.Path] = hzText;
                        }

                        byte[] txBat = new byte[17];
                        txBat[0] = 0x08; txBat[1] = 0x04; txBat[16] = 0x49;
                        byte[] rxBat;
                        int pct = 0;
                        bool charging = false;
                        int mv = 0;
                        if (OverlappedHidQuery(hDev, txBat, out rxBat, 17, 130) && rxBat[0] == 0x08 && rxBat[1] == 0x04)
                        {
                            pct = rxBat[6];
                            charging = rxBat[7] == 1;
                            mv = (rxBat[8] << 8) | rxBat[9];
                        }

                        if (pct > 0 && pct <= 100)
                        {
                            lastKnownPcts[c.Path] = pct;
                            string det = charging
                                ? (hzText + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda"))
                                : (mv > 3000 && mv < 4500 ? string.Format("{0} • {1:0.00}V", hzText, mv / 1000.0) : (hzText + " • 2.4GHz"));
                            results.Add(new WirelessDeviceReading
                            {
                                IdKey = c.Path,
                                Icon = icon,
                                Name = cleanName,
                                Detail = det,
                                PctText = isEn ? (pct + "%") : ("%" + pct),
                                BarPct = pct,
                                IsCharging = charging
                            });
                            addedNames.Add(cleanName);
                        }
                        else if (lastKnownPcts.ContainsKey(c.Path) && lastKnownPcts[c.Path] > 0)
                        {
                            int lastPct = lastKnownPcts[c.Path];
                            results.Add(new WirelessDeviceReading
                            {
                                IdKey = c.Path,
                                Icon = icon,
                                Name = cleanName,
                                Detail = hzText + " • " + (isEn ? "Sleep" : "Uyku"),
                                PctText = isEn ? (lastPct + "%") : ("%" + lastPct),
                                BarPct = lastPct,
                                IsCharging = false,
                                IsAsleep = true
                            });
                            addedNames.Add(cleanName);
                        }
                    }
                    finally { CloseHandle(hDev); }
                }
            }

            // 1C. SteelSeries Wireless Headsets (VID 1038) via Direct HID 2.4GHz Dongle
            foreach (HidCollectionInfo c in colls)
            {
                if (c.Vid != 0x1038 || claimedVidPids.Contains(vpKey(c.Vid, c.Pid))) continue;
                bool isNovaColl = (c.UsagePage == 0xFFC0 && c.Usage == 0x0001 && c.OutLen > 0 && c.InLen >= 7);
                bool isArctisColl = (c.UsagePage == 0xFF43 && c.Usage == 0x0202 && c.OutLen > 0 && c.InLen >= 4);
                if (!isNovaColl && !isArctisColl) continue;

                IntPtr hSs = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                if (hSs == IntPtr.Zero || hSs == new IntPtr(-1)) continue;
                try
                {
                    int pct = 0;
                    bool charging = false;
                    bool connected = false;
                    string cleanName = Regex.Replace(ReadUsbProductName(c.Path, "SteelSeries Headset"), "(?i)\\s*(dongle|receiver|transmitter)", "").Trim();
                    if (string.IsNullOrEmpty(cleanName)) cleanName = "SteelSeries Headset";

                    if (isNovaColl)
                    {
                        byte[] tx = new byte[c.OutLen];
                        tx[0] = 0x00;
                        tx[1] = 0xB0;
                        byte[] rx;
                        if (OverlappedHidReadWithRetry(hSs, tx, c.InLen, out rx, r => r.Length >= 7 && r[0] == 0xB0, 500))
                        {
                            if (c.Pid == 0x220E || c.Pid == 0x2212 || c.Pid == 0x2216 || c.Pid == 0x2236)
                            {
                                connected = rx[1] != 0x01;
                                pct = Math.Max(0, Math.Min(100, (int)Math.Round(rx[2] * 25.0)));
                                charging = rx[3] == 0x01;
                            }
                            else if (c.Pid == 0x2232 || c.Pid == 0x2253 || c.Pid == 0x2255 || c.Pid == 0x2269 || c.Pid == 0x226D ||
                                     cleanName.IndexOf("Nova 5", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     cleanName.IndexOf("Nova 3", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                connected = rx[1] != 0x02;
                                pct = Math.Max(0, Math.Min(100, (int)rx[3]));
                                charging = rx[4] == 0x01;
                                if (cleanName.Equals("SteelSeries Headset", StringComparison.OrdinalIgnoreCase))
                                    cleanName = (c.Pid == 0x2232 || c.Pid == 0x2253 || c.Pid == 0x2255) ? "SteelSeries Arctis Nova 5" : "SteelSeries Arctis Nova 3P";
                            }
                            else
                            {
                                bool discrete = (c.Pid == 0x2202 || c.Pid == 0x2206 || c.Pid == 0x220A || c.Pid == 0x223A || c.Pid == 0x227A || c.Pid == 0x22A4);
                                connected = rx[3] != 0x00;
                                charging = (rx[3] == 0x01 || rx[3] == 0x02);
                                pct = Math.Max(0, Math.Min(100, discrete ? (int)Math.Round(rx[2] * 25.0) : (int)rx[2]));
                            }
                        }
                    }
                    else if (isArctisColl)
                    {
                        bool isA1 = (c.Pid == 0x12B3 || c.Pid == 0x12B6 || c.Pid == 0x12D7);
                        bool isA7 = (c.Pid == 0x1260 || c.Pid == 0x12AD || c.Pid == 0x1252);
                        if (isA1 || isA7)
                        {
                            byte[] tx = new byte[c.OutLen];
                            tx[0] = 0x06;
                            tx[1] = isA1 ? (byte)0x12 : (byte)0x18;
                            byte[] rx;
                            if (OverlappedHidReadWithRetry(hSs, tx, c.InLen, out rx, r => r.Length >= 4, 500))
                            {
                                if (isA1) { connected = rx[2] != 0x01; pct = rx[3]; }
                                else { pct = rx[2]; connected = pct > 0; }
                            }
                        }
                    }

                    claimDev(c.Vid, c.Pid, c.ContainerId);
                    if (connected && pct > 0 && pct <= 100 && !addedNames.Contains(cleanName))
                    {
                        results.Add(new WirelessDeviceReading
                        {
                            IdKey = "HID_1038_" + c.Pid.ToString("X4"),
                            Icon = "🎧",
                            Name = cleanName,
                            Detail = charging ? (isEn ? "Headset • ⚡ Charging" : "Kulaklık • ⚡ Şarjda") : (isEn ? "Headset • 2.4GHz" : "Kulaklık • 2.4GHz"),
                            PctText = isEn ? (pct + "%") : ("%" + pct),
                            BarPct = pct,
                            IsCharging = charging
                        });
                        addedNames.Add(cleanName);
                    }
                }
                finally { CloseHandle(hSs); }
            }

            // 1D. HyperX / HP Wireless Headsets (VID 03F0 / 0951, MI_03 Col01, Report 0x66)
            foreach (HidCollectionInfo c in colls)
            {
                if (!((c.Vid == 0x03F0 && (c.Pid == 0x05B7 || (c.Pid & 0xFF00) == 0x0900)) ||
                      (c.Vid == 0x0951 && (c.Pid & 0xFF00) == 0x1700))) continue;
                if (c.Path.IndexOf("&mi_03&col01", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (claimedVidPids.Contains(vpKey(c.Vid, c.Pid))) continue;

                claimDev(c.Vid, c.Pid, c.ContainerId);
                string rawProd = ReadUsbProductName(c.Path, "HyperX Wireless");
                string cleanName = Regex.Replace(rawProd, "(?i)\\s*wireless\\s*$", "").Trim();
                if (string.IsNullOrEmpty(cleanName)) cleanName = rawProd;

                IntPtr hHeadset = CreateFile(c.Path, 0xC0000000U, 3, IntPtr.Zero, 3, 0x40000000U, IntPtr.Zero);
                if (hHeadset != IntPtr.Zero && hHeadset != new IntPtr(-1))
                {
                    try
                    {
                        byte[] tx = new byte[62];
                        tx[0] = 0x66; tx[1] = 0x89;
                        byte[] rx;
                        if (OverlappedHidQuery(hHeadset, tx, out rx, 62, 120) && rx[0] == 0x66 && rx[1] == 0x89)
                        {
                            int pct = (rx[4] > 0 && rx[4] <= 100) ? (int)rx[4] : ((rx[3] > 0 && rx[3] <= 100) ? (int)rx[3] : 0);
                            if (pct > 0)
                            {
                                bool isCharging = false;
                                byte[] txChg = new byte[62];
                                txChg[0] = 0x66; txChg[1] = 0x8A;
                                byte[] rxChg;
                                if (OverlappedHidQuery(hHeadset, txChg, out rxChg, 62, 100) && rxChg[0] == 0x66 && rxChg[1] == 0x8A)
                                {
                                    if (rxChg[4] == 1 || rxChg[3] == 1) isCharging = true;
                                }
                                results.Add(new WirelessDeviceReading
                                {
                                    IdKey = c.Path,
                                    Icon = "🎧",
                                    Name = cleanName,
                                    Detail = isCharging ? (isEn ? "Headset • ⚡ Charging" : "Kulaklık • ⚡ Şarjda") : (isEn ? "Headset • 2.4GHz" : "Kulaklık • 2.4GHz"),
                                    PctText = isEn ? (pct + "%") : ("%" + pct),
                                    BarPct = pct,
                                    IsCharging = isCharging
                                });
                                addedNames.Add(cleanName);
                            }
                        }
                    }
                    finally { CloseHandle(hHeadset); }
                }
            }

            // 1E. Logitech HID++ 2.0 / 1.0 (VID 046D — Unifying, Bolt, LIGHTSPEED, Wired/BT, G Headsets)
            try { PollLogitechHidpp(colls, isEn, claimedVidPids, claimDev, lastKnownPcts, addedNames, results); } catch { }

            // 1F. Razer Wireless (VID 1532 — 90-byte Feature Report HyperSpeed/Mice/Keyboards + BlackShark V2 HyperSpeed)
            try { PollRazerHid(colls, isEn, claimedVidPids, claimDev, lastKnownPcts, addedNames, results); } catch { }

            // 1G. Corsair Wireless (VID 1B1C — Void/HS70/HS80, CompX Sabre V2, Bragi/Slipstream)
            try { PollCorsairHid(colls, isEn, claimedVidPids, claimDev, addedNames, results); } catch { }

            // 1H. Sony DualSense / DualShock 4 Wireless Controllers (VID 054C via USB/BT HID)
            try { PollSonyGamepadsHid(colls, isEn, claimedVidPids, claimDev, addedNames, results); } catch { }

            // 1I. Nintendo Switch Pro Controller (VID 057E PID 2009 via BT/USB HID)
            try { PollSwitchGamepadsHid(colls, isEn, claimedVidPids, claimDev, addedNames, results); } catch { }

            // 2. Scan Windows Native PnP / Bluetooth / BLE / Dongle Battery Devices (generic.cpp PollBluetooth logic)
            try
            {
                Dictionary<string, bool> btConnByMac;
                Dictionary<string, bool> btConnByName;
                QueryClassicBluetoothStates(out btConnByMac, out btConnByName);

                IntPtr hPnp = SetupDiGetClassDevsAll(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0x02 | 0x04);
                if (hPnp != IntPtr.Zero && hPnp != new IntPtr(-1))
                {
                    try
                    {
                        SP_DEVINFO_DATA devInfo = new SP_DEVINFO_DATA();
                        devInfo.cbSize = (uint)Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
                        DEVPROPKEY batKey = new DEVPROPKEY { fmtid = new Guid("104EA319-6EE2-4701-BD47-8DDBF425BBE5"), pid = 2 };
                        DEVPROPKEY isConnKey = new DEVPROPKEY { fmtid = new Guid("83DA6326-97A6-4088-9453-A1923F573B29"), pid = 15 };
                        DEVPROPKEY containerKey = new DEVPROPKEY { fmtid = new Guid("8C7ED206-3F8A-4827-B3AB-AE9E1FAEFC6C"), pid = 2 };
                        DEVPROPKEY hwIdsKey = new DEVPROPKEY { fmtid = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), pid = 3 };
                        DEVPROPKEY codKey = new DEVPROPKEY { fmtid = new Guid("2BD67D8B-8BEB-48D5-87E0-6CDA3428040A"), pid = 10 };

                        Dictionary<string, PnpBatteryCandidate> byContainer = new Dictionary<string, PnpBatteryCandidate>(StringComparer.OrdinalIgnoreCase);
                        Dictionary<Guid, bool> containerConn = new Dictionary<Guid, bool>();
                        Dictionary<Guid, string> containerBaseNames = new Dictionary<Guid, string>();
                        Dictionary<Guid, uint> containerCod = new Dictionary<Guid, uint>();

                        byte[] propBuf = new byte[1024];
                        StringBuilder sbInst = new StringBuilder(512);
                        StringBuilder sbName = new StringBuilder(256);
                        StringBuilder sbClass = new StringBuilder(128);
                        StringBuilder sbEnum = new StringBuilder(128);

                        uint idx = 0;
                        while (SetupDiEnumDeviceInfo(hPnp, idx, ref devInfo))
                        {
                            idx++;
                            uint propType, reqSize;

                            sbInst.Clear();
                            int instReq;
                            SetupDiGetDeviceInstanceIdW(hPnp, ref devInfo, sbInst, sbInst.Capacity, out instReq);
                            string instId = sbInst.ToString().Trim();

                            Guid containerId = Guid.Empty;
                            if (SetupDiGetDevicePropertyW(hPnp, ref devInfo, ref containerKey, out propType, propBuf, 16, out reqSize, 0) && reqSize >= 16)
                            {
                                byte[] gBytes = new byte[16];
                                Array.Copy(propBuf, 0, gBytes, 0, 16);
                                containerId = new Guid(gBytes);
                            }

                            sbName.Clear();
                            uint regType, regReq;
                            if (!SetupDiGetDeviceRegistryProperty(hPnp, ref devInfo, 0x0C, out regType, sbName, (uint)sbName.Capacity, out regReq) || sbName.Length == 0)
                            {
                                sbName.Clear();
                                SetupDiGetDeviceRegistryProperty(hPnp, ref devInfo, 0x00, out regType, sbName, (uint)sbName.Capacity, out regReq);
                            }
                            string devName = sbName.ToString().Trim();

                            bool hasConnProp = false;
                            bool connVal = true; // default true if property missing, matching generic.cpp
                            if (SetupDiGetDevicePropertyW(hPnp, ref devInfo, ref isConnKey, out propType, propBuf, 16, out reqSize, 0) && reqSize >= 1)
                            {
                                hasConnProp = true;
                                connVal = (propBuf[0] != 0);
                            }

                            if (containerId != Guid.Empty &&
                                (instId.StartsWith(@"BTHENUM\DEV_", StringComparison.OrdinalIgnoreCase) ||
                                 instId.StartsWith(@"BTHLE\DEV_", StringComparison.OrdinalIgnoreCase)))
                            {
                                if (!string.IsNullOrEmpty(devName) && !IsGenericBluetoothNodeName(devName) && !containerBaseNames.ContainsKey(containerId))
                                {
                                    string baseClean = StripAudioProfileSuffixes(devName);
                                    if (!string.IsNullOrEmpty(baseClean)) containerBaseNames[containerId] = baseClean;
                                }
                                if (SetupDiGetDevicePropertyW(hPnp, ref devInfo, ref codKey, out propType, propBuf, 16, out reqSize, 0) && reqSize >= 4)
                                {
                                    containerCod[containerId] = BitConverter.ToUInt32(propBuf, 0);
                                }
                                if (hasConnProp)
                                {
                                    bool prevC = false;
                                    containerConn.TryGetValue(containerId, out prevC);
                                    containerConn[containerId] = prevC || connVal;
                                }
                            }

                            if (SetupDiGetDevicePropertyW(hPnp, ref devInfo, ref batKey, out propType, propBuf, 16, out reqSize, 0) && reqSize >= 1 && (propType == 3 || propType == 7))
                            {
                                int pct = (propType == 7 && reqSize >= 4) ? (int)BitConverter.ToUInt32(propBuf, 0) : (int)propBuf[0];
                                if (pct >= 1 && pct <= 100)
                                {
                                    uint cmStatus = 0, cmProblem = 0;
                                    bool cmOk = false;
                                    try { cmOk = (CM_Get_DevNode_Status(out cmStatus, out cmProblem, devInfo.DevInst, 0) == 0); } catch { }
                                    if (cmOk && (cmStatus & 0x00000400u) != 0) continue; // DN_HAS_PROBLEM

                                    sbClass.Clear();
                                    SetupDiGetDeviceRegistryProperty(hPnp, ref devInfo, 0x07, out regType, sbClass, (uint)sbClass.Capacity, out regReq);
                                    sbEnum.Clear();
                                    SetupDiGetDeviceRegistryProperty(hPnp, ref devInfo, 0x16, out regType, sbEnum, (uint)sbEnum.Capacity, out regReq);

                                    string hwIds = "";
                                    if (SetupDiGetDevicePropertyW(hPnp, ref devInfo, ref hwIdsKey, out propType, propBuf, (uint)propBuf.Length, out reqSize, 0) && reqSize > 0)
                                    {
                                        int byteLen = (int)Math.Min(reqSize, (uint)propBuf.Length);
                                        hwIds = Encoding.Unicode.GetString(propBuf, 0, byteLen).Replace('\0', ' ').Trim();
                                    }

                                    string cKey = (containerId != Guid.Empty) ? containerId.ToString("N") : instId;
                                    PnpBatteryCandidate prev;
                                    if (byContainer.TryGetValue(cKey, out prev) && prev.IsConnected && !connVal) continue;

                                    byContainer[cKey] = new PnpBatteryCandidate
                                    {
                                        RawName = devName,
                                        DevClass = sbClass.ToString().Trim(),
                                        InstanceId = instId,
                                        Enumerator = sbEnum.ToString().Trim(),
                                        HardwareIds = hwIds,
                                        ContainerId = containerId,
                                        Pct = pct,
                                        IsConnected = connVal
                                    };
                                }
                            }
                        }

                        foreach (PnpBatteryCandidate c in byContainer.Values)
                        {
                            if (c.ContainerId != Guid.Empty && claimedContainers.Contains(c.ContainerId)) continue;

                            bool isBt = IsBluetoothTransport(c.Enumerator, c.InstanceId, c.HardwareIds);
                            bool mainConnected = false;
                            if (c.ContainerId != Guid.Empty && containerConn.TryGetValue(c.ContainerId, out mainConnected))
                            {
                                if (!mainConnected) continue;
                            }
                            else
                            {
                                if (!c.IsConnected) continue;
                                if (isBt)
                                {
                                    string mac = ExtractBtMacFromInstanceId(c.InstanceId);
                                    bool macConn;
                                    if (!string.IsNullOrEmpty(mac) && btConnByMac.TryGetValue(mac, out macConn) && !macConn) continue;
                                }
                            }

                            string baseName = (c.ContainerId != Guid.Empty && containerBaseNames.ContainsKey(c.ContainerId))
                                ? containerBaseNames[c.ContainerId]
                                : "";
                            string cleanName = CleanWirelessDeviceName(c.RawName, baseName);
                            if (string.IsNullOrEmpty(cleanName) || addedNames.Contains(cleanName)) continue;

                            string icon, typeLabel;
                            uint cod;
                            if (c.ContainerId != Guid.Empty && containerCod.TryGetValue(c.ContainerId, out cod) &&
                                KindFromClassOfDevice(cod, isEn, out icon, out typeLabel))
                            {
                            }
                            else
                            {
                                ClassifyDeviceTypeAndIcon(cleanName, c.DevClass, isEn, out icon, out typeLabel);
                            }

                            string protoSuffix = "";
                            if (isBt && !c.InstanceId.StartsWith(@"HID\VID_", StringComparison.OrdinalIgnoreCase) && !c.InstanceId.StartsWith(@"USB\VID_", StringComparison.OrdinalIgnoreCase))
                            {
                                protoSuffix = " • Bluetooth";
                            }
                            else if (c.Enumerator.Equals("HID", StringComparison.OrdinalIgnoreCase) ||
                                     c.Enumerator.Equals("USB", StringComparison.OrdinalIgnoreCase) ||
                                     c.InstanceId.StartsWith(@"HID\", StringComparison.OrdinalIgnoreCase) ||
                                     c.InstanceId.StartsWith(@"USB\", StringComparison.OrdinalIgnoreCase))
                            {
                                protoSuffix = " • 2.4GHz";
                            }

                            bool btCharging = false;
                            if (icon == "🎮")
                            {
                                int dummyPct;
                                bool wgiChg;
                                if (TryReadWgiGamepadBattery(0, out dummyPct, out wgiChg) && wgiChg)
                                    btCharging = true;
                            }

                            string idKey = "PNP_" + (c.ContainerId != Guid.Empty ? c.ContainerId.ToString("N") : cleanName.ToLowerInvariant());
                            results.Add(new WirelessDeviceReading
                            {
                                IdKey = idKey,
                                Icon = icon,
                                Name = cleanName,
                                Detail = btCharging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + protoSuffix),
                                PctText = isEn ? (c.Pct + "%") : ("%" + c.Pct),
                                BarPct = c.Pct,
                                HasBatteryPct = true,
                                IsCharging = btCharging
                            });
                            addedNames.Add(cleanName);
                            if (c.ContainerId != Guid.Empty) claimedContainers.Add(c.ContainerId);
                        }
                    }
                    finally { SetupDiDestroyDeviceInfoList(hPnp); }
                }
            }
            catch { }

            // 3. Generic USB HID Battery Fallback (UsagePage 0x06/0x20 or 0x85/0x65)
            try
            {
                HashSet<uint> digitizers = new HashSet<uint>();
                foreach (HidCollectionInfo c in colls)
                {
                    if (c.UsagePage == 0x0D) digitizers.Add(vpKey(c.Vid, c.Pid));
                }

                foreach (HidCollectionInfo c in colls)
                {
                    uint k = vpKey(c.Vid, c.Pid);
                    if (claimedVidPids.Contains(k) || digitizers.Contains(k)) continue;
                    if (c.ContainerId != Guid.Empty && claimedContainers.Contains(c.ContainerId)) continue;
                    if (c.UsagePage == 0x84) continue; // Skip UPS power supplies (0x85 Battery System allowed)
                    if (c.NumFeatureValueCaps == 0 && c.NumInputValueCaps == 0) continue;

                    IntPtr h = CreateFile(c.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                    if (h == IntPtr.Zero || h == new IntPtr(-1)) continue;
                    try
                    {
                        IntPtr pp;
                        if (!HidD_GetPreparsedData(h, out pp) || pp == IntPtr.Zero) continue;
                        try
                        {
                            int pct = -1;
                            bool charging = false;
                            int[] reportTypes = { 2, 0 }; // HidP_Feature = 2, HidP_Input = 0
                            foreach (int rType in reportTypes)
                            {
                                ushort nCaps = (rType == 2) ? c.NumFeatureValueCaps : c.NumInputValueCaps;
                                ushort rLen = (rType == 2) ? c.FeatLen : c.InLen;
                                if (nCaps == 0 || rLen == 0) continue;

                                HIDP_VALUE_CAPS[] vc = new HIDP_VALUE_CAPS[nCaps];
                                if (HidP_GetValueCaps(rType, vc, ref nCaps, pp) != 0x00110000) continue;

                                for (int i = 0; i < nCaps && pct < 0; i++)
                                {
                                    ushort u = 0;
                                    if (vc[i].IsRange != 0)
                                    {
                                        if (vc[i].UsagePage == 0x06 && 0x20 >= vc[i].UsageMin && 0x20 <= vc[i].UsageMax) u = 0x20;
                                        else if (vc[i].UsagePage == 0x85 && 0x65 >= vc[i].UsageMin && 0x65 <= vc[i].UsageMax) u = 0x65;
                                        else if (vc[i].UsagePage == 0x85 && 0x66 >= vc[i].UsageMin && 0x66 <= vc[i].UsageMax) u = 0x66;
                                        else continue;
                                    }
                                    else
                                    {
                                        u = vc[i].UsageMin;
                                    }
                                    if (!IsGenericHidBatteryUsage(vc[i].UsagePage, u)) continue;

                                    byte[] buf = new byte[rLen];
                                    buf[0] = vc[i].ReportID;
                                    bool got = (rType == 2) ? HidD_GetFeature(h, buf, rLen) : HidD_GetInputReport(h, buf, rLen);
                                    if (!got) continue;

                                    uint rawVal;
                                    if (HidP_GetUsageValue(rType, vc[i].UsagePage, vc[i].LinkCollection, u, out rawVal, pp, buf, rLen) != 0x00110000) continue;

                                    if (c.Vid == 0x05AC || (vc[i].LogicalMin == 0 && vc[i].LogicalMax == 100) || (vc[i].UsagePage == 0x85 && rawVal <= 100))
                                    {
                                        pct = (rawVal <= 100) ? (int)rawVal : -1;
                                    }
                                    else if (vc[i].UsagePage == 0x06 && u == 0x20 && (vc[i].LogicalMax == 255 || vc[i].LogicalMax == -1 || vc[i].LogicalMax <= vc[i].LogicalMin))
                                    {
                                        if (rawVal >= 1 && rawVal <= 100) pct = (int)rawVal;
                                        else if (rawVal > 100 && rawVal <= 255) pct = (int)Math.Round((rawVal * 100.0) / 255.0);
                                    }
                                    else if (vc[i].LogicalMax > vc[i].LogicalMin)
                                    {
                                        double scaled = (((int)rawVal - vc[i].LogicalMin) * 100.0) / (vc[i].LogicalMax - vc[i].LogicalMin);
                                        pct = Math.Max(0, Math.Min(100, (int)Math.Round(scaled)));
                                    }
                                    else if (rawVal <= 100)
                                    {
                                        pct = (int)rawVal;
                                    }

                                    if (pct >= 0)
                                    {
                                        bool chg = false, ac = false, dis = false;
                                        uint maxU = HidP_MaxUsageListLength(rType, 0x85, pp);
                                        if (maxU > 0)
                                        {
                                            ushort[] on = new ushort[maxU];
                                            uint uLen = maxU;
                                            if (HidP_GetUsages(rType, 0x85, 0, on, ref uLen, pp, buf, rLen) == 0x00110000)
                                            {
                                                for (int ui = 0; ui < uLen; ui++)
                                                {
                                                    if (on[ui] == 0x44) chg = true;
                                                    else if (on[ui] == 0x45) dis = true;
                                                    else if (on[ui] == 0xD0) ac = true;
                                                }
                                            }
                                        }
                                        for (int vi = 0; vi < nCaps; vi++)
                                        {
                                            if (vc[vi].UsagePage != 0x85) continue;
                                            ushort vu = vc[vi].UsageMin;
                                            if (vu != 0x44 && vu != 0x45 && vu != 0xD0) continue;
                                            uint vVal;
                                            if (HidP_GetUsageValue(rType, 0x85, vc[vi].LinkCollection, vu, out vVal, pp, buf, rLen) == 0x00110000 && vVal != 0)
                                            {
                                                if (vu == 0x44) chg = true;
                                                else if (vu == 0x45) dis = true;
                                                else if (vu == 0xD0) ac = true;
                                            }
                                        }
                                        charging = chg || (ac && !dis);
                                    }
                                }
                                if (pct >= 0) break;
                            }

                            if (pct > 0 && pct <= 100)
                            {
                                claimDev(c.Vid, c.Pid, c.ContainerId);
                                string rawName = ReadUsbProductName(c.Path, isEn ? "Wireless Device" : "Kablosuz Cihaz");
                                string cleanName = StripAudioProfileSuffixes(rawName);
                                if (string.IsNullOrEmpty(cleanName)) cleanName = isEn ? "Wireless Device" : "Kablosuz Cihaz";
                                if (!addedNames.Contains(cleanName))
                                {
                                    string icon, typeLabel;
                                    ClassifyDeviceTypeAndIcon(cleanName, "", isEn, out icon, out typeLabel);
                                    string lp = (c.Path ?? "").ToLowerInvariant();
                                    string proto = (lp.IndexOf("{00001812-", StringComparison.Ordinal) >= 0 ||
                                                    lp.IndexOf("{00001124-", StringComparison.Ordinal) >= 0 ||
                                                    lp.IndexOf("bthenum", StringComparison.Ordinal) >= 0 ||
                                                    lp.IndexOf("bthle", StringComparison.Ordinal) >= 0)
                                        ? "Bluetooth" : "2.4GHz";
                                    results.Add(new WirelessDeviceReading
                                    {
                                        IdKey = string.Format("HID_{0:X4}_{1:X4}", c.Vid, c.Pid),
                                        Icon = icon,
                                        Name = cleanName,
                                        Detail = charging ? (typeLabel + " • " + (isEn ? "⚡ Charging" : "⚡ Şarjda")) : (typeLabel + " • " + proto),
                                        PctText = isEn ? (pct + "%") : ("%" + pct),
                                        BarPct = pct,
                                        IsCharging = charging
                                    });
                                    addedNames.Add(cleanName);
                                }
                            }
                        }
                        finally { HidD_FreePreparsedData(pp); }
                    }
                    finally { CloseHandle(h); }
                }
            }
            catch { }

            // 4. Scan XInput & DirectInput Wireless Controllers (Gamepads)
            bool hasControllerAlready = false;
            foreach (WirelessDeviceReading r in results)
            {
                if (r.Icon == "🎮") { hasControllerAlready = true; break; }
            }

            if (!hasControllerAlready)
            {
                bool padConnected = false;
                bool padHasBatteryPct = false;
                bool padCharging = false;
                string padDetail = "";
                string padPctText = "";
                int padBarPct = 0;

                try
                {
                    for (uint i = 0; i < 4; i++)
                    {
                        XINPUT_STATE st;
                        if (XInputGetState(i, out st) == 0)
                        {
                            padConnected = true;
                            XINPUT_BATTERY_INFORMATION bat;
                            bool gotBat = (XInputGetBatteryInformation(i, 0, out bat) == 0);
                            byte batType = gotBat ? bat.BatteryType : (byte)0;
                            string padTrans = DetectActiveGamepadTransport(colls);

                            int wgiPct;
                            bool wgiChg;
                            if (TryReadWgiGamepadBattery(batType, out wgiPct, out wgiChg))
                            {
                                padHasBatteryPct = true;
                                padBarPct = wgiPct;
                                padCharging = wgiChg;
                                padPctText = isEn ? (wgiPct + "%") : ("%" + wgiPct);
                                string transText = (padTrans == "Bluetooth") ? "Bluetooth" : (isEn ? "Wireless" : "Kablosuz");
                                padDetail = wgiChg
                                    ? (isEn ? "Controller • ⚡ Charging" : "Kumanda • ⚡ Şarjda")
                                    : ((isEn ? "Controller • " : "Kumanda • ") + transText);
                            }
                            else if (gotBat && (batType == 2 || batType == 3))
                            {
                                padHasBatteryPct = true;
                                padCharging = false;
                                if (bat.BatteryLevel == 3) { padBarPct = 100; padPctText = isEn ? "100%" : "%100"; padDetail = isEn ? "Controller • Full" : "Kumanda • Tam Dolu"; }
                                else if (bat.BatteryLevel == 2) { padBarPct = 65; padPctText = isEn ? "65%" : "%65"; padDetail = isEn ? "Controller • Good" : "Kumanda • İyi Seviye"; }
                                else if (bat.BatteryLevel == 1) { padBarPct = 30; padPctText = isEn ? "30%" : "%30"; padDetail = isEn ? "Controller • Low" : "Kumanda • Düşük Pil"; }
                                else { padBarPct = 10; padPctText = isEn ? "10%" : "%10"; padDetail = isEn ? "Controller • Critical" : "Kumanda • Çok Düşük!"; }
                            }
                            else
                            {
                                // XInput BATTERY_TYPE_WIRED (1) or DISCONNECTED (0): 2.4GHz dongles & 3rd-party BT 045E:02FD clones do not report battery %
                                padHasBatteryPct = false;
                                padBarPct = 0;
                                padCharging = false;
                                padPctText = isEn ? "Active" : "Açık";
                                if (padTrans == "Bluetooth")
                                    padDetail = isEn ? "Controller • Bluetooth" : "Kumanda • Bluetooth";
                                else if (padTrans == "2.4GHz")
                                    padDetail = isEn ? "Controller • 2.4GHz" : "Kumanda • 2.4GHz";
                                else
                                    padDetail = (batType == 1)
                                        ? (isEn ? "Controller • USB / 2.4GHz" : "Kumanda • USB / 2.4GHz")
                                        : (isEn ? "Controller • Connected" : "Kumanda • Bağlı");
                            }
                            break;
                        }
                    }
                }
                catch { }

                if (!padConnected)
                {
                    try
                    {
                        int numDevs = Math.Min(16, joyGetNumDevs());
                        for (int i = 0; i < numDevs; i++)
                        {
                            JOYINFOEX ji = new JOYINFOEX();
                            ji.dwSize = Marshal.SizeOf(typeof(JOYINFOEX));
                            ji.dwFlags = 0xFF;
                            if (joyGetPosEx(i, ref ji) == 0)
                            {
                                padConnected = true;
                                padHasBatteryPct = false;
                                padBarPct = 0;
                                padCharging = false;
                                padPctText = isEn ? "Active" : "Açık";
                                padDetail = isEn ? "Controller • Wireless" : "Kumanda • Kablosuz";
                                break;
                            }
                        }
                    }
                    catch { }
                }

                if (padConnected && (!padHasBatteryPct || padBarPct > 0))
                {
                    results.Add(new WirelessDeviceReading
                    {
                        IdKey = "GAMEPAD_0",
                        Icon = "🎮",
                        Name = isEn ? "Wireless Controller" : "Kablosuz Kumanda",
                        Detail = padDetail,
                        PctText = padPctText,
                        BarPct = padHasBatteryPct ? padBarPct : 0,
                        HasBatteryPct = padHasBatteryPct,
                        IsCharging = padCharging
                    });
                }
            }

            return results;
        }
    }

    public class ClipboardEntry
    {
        public string Text { get; set; }
        public string Time { get; set; }
    }

    public class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("shcore.dll")]
        private static extern int SetProcessDpiAwareness(int value);

        [STAThread]
        public static void Main(string[] args)
        {
            // Multi-core background JIT profile for faster cold-boot launches
            try
            {
                System.Runtime.ProfileOptimization.SetProfileRoot(AppDomain.CurrentDomain.BaseDirectory);
                System.Runtime.ProfileOptimization.StartProfile("OpenWidget.jit.profile");
            }
            catch { }

            // Force Per-Monitor High-DPI Crisp Rendering on 2K / 4K monitors
            try { SetProcessDpiAwareness(2); }
            catch { try { SetProcessDPIAware(); } catch { } }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "OpenWidget_Desktop_Singleton_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }
                Application app = new Application();
                MainWindow win = new MainWindow();
                app.Run(win);
            }
        }
    }

    internal static class MonitorDdcNative
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int left, top, right, bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szPhysicalMonitorDescription;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct LUID
        {
            public uint LowPart;
            public int HighPart;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public uint refreshRateNumerator;
            public uint refreshRateDenominator;
            public uint scanLineOrdering;
            public int targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_MODE_INFO
        {
            public uint infoType;
            public uint id;
            public LUID adapterId;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
            public byte[] data;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public int type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public uint outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string monitorDevicePath;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_SDR_WHITE_LEVEL
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint SDRWhiteLevel;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_SET_SDR_WHITE_LEVEL
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint SDRWhiteLevel;
            public byte finalValue;
            public byte pad1;
            public byte pad2;
            public byte pad3;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value;
            public int colorEncoding;
            public uint bitsPerColorChannel;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint value;
            public int colorEncoding;
            public uint bitsPerColorChannel;
            public int activeColorMode; // 0 = SDR, 1 = WCG, 2 = HDR
        }

        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [DllImport("user32.dll")]
        public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        [DllImport("user32.dll")]
        public static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        public static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, [Out] DISPLAYCONFIG_PATH_INFO[] pathArray, ref uint numModeInfoArrayElements, [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, IntPtr currentTopologyId);

        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME requestPacket);

        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SDR_WHITE_LEVEL requestPacket);

        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO requestPacket);

        [DllImport("user32.dll")]
        public static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2 requestPacket);

        [DllImport("user32.dll")]
        public static extern int DisplayConfigSetDeviceInfo(ref DISPLAYCONFIG_SET_SDR_WHITE_LEVEL setPacket);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint pdwNumberOfPhysicalMonitors);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool GetMonitorBrightness(IntPtr hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool SetMonitorBrightness(IntPtr hMonitor, uint dwNewBrightness);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr hMonitor, byte bVCPCode, out uint pvct, out uint pdwCurrentValue, out uint pdwMaximumValue);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool SetVCPFeature(IntPtr hMonitor, byte bVCPCode, uint dwNewValue);

        [DllImport("dxva2.dll", SetLastError = true)]
        public static extern bool DestroyPhysicalMonitor(IntPtr hMonitor);

        public class WmiBrightnessInfo
        {
            public string InstanceName;
            public int CurrentBrightness;
        }

        public static List<WmiBrightnessInfo> QueryWmiBrightnessDisplays()
        {
            List<WmiBrightnessInfo> list = new List<WmiBrightnessInfo>();
            try
            {
                ManagementScope scope = new ManagementScope(@"\\.\root\wmi");
                SelectQuery query = new SelectQuery("SELECT InstanceName, CurrentBrightness FROM WmiMonitorBrightness");
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(scope, query))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    foreach (ManagementBaseObject obj in results)
                    {
                        using (obj)
                        {
                            string inst = obj["InstanceName"] as string ?? "";
                            int cur = 60;
                            if (obj["CurrentBrightness"] != null)
                            {
                                cur = Math.Max(0, Math.Min(100, Convert.ToInt32(obj["CurrentBrightness"])));
                            }
                            list.Add(new WmiBrightnessInfo { InstanceName = inst, CurrentBrightness = cur });
                        }
                    }
                }
            }
            catch { }
            return list;
        }

        public static bool SetWmiBrightness(string instanceName, int targetPct)
        {
            int clamped = Math.Max(0, Math.Min(100, targetPct));
            try
            {
                ManagementScope scope = new ManagementScope(@"\\.\root\wmi");
                SelectQuery query = new SelectQuery("WmiMonitorBrightnessMethods");
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(scope, query))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    ManagementObject fallbackObj = null;
                    try
                    {
                        foreach (ManagementObject mObj in results)
                        {
                            string inst = mObj["InstanceName"] as string ?? "";
                            if (string.IsNullOrEmpty(instanceName) || string.Equals(inst, instanceName, StringComparison.OrdinalIgnoreCase))
                            {
                                mObj.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)clamped });
                                mObj.Dispose();
                                return true;
                            }
                            if (fallbackObj == null) fallbackObj = mObj;
                            else mObj.Dispose();
                        }
                        if (fallbackObj != null)
                        {
                            fallbackObj.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)clamped });
                            return true;
                        }
                    }
                    finally
                    {
                        if (fallbackObj != null) fallbackObj.Dispose();
                    }
                }
            }
            catch { }
            return false;
        }
    }

    internal class PhysicalMonitorSlot
    {
        public IntPtr Handle = IntPtr.Zero;
        public MonitorDdcNative.LUID AdapterId;
        public uint TargetId = 0;
        public bool HdrSdrMode = false;
        public bool UseWmiBrightness = false;
        public string WmiInstanceName = "";
        public string GdiDeviceName = "";
        public bool PreferHighLevelDdc = false;
        public uint MinVal = 0;
        public uint MaxVal = 100;
        public string RawModel = "";
        public string FriendlyName = "Monitör";
        public bool IsPrimary = false;
        public int CurrentBrightness = 60;
        public int PendingBrightness = -1;
        public int WorkerBusy = 0;
    }

    public class MainWindow : Window
    {
        // Win32 Interop
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out MonitorDdcNative.RECT lpRect);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);
        private const int SW_HIDE = 0;
        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();
        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, StringBuilder pvParam, uint fWinIni);
        private const uint SPI_GETDESKWALLPAPER = 0x0073;
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, int dwFlags, StringBuilder lpExeName, ref int lpdwSize);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint lpExitCode);

        [StructLayout(LayoutKind.Sequential)]
        private struct WIN32_POINT
        {
            public int X;
            public int Y;
        }
        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out WIN32_POINT lpPoint);
        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(WIN32_POINT pt);
        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(WIN32_POINT pt, uint dwFlags);
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);
        private delegate void WinEventDelegate(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);
        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);
        [DllImport("user32.dll")]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        private const uint GA_ROOT = 2;
        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const int DWMWA_CLOAKED = 14;
        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint STILL_ACTIVE = 259;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
            public MEMORYSTATUSEX() { this.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)); }
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        private const int GWL_EXSTYLE = -20;
        private const int GWLP_HWNDPARENT = -8;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int HOTKEY_ID_MIC = 9001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint VK_M = 0x4D;
        private const uint WM_NCLBUTTONDOWN = 0x00A1;
        private const int HT_CAPTION = 0x02;
        private const int WM_CLIPBOARDUPDATE = 0x031D;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
        private const int WS_EX_TOPMOST = 0x00000008;
        private const uint GW_HWNDPREV = 3;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const int SW_SHOWNOACTIVATE = 4;

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPOS
        {
            public IntPtr hwnd;
            public IntPtr hwndInsertAfter;
            public int x;
            public int y;
            public int cx;
            public int cy;
            public uint flags;
        }

        private bool userHidden = false;
        private bool isDesktopForeground = false;
        private bool isWinDShowDesktop = false;
        private IntPtr activeDesktopMonitor = IntPtr.Zero;
        private bool mainDesktopElevated = false;
        private bool calDesktopElevated = false;
        private bool timerDesktopElevated = false;
        private bool todoDesktopElevated = false;
        private uint ownProcessId = 0;
        private WinEventDelegate fgWinEventDelegate;
        private IntPtr fgWinEventHook = IntPtr.Zero;
        private IntPtr cachedMainHwnd = IntPtr.Zero;
        private IntPtr cachedCalHwnd = IntPtr.Zero;
        private IntPtr cachedTimerHwnd = IntPtr.Zero;
        private IntPtr lastVerifiedFgHwnd = IntPtr.Zero;
        private readonly StringBuilder fgClassBuilder = new StringBuilder(64);
        private readonly StringBuilder zWalkClassBuilder = new StringBuilder(64);
        private DispatcherTimer saveSettingsDebounceTimer;

        // Theme & Settings State
        private string settingsFilePath;
        private string accentColorHex = "#E2925C";
        private string surfaceTintHex = ""; // "" = Auto from accentColorHex
        private string textColorHex = ""; // "" = Auto theme-harmonized crisp white
        private int bgOpacityPercent = 88;
        private bool isDraggable = false;
        private double savedFreeWidth = 375;
        private double savedFreeHeight = 760;
        private double savedLeft = double.NaN;
        private double savedTop = double.NaN;
        private bool isWindowInitialized = false;
        private bool hasSavedDimensions = false;
        private bool isCalWindowInitialized = false;
        private bool isTimerWindowInitialized = false;

        // WiZ Smart Bulb State (Reusable Single UdpClient)
        private string bulbIp = "192.168.0.132";
        private bool bulbOn = true;
        private int bulbDimming = 50;
        private int bulbTemp = 2700;
        private bool bulbIsCustomColor = false;
        private string bulbCustomColorHex = "#FF7A2E";
        private bool isUpdatingBulbUi = false;
        private DateTime lastBulbCommandSent = DateTime.MinValue;
        private UdpClient sharedUdpClient;
        private readonly object udpLock = new object();

        // Audio / Tray State (Cached Single COM Endpoint to prevent Handle Leaks)
        private bool isMicMuted = false;
        private IAudioEndpointVolume cachedMicVolumeConsole;
        private IAudioEndpointVolume cachedMicVolumeComm;
        private System.Windows.Forms.NotifyIcon trayIcon;
        private System.Drawing.Icon iconMicUnmuted;
        private System.Drawing.Icon iconMicMuted;
        private System.Windows.Forms.ToolStripMenuItem trayMuteItem;
        private System.Windows.Forms.ToolStripMenuItem trayLockItem;
        private Window settingsWindow;

        // Telemetry Counters & Direct NVML Handle
        private PerformanceCounter cpuCounter;
        private bool nvmlInitialized = false;
        private IntPtr nvmlDeviceHandle = IntPtr.Zero;
        private Ping sharedPing;
        private MEMORYSTATUSEX sharedMemStatus = new MEMORYSTATUSEX();
        private DriveInfo driveC;
        private DriveInfo driveD;

        private List<double> cpuHistory = new List<double>(20);
        private List<double> gpuHistory = new List<double>(20);
        private NetworkInterface[] cachedActiveNics = null;
        private int telemetryTickCounter = 0;
        private long lastBytesRecv = 0;
        private long lastBytesSent = 0;
        private DateTime lastNetTime = DateTime.Now;
        private double lastPingMs = 9;
        private double cpuTemp = 48;
        private string gpuModelName = "RTX 5070";
        private double gpuTemp = 49;
        private double gpuLoad = 0;
        private double vramUsedGb = 2.1;
        private double vramTotalGb = 12.0;

        // Clipboard History
        private List<ClipboardEntry> clipboardHistory = new List<ClipboardEntry>();
        private string lastClipboardText = "";

        // Dynamic Theme UI References
        private Border outerBorder;
        private List<Border> glassCards = new List<Border>();
        private List<Border> subBoxes = new List<Border>();
        private List<TextBlock> accentTextBlocks = new List<TextBlock>();
        private List<Polyline> accentSparklines = new List<Polyline>();
        private List<Border> accentBarFills = new List<Border>();
        private readonly List<Button> themedSubButtons = new List<Button>();
        private readonly List<Border> themedTrackBorders = new List<Border>();
        private Border timerDialCard;
        private Border timerHeatmapBorder;
        private readonly List<Border> timerStatCards = new List<Border>();
        private Border calVerticalDivider;
        private Border todoBadgeBg;
        private Border todoEmptyCard;
        private Border weatherIconBox;
        private Border resizeGripIndicator;
        private WindowChrome windowChrome;

        // Specific UI Elements
        private TextBlock txtClockAndUptime;
        private Button btnLockDrag;
        private Button btnSettingsHeader;
        private Button btnMicHeader;
        private TextBlock txtMicHeaderIcon;

        // Weather UI
        private TextBlock txtLocationBadge;
        private TextBlock txtWeatherTemp;
        private TextBlock txtWeatherDesc;
        private TextBlock txtWeatherFeels;
        private TextBlock txtWeatherMainIcon;
        private TextBlock txtWeatherHumidity;
        private TextBlock txtWeatherWind;
        private TextBlock txtWeatherRain;
        private TextBlock[] txtDayNames = new TextBlock[3];
        private TextBlock[] txtDayIcons = new TextBlock[3];
        private TextBlock[] txtDayTemps = new TextBlock[3];

        // Smart Bulb UI
        private Border bulbStatusDot;
        private TextBlock txtBulbStatus;
        private Button btnBulbPower;
        private TextBlock txtBulbPercent;
        private Slider sliderBulbDim;
        private Border sliderTrackContainer;
        private Button[] btnScenes = new Button[4];
        private Border bulbCustomColorDot;
        private StackPanel panelBulbCustomSpectrum;
        private TextBlock txtBulbCustomHexLabel;
        private Border bulbSpectrumPreviewSwatch;
        private Action<string> syncBulbSpectrumPosition;

        // Monitor DDC/CI Brightness UI & State (Replaces Twinkle Tray with zero RAM overhead)
        private readonly List<PhysicalMonitorSlot> monitorSlots = new List<PhysicalMonitorSlot>();
        private readonly object monitorHandleLock = new object();
        private readonly object monitorRefreshLock = new object();
        private CancellationTokenSource monitorRefreshCts;
        private EventHandler displaySettingsChangedHandler;
        private PowerModeChangedEventHandler powerModeChangedHandler;
        private bool monitorLinkSync = false;
        private bool isUpdatingMonitorUi = false;
        private Border monitorCard;
        private Button btnMonitorLink;
        private TextBlock[] txtMonitorNames = new TextBlock[2];
        private TextBlock[] txtMonitorPercents = new TextBlock[2];
        private Slider[] sliderMonitors = new Slider[2];
        private Border[] monitorSliderContainers = new Border[2];
        private Grid[] rowMonitors = new Grid[2];

        // Wireless Peripherals Battery UI & State (Auto-Detects Mouse, Keyboard, Headset, Controller)
        private class WirelessRowUi
        {
            public Grid Row;
            public TextBlock Label;
            public TextBlock Detail;
            public Border Fill;
            public TextBlock Pct;
            public bool IsCharging;
            public int BarPct;
            public bool HasBatteryPct = true;
        }
        private Grid wirelessHeaderGrid;
        private StackPanel panelWirelessContent;
        private readonly Dictionary<string, WirelessRowUi> wirelessRowCache = new Dictionary<string, WirelessRowUi>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> wirelessLastPcts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> wirelessLastHz = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private int lastWirelessCount = 0;
        private int wirelessPollingBusy = 0;

        // Telemetry UI
        private StackPanel panelTelemetryContent;
        private Grid rowTeleCpu;
        private Grid rowTeleRam;
        private Grid rowTeleGpu;
        private Grid rowTeleVram;
        private Grid rowTeleNet;
        private Grid rowTeleDiskC;
        private Grid rowTeleDiskD;
        private TextBlock txtCpuDetail;
        private TextBlock txtCpuPct;
        private Polyline sparkCpu;
        private TextBlock txtRamDetail;
        private TextBlock txtRamPct;
        private Border barRamFill;
        private TextBlock txtGpuDetail;
        private TextBlock txtGpuPct;
        private Polyline sparkGpu;
        private TextBlock txtVramDetail;
        private TextBlock txtVramPct;
        private Border barVramFill;
        private TextBlock txtNetSpeed;
        private TextBlock txtNetBadge;
        private TextBlock txtNetPing;
        private TextBlock txtDiskCDetail;
        private TextBlock txtDiskCPct;
        private Border barDiskCFill;
        private TextBlock txtDiskDDetail;
        private TextBlock txtDiskDPct;
        private Border barDiskDFill;

        // Layout Order & Visibility State
        private List<string> sectionOrder = new List<string> { "weather", "bulb", "monitors", "wireless", "telemetry", "clipboard" };
        private bool showSecWeather = true;
        private bool showSecBulb = true;
        private bool showSecMonitors = true;
        private bool showSecWireless = true;
        private bool showSecTelemetry = true;
        private bool showSecClipboard = true;
        private bool showTeleCpu = true;
        private bool showTeleRam = true;
        private bool showTeleGpu = true;
        private bool showTeleVram = true;
        private bool showTeleNet = true;
        private bool showTeleDisks = true;
        private bool anyWirelessDeviceActive = true;
        private int currentSettingsTab = 0;

        // Standalone Google Calendar Widget (Apple Calendar iOS Style Desktop Companion)
        private bool showCalendarWidget = true;
        private double savedCalWidth = 468;
        private double savedCalHeight = 258;
        private double savedCalLeft = double.NaN;
        private double savedCalTop = double.NaN;
        private string calendarSecretIcalUrl = "";
        private Window calendarWindow;
        private Border calOuterBorder;
        private WindowChrome calWindowChrome;
        private Border calResizeGrip;
        private Button btnCalLockDrag;
        private TextBlock txtCalDayOfWeekHeader;
        private TextBlock txtCalBigDayNum;
        private TextBlock txtCalMonthYearLabel;
        private StackPanel calMiniMonthGrid;
        private TextBlock txtCalRightScheduleTitle;
        private ScrollViewer calEventsScroll;
        private StackPanel calEventsListPanel;
        private Border calQuickAddPanel;
        private TextBox txtCalQuickTitle;
        private TextBox txtCalQuickTime;
        private TextBox txtCalQuickLoc;
        private DateTime calDisplayedMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
        private DateTime calSelectedDate = DateTime.Today;
        private readonly List<CalendarEventItem> allCalendarEvents = new List<CalendarEventItem>();
        private Dictionary<DateTime, byte> calEventDotsByDate = new Dictionary<DateTime, byte>();
        private int calEventsVersion = 0;
        private string lastLeftColumnSignature = "";
        private string lastRightScheduleSignature = "";
        private DateTime lastCalDatWriteUtc = DateTime.MinValue;
        private DateTime lastCustomDatWriteUtc = DateTime.MinValue;
        private readonly object calEventsLock = new object();
        private System.Windows.Forms.ToolStripMenuItem trayCalendarItem;

        // Standalone Timer Widget (Modes, Pomodoro, Daily Study/Game/PC Tracker & GitHub Activity Heatmap)
        private bool showTimerWidget = true;
        private double savedTimerWidth = 540;
        private double savedTimerHeight = 310;
        private double savedTimerLeft = double.NaN;
        private double savedTimerTop = double.NaN;
        private int timerCurrentMode = 0; // 0 = Default, 1 = Eğlence (Oyun) Modu, 2 = Ders (Pomodoro) Modu, 3 = İş Modu
        private bool defaultTimerIsRunning = false;
        private int defaultTimerSeconds = 0;
        private bool gameTimerIsRunning = false;
        private int pomoFocusMinutes = 25;
        private int pomoBreakMinutes = 5;
        private bool pomoIsRunning = false;
        private bool pomoIsBreakPhase = false;
        private int pomoRemainingSeconds = 25 * 60;
        private int timerGameSessionSeconds = 0;
        private int timerSaveTickCounter = 0;
        private bool syncActivityToSite = true;
        private int timerCloudSyncTickCounter = 885;
        private int cloudActivitySyncBusy = 0;
        private string lastCloudSyncedSignature = null;
        private string cachedGithubSyncToken = null;
        private DateTime activeTrackingDate = DateTime.Today;
        private string activityDataFilePath;
        private string lastSavedActivityPayload = null;
        private static readonly object atomicFileIoLock = new object();
        private Window timerWindow;
        private Border timerOuterBorder;
        private WindowChrome timerWindowChrome;
        private Border timerResizeGrip;
        private Button btnTimerLockDrag;
        private Button btnTimerJournalAdd;
        private Button[] btnTimerModes = new Button[3];
        private Border timerPomoSettingsPopup;
        private TextBlock txtTimerDialPhase;
        private TextBlock txtTimerDialCenter;
        private TextBlock txtTimerDialSub;
        private TextBlock txtPomoFocusSettingVal;
        private TextBlock txtPomoBreakSettingVal;
        private Border timerDialInnerCircle;
        private Line[] timerDialTicks = new Line[24];
        private Button btnPomoPlayPause;
        private TextBlock txtPomoPlayPauseIcon;
        private Button btnPomoReset;
        private TextBlock txtTodayStudyVal;
        private TextBlock txtTodayGameVal;
        private TextBlock txtTodayPcVal;
        private Grid timerHeatmapHost;
        private Canvas timerHeatmapCanvas;
        private int lastHeatmapLayoutWidth = 0;
        private int lastHeatmapLayoutHeight = 0;
        private readonly List<Border> heatmapCellPool = new List<Border>(400);
        private readonly List<TextBlock> heatmapMonthPool = new List<TextBlock>(16);
        private string lastPlayBtnBrushKey = "";
        private Brush cachedPlayBtnBg = null;
        private Brush cachedPlayBtnBd = null;
        private int lastRenderedLitTicks = -1;
        private string lastRenderedTickHex = "";
        private Border todayHeatmapCell;
        private Brush[] cachedHeatmapTierBrushes = new Brush[6];
        private string cachedHeatmapAccentHex = "";
        private DispatcherTimer timerWidgetTickTimer;
        private System.Windows.Forms.ToolStripMenuItem trayTimerItem;
        private readonly Dictionary<DateTime, DailyActivityRecord> activityByDate = new Dictionary<DateTime, DailyActivityRecord>();
        private uint activeGamePid = 0;
        private string activeGameName = "";
        private uint lastCheckedNonGamePid = 0;
        private bool lastCheckedWasJava = false;
        private int autoGameCheckTick = 0;
        private readonly StringBuilder procPathSb = new StringBuilder(512);
        private readonly StringBuilder windowTitleSb = new StringBuilder(256);

        // Taskbar Wireless Devices Battery Overlay
        private bool showTaskbarDevices = true;
        private Window taskbarDevicesWindow;
        private IntPtr cachedTaskbarOverlayHwnd = IntPtr.Zero;
        private StackPanel taskbarDevicesPanel;
        private System.Windows.Forms.ToolStripMenuItem trayTaskbarDevicesItem;
        private string lastTaskbarDevicesSignature = "";
        private int lastTaskbarOverlayX = int.MinValue;
        private int lastTaskbarOverlayY = int.MinValue;
        private int lastTaskbarOverlayW = int.MinValue;
        private bool taskbarOverlayHiddenByFullscreen = false;
        private bool notifyLowBattery = true;
        private readonly HashSet<string> lowBatteryNotifiedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private struct TaskbarDeviceItem { public string Kind; public string Name; public int Pct; public string Detail; public bool IsCharging; }
        private readonly List<TaskbarDeviceItem> latestTaskbarDevices = new List<TaskbarDeviceItem>();

        // Custom Timer Mode Colors & Settings / Detailed View / Journal Windows
        private string timerStudyColorHex = "#2EA043";
        private string timerWorkColorHex = "#1D4ED8";
        private string timerGameColorHex = "#A78BFA";
        private Border timerStudyStatBar;
        private Border timerGameStatBar;
        private Border timerPcStatBar;
        private Window timerSettingsWindow;
        private Window timerDetailedWindow;
        private Window dailyJournalWindow;
        private Action refreshTimerSettingsPreviewAction;
        private Action refreshTimerDetailedViewAction;

        // Standalone Smart To-Do List Widget & History
        private int todoWidgetMode = 0; // 0 = Akıllı (Görev varken), 1 = Her zaman açık, 2 = Kapalı
        private string todoColorUrgentHex = "#EF4444";
        private string todoColorNormalHex = "#22C55E";
        private string todoColorSomedayHex = "#38BDF8";
        private double savedTodoLeft = double.NaN;
        private double savedTodoTop = double.NaN;
        private double savedTodoWidth = 296.0;
        private double savedTodoHeight = 220.0;
        private bool isTodoWindowInitialized = false;
        private bool todoUserResizedHeight = false;
        private IntPtr cachedTodoHwnd = IntPtr.Zero;
        private Window todoWindow;
        private WindowChrome todoWindowChrome;
        private Border todoOuterBorder;
        private Border todoResizeGrip;
        private TextBlock txtTodoCountBadge;
        private Button btnTodoLockDrag;
        private ScrollViewer todoListScroll;
        private StackPanel todoListPanel;
        private Window todoEditorWindow;
        private Window colorPickerWindow;
        private Action refreshTodoEditorAction;
        private Popup timerQuickAddPopup;
        private System.Windows.Forms.ToolStripMenuItem trayTodoItem;
        private string todoDataFilePath;
        private string lastSavedTodoPayload = null;
        private readonly List<TodoItem> todoItems = new List<TodoItem>();
        private readonly Dictionary<DateTime, List<TodoItem>> completedTodosByDate = new Dictionary<DateTime, List<TodoItem>>();

        private class TodoItem
        {
            public string Id;
            public string Text;
            public int Priority; // 0 = Acil, 1 = Yapılacaklar, 2 = Bi ara yapılacaklar
            public long CreatedTicks; // DateTime.UtcNow.Ticks (FIFO within same priority)
            public bool IsCompleted;
            public long CompletedTicks; // DateTime.UtcNow.Ticks (0 if active)
        }

        private static readonly HashSet<string> ExcludedNonGameExes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "explorer", "searchhost", "searchapp", "shellexperiencehost", "startmenuexperiencehost",
            "textinputhost", "applicationframehost", "systemsettings", "taskmgr", "dwm", "csrss", "svchost",
            "lockapp", "snippingtool", "screenclippinghost", "mspaint", "notepad", "calc", "calculatorapp",
            "cmd", "powershell", "pwsh", "windowsterminal", "conhost", "regedit", "mmc", "control", "msiexec", "rundll32",
            "chrome", "msedge", "firefox", "opera", "opera_gx", "brave", "vivaldi",
            "discord", "discordptb", "discordcanary", "spotify", "vlc", "mpv", "potplayermini64",
            "telegram", "whatsapp", "teams", "ms-teams", "slack", "zoom",
            "code", "devenv", "rider64", "idea64", "pycharm64", "clion64", "sublime_text", "notepad++",
            "openwidget", "wallpaper32", "wallpaper64", "ui32", "obs64", "obs32", "sharex", "nvidia overlay", "geforceexperience",
            "steam", "steamwebhelper", "steamservice", "gameoverlayui", "epicgameslauncher", "epicwebhelper",
            "eosoverlayrenderer-win64-shipping", "riotclientservices", "riotclientux", "riotclientuxrender", "riotclientelectron",
            "battle.net", "agent", "eaapp", "eadesktop", "eabackgroundservice", "ealocalhostsvc", "origin",
            "ubisoftconnect", "upc", "ubisoftgamelauncher", "galaxyclient", "xboxpcapp", "gamingservices",
            "curseforge", "overwolf", "overwolfbrowser", "modrinth app", "prismlauncher", "multimc", "tlauncher",
            "vgc", "vgtray", "easyanticheat", "easyanticheat_eos"
        };

        private static readonly Dictionary<string, string> KnownGameFriendlyNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "cs2", "Counter-Strike 2" },
            { "csgo", "CS:GO" },
            { "valorant", "VALORANT" },
            { "valorant-win64-shipping", "VALORANT" },
            { "league of legends", "League of Legends" },
            { "r5apex", "Apex Legends" },
            { "r5apex_dx12", "Apex Legends" },
            { "eldenring", "ELDEN RING" },
            { "gta5", "GTA V" },
            { "gta5_enhanced", "GTA V" },
            { "playgtav", "GTA V" },
            { "rdr2", "Red Dead Redemption 2" },
            { "cyberpunk2077", "Cyberpunk 2077" },
            { "witcher3", "The Witcher 3" },
            { "fortniteclient-win64-shipping", "Fortnite" },
            { "overwatch", "Overwatch 2" },
            { "dota2", "Dota 2" },
            { "rocketleague", "Rocket League" },
            { "tslgame", "PUBG" },
            { "bg3", "Baldur's Gate 3" },
            { "bg3_dx11", "Baldur's Gate 3" },
            { "fc24", "EA FC 24" },
            { "fc25", "EA FC 25" },
            { "forzahorizon5", "Forza Horizon 5" },
            { "eurotrucks2", "Euro Truck Sim 2" },
            { "amtrucks", "American Truck Sim" },
            { "rustclient", "Rust" },
            { "deadbydaylight-win64-shipping", "Dead by Daylight" },
            { "genshinimpact", "Genshin Impact" },
            { "starrail", "Honkai: Star Rail" },
            { "palworld-win64-shipping", "Palworld" },
            { "helldivers2", "HELLDIVERS 2" },
            { "marvel-win64-shipping", "Marvel Rivals" },
            { "marvelrivals-win64-shipping", "Marvel Rivals" },
            { "b1-win64-shipping", "Black Myth: Wukong" },
            { "pathofexile", "Path of Exile" },
            { "pathofexile_x64", "Path of Exile" },
            { "pathofexile2", "Path of Exile 2" },
            { "pathofexile2steam", "Path of Exile 2" },
            { "escapefromtarkov", "Escape from Tarkov" },
            { "rainbowsix", "Rainbow Six Siege" },
            { "rainbowsix_vulkan", "Rainbow Six Siege" },
            { "rainbowsix_be", "Rainbow Six Siege" },
            { "robloxplayerbeta", "Roblox" },
            { "minecraft.windows", "Minecraft Bedrock" },
            { "stardew valley", "Stardew Valley" },
            { "hades", "Hades" },
            { "hades2", "Hades II" },
            { "hollow_knight", "Hollow Knight" },
            { "terraria", "Terraria" },
            { "factorio", "Factorio" },
            { "factorygame-win64-shipping", "Satisfactory" },
            { "factorygamesteam-win64-shipping", "Satisfactory" },
            { "valheim", "Valheim" },
            { "sekiro", "Sekiro" },
            { "darksoulsiii", "Dark Souls III" },
            { "l4d2", "Left 4 Dead 2" },
            { "left4dead2", "Left 4 Dead 2" },
            { "tf_win64", "Team Fortress 2" },
            { "brawlhalla", "Brawlhalla" },
            { "osu!", "osu!" },
            { "xerogame", "Xero" }
        };

        private class DailyActivityRecord
        {
            public DateTime Date;
            public int StudySeconds;
            public int WorkSeconds;
            public int GameSeconds;
            public int PcSeconds;
            public string JournalNote = "";
            public Dictionary<string, int> GameBreakdown = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        private class CalendarEventItem
        {
            public DateTime Start;
            public DateTime End;
            public bool AllDay;
            public string Source; // "primary", "holiday", "custom", "ical"
            public string ColorHex;
            public string Title;
            public string Location;
            public string Description;
            public string HtmlLink;
            public string RawCustomLine;
        }

        // Section Containers for Dynamic Reordering & Visibility
        private StackPanel modulesHostPanel;
        private StackPanel secContainerWeather;
        private StackPanel secContainerBulb;
        private StackPanel secContainerMonitors;
        private StackPanel secContainerWireless;
        private StackPanel secContainerTelemetry;
        private StackPanel secContainerClipboard;

        // Clipboard UI
        private TextBlock txtClipCount;
        private StackPanel panelClipItems;
        private Popup toastPopup;
        private Border toastBorder;
        private TextBlock txtToastMessage;
        private DispatcherTimer toastTimer;

        public MainWindow()
        {
            settingsFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.cfg");
            LoadSettings();
            UpdateAppThemeResources();

            for (int i = 0; i < 20; i++)
            {
                cpuHistory.Add(8);
                gpuHistory.Add(2);
            }

            try
            {
                sharedUdpClient = new UdpClient();
                sharedUdpClient.EnableBroadcast = true;
                sharedUdpClient.Client.SendTimeout = 700;
                sharedUdpClient.Client.ReceiveTimeout = 700;
            }
            catch { }

            try { sharedPing = new Ping(); } catch { }
            try { driveC = new DriveInfo("C:\\"); } catch { }
            try { driveD = new DriveInfo("D:\\"); } catch { }

            InitializeWindowProps();
            BuildUserInterface();
            ApplyTheme(accentColorHex, bgOpacityPercent);
            InitializeTrayAndAudio();
            InitializeTimers();
        }

        private static bool IsValidTextFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                FileInfo fi = new FileInfo(path);
                if (fi.Length <= 0) return false;
                int checkLen = (int)Math.Min(fi.Length, 512);
                byte[] buf = new byte[checkLen];
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    int read = fs.Read(buf, 0, checkLen);
                    if (read <= 0) return false;
                    bool hasNonWhitespace = false;
                    for (int i = 0; i < read; i++)
                    {
                        byte b = buf[i];
                        if (b == 0) return false; // NUL byte indicates NTFS crash truncation / corruption
                        if (b != (byte)' ' && b != (byte)'\t' && b != (byte)'\r' && b != (byte)'\n')
                            hasNonWhitespace = true;
                    }
                    return hasNonWhitespace;
                }
            }
            catch { return false; }
        }

        private static void WriteAllTextAtomic(string path, string content, Encoding encoding)
        {
            if (string.IsNullOrEmpty(path)) return;
            lock (atomicFileIoLock)
            {
                string tmpPath = path + ".tmp";
                string bakPath = path + ".bak";
                byte[] data = (encoding ?? new UTF8Encoding(false)).GetBytes(content ?? "");

                // 1. Write to temp file with WriteThrough + Flush(true) so bytes reach physical disk before rename
                using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
                {
                    if (data.Length > 0) fs.Write(data, 0, data.Length);
                    fs.Flush(true);
                }

                // 2. Atomically replace target while preserving previous healthy version as .bak
                bool targetExists = File.Exists(path);
                if (targetExists)
                {
                    bool targetHealthy = IsValidTextFile(path);
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        try
                        {
                            if (targetHealthy)
                            {
                                // ReplaceFileW atomically rotates path -> bakPath and tmpPath -> path
                                File.Replace(tmpPath, path, bakPath, true);
                            }
                            else
                            {
                                // Do not overwrite a potentially healthy .bak with a corrupted target
                                File.Copy(tmpPath, path, true);
                                try { File.Delete(tmpPath); } catch { }
                            }
                            return;
                        }
                        catch (IOException)
                        {
                            if (attempt < 2) System.Threading.Thread.Sleep(25);
                        }
                        catch (UnauthorizedAccessException)
                        {
                            if (attempt < 2) System.Threading.Thread.Sleep(25);
                        }
                    }

                    // Fallback if File.Replace is blocked by AV/lock
                    if (targetHealthy)
                    {
                        try { File.Copy(path, bakPath, true); } catch { }
                    }
                    File.Copy(tmpPath, path, true);
                    try { File.Delete(tmpPath); } catch { }
                }
                else
                {
                    File.Move(tmpPath, path);
                    try
                    {
                        if (!File.Exists(bakPath)) File.Copy(path, bakPath, false);
                    }
                    catch { }
                }
            }
        }

        private static string[] ReadAllLinesCrashSafe(string path, Encoding encoding)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Encoding enc = encoding ?? Encoding.UTF8;
            string[] candidates = new string[] { path, path + ".bak", path + ".tmp" };
            for (int i = 0; i < candidates.Length; i++)
            {
                string c = candidates[i];
                if (!IsValidTextFile(c)) continue;
                try
                {
                    string[] lines = File.ReadAllLines(c, enc);
                    if (lines != null && lines.Length > 0)
                    {
                        // If recovered from .bak or .tmp because primary was missing/corrupted, self-heal primary
                        if (i > 0)
                        {
                            try { WriteAllTextAtomic(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, new UTF8Encoding(false)); } catch { }
                        }
                        return lines;
                    }
                }
                catch { }
            }
            return null;
        }

        private void LoadSettings()
        {
            EnsureAutoStart(true);
            try
            {
                string[] settingsLines = ReadAllLinesCrashSafe(settingsFilePath, Encoding.UTF8);
                if (settingsLines != null)
                {
                    foreach (string line in settingsLines)
                    {
                        string[] kv = line.Split('=');
                        if (kv.Length == 2)
                        {
                            string k = kv[0].Trim();
                            string v = kv[1].Trim();
                            if (k == "Accent" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                                accentColorHex = v;
                            else if (k == "BulbColor" && v.StartsWith("#") && v.Length == 7)
                                bulbCustomColorHex = v;
                            else if (k == "MonitorLink")
                                monitorLinkSync = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "Opacity")
                            {
                                int op;
                                if (int.TryParse(v, out op)) bgOpacityPercent = Math.Max(30, Math.Min(100, op));
                            }
                            else if (k == "FreeWidth")
                            {
                                double fw;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out fw))
                                {
                                    savedFreeWidth = Math.Max(330, Math.Min(700, fw));
                                    hasSavedDimensions = true;
                                }
                            }
                            else if (k == "FreeHeight")
                            {
                                double fh;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out fh))
                                {
                                    savedFreeHeight = Math.Max(420, Math.Min(1400, fh));
                                    hasSavedDimensions = true;
                                }
                            }
                            else if (k == "Left")
                            {
                                double l;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out l))
                                    savedLeft = l;
                            }
                            else if (k == "Top")
                            {
                                double t;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out t))
                                    savedTop = t;
                            }
                            else if (k == "SectionOrder" && !string.IsNullOrEmpty(v))
                            {
                                string[] parts = v.Split(',');
                                List<string> valid = new List<string>();
                                string[] allKeys = { "weather", "bulb", "monitors", "wireless", "telemetry", "clipboard" };
                                foreach (string p in parts)
                                {
                                    string clean = p.Trim().ToLowerInvariant();
                                    if (Array.IndexOf(allKeys, clean) >= 0 && !valid.Contains(clean)) valid.Add(clean);
                                }
                                foreach (string ak in allKeys)
                                {
                                    if (!valid.Contains(ak)) valid.Add(ak);
                                }
                                sectionOrder = valid;
                            }
                            else if (k == "ShowWeather") showSecWeather = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowBulb") showSecBulb = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowMonitors") showSecMonitors = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowWireless") showSecWireless = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTelemetry") showSecTelemetry = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowClipboard") showSecClipboard = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTeleCpu") showTeleCpu = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTeleRam") showTeleRam = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTeleGpu") showTeleGpu = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTeleVram") showTeleVram = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTeleNet") showTeleNet = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowTeleDisks") showTeleDisks = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "ShowCalendarWidget") showCalendarWidget = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "CalWidth")
                            {
                                double cw;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out cw))
                                    savedCalWidth = Math.Max(380, Math.Min(900, cw));
                            }
                            else if (k == "CalHeight")
                            {
                                double ch;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out ch))
                                    savedCalHeight = Math.Max(210, Math.Min(800, ch));
                            }
                            else if (k == "CalLeft")
                            {
                                double cl;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out cl))
                                    savedCalLeft = cl;
                            }
                            else if (k == "CalTop")
                            {
                                double ct;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out ct))
                                    savedCalTop = ct;
                            }
                            else if (k == "CalendarIcalUrl")
                            {
                                calendarSecretIcalUrl = v.Trim();
                            }
                            else if (k == "ShowTimerWidget") showTimerWidget = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            else if (k == "TimerWidth")
                            {
                                double tw;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tw))
                                    savedTimerWidth = Math.Max(460, Math.Min(950, tw));
                            }
                            else if (k == "TimerHeight")
                            {
                                double th;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out th))
                                    savedTimerHeight = Math.Max(275, Math.Min(650, th));
                            }
                            else if (k == "TimerLeft")
                            {
                                double tl;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tl))
                                    savedTimerLeft = tl;
                            }
                            else if (k == "TimerTop")
                            {
                                double tt;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tt))
                                    savedTimerTop = tt;
                            }
                            else if (k == "PomoFocusMin")
                            {
                                int pf;
                                if (int.TryParse(v, out pf))
                                {
                                    pomoFocusMinutes = Math.Max(1, Math.Min(180, pf));
                                    pomoRemainingSeconds = pomoFocusMinutes * 60;
                                }
                            }
                            else if (k == "PomoBreakMin")
                            {
                                int pb;
                                if (int.TryParse(v, out pb))
                                    pomoBreakMinutes = Math.Max(1, Math.Min(60, pb));
                            }
                            else if (k == "ShowTaskbarDevices")
                            {
                                showTaskbarDevices = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            }
                            else if (k == "NotifyLowBattery")
                            {
                                notifyLowBattery = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            }
                            else if (k == "SyncActivityToSite")
                            {
                                syncActivityToSite = (v == "1" || v.Equals("true", StringComparison.OrdinalIgnoreCase));
                            }
                            else if (k == "TimerStudyColor" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                            {
                                timerStudyColorHex = v;
                            }
                            else if (k == "TimerWorkColor" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                            {
                                timerWorkColorHex = v;
                            }
                            else if (k == "TimerGameColor" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                            {
                                timerGameColorHex = v;
                            }
                            else if (k == "TodoWidgetMode")
                            {
                                int tm;
                                if (int.TryParse(v, out tm))
                                    todoWidgetMode = Math.Max(0, Math.Min(2, tm));
                            }
                            else if (k == "TodoWidth")
                            {
                                double tdw;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tdw))
                                    savedTodoWidth = Math.Max(240, Math.Min(560, tdw));
                            }
                            else if (k == "TodoHeight")
                            {
                                double tdh;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tdh))
                                    savedTodoHeight = Math.Max(114, Math.Min(680, tdh));
                            }
                            else if (k == "TodoLeft")
                            {
                                double tdl;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tdl))
                                    savedTodoLeft = tdl;
                            }
                            else if (k == "TodoTop")
                            {
                                double tdt;
                                if (double.TryParse(v, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out tdt))
                                    savedTodoTop = tdt;
                            }
                            else if (k == "TodoColorUrgent" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                            {
                                todoColorUrgentHex = v;
                            }
                            else if (k == "TodoColorNormal" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                            {
                                todoColorNormalHex = v;
                            }
                            else if (k == "TodoColorSomeday" && v.StartsWith("#") && (v.Length == 7 || v.Length == 9))
                            {
                                todoColorSomedayHex = v;
                            }
                            else if (k == "SurfaceTintColor")
                            {
                                string st = v.Trim();
                                if (string.IsNullOrEmpty(st) || st.Equals("auto", StringComparison.OrdinalIgnoreCase))
                                    surfaceTintHex = "";
                                else if (st.StartsWith("#") && (st.Length == 7 || st.Length == 9))
                                    surfaceTintHex = st;
                            }
                            else if (k == "TextColor")
                            {
                                string tc = v.Trim();
                                if (string.IsNullOrEmpty(tc) || tc.Equals("auto", StringComparison.OrdinalIgnoreCase))
                                    textColorHex = "";
                                else if (tc.StartsWith("#") && (tc.Length == 7 || tc.Length == 9))
                                    textColorHex = tc;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void SaveSettings()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Accent=" + accentColorHex);
                sb.AppendLine("BulbColor=" + bulbCustomColorHex);
                sb.AppendLine("MonitorLink=" + (monitorLinkSync ? "1" : "0"));
                sb.AppendLine("Opacity=" + bgOpacityPercent);
                sb.AppendLine("FreeWidth=" + savedFreeWidth.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("FreeHeight=" + savedFreeHeight.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedLeft))
                    sb.AppendLine("Left=" + savedLeft.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedTop))
                    sb.AppendLine("Top=" + savedTop.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("SectionOrder=" + string.Join(",", sectionOrder.ToArray()));
                sb.AppendLine("ShowWeather=" + (showSecWeather ? "1" : "0"));
                sb.AppendLine("ShowBulb=" + (showSecBulb ? "1" : "0"));
                sb.AppendLine("ShowMonitors=" + (showSecMonitors ? "1" : "0"));
                sb.AppendLine("ShowWireless=" + (showSecWireless ? "1" : "0"));
                sb.AppendLine("ShowTelemetry=" + (showSecTelemetry ? "1" : "0"));
                sb.AppendLine("ShowClipboard=" + (showSecClipboard ? "1" : "0"));
                sb.AppendLine("ShowTeleCpu=" + (showTeleCpu ? "1" : "0"));
                sb.AppendLine("ShowTeleRam=" + (showTeleRam ? "1" : "0"));
                sb.AppendLine("ShowTeleGpu=" + (showTeleGpu ? "1" : "0"));
                sb.AppendLine("ShowTeleVram=" + (showTeleVram ? "1" : "0"));
                sb.AppendLine("ShowTeleNet=" + (showTeleNet ? "1" : "0"));
                sb.AppendLine("ShowTeleDisks=" + (showTeleDisks ? "1" : "0"));
                sb.AppendLine("ShowCalendarWidget=" + (showCalendarWidget ? "1" : "0"));
                sb.AppendLine("CalWidth=" + savedCalWidth.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("CalHeight=" + savedCalHeight.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedCalLeft))
                    sb.AppendLine("CalLeft=" + savedCalLeft.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedCalTop))
                    sb.AppendLine("CalTop=" + savedCalTop.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!string.IsNullOrEmpty(calendarSecretIcalUrl))
                    sb.AppendLine("CalendarIcalUrl=" + calendarSecretIcalUrl);
                sb.AppendLine("ShowTimerWidget=" + (showTimerWidget ? "1" : "0"));
                sb.AppendLine("TimerWidth=" + savedTimerWidth.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("TimerHeight=" + savedTimerHeight.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedTimerLeft))
                    sb.AppendLine("TimerLeft=" + savedTimerLeft.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedTimerTop))
                    sb.AppendLine("TimerTop=" + savedTimerTop.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("PomoFocusMin=" + pomoFocusMinutes);
                sb.AppendLine("PomoBreakMin=" + pomoBreakMinutes);
                sb.AppendLine("ShowTaskbarDevices=" + (showTaskbarDevices ? "1" : "0"));
                sb.AppendLine("NotifyLowBattery=" + (notifyLowBattery ? "1" : "0"));
                sb.AppendLine("SyncActivityToSite=" + (syncActivityToSite ? "1" : "0"));
                sb.AppendLine("TimerStudyColor=" + timerStudyColorHex);
                sb.AppendLine("TimerWorkColor=" + timerWorkColorHex);
                sb.AppendLine("TimerGameColor=" + timerGameColorHex);
                sb.AppendLine("TodoWidgetMode=" + todoWidgetMode);
                sb.AppendLine("TodoWidth=" + savedTodoWidth.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("TodoHeight=" + savedTodoHeight.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedTodoLeft))
                    sb.AppendLine("TodoLeft=" + savedTodoLeft.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                if (!double.IsNaN(savedTodoTop))
                    sb.AppendLine("TodoTop=" + savedTodoTop.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                sb.AppendLine("TodoColorUrgent=" + todoColorUrgentHex);
                sb.AppendLine("TodoColorNormal=" + todoColorNormalHex);
                sb.AppendLine("TodoColorSomeday=" + todoColorSomedayHex);
                sb.AppendLine("SurfaceTintColor=" + (string.IsNullOrEmpty(surfaceTintHex) ? "" : surfaceTintHex));
                sb.AppendLine("TextColor=" + (string.IsNullOrEmpty(textColorHex) ? "" : textColorHex));
                WriteAllTextAtomic(settingsFilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        private void SaveSettingsDebounced()
        {
            if (!isWindowInitialized) return;
            if (saveSettingsDebounceTimer == null)
            {
                saveSettingsDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
                saveSettingsDebounceTimer.Tick += (s, e) =>
                {
                    saveSettingsDebounceTimer.Stop();
                    SaveSettings();
                    TrimProcessMemory();
                };
            }
            saveSettingsDebounceTimer.Stop();
            saveSettingsDebounceTimer.Start();
        }

        private bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key != null) return key.GetValue("OpenWidget") != null;
                }
            }
            catch { }
            return false;
        }

        private void EnsureAutoStart(bool enable)
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable) key.SetValue("OpenWidget", "\"" + exePath + "\"");
                        else key.DeleteValue("OpenWidget", false);
                    }
                }
                if (enable)
                {
                    // Eliminate Windows 10/11 Explorer 10-second shell startup throttle for Run apps
                    using (RegistryKey serKey = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Serialize"))
                    {
                        if (serKey != null)
                        {
                            serKey.SetValue("StartupDelayInMSec", 0, RegistryValueKind.DWord);
                            serKey.SetValue("WaitForIdleState", 0, RegistryValueKind.DWord);
                        }
                    }
                }
            }
            catch { }
        }

        private static ImageSource cachedWindowIcon;
        private static void TryApplyWindowIcon(Window w)
        {
            try
            {
                if (cachedWindowIcon == null)
                {
                    string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    using (System.Drawing.Icon ico = System.Drawing.Icon.ExtractAssociatedIcon(exePath))
                    {
                        if (ico != null)
                        {
                            ImageSource img = Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                            img.Freeze();
                            cachedWindowIcon = img;
                        }
                    }
                }
                if (cachedWindowIcon != null) w.Icon = cachedWindowIcon;
            }
            catch { }
        }

        private bool IsPositionWithinVirtualDesktop(double left, double top, double width, double height)
        {
            if (double.IsNaN(left) || double.IsNaN(top) || double.IsInfinity(left) || double.IsInfinity(top))
                return false;
            if (left <= -10000 || top <= -10000 || left >= 20000 || top >= 20000)
                return false;

            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            try
            {
                foreach (var scr in System.Windows.Forms.Screen.AllScreens)
                {
                    if (scr.Bounds.Left < vLeft) vLeft = scr.Bounds.Left;
                    if (scr.Bounds.Top < vTop) vTop = scr.Bounds.Top;
                    if (scr.Bounds.Right > vRight) vRight = scr.Bounds.Right;
                    if (scr.Bounds.Bottom > vBottom) vBottom = scr.Bounds.Bottom;
                }
            }
            catch { }

            double w = Math.Max(200, width);
            double h = Math.Max(150, height);
            bool horizOk = (left + w >= vLeft + 60) && (left <= vRight - 60);
            bool vertOk = (top + h >= vTop + 40) && (top <= vBottom - 60);
            return horizOk && vertOk;
        }

        private Rect GetWindowMonitorWorkArea(Window win)
        {
            try
            {
                if (win != null)
                {
                    IntPtr hwnd = new WindowInteropHelper(win).Handle;
                    System.Windows.Forms.Screen scr = hwnd != IntPtr.Zero
                        ? System.Windows.Forms.Screen.FromHandle(hwnd)
                        : System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(
                            (int)Math.Round(double.IsNaN(win.Left) ? 0 : win.Left + (win.Width / 2)),
                            (int)Math.Round(double.IsNaN(win.Top) ? 0 : win.Top + (win.Height / 2))));
                    if (scr != null)
                    {
                        double scaleX = 1.0, scaleY = 1.0;
                        PresentationSource src = PresentationSource.FromVisual(win);
                        if (src != null && src.CompositionTarget != null)
                        {
                            scaleX = src.CompositionTarget.TransformToDevice.M11;
                            scaleY = src.CompositionTarget.TransformToDevice.M22;
                        }
                        if (scaleX <= 0.1) scaleX = 1.0;
                        if (scaleY <= 0.1) scaleY = 1.0;
                        var wa = scr.WorkingArea;
                        return new Rect(wa.Left / scaleX, wa.Top / scaleY, wa.Width / scaleX, wa.Height / scaleY);
                    }
                }
            }
            catch { }
            return SystemParameters.WorkArea;
        }

        private void InitializeWindowProps()
        {
            this.Title = "OpenWidget Desktop";
            TryApplyWindowIcon(this);
            this.MinWidth = 335;
            this.MinHeight = 420;
            this.Width = savedFreeWidth;
            this.Height = savedFreeHeight;

            var workArea = SystemParameters.WorkArea;
            if (IsPositionWithinVirtualDesktop(savedLeft, savedTop, this.Width, this.Height))
            {
                this.Left = savedLeft;
                this.Top = savedTop;
            }
            else
            {
                this.Left = workArea.Right - this.Width - 14;
                this.Top = workArea.Top + 14;
                savedLeft = this.Left;
                savedTop = this.Top;
            }

            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.ResizeMode = ResizeMode.NoResize;
            this.ShowInTaskbar = false;
            this.Topmost = false;

            // Crisp 2K / High-DPI Font & Layout Snapping Properties
            this.UseLayoutRounding = true;
            this.SnapsToDevicePixels = true;
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(this, ClearTypeHint.Enabled);
            this.FontFamily = new FontFamily("Segoe UI");

            windowChrome = new WindowChrome
            {
                CaptionHeight = 0,
                CornerRadius = new CornerRadius(0),
                GlassFrameThickness = new Thickness(0),
                NonClientFrameEdges = NonClientFrameEdges.None,
                ResizeBorderThickness = new Thickness(0)
            };
            WindowChrome.SetWindowChrome(this, windowChrome);

            this.SizeChanged += (s, e) =>
            {
                if (this.ActualWidth >= 335 && this.ActualHeight >= 420)
                {
                    savedFreeWidth = this.ActualWidth;
                    savedFreeHeight = this.ActualHeight;
                    SaveSettingsDebounced();
                }
            };

            this.LocationChanged += (s, e) =>
            {
                if (isWindowInitialized && !double.IsNaN(this.Left) && !double.IsNaN(this.Top) && this.Left > -10000 && this.Top > -10000)
                {
                    savedLeft = this.Left;
                    savedTop = this.Top;
                    SaveSettingsDebounced();
                }
            };

            this.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!isDraggable) return;
                DependencyObject dep = e.OriginalSource as DependencyObject;
                if (IsInteractiveControl(dep)) return;

                try
                {
                    IntPtr hwnd = cachedMainHwnd != IntPtr.Zero ? cachedMainHwnd : new WindowInteropHelper(this).Handle;
                    ReleaseCapture();
                    SendMessage(hwnd, WM_NCLBUTTONDOWN, (IntPtr)HT_CAPTION, IntPtr.Zero);
                    savedLeft = this.Left;
                    savedTop = this.Top;
                    SaveSettingsDebounced();
                    e.Handled = true;
                }
                catch { }
            };

            this.Loaded += (s, e) =>
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                cachedMainHwnd = hwnd;
                int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);

                // Attach to Desktop SHELLDLL_DefView parent if available so Win+D treats widget as part of the Desktop
                AttachToDesktopShell(hwnd);

                // Register event-driven Clipboard Listener (zero polling overhead)
                try { AddClipboardFormatListener(hwnd); } catch { }

                // Global Hotkey: Ctrl + Shift + M for Mic Mute
                RegisterHotKey(hwnd, HOTKEY_ID_MIC, MOD_CONTROL | MOD_SHIFT, VK_M);
                HwndSource source = HwndSource.FromHwnd(hwnd);
                source.AddHook(WndProc);
                try
                {
                    ownProcessId = (uint)Process.GetCurrentProcess().Id;
                    fgWinEventDelegate = new WinEventDelegate(OnForegroundWindowChanged);
                    fgWinEventHook = SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, fgWinEventDelegate, 0, 0, WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
                }
                catch { }

                Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!hasSavedDimensions)
                    {
                        FitHeightToContentIfCompact();
                    }
                    isWindowInitialized = true;
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        InitializeCalendarWidget();
                        InitializeTimerWidget();
                        InitializeTodoWidget();
                        if (showTaskbarDevices) InitializeTaskbarDevicesOverlay();
                    }), DispatcherPriority.ApplicationIdle);
                    Task.Run(async () =>
                    {
                        await Task.Delay(2500);
                        TrimProcessMemory();
                    });
                }), DispatcherPriority.Loaded);

                if (displaySettingsChangedHandler == null)
                {
                    displaySettingsChangedHandler = (ds, de) => ScheduleMonitorRediscovery(1500);
                    SystemEvents.DisplaySettingsChanged += displaySettingsChangedHandler;
                }
                if (powerModeChangedHandler == null)
                {
                    powerModeChangedHandler = (ps, pe) =>
                    {
                        if (pe.Mode == PowerModes.Resume) ScheduleMonitorRediscovery(1800);
                    };
                    SystemEvents.PowerModeChanged += powerModeChangedHandler;
                }
            };

            this.StateChanged += (s, e) =>
            {
                if (this.WindowState == WindowState.Minimized)
                {
                    this.WindowState = WindowState.Normal;
                }
            };

            this.Closed += (s, e) =>
            {
                if (isWindowInitialized && IsPositionWithinVirtualDesktop(this.Left, this.Top, this.ActualWidth, this.ActualHeight))
                {
                    savedLeft = this.Left;
                    savedTop = this.Top;
                }
                if (calendarWindow != null && isCalWindowInitialized && IsPositionWithinVirtualDesktop(calendarWindow.Left, calendarWindow.Top, calendarWindow.ActualWidth, calendarWindow.ActualHeight))
                {
                    savedCalLeft = calendarWindow.Left;
                    savedCalTop = calendarWindow.Top;
                }
                if (timerWindow != null && isTimerWindowInitialized && IsPositionWithinVirtualDesktop(timerWindow.Left, timerWindow.Top, timerWindow.ActualWidth, timerWindow.ActualHeight))
                {
                    savedTimerLeft = timerWindow.Left;
                    savedTimerTop = timerWindow.Top;
                }
                if (todoWindow != null && isTodoWindowInitialized && todoWindow.Visibility == Visibility.Visible && IsPositionWithinVirtualDesktop(todoWindow.Left, todoWindow.Top, todoWindow.ActualWidth, todoWindow.ActualHeight))
                {
                    savedTodoLeft = todoWindow.Left;
                    savedTodoTop = todoWindow.Top;
                }
                SaveTimerActivityData();
                SaveTodoItems();
                SaveSettings();
                try
                {
                    if (calendarWindow != null)
                    {
                        calendarWindow.Close();
                        calendarWindow = null;
                    }
                    if (timerWindow != null)
                    {
                        timerWindow.Close();
                        timerWindow = null;
                    }
                    if (todoWindow != null)
                    {
                        todoWindow.Close();
                        todoWindow = null;
                    }
                    if (todoEditorWindow != null)
                    {
                        todoEditorWindow.Close();
                        todoEditorWindow = null;
                    }
                    if (taskbarDevicesWindow != null)
                    {
                        taskbarDevicesWindow.Close();
                        taskbarDevicesWindow = null;
                    }
                    if (timerSettingsWindow != null)
                    {
                        timerSettingsWindow.Close();
                        timerSettingsWindow = null;
                    }
                    if (timerDetailedWindow != null)
                    {
                        timerDetailedWindow.Close();
                        timerDetailedWindow = null;
                    }
                }
                catch { }
                try
                {
                    if (fgWinEventHook != IntPtr.Zero)
                    {
                        UnhookWinEvent(fgWinEventHook);
                        fgWinEventHook = IntPtr.Zero;
                    }
                    fgWinEventDelegate = null;
                }
                catch { }
                try
                {
                    IntPtr hwnd = new WindowInteropHelper(this).Handle;
                    RemoveClipboardFormatListener(hwnd);
                    UnregisterHotKey(hwnd, HOTKEY_ID_MIC);
                }
                catch { }
                try
                {
                    if (nvmlInitialized) NvmlNative.nvmlShutdown();
                }
                catch { }
                try
                {
                    if (displaySettingsChangedHandler != null)
                    {
                        SystemEvents.DisplaySettingsChanged -= displaySettingsChangedHandler;
                        displaySettingsChangedHandler = null;
                    }
                    if (powerModeChangedHandler != null)
                    {
                        SystemEvents.PowerModeChanged -= powerModeChangedHandler;
                        powerModeChangedHandler = null;
                    }
                    lock (monitorRefreshLock)
                    {
                        if (monitorRefreshCts != null) { monitorRefreshCts.Cancel(); monitorRefreshCts.Dispose(); monitorRefreshCts = null; }
                    }
                }
                catch { }
                CleanupMonitorHandles();
                try
                {
                    if (sharedUdpClient != null) sharedUdpClient.Close();
                    if (sharedPing != null) sharedPing.Dispose();
                }
                catch { }
                if (trayIcon != null)
                {
                    trayIcon.Visible = false;
                    trayIcon.Dispose();
                }
            };
        }

        private void AttachToDesktopShell(IntPtr hwnd)
        {
            try
            {
                // Place widget on the desktop layer (bottom of normal windows) without binding GWLP_HWNDPARENT to WorkerW
                SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
            catch { }
        }

        private bool IsWindowAbove(IntPtr hwnd, IntPtr targetHwnd)
        {
            if (hwnd == IntPtr.Zero || targetHwnd == IntPtr.Zero || hwnd == targetHwnd) return false;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            if ((exStyle & WS_EX_TOPMOST) != 0) return true;
            IntPtr cur = GetWindow(targetHwnd, GW_HWNDPREV);
            int steps = 0;
            while (cur != IntPtr.Zero && steps < 64)
            {
                if (cur == hwnd) return true;
                cur = GetWindow(cur, GW_HWNDPREV);
                steps++;
            }
            return false;
        }

        private bool IsWindowStrictlyAbove(IntPtr candidate, IntPtr reference)
        {
            if (candidate == IntPtr.Zero || reference == IntPtr.Zero || candidate == reference) return false;
            IntPtr cur = GetWindow(reference, GW_HWNDPREV);
            int steps = 0;
            while (cur != IntPtr.Zero && steps < 96)
            {
                if (cur == candidate) return true;
                cur = GetWindow(cur, GW_HWNDPREV);
                steps++;
            }
            return false;
        }

        private IntPtr TaskbarOverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 3;
            if (msg == WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }
            return IntPtr.Zero;
        }

        private void SendWidgetToDesktopBottom(IntPtr hwnd)
        {
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
        }

        private void OnForegroundWindowChanged(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            try
            {
                if (!userHidden)
                    CheckAndEnforceShowDesktopImmunity();
            }
            catch { }
        }

        private bool IsWidgetElevatedForDesktop(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            if (hwnd == cachedMainHwnd) return mainDesktopElevated;
            if (hwnd == cachedCalHwnd) return calDesktopElevated;
            if (hwnd == cachedTimerHwnd) return timerDesktopElevated;
            if (hwnd == cachedTodoHwnd) return todoDesktopElevated;
            return false;
        }

        private bool IsPointOnDesktopShell(WIN32_POINT pt)
        {
            try
            {
                IntPtr h = WindowFromPoint(pt);
                if (h == IntPtr.Zero) return false;
                IntPtr root = GetAncestor(h, GA_ROOT);
                if (root == IntPtr.Zero) root = h;
                zWalkClassBuilder.Length = 0;
                GetClassName(root, zWalkClassBuilder, 64);
                string cls = zWalkClassBuilder.ToString();
                return cls == "Progman" || cls == "WorkerW";
            }
            catch { return false; }
        }

        private bool IsDesktopRaisedAboveWindow(IntPtr desktopHwnd, IntPtr widgetHwnd)
        {
            if (desktopHwnd == IntPtr.Zero || widgetHwnd == IntPtr.Zero || desktopHwnd == widgetHwnd) return false;
            IntPtr cur = GetWindow(widgetHwnd, GW_HWNDPREV);
            int steps = 0;
            while (cur != IntPtr.Zero && steps < 512)
            {
                if (cur == desktopHwnd) return true;
                cur = GetWindow(cur, GW_HWNDPREV);
                steps++;
            }
            return false;
        }

        private bool HasVisibleNormalAppAboveDesktop(IntPtr desktopHwnd)
        {
            if (desktopHwnd == IntPtr.Zero) return false;
            IntPtr cur = GetWindow(desktopHwnd, GW_HWNDPREV);
            int steps = 0;
            while (cur != IntPtr.Zero && steps < 512)
            {
                if (IsWindowVisible(cur) && !IsIconic(cur))
                {
                    int exStyle = GetWindowLong(cur, GWL_EXSTYLE);
                    if ((exStyle & WS_EX_TOPMOST) == 0 && (exStyle & WS_EX_TOOLWINDOW) == 0)
                    {
                        uint pid = 0;
                        GetWindowThreadProcessId(cur, out pid);
                        if (pid != ownProcessId)
                        {
                            int cloaked = 0;
                            bool isCloaked = (DwmGetWindowAttribute(cur, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf(typeof(int))) == 0 && cloaked != 0);
                            if (!isCloaked)
                            {
                                MonitorDdcNative.RECT r;
                                if (GetWindowRect(cur, out r) && (r.right - r.left) >= 60 && (r.bottom - r.top) >= 40)
                                {
                                    zWalkClassBuilder.Length = 0;
                                    GetClassName(cur, zWalkClassBuilder, 64);
                                    string cls = zWalkClassBuilder.ToString();
                                    if (cls != "Progman" && cls != "WorkerW" && cls != "Shell_TrayWnd" && cls != "Shell_SecondaryTrayWnd" &&
                                        cls != "Windows.UI.Core.CoreWindow" && cls != "DummyDWMListenerWindow" &&
                                        cls != "EdgeUiInputTopWndClass" && cls != "NativeHWNDHost")
                                    {
                                        return true;
                                    }
                                }
                            }
                        }
                    }
                }
                cur = GetWindow(cur, GW_HWNDPREV);
                steps++;
            }
            return false;
        }

        private bool ShouldElevateWidgetForDesktop(IntPtr wHwnd)
        {
            if (wHwnd == IntPtr.Zero) return false;
            if (isWinDShowDesktop) return true;
            if (activeDesktopMonitor == IntPtr.Zero) return false;
            return MonitorFromWindow(wHwnd, MONITOR_DEFAULTTONEAREST) == activeDesktopMonitor;
        }

        private void SyncWidgetDesktopElevation(IntPtr wHwnd, ref bool isElevated, bool shouldElevate)
        {
            if (wHwnd == IntPtr.Zero)
            {
                isElevated = false;
                return;
            }
            if (shouldElevate && !isElevated)
            {
                isElevated = true;
                SetWindowPos(wHwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
            else if (!shouldElevate && isElevated)
            {
                isElevated = false;
                SendWidgetToDesktopBottom(wHwnd);
            }
        }

        private void CheckAndEnforceShowDesktopImmunity()
        {
            UpdateTaskbarDevicesOverlayState();
            if (userHidden) return;
            try
            {
                IntPtr hwnd = cachedMainHwnd != IntPtr.Zero ? cachedMainHwnd : (cachedMainHwnd = new WindowInteropHelper(this).Handle);
                if (hwnd == IntPtr.Zero) return;

                IntPtr calHwnd = (calendarWindow != null && showCalendarWidget)
                    ? (cachedCalHwnd != IntPtr.Zero ? cachedCalHwnd : (cachedCalHwnd = new WindowInteropHelper(calendarWindow).Handle))
                    : IntPtr.Zero;

                IntPtr timerHwnd = (timerWindow != null && showTimerWidget)
                    ? (cachedTimerHwnd != IntPtr.Zero ? cachedTimerHwnd : (cachedTimerHwnd = new WindowInteropHelper(timerWindow).Handle))
                    : IntPtr.Zero;

                IntPtr todoHwnd = (todoWindow != null && todoWindow.Visibility == Visibility.Visible)
                    ? (cachedTodoHwnd != IntPtr.Zero ? cachedTodoHwnd : (cachedTodoHwnd = new WindowInteropHelper(todoWindow).Handle))
                    : IntPtr.Zero;

                bool anyElevated = mainDesktopElevated || calDesktopElevated || timerDesktopElevated || todoDesktopElevated;
                IntPtr fg = GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    // Fast path: if foreground window hasn't changed and we're already in normal desktop-bottom state, skip Win32 class/z-order queries
                    if (fg == lastVerifiedFgHwnd && !isDesktopForeground && !anyElevated)
                        return;

                    fgClassBuilder.Length = 0;
                    GetClassName(fg, fgClassBuilder, 64);
                    string cls = fgClassBuilder.ToString();
                    // WorkerW or Progman becomes foreground both on Win+D (Show Desktop) and on desktop clicks
                    if (cls == "WorkerW" || cls == "Progman")
                    {
                        lastVerifiedFgHwnd = IntPtr.Zero;
                        bool freshDesktopEntry = !isDesktopForeground;
                        isDesktopForeground = true;

                        if (!isWinDShowDesktop)
                        {
                            bool desktopAboveAnyBottomWidget =
                                (!mainDesktopElevated && IsDesktopRaisedAboveWindow(fg, hwnd)) ||
                                (calHwnd != IntPtr.Zero && !calDesktopElevated && IsDesktopRaisedAboveWindow(fg, calHwnd)) ||
                                (timerHwnd != IntPtr.Zero && !timerDesktopElevated && IsDesktopRaisedAboveWindow(fg, timerHwnd)) ||
                                (todoHwnd != IntPtr.Zero && !todoDesktopElevated && IsDesktopRaisedAboveWindow(fg, todoHwnd));

                            if (desktopAboveAnyBottomWidget && !HasVisibleNormalAppAboveDesktop(fg))
                                isWinDShowDesktop = true;
                        }

                        if (!isWinDShowDesktop)
                        {
                            short lState = GetAsyncKeyState(VK_LBUTTON);
                            short rState = GetAsyncKeyState(VK_RBUTTON);
                            bool clickedDesktopAgain = !freshDesktopEntry && (((lState & 0x8001) != 0) || ((rState & 0x8001) != 0));
                            if (freshDesktopEntry || clickedDesktopAgain)
                            {
                                WIN32_POINT pt;
                                if (GetCursorPos(out pt) && IsPointOnDesktopShell(pt))
                                    activeDesktopMonitor = MonitorFromPoint(pt, MONITOR_DEFAULTTONEAREST);
                                else if (freshDesktopEntry)
                                    activeDesktopMonitor = IntPtr.Zero;
                            }
                        }

                        SyncWidgetDesktopElevation(hwnd, ref mainDesktopElevated, ShouldElevateWidgetForDesktop(hwnd));
                        SyncWidgetDesktopElevation(calHwnd, ref calDesktopElevated, ShouldElevateWidgetForDesktop(calHwnd));
                        SyncWidgetDesktopElevation(timerHwnd, ref timerDesktopElevated, ShouldElevateWidgetForDesktop(timerHwnd));
                        SyncWidgetDesktopElevation(todoHwnd, ref todoDesktopElevated, ShouldElevateWidgetForDesktop(todoHwnd));
                    }
                    else if (fg != hwnd && fg != calHwnd && fg != timerHwnd && fg != todoHwnd &&
                             cls != "Shell_TrayWnd" && cls != "Shell_SecondaryTrayWnd" && cls != "NotifyIconOverflowWindow")
                    {
                        if (isDesktopForeground || anyElevated)
                        {
                            isDesktopForeground = false;
                            isWinDShowDesktop = false;
                            activeDesktopMonitor = IntPtr.Zero;
                            if (mainDesktopElevated || IsWindowAbove(hwnd, fg)) SendWidgetToDesktopBottom(hwnd);
                            if (calHwnd != IntPtr.Zero && (calDesktopElevated || IsWindowAbove(calHwnd, fg))) SendWidgetToDesktopBottom(calHwnd);
                            if (timerHwnd != IntPtr.Zero && (timerDesktopElevated || IsWindowAbove(timerHwnd, fg))) SendWidgetToDesktopBottom(timerHwnd);
                            if (todoHwnd != IntPtr.Zero && (todoDesktopElevated || IsWindowAbove(todoHwnd, fg))) SendWidgetToDesktopBottom(todoHwnd);
                            mainDesktopElevated = false;
                            calDesktopElevated = false;
                            timerDesktopElevated = false;
                            todoDesktopElevated = false;
                        }
                        else
                        {
                            if (IsWindowAbove(hwnd, fg)) SendWidgetToDesktopBottom(hwnd);
                            if (calHwnd != IntPtr.Zero && IsWindowAbove(calHwnd, fg)) SendWidgetToDesktopBottom(calHwnd);
                            if (timerHwnd != IntPtr.Zero && IsWindowAbove(timerHwnd, fg)) SendWidgetToDesktopBottom(timerHwnd);
                            if (todoHwnd != IntPtr.Zero && IsWindowAbove(todoHwnd, fg)) SendWidgetToDesktopBottom(todoHwnd);
                        }
                        lastVerifiedFgHwnd = fg;
                    }
                }
            }
            catch { }
        }

        private static void TrimProcessMemory()
        {
            try
            {
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, false);
                GC.WaitForPendingFinalizers();
                SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle, (IntPtr)(-1), (IntPtr)(-1));
            }
            catch { }
        }

        private bool IsInteractiveControl(DependencyObject dep)
        {
            while (dep != null && dep != this)
            {
                if (dep is ButtonBase || dep is Slider || dep is Thumb || dep is TextBox)
                    return true;
                if (dep is FrameworkElement)
                {
                    FrameworkElement fe = (FrameworkElement)dep;
                    if (fe.Tag != null && fe.Tag.ToString() == "Interactive")
                        return true;
                }
                dep = VisualTreeHelper.GetParent(dep);
            }
            return false;
        }

        private void FitHeightToContentIfCompact()
        {
            if (outerBorder != null && outerBorder.Child is Grid)
            {
                Grid g = (Grid)outerBorder.Child;
                if (g.Children.Count > 0 && g.Children[0] is ScrollViewer)
                {
                    ScrollViewer sv = (ScrollViewer)g.Children[0];
                    if (sv.Content is FrameworkElement)
                    {
                        FrameworkElement content = (FrameworkElement)sv.Content;
                        content.Measure(new Size(this.ActualWidth - 36, double.PositiveInfinity));
                        double desiredH = content.DesiredSize.Height + 42;
                        Rect workArea = GetWindowMonitorWorkArea(this);
                        double targetH = Math.Min(workArea.Height - 28, Math.Max(460, desiredH));
                        this.Height = targetH;
                        savedFreeHeight = targetH;
                    }
                }
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 3;
            const int WM_HOTKEY = 0x0312;
            const int WM_SYSCOMMAND = 0x0112;
            const int SC_MINIMIZE = 0xF020;
            const int WM_WINDOWPOSCHANGING = 0x0046;
            const uint SWP_HIDEWINDOW = 0x0080;

            if (msg == WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }
            else if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID_MIC)
            {
                ToggleMicrophoneMute();
                handled = true;
            }
            else if (msg == WM_CLIPBOARDUPDATE)
            {
                // Event-driven clipboard update: triggered ONLY when user copies something
                CheckClipboardChanges();
            }
            else if (msg == WM_SYSCOMMAND && (wParam.ToInt32() & 0xFFF0) == SC_MINIMIZE)
            {
                handled = true;
            }
            else if (msg == WM_WINDOWPOSCHANGING && !userHidden && lParam != IntPtr.Zero)
            {
                try
                {
                    WINDOWPOS wp = (WINDOWPOS)Marshal.PtrToStructure(lParam, typeof(WINDOWPOS));
                    bool modified = false;
                    if ((wp.flags & SWP_HIDEWINDOW) != 0)
                    {
                        wp.flags &= ~SWP_HIDEWINDOW;
                        wp.flags |= SWP_SHOWWINDOW;
                        modified = true;
                    }
                    // Prevent mouse clicks on the widget from raising it above normal windows (browsers, apps)
                    if (!IsWidgetElevatedForDesktop(hwnd) && (wp.flags & SWP_NOZORDER) == 0 && wp.hwndInsertAfter == IntPtr.Zero)
                    {
                        wp.hwndInsertAfter = HWND_BOTTOM;
                        modified = true;
                    }
                    if (modified)
                    {
                        Marshal.StructureToPtr(wp, lParam, true);
                    }
                }
                catch { }
            }
            return IntPtr.Zero;
        }

        private static readonly Dictionary<string, SolidColorBrush> brushCache = new Dictionary<string, SolidColorBrush>(StringComparer.OrdinalIgnoreCase);

        private Brush HexBrush(string hex)
        {
            SolidColorBrush b;
            if (!brushCache.TryGetValue(hex, out b))
            {
                b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
                if (b.CanFreeze) b.Freeze();
                brushCache[hex] = b;
            }
            return b;
        }

        private Color ParseColor(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        private Color BlendColors(Color baseColor, Color tint, double tintRatio, byte alpha)
        {
            byte r = (byte)Math.Max(0, Math.Min(255, baseColor.R * (1 - tintRatio) + tint.R * tintRatio));
            byte g = (byte)Math.Max(0, Math.Min(255, baseColor.G * (1 - tintRatio) + tint.G * tintRatio));
            byte b = (byte)Math.Max(0, Math.Min(255, baseColor.B * (1 - tintRatio) + tint.B * tintRatio));
            return Color.FromArgb(alpha, r, g, b);
        }

        // ==========================================
        // DYNAMIC THEME & OPACITY ENGINE
        // ==========================================
        public void ApplyTheme(string newAccentHex, int newOpacityPct)
        {
            try
            {
                Color accent = ParseColor(newAccentHex);
                accentColorHex = newAccentHex;
                UpdateAppThemeResources();
                Color surf = GetSurfaceTintColor();
                bgOpacityPercent = Math.Max(30, Math.Min(100, newOpacityPct));

                byte mainAlpha = (byte)Math.Round((bgOpacityPercent / 100.0) * 255.0);
                byte cardAlpha = (byte)Math.Round((Math.Min(100, bgOpacityPercent * 0.65) / 100.0) * 255.0);
                byte subAlpha = (byte)Math.Round((Math.Min(100, bgOpacityPercent * 0.55) / 100.0) * 255.0);

                Color darkTop = BlendColors(Color.FromRgb(18, 18, 21), surf, 0.11, mainAlpha);
                Color darkBottom = BlendColors(Color.FromRgb(23, 23, 27), surf, 0.16, mainAlpha);
                Color outerBorderCol = BlendColors(Color.FromRgb(54, 54, 62), accent, 0.42, 220);

                Color cardBgCol = BlendColors(Color.FromRgb(26, 26, 31), surf, 0.13, cardAlpha);
                Color cardBorderCol = BlendColors(Color.FromRgb(56, 56, 65), surf, 0.30, 190);

                Color subBgCol = BlendColors(Color.FromRgb(32, 32, 38), surf, 0.15, subAlpha);
                Color subBorderCol = BlendColors(Color.FromRgb(64, 64, 74), surf, 0.30, 180);

                SolidColorBrush accentBrush = new SolidColorBrush(accent); accentBrush.Freeze();
                SolidColorBrush cardBgBrush = new SolidColorBrush(cardBgCol); cardBgBrush.Freeze();
                SolidColorBrush cardBorderBrush = new SolidColorBrush(cardBorderCol); cardBorderBrush.Freeze();
                SolidColorBrush subBgBrush = new SolidColorBrush(subBgCol); subBgBrush.Freeze();
                SolidColorBrush subBorderBrush = new SolidColorBrush(subBorderCol); subBorderBrush.Freeze();

                if (outerBorder != null)
                {
                    LinearGradientBrush grad = new LinearGradientBrush(darkTop, darkBottom, new Point(0, 0), new Point(0, 1));
                    grad.Freeze();
                    outerBorder.Background = grad;
                    SolidColorBrush ob = new SolidColorBrush(outerBorderCol); ob.Freeze();
                    outerBorder.BorderBrush = ob;
                }

                foreach (Border card in glassCards)
                {
                    card.Background = cardBgBrush;
                    card.BorderBrush = cardBorderBrush;
                }

                foreach (Border box in subBoxes)
                {
                    box.Background = subBgBrush;
                    box.BorderBrush = subBorderBrush;
                }

                Brush subBtnBg = SoftThemeBrush(28, 28, 34, 0.15, 225);
                Brush subBtnBd = SoftThemeBrush(58, 58, 68, 0.28, 185);
                for (int bi = 0; bi < themedSubButtons.Count; bi++)
                {
                    Button sbBtn = themedSubButtons[bi];
                    if (sbBtn == null) continue;
                    sbBtn.Background = subBtnBg;
                    if (sbBtn.Tag != null && sbBtn.Tag.ToString() == "BorderedBtn")
                        sbBtn.BorderBrush = subBtnBd;
                }

                Brush trackBg = SoftThemeBrush(24, 24, 29, 0.14, 210);
                for (int ti = 0; ti < themedTrackBorders.Count; ti++)
                {
                    if (themedTrackBorders[ti] != null)
                        themedTrackBorders[ti].Background = trackBg;
                }

                if (weatherIconBox != null)
                {
                    weatherIconBox.Background = new SolidColorBrush(BlendColors(Color.FromRgb(28, 28, 34), accent, 0.24, 215));
                    weatherIconBox.BorderBrush = new SolidColorBrush(BlendColors(Color.FromRgb(56, 56, 66), accent, 0.48, 220));
                }

                if (resizeGripIndicator != null)
                {
                    TextBlock gripTb = resizeGripIndicator.Child as TextBlock;
                    if (gripTb != null) gripTb.Foreground = accentBrush;
                }

                foreach (TextBlock tb in accentTextBlocks)
                {
                    tb.Foreground = accentBrush;
                }

                foreach (Polyline poly in accentSparklines)
                {
                    poly.Stroke = accentBrush;
                }

                foreach (Border fill in accentBarFills)
                {
                    fill.Background = accentBrush;
                }
                RefreshWirelessRowColors();

                if (sliderTrackContainer != null)
                {
                    double currentVal = sliderBulbDim != null ? sliderBulbDim.Value : bulbDimming;
                    sliderBulbDim = CreateModernSlider(accentColorHex, currentVal);
                    sliderBulbDim.ValueChanged += SliderBulbDim_ValueChanged;
                    sliderTrackContainer.Child = sliderBulbDim;
                }

                for (int i = 0; i < 2; i++)
                {
                    if (monitorSliderContainers[i] != null)
                    {
                        int idx = i;
                        double curVal = sliderMonitors[i] != null ? sliderMonitors[i].Value : (i < monitorSlots.Count ? monitorSlots[i].CurrentBrightness : 100);
                        Slider ms = CreateModernSlider(accentColorHex, curVal, 0, "6,0,8,0");
                        ms.ValueChanged += (s, e) => OnMonitorSliderValueChanged(idx, e.NewValue);
                        AttachMonitorSliderWheel(ms, idx);
                        sliderMonitors[i] = ms;
                        monitorSliderContainers[i].Child = ms;
                    }
                }

                UpdateBulbPowerButtonUi();
                UpdateBulbSceneButtonsUi();
                UpdateMonitorLinkButtonUi();
                UpdateDraggableButtonUi();
                UpdateMicrophoneUi();
                if (panelClipItems != null) RefreshClipboardUi();
                ApplyCalendarWidgetTheme();
                ApplyTimerWidgetTheme();
                ApplyTodoWidgetTheme();
                if (todoEditorWindow != null) PopulateSettingsThemeResources(todoEditorWindow);
                if (dailyJournalWindow != null) PopulateSettingsThemeResources(dailyJournalWindow);

                if (toastBorder != null)
                {
                    toastBorder.Background = new SolidColorBrush(BlendColors(Color.FromRgb(24, 24, 29), accent, 0.72, 242));
                }

                SaveSettings();
            }
            catch { }
        }

        private void BuildUserInterface()
        {
            outerBorder = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(4)
            };
            DropShadowEffect shadow = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 14,
                ShadowDepth = 2,
                Opacity = 0.60
            };
            shadow.Freeze();
            outerBorder.Effect = shadow;

            Grid outerGrid = new Grid();

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Padding = new Thickness(14, 12, 14, 14)
            };

            StackPanel rootStack = new StackPanel();

            // 1. TOP HEADER (Clock + Date + Uptime + Quick Mic + Drag Toggle + Settings)
            Grid headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            txtClockAndUptime = BindRes(new TextBlock
            {
                Text = "05:25 · 6 Kas Cum  Açık: 2s 10dk",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(txtClockAndUptime, 0);
            headerGrid.Children.Add(txtClockAndUptime);

            // Header Quick Mic Button (Icon-only, no outline when unmuted)
            btnMicHeader = CreateStyledIconButton("Transparent", "Transparent", "Mikrofonu Sustur / Aç (Ctrl+Shift+M)");
            btnMicHeader.Margin = new Thickness(4, 0, 4, 0);
            btnMicHeader.Padding = new Thickness(7, 3, 7, 3);
            txtMicHeaderIcon = BindRes(new TextBlock { Text = "🎙", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnMicHeader.Content = txtMicHeaderIcon;
            btnMicHeader.Click += (s, e) => ToggleMicrophoneMute();
            Grid.SetColumn(btnMicHeader, 1);
            headerGrid.Children.Add(btnMicHeader);

            // Lock / Drag & Resize Toggle Button (Icon-only)
            btnLockDrag = CreateStyledIconButton("Transparent", "Transparent", "Sabit Mod (Taşınabilir ve Boyutlandırılabilir Modu Açmak İçin Tıklayın)");
            btnLockDrag.Padding = new Thickness(7, 3, 7, 3);
            btnLockDrag.Margin = new Thickness(0, 0, 4, 0);
            btnLockDrag.Content = BindRes(new TextBlock { Text = "📌", FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnLockDrag.Click += (s, e) => ToggleDraggableMode();
            Grid.SetColumn(btnLockDrag, 2);
            headerGrid.Children.Add(btnLockDrag);

            // Quick Settings Button in Header (Icon-only, subtle no-outline)
            btnSettingsHeader = CreateStyledIconButton("Transparent", "Transparent", "Widget Ayarları (Tema Rengi & Opaklık)");
            btnSettingsHeader.Padding = new Thickness(7, 3, 7, 3);
            btnSettingsHeader.Content = BindRes(new TextBlock { Text = "⚙", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnSettingsHeader.Click += (s, e) => OpenSettingsWindow();
            themedSubButtons.Add(btnSettingsHeader);
            Grid.SetColumn(btnSettingsHeader, 3);
            headerGrid.Children.Add(btnSettingsHeader);

            rootStack.Children.Add(headerGrid);

            modulesHostPanel = new StackPanel();
            rootStack.Children.Add(modulesHostPanel);

            secContainerWeather = new StackPanel();
            secContainerBulb = new StackPanel();
            secContainerMonitors = new StackPanel();
            secContainerWireless = new StackPanel();
            secContainerTelemetry = new StackPanel();
            secContainerClipboard = new StackPanel();

            // 2. WEATHER SECTION (Hava Durumu - Kütahya / Merkez)
            Grid weatherTitleGrid = new Grid { Margin = new Thickness(0, 2, 0, 6) };
            weatherTitleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            weatherTitleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel weatherTitleLeft = new StackPanel { Orientation = Orientation.Horizontal };
            weatherTitleLeft.Children.Add(BindRes(new TextBlock { Text = "☀ ", FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            weatherTitleLeft.Children.Add(BindRes(new TextBlock { Text = "Hava Durumu", FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Grid.SetColumn(weatherTitleLeft, 0);
            weatherTitleGrid.Children.Add(weatherTitleLeft);

            txtLocationBadge = new TextBlock
            {
                Text = "Kütahya / Merkez",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = Cursors.Hand,
                Tag = "Interactive",
                ToolTip = "Hava durumunu şimdi güncellemek için tıklayın"
            };
            accentTextBlocks.Add(txtLocationBadge);
            txtLocationBadge.MouseLeftButtonDown += (s, e) => Task.Run(() => FetchWeatherAsync());
            Grid.SetColumn(txtLocationBadge, 1);
            weatherTitleGrid.Children.Add(txtLocationBadge);
            secContainerWeather.Children.Add(weatherTitleGrid);

            Border weatherCard = CreateGlassCard();
            StackPanel weatherStack = new StackPanel();

            Grid mainWeatherRow = new Grid { Margin = new Thickness(2, 0, 2, 10) };
            mainWeatherRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            mainWeatherRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mainWeatherRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            txtWeatherTemp = new TextBlock
            {
                Text = "3°",
                Foreground = Brushes.White,
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            Grid.SetColumn(txtWeatherTemp, 0);
            mainWeatherRow.Children.Add(txtWeatherTemp);

            StackPanel descStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            txtWeatherDesc = BindRes(new TextBlock { Text = "Parçalı Bulutlu", FontSize = 13.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtWeatherFeels = BindRes(new TextBlock { Text = "Hissedilen 1°C", FontSize = 11.5, Margin = new Thickness(0, 2, 0, 0) }, TextBlock.ForegroundProperty, "AppTextMuted");
            descStack.Children.Add(txtWeatherDesc);
            descStack.Children.Add(txtWeatherFeels);
            Grid.SetColumn(descStack, 1);
            mainWeatherRow.Children.Add(descStack);

            weatherIconBox = new Border
            {
                Width = 38,
                Height = 38,
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1)
            };
            txtWeatherMainIcon = new TextBlock
            {
                Text = "☀",
                FontSize = 19,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            accentTextBlocks.Add(txtWeatherMainIcon);
            weatherIconBox.Child = txtWeatherMainIcon;
            Grid.SetColumn(weatherIconBox, 2);
            mainWeatherRow.Children.Add(weatherIconBox);
            weatherStack.Children.Add(mainWeatherRow);

            UniformGrid metricsGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 10) };
            metricsGrid.Children.Add(CreateWeatherMetricBox("💧 Nem", "%92", out txtWeatherHumidity, new Thickness(0, 0, 4, 0)));
            metricsGrid.Children.Add(CreateWeatherMetricBox("💨 Rüzgar", "8 km/s", out txtWeatherWind, new Thickness(2, 0, 2, 0)));
            metricsGrid.Children.Add(CreateWeatherMetricBox("🌧 Yağış", "0 mm", out txtWeatherRain, new Thickness(4, 0, 0, 0)));
            weatherStack.Children.Add(metricsGrid);

            weatherStack.Children.Add(BindRes(new Border { Height = 1, Margin = new Thickness(0, 0, 0, 8) }, Border.BackgroundProperty, "AppDividerBg"));

            UniformGrid forecastGrid = new UniformGrid { Columns = 3 };
            string[] defaultDays = { "Bugün", "Yarın", "Pazar" };
            for (int i = 0; i < 3; i++)
            {
                StackPanel dayBox = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
                txtDayNames[i] = BindRes(new TextBlock { Text = defaultDays[i], FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted");
                txtDayIcons[i] = new TextBlock { Text = "⛅", FontSize = 13, Margin = new Thickness(0, 3, 0, 3), HorizontalAlignment = HorizontalAlignment.Center };
                accentTextBlocks.Add(txtDayIcons[i]);
                txtDayTemps[i] = BindRes(new TextBlock { Text = "3° / 14°", FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
                dayBox.Children.Add(txtDayNames[i]);
                dayBox.Children.Add(txtDayIcons[i]);
                dayBox.Children.Add(txtDayTemps[i]);
                forecastGrid.Children.Add(dayBox);
            }
            weatherStack.Children.Add(forecastGrid);
            weatherCard.Child = weatherStack;
            secContainerWeather.Children.Add(weatherCard);

            // 3. MATTER / WiZ SMART BULB SECTION
            Grid bulbHeaderGrid = new Grid { Margin = new Thickness(0, 12, 0, 6) };
            bulbHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bulbHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel bulbHeaderLeft = new StackPanel { Orientation = Orientation.Horizontal };
            bulbHeaderLeft.Children.Add(new TextBlock { Text = "💡 ", FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
            bulbHeaderLeft.Children.Add(BindRes(new TextBlock { Text = "Akıllı Ampul (Matter / WiZ)", FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Grid.SetColumn(bulbHeaderLeft, 0);
            bulbHeaderGrid.Children.Add(bulbHeaderLeft);

            StackPanel bulbStatusRight = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            bulbStatusDot = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = HexBrush("#E2925C"), Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center };
            accentBarFills.Add(bulbStatusDot);
            txtBulbStatus = BindRes(new TextBlock { Text = "Bağlı (" + bulbIp + ")", FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted");
            bulbStatusRight.Children.Add(bulbStatusDot);
            bulbStatusRight.Children.Add(txtBulbStatus);
            Grid.SetColumn(bulbStatusRight, 1);
            bulbHeaderGrid.Children.Add(bulbStatusRight);
            secContainerBulb.Children.Add(bulbHeaderGrid);

            Border bulbCard = CreateGlassCard();
            StackPanel bulbStack = new StackPanel();

            Grid bulbControlTop = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            bulbControlTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bulbControlTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bulbControlTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            btnBulbPower = CreateStyledIconButton("Transparent", "Transparent", "Ampulü Aç / Kapat");
            btnBulbPower.Padding = new Thickness(10, 4, 10, 4);
            btnBulbPower.Content = BindRes(new TextBlock { Text = "⚡ Açık", FontSize = 11.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppAccentFg");
            btnBulbPower.Click += (s, e) => ToggleBulbPower();
            Grid.SetColumn(btnBulbPower, 0);
            bulbControlTop.Children.Add(btnBulbPower);

            TextBlock txtSliderTitle = BindRes(new TextBlock
            {
                Text = "Parlaklık Seviyesi",
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 0, 0, 0)
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(txtSliderTitle, 1);
            bulbControlTop.Children.Add(txtSliderTitle);

            txtBulbPercent = new TextBlock
            {
                Text = "%13",
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            accentTextBlocks.Add(txtBulbPercent);
            Grid.SetColumn(txtBulbPercent, 2);
            bulbControlTop.Children.Add(txtBulbPercent);
            bulbStack.Children.Add(bulbControlTop);

            sliderTrackContainer = new Border();
            sliderBulbDim = CreateModernSlider(accentColorHex, 13);
            sliderBulbDim.ValueChanged += SliderBulbDim_ValueChanged;
            sliderTrackContainer.Child = sliderBulbDim;
            bulbStack.Children.Add(sliderTrackContainer);

            UniformGrid presetGrid = new UniformGrid { Columns = 4 };
            string[] sceneLabels = { "🌙 Gece %10", "🕯 Sıcak", "☀ Gün Işığı", "🎨 Özel" };
            int[] sceneTemps = { 2200, 2700, 4200, 0 };
            int[] sceneDims = { 10, -1, -1, -1 };

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                Button b = CreateStyledIconButton("Transparent", "Transparent", idx == 3 ? "Özel RGB renk spektrumunu aç / kapat" : "Renk sıcaklığı / mod seç");
                b.Margin = new Thickness(i == 0 ? 0 : 2, 0, i == 3 ? 0 : 2, 0);
                b.Padding = new Thickness(2, 4, 2, 4);

                if (idx == 3)
                {
                    StackPanel customBtnContent = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                    bulbCustomColorDot = BindRes(new Border
                    {
                        Width = 8,
                        Height = 8,
                        CornerRadius = new CornerRadius(4),
                        Background = HexBrush(bulbCustomColorHex),
                        BorderThickness = new Thickness(1),
                        Margin = new Thickness(0, 0, 4, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    }, Border.BorderBrushProperty, "AppTextPrimary");
                    customBtnContent.Children.Add(bulbCustomColorDot);
                    customBtnContent.Children.Add(BindRes(new TextBlock { Text = "Özel", FontSize = 10, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
                    b.Content = customBtnContent;

                    b.Click += (s, e) =>
                    {
                        if (panelBulbCustomSpectrum.Visibility == Visibility.Visible)
                        {
                            panelBulbCustomSpectrum.Visibility = Visibility.Collapsed;
                        }
                        else
                        {
                            panelBulbCustomSpectrum.Visibility = Visibility.Visible;
                            bulbIsCustomColor = true;
                            bulbOn = true;
                            UpdateBulbPowerButtonUi();
                            UpdateBulbSceneButtonsUi();
                            int targetDim = (int)Math.Round(sliderBulbDim.Value);
                            string hexCopy = bulbCustomColorHex;
                            Task.Run(() => SendWizPilotCustomHexCommand(true, targetDim, hexCopy));
                        }
                    };
                }
                else
                {
                    b.Content = BindRes(new TextBlock { Text = sceneLabels[i], FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    b.Click += (s, e) =>
                    {
                        int targetTemp = sceneTemps[idx];
                        int targetDim = sceneDims[idx] > 0 ? sceneDims[idx] : (int)Math.Round(sliderBulbDim.Value);
                        bulbTemp = targetTemp;
                        bulbIsCustomColor = false;
                        if (sceneDims[idx] > 0)
                        {
                            isUpdatingBulbUi = true;
                            sliderBulbDim.Value = targetDim;
                            txtBulbPercent.Text = "%" + targetDim;
                            isUpdatingBulbUi = false;
                        }
                        bulbOn = true;
                        UpdateBulbPowerButtonUi();
                        UpdateBulbSceneButtonsUi();
                        Task.Run(() => SendWizPilotCommand(true, targetDim, targetTemp));
                    };
                }
                btnScenes[i] = b;
                presetGrid.Children.Add(b);
            }
            bulbStack.Children.Add(presetGrid);

            panelBulbCustomSpectrum = CreateBulbInlineSpectrumPanel();
            bulbStack.Children.Add(panelBulbCustomSpectrum);

            bulbCard.Child = bulbStack;
            secContainerBulb.Children.Add(bulbCard);

            // 3B. MONITOR SDR BRIGHTNESS SECTION (DDC/CI Hardware Luminance - Replaces Twinkle Tray)
            Grid monHeaderGrid = new Grid { Margin = new Thickness(0, 12, 0, 6), Cursor = Cursors.Hand, Tag = "Interactive", ToolTip = "Aç/Kapat (Monitör donanım parlaklığını DDC/CI üzerinden sıfır RAM yüküyle kontrol eder)" };
            monHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            monHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            monHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            monHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel monHeaderLeft = new StackPanel { Orientation = Orientation.Horizontal };
            monHeaderLeft.Children.Add(new TextBlock { Text = "🖥 ", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center });
            monHeaderLeft.Children.Add(BindRes(new TextBlock { Text = "Monitör Parlaklığı (SDR / DDC)", FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Grid.SetColumn(monHeaderLeft, 0);
            monHeaderGrid.Children.Add(monHeaderLeft);

            btnMonitorLink = CreateStyledIconButton("Transparent", "Transparent", "İki monitörün parlaklığını birlikte (senkron) değiştir");
            btnMonitorLink.Padding = new Thickness(6, 2, 6, 2);
            btnMonitorLink.Margin = new Thickness(0, 0, 4, 0);
            btnMonitorLink.Click += (s, e) =>
            {
                e.Handled = true;
                monitorLinkSync = !monitorLinkSync;
                UpdateMonitorLinkButtonUi();
                SaveSettings();
                if (monitorLinkSync && sliderMonitors[0] != null)
                {
                    SetMonitorBrightnessFromUi(0, (int)Math.Round(sliderMonitors[0].Value), true);
                }
            };
            Grid.SetColumn(btnMonitorLink, 1);
            monHeaderGrid.Children.Add(btnMonitorLink);

            Button btnRefreshMonitors = CreateStyledIconButton("Transparent", "Transparent", "Monitör parlaklıklarını donanımdan yeniden oku");
            btnRefreshMonitors.Padding = new Thickness(5, 1, 5, 1);
            btnRefreshMonitors.Margin = new Thickness(0, 0, 4, 0);
            btnRefreshMonitors.Content = BindRes(new TextBlock { Text = "↻", FontSize = 12, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextMuted");
            btnRefreshMonitors.Click += (s, e) =>
            {
                e.Handled = true;
                Task.Run(() => DiscoverAndSyncMonitors(true));
                ShowToast("Monitör parlaklıkları okunuyor...");
            };
            Grid.SetColumn(btnRefreshMonitors, 2);
            monHeaderGrid.Children.Add(btnRefreshMonitors);

            TextBlock monChevron = BindRes(new TextBlock { Text = "⌄", FontSize = 13, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(monChevron, 3);
            monHeaderGrid.Children.Add(monChevron);

            monitorCard = CreateGlassCard();
            monHeaderGrid.MouseLeftButtonDown += (s, e) =>
            {
                if (monitorCard.Visibility == Visibility.Visible)
                {
                    monitorCard.Visibility = Visibility.Collapsed;
                    monChevron.Text = "›";
                }
                else
                {
                    monitorCard.Visibility = Visibility.Visible;
                    monChevron.Text = "⌄";
                }
            };
            secContainerMonitors.Children.Add(monHeaderGrid);

            StackPanel monStack = new StackPanel();
            string[] defaultMonNames = { "Lenovo 27Q-11", "ViewSonic VX2428" };
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                Grid mRow = new Grid { Margin = new Thickness(0, i == 0 ? 0 : 4, 0, 4) };
                mRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(112) });
                mRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                mRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

                txtMonitorNames[i] = BindRes(new TextBlock
                {
                    Text = defaultMonNames[i],
                    FontSize = 11.5,
                    FontWeight = FontWeights.Medium,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    ToolTip = defaultMonNames[i] + " (Fare tekerleği ile ±%5 değiştirebilirsiniz)"
                }, TextBlock.ForegroundProperty, "AppTextPrimary");
                Grid.SetColumn(txtMonitorNames[i], 0);
                mRow.Children.Add(txtMonitorNames[i]);

                monitorSliderContainers[i] = new Border { VerticalAlignment = VerticalAlignment.Center };
                sliderMonitors[i] = CreateModernSlider(accentColorHex, 100, 0, "6,0,8,0");
                sliderMonitors[i].ValueChanged += (s, e) => OnMonitorSliderValueChanged(idx, e.NewValue);
                AttachMonitorSliderWheel(sliderMonitors[i], idx);
                monitorSliderContainers[i].Child = sliderMonitors[i];
                Grid.SetColumn(monitorSliderContainers[i], 1);
                mRow.Children.Add(monitorSliderContainers[i]);

                txtMonitorPercents[i] = new TextBlock
                {
                    Text = "%100",
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                accentTextBlocks.Add(txtMonitorPercents[i]);
                Grid.SetColumn(txtMonitorPercents[i], 2);
                mRow.Children.Add(txtMonitorPercents[i]);

                rowMonitors[i] = mRow;
                monStack.Children.Add(mRow);
            }

            UniformGrid monPresetGrid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 4, 0, 0) };
            string[] monPresetLabels = { "🌙 %15", "🔉 %40", "🔆 %75", "☀ %100" };
            int[] monPresetVals = { 15, 40, 75, 100 };
            for (int i = 0; i < 4; i++)
            {
                int targetVal = monPresetVals[i];
                Button b = CreateStyledIconButton("Transparent", "Transparent", "Tüm monitörleri %" + targetVal + " parlaklığa ayarla");
                b.Tag = "BorderedBtn";
                themedSubButtons.Add(b);
                b.Margin = new Thickness(i == 0 ? 0 : 2, 0, i == 3 ? 0 : 2, 0);
                b.Padding = new Thickness(2, 3, 2, 3);
                b.Content = BindRes(new TextBlock { Text = monPresetLabels[i], FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                b.Click += (s, e) =>
                {
                    SetMonitorBrightnessFromUi(0, targetVal, true);
                };
                monPresetGrid.Children.Add(b);
            }
            monStack.Children.Add(monPresetGrid);
            monitorCard.Child = monStack;
            secContainerMonitors.Children.Add(monitorCard);
            UpdateMonitorLinkButtonUi();

            // 4. WIRELESS DEVICES BATTERY SECTION (Scyrox V8, HyperX Cloud III, Wireless Controller)
            wirelessHeaderGrid = new Grid { Margin = new Thickness(0, 12, 0, 4), Cursor = Cursors.Hand, Tag = "Interactive", ToolTip = "Aç/Kapat (Şarj durumunu anında yenilemek için ↻ ikonuna tıklayın)" };
            wirelessHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            wirelessHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            wirelessHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel wirelessTitleLeft = new StackPanel { Orientation = Orientation.Horizontal };
            wirelessTitleLeft.Children.Add(BindRes(new TextBlock { Text = "🔋 ", FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted"));
            wirelessTitleLeft.Children.Add(BindRes(new TextBlock { Text = "Kablosuz Cihazlar", FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Grid.SetColumn(wirelessTitleLeft, 0);
            wirelessHeaderGrid.Children.Add(wirelessTitleLeft);

            Button btnRefreshWireless = CreateStyledIconButton("Transparent", "Transparent", "Kablosuz cihaz şarjlarını şimdi yenile");
            btnRefreshWireless.Padding = new Thickness(5, 1, 5, 1);
            btnRefreshWireless.Margin = new Thickness(0, 0, 4, 0);
            btnRefreshWireless.Content = BindRes(new TextBlock { Text = "↻", FontSize = 12, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextMuted");
            btnRefreshWireless.Click += (s, e) =>
            {
                e.Handled = true;
                Task.Run(() => PollWirelessDevicesAsync(true));
                ShowToast("Kablosuz cihaz şarjları güncelleniyor...");
            };
            Grid.SetColumn(btnRefreshWireless, 1);
            wirelessHeaderGrid.Children.Add(btnRefreshWireless);

            TextBlock wirelessChevron = BindRes(new TextBlock { Text = "⌄", FontSize = 13, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(wirelessChevron, 2);
            wirelessHeaderGrid.Children.Add(wirelessChevron);

            panelWirelessContent = new StackPanel();
            wirelessHeaderGrid.MouseLeftButtonDown += (s, e) =>
            {
                if (panelWirelessContent.Visibility == Visibility.Visible)
                {
                    panelWirelessContent.Visibility = Visibility.Collapsed;
                    wirelessChevron.Text = "›";
                }
                else
                {
                    panelWirelessContent.Visibility = Visibility.Visible;
                    wirelessChevron.Text = "⌄";
                    Task.Run(() => PollWirelessDevicesAsync(false));
                }
            };
            secContainerWireless.Children.Add(wirelessHeaderGrid);
            secContainerWireless.Children.Add(panelWirelessContent);

            // 5. TELEMETRY SECTION
            Grid teleHeader = new Grid { Margin = new Thickness(0, 12, 0, 4), Cursor = Cursors.Hand, Tag = "Interactive" };
            teleHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            teleHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            teleHeader.Children.Add(BindRes(new TextBlock { Text = "Telemetri", FontSize = 12.5, FontWeight = FontWeights.Medium }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            TextBlock teleChevron = BindRes(new TextBlock { Text = "⌄", FontSize = 13, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(teleChevron, 1);
            teleHeader.Children.Add(teleChevron);

            panelTelemetryContent = new StackPanel();
            teleHeader.MouseLeftButtonDown += (s, e) =>
            {
                if (panelTelemetryContent.Visibility == Visibility.Visible)
                {
                    panelTelemetryContent.Visibility = Visibility.Collapsed;
                    teleChevron.Text = "›";
                }
                else
                {
                    panelTelemetryContent.Visibility = Visibility.Visible;
                    teleChevron.Text = "⌄";
                }
            };
            secContainerTelemetry.Children.Add(teleHeader);

            rowTeleCpu = CreateTelemetrySparkRow("⚙", "İşlemci (CPU)", "Ryzen 5 7500F • 48°C", true, out txtCpuDetail, out sparkCpu, out txtCpuPct);
            panelTelemetryContent.Children.Add(rowTeleCpu);
            rowTeleRam = CreateTelemetryBarRow("📟", "Bellek (RAM)", "12,4 / 32 GB", true, out txtRamDetail, out barRamFill, out txtRamPct);
            panelTelemetryContent.Children.Add(rowTeleRam);
            rowTeleGpu = CreateTelemetrySparkRow("🎮", "Ekran Kartı (GPU)", "RTX 5070 • 49°C", true, out txtGpuDetail, out sparkGpu, out txtGpuPct);
            panelTelemetryContent.Children.Add(rowTeleGpu);
            rowTeleVram = CreateTelemetryBarRow("🎞", "Video Belleği (VRAM)", "2,1 / 12 GB", true, out txtVramDetail, out barVramFill, out txtVramPct);
            panelTelemetryContent.Children.Add(rowTeleVram);

            // Network Row
            Grid netRow = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            netRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            netRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            netRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            netRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel netLeft = new StackPanel { Orientation = Orientation.Horizontal };
            netLeft.Children.Add(CreateMiniIconBadge("⇄"));
            netLeft.Children.Add(BindRes(new TextBlock { Text = "Ağ Trafiği", FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            Grid.SetColumn(netLeft, 0);
            netRow.Children.Add(netLeft);

            txtNetSpeed = BindRes(new TextBlock
            {
                Text = "↓ 120 Kbps ↑ 45 Kbps",
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(4, 0, 6, 0)
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(txtNetSpeed, 1);
            netRow.Children.Add(txtNetSpeed);

            Border netBadgeBorder = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5, 1, 5, 1),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            subBoxes.Add(netBadgeBorder);
            txtNetBadge = new TextBlock { Text = "Harika", FontSize = 10, FontWeight = FontWeights.SemiBold };
            accentTextBlocks.Add(txtNetBadge);
            netBadgeBorder.Child = txtNetBadge;
            Grid.SetColumn(netBadgeBorder, 2);
            netRow.Children.Add(netBadgeBorder);

            txtNetPing = new TextBlock
            {
                Text = "9 ms",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Width = 48,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            accentTextBlocks.Add(txtNetPing);
            Grid.SetColumn(txtNetPing, 3);
            netRow.Children.Add(txtNetPing);
            rowTeleNet = netRow;
            panelTelemetryContent.Children.Add(netRow);

            rowTeleDiskC = CreateTelemetryBarRow("💾", "C: Diski (NVMe)", "385 GB Boş / 931 GB", true, out txtDiskCDetail, out barDiskCFill, out txtDiskCPct);
            panelTelemetryContent.Children.Add(rowTeleDiskC);
            rowTeleDiskD = CreateTelemetryBarRow("💿", "D: Diski (NVMe)", "467 GB Boş / 931 GB", true, out txtDiskDDetail, out barDiskDFill, out txtDiskDPct);
            panelTelemetryContent.Children.Add(rowTeleDiskD);

            secContainerTelemetry.Children.Add(panelTelemetryContent);

            // 6. CLIPBOARD HISTORY SECTION
            Grid clipHeader = new Grid { Margin = new Thickness(0, 12, 0, 6) };
            clipHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            clipHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            clipHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel clipTitleLeft = new StackPanel { Orientation = Orientation.Horizontal };
            clipTitleLeft.Children.Add(BindRes(new TextBlock { Text = "📋 ", FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted"));
            clipTitleLeft.Children.Add(BindRes(new TextBlock { Text = "Pano Geçmişi", FontSize = 12.5, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Grid.SetColumn(clipTitleLeft, 0);
            clipHeader.Children.Add(clipTitleLeft);

            Button btnClearClip = CreateStyledIconButton("Transparent", "Transparent", "Pano geçmişini temizle");
            btnClearClip.Padding = new Thickness(5, 2, 5, 2);
            btnClearClip.Margin = new Thickness(0, 0, 6, 0);
            btnClearClip.Content = BindRes(new TextBlock { Text = "🗑", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextMuted");
            btnClearClip.Click += (s, e) =>
            {
                clipboardHistory.Clear();
                RefreshClipboardUi();
                ShowToast("Pano geçmişi temizlendi");
            };
            Grid.SetColumn(btnClearClip, 1);
            clipHeader.Children.Add(btnClearClip);

            Border clipCountBadge = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 2, 7, 2)
            };
            subBoxes.Add(clipCountBadge);
            txtClipCount = BindRes(new TextBlock { Text = "0 öğe", FontSize = 11 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            clipCountBadge.Child = txtClipCount;
            Grid.SetColumn(clipCountBadge, 2);
            clipHeader.Children.Add(clipCountBadge);
            secContainerClipboard.Children.Add(clipHeader);

            panelClipItems = new StackPanel();
            secContainerClipboard.Children.Add(panelClipItems);

            ApplyLayoutAndVisibility();

            resizeGripIndicator = new Border
            {
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 6, 4),
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            resizeGripIndicator.Child = new TextBlock
            {
                Text = "◢",
                FontSize = 11,
                Foreground = HexBrush("#E2925C"),
                Opacity = 0.75
            };

            toastPopup = new Popup
            {
                PlacementTarget = this,
                Placement = PlacementMode.Bottom,
                VerticalOffset = -45,
                HorizontalOffset = 80,
                AllowsTransparency = true,
                StaysOpen = true
            };
            toastBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = HexBrush("#E6E2925C"),
                Padding = new Thickness(12, 6, 12, 6)
            };
            txtToastMessage = new TextBlock { Text = "Panoya kopyalandı", Foreground = Brushes.White, FontSize = 11.5, FontWeight = FontWeights.SemiBold };
            toastBorder.Child = txtToastMessage;
            toastPopup.Child = toastBorder;

            toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            toastTimer.Tick += (s, e) => { toastPopup.IsOpen = false; toastTimer.Stop(); };

            scroll.Content = rootStack;
            outerGrid.Children.Add(scroll);
            outerGrid.Children.Add(resizeGripIndicator);
            outerBorder.Child = outerGrid;
            this.Content = outerBorder;
        }

        private void ApplyLayoutAndVisibility()
        {
            if (modulesHostPanel == null) return;

            if (secContainerWeather != null) secContainerWeather.Visibility = showSecWeather ? Visibility.Visible : Visibility.Collapsed;
            if (secContainerBulb != null) secContainerBulb.Visibility = showSecBulb ? Visibility.Visible : Visibility.Collapsed;
            if (secContainerMonitors != null) secContainerMonitors.Visibility = showSecMonitors ? Visibility.Visible : Visibility.Collapsed;
            if (secContainerWireless != null) secContainerWireless.Visibility = (showSecWireless && anyWirelessDeviceActive) ? Visibility.Visible : Visibility.Collapsed;
            if (secContainerTelemetry != null) secContainerTelemetry.Visibility = showSecTelemetry ? Visibility.Visible : Visibility.Collapsed;
            if (secContainerClipboard != null) secContainerClipboard.Visibility = showSecClipboard ? Visibility.Visible : Visibility.Collapsed;

            if (rowTeleCpu != null) rowTeleCpu.Visibility = showTeleCpu ? Visibility.Visible : Visibility.Collapsed;
            if (rowTeleRam != null) rowTeleRam.Visibility = showTeleRam ? Visibility.Visible : Visibility.Collapsed;
            if (rowTeleGpu != null) rowTeleGpu.Visibility = showTeleGpu ? Visibility.Visible : Visibility.Collapsed;
            if (rowTeleVram != null) rowTeleVram.Visibility = showTeleVram ? Visibility.Visible : Visibility.Collapsed;
            if (rowTeleNet != null) rowTeleNet.Visibility = showTeleNet ? Visibility.Visible : Visibility.Collapsed;
            if (rowTeleDiskC != null) rowTeleDiskC.Visibility = showTeleDisks ? Visibility.Visible : Visibility.Collapsed;
            if (rowTeleDiskD != null) rowTeleDiskD.Visibility = showTeleDisks ? Visibility.Visible : Visibility.Collapsed;

            modulesHostPanel.Children.Clear();
            bool isFirstVisible = true;
            foreach (string key in sectionOrder)
            {
                StackPanel container = null;
                if (key == "weather") container = secContainerWeather;
                else if (key == "bulb") container = secContainerBulb;
                else if (key == "monitors") container = secContainerMonitors;
                else if (key == "wireless") container = secContainerWireless;
                else if (key == "telemetry") container = secContainerTelemetry;
                else if (key == "clipboard") container = secContainerClipboard;

                if (container != null)
                {
                    if (container.Children.Count > 0 && container.Children[0] is FrameworkElement)
                    {
                        FrameworkElement hdr = (FrameworkElement)container.Children[0];
                        if (container.Visibility == Visibility.Visible)
                        {
                            hdr.Margin = isFirstVisible ? new Thickness(0, 2, 0, 6) : new Thickness(0, 12, 0, 6);
                            isFirstVisible = false;
                        }
                    }
                    modulesHostPanel.Children.Add(container);
                }
            }
        }

        private Border CreateGlassCard()
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10)
            };
            glassCards.Add(b);
            return b;
        }

        private Slider CreateModernSlider(string accentHex, double initialVal)
        {
            return CreateModernSlider(accentHex, initialVal, 10, "0,2,0,10");
        }

        private Slider CreateModernSlider(string accentHex, double initialVal, double minVal, string marginStr)
        {
            Color tc = BlendColors(Color.FromRgb(26, 26, 32), GetSurfaceTintColor(), 0.16, 255);
            string trackHex = string.Format("#{0:X2}{1:X2}{2:X2}", tc.R, tc.G, tc.B);
            string thumbBorderHex = (!string.IsNullOrEmpty(textColorHex) && (textColorHex.Length == 7 || textColorHex.Length == 9)) ? textColorHex : "#F8FAFC";
            string xaml = string.Format(@"
            <Slider xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
                    Minimum='{2}' Maximum='100' Value='{1}' IsMoveToPointEnabled='True' Cursor='Hand' Margin='{3}'>
                <Slider.Template>
                    <ControlTemplate TargetType='Slider'>
                        <Grid VerticalAlignment='Center' Height='18'>
                            <Border Height='4' CornerRadius='2' Background='{4}' VerticalAlignment='Center'/>
                            <Track x:Name='PART_Track'>
                                <Track.DecreaseRepeatButton>
                                    <RepeatButton Command='Slider.DecreaseLarge'>
                                        <RepeatButton.Template>
                                            <ControlTemplate TargetType='RepeatButton'>
                                                <Border Height='4' CornerRadius='2' Background='{0}' VerticalAlignment='Center'/>
                                            </ControlTemplate>
                                        </RepeatButton.Template>
                                    </RepeatButton>
                                </Track.DecreaseRepeatButton>
                                <Track.IncreaseRepeatButton>
                                    <RepeatButton Command='Slider.IncreaseLarge'>
                                        <RepeatButton.Template>
                                            <ControlTemplate TargetType='RepeatButton'>
                                                <Border Height='4' CornerRadius='2' Background='Transparent' VerticalAlignment='Center'/>
                                            </ControlTemplate>
                                        </RepeatButton.Template>
                                    </RepeatButton>
                                </Track.IncreaseRepeatButton>
                                <Track.Thumb>
                                    <Thumb>
                                        <Thumb.Template>
                                            <ControlTemplate TargetType='Thumb'>
                                                <Border Width='14' Height='14' CornerRadius='7' Background='{0}' BorderBrush='{5}' BorderThickness='2'/>
                                            </ControlTemplate>
                                        </Thumb.Template>
                                    </Thumb>
                                </Track.Thumb>
                            </Track>
                        </Grid>
                    </ControlTemplate>
                </Slider.Template>
            </Slider>", accentHex, (int)Math.Round(initialVal), (int)Math.Round(minVal), marginStr, trackHex, thumbBorderHex);
            return (Slider)System.Windows.Markup.XamlReader.Parse(xaml);
        }

        private Border CreateWeatherMetricBox(string label, string initialValue, out TextBlock valueBlock, Thickness margin)
        {
            Border b = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 6, 6, 6),
                Margin = margin
            };
            subBoxes.Add(b);
            StackPanel sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            sp.Children.Add(BindRes(new TextBlock { Text = label, FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextMuted"));
            valueBlock = BindRes(new TextBlock
            {
                Text = initialValue,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 2, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            sp.Children.Add(valueBlock);
            b.Child = sp;
            return b;
        }

        private Border CreateMiniIconBadge(string iconText)
        {
            Border b = new Border
            {
                Width = 20,
                Height = 20,
                CornerRadius = new CornerRadius(5),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            subBoxes.Add(b);
            b.Child = BindRes(new TextBlock
            {
                Text = iconText,
                FontSize = 10,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }, TextBlock.ForegroundProperty, "AppTextSecondary");
            return b;
        }

        private Grid CreateTelemetrySparkRow(string icon, string label, string detail, bool useThemeAccent, out TextBlock detailBlock, out Polyline sparkline, out TextBlock pctBlock)
        {
            Grid g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
            left.Children.Add(CreateMiniIconBadge(icon));
            left.Children.Add(BindRes(new TextBlock { Text = label, FontSize = 12, FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            detailBlock = BindRes(new TextBlock
            {
                Text = detail,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(4, 0, 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(detailBlock, 1);
            g.Children.Add(detailBlock);

            Border sparkBox = new Border
            {
                Width = 46,
                Height = 16,
                CornerRadius = new CornerRadius(3),
                Background = SoftThemeBrush(24, 24, 29, 0.14, 210),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0),
                ClipToBounds = true
            };
            themedTrackBorders.Add(sparkBox);
            Canvas c = new Canvas { Width = 46, Height = 16 };
            sparkline = new Polyline { StrokeThickness = 1.6 };
            if (useThemeAccent) accentSparklines.Add(sparkline);
            c.Children.Add(sparkline);
            sparkBox.Child = c;
            Grid.SetColumn(sparkBox, 2);
            g.Children.Add(sparkBox);

            pctBlock = new TextBlock
            {
                Text = "%8",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Width = 46,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (useThemeAccent) accentTextBlocks.Add(pctBlock);
            Grid.SetColumn(pctBlock, 3);
            g.Children.Add(pctBlock);

            return g;
        }

        private Grid CreateTelemetryBarRow(string icon, string label, string detail, bool useThemeAccent, out TextBlock detailBlock, out Border barFill, out TextBlock pctBlock)
        {
            Grid g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MaxWidth = 148 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 0 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid left = new Grid { VerticalAlignment = VerticalAlignment.Center };
            left.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            left.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 0 });
            FrameworkElement badge = CreateMiniIconBadge(icon);
            Grid.SetColumn(badge, 0);
            left.Children.Add(badge);
            TextBlock labelBlock = BindRes(new TextBlock
            {
                Text = label,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(labelBlock, 1);
            left.Children.Add(labelBlock);
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            detailBlock = BindRes(new TextBlock
            {
                Text = detail,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(4, 0, 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(detailBlock, 1);
            g.Children.Add(detailBlock);

            Border track = BindRes(new Border
            {
                Width = 42,
                Height = 4,
                CornerRadius = new CornerRadius(2),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            }, Border.BackgroundProperty, "AppTrackBg");
            themedTrackBorders.Add(track);
            barFill = new Border
            {
                Width = 20,
                Height = 4,
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            if (useThemeAccent) accentBarFills.Add(barFill);
            track.Child = barFill;
            Grid.SetColumn(track, 2);
            g.Children.Add(track);

            pctBlock = new TextBlock
            {
                Text = "%40",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                MinWidth = 48,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (useThemeAccent) accentTextBlocks.Add(pctBlock);
            Grid.SetColumn(pctBlock, 3);
            g.Children.Add(pctBlock);

            return g;
        }

        private Grid CreateWirelessBarRow(string icon, string label, string detail, out TextBlock labelBlock, out TextBlock detailBlock, out Border barFill, out TextBlock pctBlock)
        {
            Grid g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MaxWidth = 148 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 0 });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid left = new Grid { VerticalAlignment = VerticalAlignment.Center };
            left.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            left.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 0 });
            FrameworkElement badge = CreateMiniIconBadge(icon);
            Grid.SetColumn(badge, 0);
            left.Children.Add(badge);
            labelBlock = BindRes(new TextBlock
            {
                Text = label,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(labelBlock, 1);
            left.Children.Add(labelBlock);
            Grid.SetColumn(left, 0);
            g.Children.Add(left);

            detailBlock = BindRes(new TextBlock
            {
                Text = detail,
                FontSize = 11,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(4, 0, 8, 0),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(detailBlock, 1);
            g.Children.Add(detailBlock);

            Border track = new Border
            {
                Width = 42,
                Height = 4,
                CornerRadius = new CornerRadius(2),
                Background = SoftThemeBrush(24, 24, 29, 0.14, 210),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            themedTrackBorders.Add(track);
            barFill = new Border
            {
                Width = 20,
                Height = 4,
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            track.Child = barFill;
            Grid.SetColumn(track, 2);
            g.Children.Add(track);

            pctBlock = new TextBlock
            {
                Text = "%40",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                MinWidth = 48,
                TextAlignment = TextAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(pctBlock, 3);
            g.Children.Add(pctBlock);

            return g;
        }

        private Button CreateStyledIconButton(string bgHex, string borderHex, string tooltip)
        {
            Button btn = new Button
            {
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Background = bgHex == "Transparent" ? Brushes.Transparent : HexBrush(bgHex),
                BorderBrush = borderHex == "Transparent" ? Brushes.Transparent : HexBrush(borderHex),
                BorderThickness = new Thickness(1)
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            template.VisualTree = border;
            btn.Template = template;
            return btn;
        }

        private Button CreateStretchSettingsButton(string bgHex, string borderHex, string tooltip)
        {
            Button btn = new Button
            {
                Cursor = Cursors.Hand,
                ToolTip = tooltip,
                Background = bgHex == "Transparent" ? Brushes.Transparent : HexBrush(bgHex),
                BorderBrush = borderHex == "Transparent" ? Brushes.Transparent : HexBrush(borderHex),
                BorderThickness = new Thickness(1),
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };

            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Stretch);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(presenter);

            template.VisualTree = border;
            btn.Template = template;
            return btn;
        }

        // ==========================================
        // SYSTEM TRAY & CACHED COREAUDIO CONTROLLER
        // ==========================================
        private void InitializeTrayAndAudio()
        {
            iconMicUnmuted = CreateModernMicTrayIcon(false);
            iconMicMuted = CreateModernMicTrayIcon(true);

            trayIcon = new System.Windows.Forms.NotifyIcon();
            trayIcon.Icon = iconMicUnmuted;
            trayIcon.Visible = true;

            // Cache CoreAudio endpoints off the UI thread so startup never stalls on audio service/COM init
            Task.Run(() =>
            {
                try
                {
                    var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                    IMMDevice devConsole;
                    if (enumerator.GetDefaultAudioEndpoint(1, 0, out devConsole) == 0 && devConsole != null)
                    {
                        Guid iid = typeof(IAudioEndpointVolume).GUID;
                        object obj;
                        devConsole.Activate(ref iid, 23, IntPtr.Zero, out obj);
                        cachedMicVolumeConsole = (IAudioEndpointVolume)obj;
                    }
                    IMMDevice devComm;
                    if (enumerator.GetDefaultAudioEndpoint(1, 2, out devComm) == 0 && devComm != null)
                    {
                        Guid iid = typeof(IAudioEndpointVolume).GUID;
                        object obj;
                        devComm.Activate(ref iid, 23, IntPtr.Zero, out obj);
                        cachedMicVolumeComm = (IAudioEndpointVolume)obj;
                    }
                }
                catch { }
                try { Dispatcher.BeginInvoke(new Action(() => SyncMicrophoneStateFromOs(true))); } catch { }
            });

            var menu = new System.Windows.Forms.ContextMenuStrip();
            trayMuteItem = new System.Windows.Forms.ToolStripMenuItem("🎙 Mikrofonu Sustur / Aç (Sol Tık)");
            trayMuteItem.Click += (s, e) => ToggleMicrophoneMute();
            menu.Items.Add(trayMuteItem);

            var settingsItem = new System.Windows.Forms.ToolStripMenuItem("⚙ Widget Ayarları (Tema & Opaklık)...");
            settingsItem.Font = new System.Drawing.Font(settingsItem.Font, System.Drawing.FontStyle.Bold);
            settingsItem.Click += (s, e) => OpenSettingsWindow();
            menu.Items.Add(settingsItem);

            trayCalendarItem = new System.Windows.Forms.ToolStripMenuItem(showCalendarWidget ? "📅 Google Takvim Widget'ını Gizle" : "📅 Google Takvim Widget'ını Göster");
            trayCalendarItem.Click += (s, e) =>
            {
                SetCalendarWidgetVisible(!showCalendarWidget);
            };
            menu.Items.Add(trayCalendarItem);

            trayTimerItem = new System.Windows.Forms.ToolStripMenuItem(showTimerWidget ? "⏱ Aktivite Widgeti'ni Gizle" : "⏱ Aktivite Widgeti'ni Göster");
            trayTimerItem.Click += (s, e) =>
            {
                SetTimerWidgetVisible(!showTimerWidget);
            };
            menu.Items.Add(trayTimerItem);

            trayTodoItem = new System.Windows.Forms.ToolStripMenuItem("✓ Yapılacaklar (To-Do Ekle / Geçmiş)");
            trayTodoItem.Click += (s, e) =>
            {
                OpenTodoEditorWindow(null, 0);
            };
            menu.Items.Add(trayTodoItem);

            trayTaskbarDevicesItem = new System.Windows.Forms.ToolStripMenuItem(showTaskbarDevices ? "🔋 Görev Çubuğu Cihaz Şarjlarını Gizle" : "🔋 Görev Çubuğu Cihaz Şarjlarını Göster");
            trayTaskbarDevicesItem.Click += (s, e) =>
            {
                SetTaskbarDevicesVisible(!showTaskbarDevices);
            };
            menu.Items.Add(trayTaskbarDevicesItem);

            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

            trayLockItem = new System.Windows.Forms.ToolStripMenuItem("🔓 Taşınabilir & Boyutlandırılabilir Modu Aç");
            trayLockItem.Click += (s, e) => ToggleDraggableMode();
            menu.Items.Add(trayLockItem);

            var fitHeightItem = new System.Windows.Forms.ToolStripMenuItem("📐 Yüksekliği İçeriğe Göre Otomatik Sığdır");
            fitHeightItem.Click += (s, e) => FitHeightToContentIfCompact();
            menu.Items.Add(fitHeightItem);

            var dockRightItem = new System.Windows.Forms.ToolStripMenuItem("➡ Sağ Kenara Hizala");
            dockRightItem.Click += (s, e) => DockWindow("Right");
            menu.Items.Add(dockRightItem);

            var dockLeftItem = new System.Windows.Forms.ToolStripMenuItem("⬅ Sol Kenara Hizala");
            dockLeftItem.Click += (s, e) => DockWindow("Left");
            menu.Items.Add(dockLeftItem);

            var toggleVisItem = new System.Windows.Forms.ToolStripMenuItem("👁 Widget'ı Göster / Gizle");
            toggleVisItem.Click += (s, e) =>
            {
                if (this.Visibility == Visibility.Visible && !userHidden)
                {
                    userHidden = true;
                    this.Visibility = Visibility.Hidden;
                }
                else
                {
                    userHidden = false;
                    this.Visibility = Visibility.Visible;
                }
            };
            menu.Items.Add(toggleVisItem);

            var autoStartItem = new System.Windows.Forms.ToolStripMenuItem("🚀 Windows Başlangıcında Otomatik Aç")
            {
                Checked = IsAutoStartEnabled(),
                CheckOnClick = true
            };
            autoStartItem.Click += (s, e) =>
            {
                EnsureAutoStart(autoStartItem.Checked);
                ShowToast(autoStartItem.Checked ? "Başlangıçta otomatik açılma aktif edildi" : "Başlangıçta otomatik açılma kapatıldı");
            };
            menu.Items.Add(autoStartItem);

            menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());

            var exitItem = new System.Windows.Forms.ToolStripMenuItem("✖ Çıkış");
            exitItem.Click += (s, e) => Application.Current.Shutdown();
            menu.Items.Add(exitItem);

            trayIcon.ContextMenuStrip = menu;

            trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    ToggleMicrophoneMute();
                }
            };
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        private System.Drawing.Icon CreateModernMicTrayIcon(bool muted)
        {
            using (var bmp = new System.Drawing.Bitmap(32, 32))
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.Clear(System.Drawing.Color.Transparent);

                if (!muted)
                {
                    using (var whiteBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(255, 250, 250, 252)))
                    using (var whitePen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 250, 250, 252), 2.8f))
                    {
                        whitePen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        whitePen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                        g.FillRectangle(whiteBrush, 11, 6, 10, 11);
                        g.FillEllipse(whiteBrush, 11, 2, 10, 8);
                        g.FillEllipse(whiteBrush, 11, 13, 10, 8);

                        g.DrawArc(whitePen, 7, 8, 18, 15, 0, 180);
                        g.DrawLine(whitePen, 16, 23, 16, 28);
                        g.DrawLine(whitePen, 10, 28, 22, 28);
                    }
                }
                else
                {
                    using (var dimWhiteBrush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(215, 240, 240, 240)))
                    using (var dimWhitePen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(215, 240, 240, 240), 2.6f))
                    {
                        dimWhitePen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        dimWhitePen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                        g.FillRectangle(dimWhiteBrush, 11, 6, 10, 11);
                        g.FillEllipse(dimWhiteBrush, 11, 2, 10, 8);
                        g.FillEllipse(dimWhiteBrush, 11, 13, 10, 8);

                        g.DrawArc(dimWhitePen, 7, 8, 18, 15, 0, 180);
                        g.DrawLine(dimWhitePen, 16, 23, 16, 28);
                        g.DrawLine(dimWhitePen, 10, 28, 22, 28);
                    }

                    using (var shadowPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(220, 20, 20, 20), 5.5f))
                    using (var redSlashPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 244, 63, 94), 3.4f))
                    {
                        shadowPen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        shadowPen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                        redSlashPen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                        redSlashPen.EndCap = System.Drawing.Drawing2D.LineCap.Round;

                        g.DrawLine(shadowPen, 5, 5, 27, 27);
                        g.DrawLine(redSlashPen, 5, 5, 27, 27);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                System.Drawing.Icon cloned = (System.Drawing.Icon)System.Drawing.Icon.FromHandle(hIcon).Clone();
                DestroyIcon(hIcon);
                return cloned;
            }
        }

        private void SyncMicrophoneStateFromOs(bool forceUiUpdate)
        {
            bool prev = isMicMuted;
            try
            {
                if (cachedMicVolumeConsole != null)
                {
                    bool muted;
                    cachedMicVolumeConsole.GetMute(out muted);
                    isMicMuted = muted;
                }
            }
            catch { }
            if (forceUiUpdate || prev != isMicMuted)
            {
                UpdateMicrophoneUi();
            }
        }

        private void ToggleMicrophoneMute()
        {
            bool targetMute = !isMicMuted;
            try
            {
                Guid ctx = Guid.Empty;
                if (cachedMicVolumeConsole != null) cachedMicVolumeConsole.SetMute(targetMute, ref ctx);
                if (cachedMicVolumeComm != null) cachedMicVolumeComm.SetMute(targetMute, ref ctx);
                isMicMuted = targetMute;
            }
            catch { }

            UpdateMicrophoneUi();
            ShowToast(isMicMuted ? "🔇 Mikrofon Susturuldu (Muted)" : "🎙 Mikrofon Açıldı (Canlı)");
        }

        private void UpdateMicrophoneUi()
        {
            Dispatcher.Invoke(() =>
            {
                if (trayIcon != null)
                {
                    trayIcon.Icon = isMicMuted ? iconMicMuted : iconMicUnmuted;
                    trayIcon.Text = isMicMuted ? "Mikrofon: KAPALI (Susturuldu) - Açmak için tıkla" : "Mikrofon: AÇIK (Canlı) - Susturmak için tıkla";
                }
                if (txtMicHeaderIcon != null && btnMicHeader != null)
                {
                    if (isMicMuted)
                    {
                        txtMicHeaderIcon.Text = "🔇";
                        txtMicHeaderIcon.Foreground = HexBrush("#FB7185");
                        btnMicHeader.Background = HexBrush("#3B1622");
                        btnMicHeader.BorderBrush = HexBrush("#E11D48");
                        btnMicHeader.ToolTip = "Mikrofon Sessiz (Açmak için tıklayın veya Ctrl+Shift+M)";
                    }
                    else
                    {
                        txtMicHeaderIcon.Text = "🎙";
                        txtMicHeaderIcon.SetResourceReference(TextBlock.ForegroundProperty, "AppTextPrimary");
                        btnMicHeader.Background = SoftThemeBrush(28, 28, 34, 0.15, 225);
                        btnMicHeader.BorderBrush = Brushes.Transparent;
                        btnMicHeader.ToolTip = "Mikrofon Açık (Susturmak için tıklayın veya Ctrl+Shift+M)";
                    }
                }
            });
        }

        // ==========================================
        // DRAGGABLE & RESIZABLE MODE + SETTINGS WINDOW
        // ==========================================
        private void ToggleDraggableMode()
        {
            isDraggable = !isDraggable;
            if (isDraggable)
            {
                this.ResizeMode = ResizeMode.CanResize;
                if (windowChrome != null) windowChrome.ResizeBorderThickness = new Thickness(8);
                if (resizeGripIndicator != null) resizeGripIndicator.Visibility = Visibility.Visible;
                if (calendarWindow != null) calendarWindow.ResizeMode = ResizeMode.CanResize;
                if (calWindowChrome != null) calWindowChrome.ResizeBorderThickness = new Thickness(8);
                if (calResizeGrip != null) calResizeGrip.Visibility = Visibility.Visible;
                if (timerWindow != null) timerWindow.ResizeMode = ResizeMode.CanResize;
                if (timerWindowChrome != null) timerWindowChrome.ResizeBorderThickness = new Thickness(8);
                if (timerResizeGrip != null) timerResizeGrip.Visibility = Visibility.Visible;
                if (todoWindow != null) todoWindow.ResizeMode = ResizeMode.CanResize;
                if (todoWindowChrome != null) todoWindowChrome.ResizeBorderThickness = new Thickness(8);
                if (todoResizeGrip != null) todoResizeGrip.Visibility = Visibility.Visible;
                if (trayLockItem != null) trayLockItem.Text = "📌 Konumu ve Boyutu Kilitle (Sabit Mod)";
                ShowToast("Taşınabilir Mod Açık: Sürükleyebilir veya kenarlardan boyutlandırabilirsiniz");
            }
            else
            {
                this.ResizeMode = ResizeMode.NoResize;
                if (windowChrome != null) windowChrome.ResizeBorderThickness = new Thickness(0);
                if (resizeGripIndicator != null) resizeGripIndicator.Visibility = Visibility.Collapsed;
                if (calendarWindow != null) calendarWindow.ResizeMode = ResizeMode.NoResize;
                if (calWindowChrome != null) calWindowChrome.ResizeBorderThickness = new Thickness(0);
                if (calResizeGrip != null) calResizeGrip.Visibility = Visibility.Collapsed;
                if (timerWindow != null) timerWindow.ResizeMode = ResizeMode.NoResize;
                if (timerWindowChrome != null) timerWindowChrome.ResizeBorderThickness = new Thickness(0);
                if (timerResizeGrip != null) timerResizeGrip.Visibility = Visibility.Collapsed;
                if (todoWindow != null) todoWindow.ResizeMode = ResizeMode.NoResize;
                if (todoWindowChrome != null) todoWindowChrome.ResizeBorderThickness = new Thickness(0);
                if (todoResizeGrip != null) todoResizeGrip.Visibility = Visibility.Collapsed;
                if (trayLockItem != null) trayLockItem.Text = "🔓 Taşınabilir & Boyutlandırılabilir Modu Aç";
                SaveSettings();
                ShowToast("Konum ve boyut kilitlendi");
            }
            UpdateDraggableButtonUi();
        }

        private void UpdateDraggableButtonUi()
        {
            Brush activeBg = SoftAccentBrush(34, 34, 42, 0.30, 235);
            Brush idleBg = SoftThemeBrush(28, 28, 34, 0.15, 225);
            if (btnLockDrag != null)
            {
                if (isDraggable)
                {
                    btnLockDrag.Content = BindRes(new TextBlock { Text = "🔓", FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppAccentFg");
                    btnLockDrag.Background = activeBg;
                    btnLockDrag.BorderBrush = HexBrush(accentColorHex);
                    btnLockDrag.ToolTip = "Taşınabilir & Boyutlandırılabilir Mod Açık (Sabitlemek için tıklayın)";
                }
                else
                {
                    btnLockDrag.Content = BindRes(new TextBlock { Text = "📌", FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnLockDrag.Background = idleBg;
                    btnLockDrag.BorderBrush = Brushes.Transparent;
                    btnLockDrag.ToolTip = "Sabit Mod (Taşınabilir ve Boyutlandırılabilir Modu Açmak İçin Tıklayın)";
                }
            }
            if (btnCalLockDrag != null)
            {
                if (isDraggable)
                {
                    btnCalLockDrag.Content = BindRes(new TextBlock { Text = "🔓", FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppAccentFg");
                    btnCalLockDrag.Background = activeBg;
                    btnCalLockDrag.BorderBrush = HexBrush(accentColorHex);
                }
                else
                {
                    btnCalLockDrag.Content = BindRes(new TextBlock { Text = "📌", FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnCalLockDrag.Background = idleBg;
                    btnCalLockDrag.BorderBrush = Brushes.Transparent;
                }
            }
            if (btnTimerLockDrag != null)
            {
                if (isDraggable)
                {
                    btnTimerLockDrag.Content = BindRes(new TextBlock { Text = "🔓", FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppAccentFg");
                    btnTimerLockDrag.Background = activeBg;
                    btnTimerLockDrag.BorderBrush = HexBrush(accentColorHex);
                }
                else
                {
                    btnTimerLockDrag.Content = BindRes(new TextBlock { Text = "📌", FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnTimerLockDrag.Background = idleBg;
                    btnTimerLockDrag.BorderBrush = Brushes.Transparent;
                }
            }
            if (btnTodoLockDrag != null)
            {
                if (isDraggable)
                {
                    btnTodoLockDrag.Content = BindRes(new TextBlock { Text = "🔓", FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppAccentFg");
                    btnTodoLockDrag.Background = activeBg;
                    btnTodoLockDrag.BorderBrush = HexBrush(accentColorHex);
                }
                else
                {
                    btnTodoLockDrag.Content = BindRes(new TextBlock { Text = "📌", FontSize = 10.5, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnTodoLockDrag.Background = idleBg;
                    btnTodoLockDrag.BorderBrush = Brushes.Transparent;
                }
            }
        }

        private void DockWindow(string side)
        {
            Rect workArea = GetWindowMonitorWorkArea(this);
            this.Top = workArea.Top + 14;
            if (side == "Left")
            {
                this.Left = workArea.Left + 14;
            }
            else
            {
                this.Left = workArea.Right - this.ActualWidth - 14;
            }
            savedLeft = this.Left;
            savedTop = this.Top;
            SaveSettings();
        }

        private string GetSectionDisplayName(string key)
        {
            if (key == "weather") return "☀  Hava Durumu";
            if (key == "bulb") return "💡  Akıllı Ampul (WiZ)";
            if (key == "monitors") return "🖥  Monitör Parlaklığı";
            if (key == "wireless") return "🔋  Kablosuz Cihazlar";
            if (key == "telemetry") return "⚙  Telemetri";
            if (key == "clipboard") return "📋  Pano Geçmişi";
            return key;
        }

        private bool IsSectionEnabled(string key)
        {
            if (key == "weather") return showSecWeather;
            if (key == "bulb") return showSecBulb;
            if (key == "monitors") return showSecMonitors;
            if (key == "wireless") return showSecWireless;
            if (key == "telemetry") return showSecTelemetry;
            if (key == "clipboard") return showSecClipboard;
            return true;
        }

        private void SetSectionEnabled(string key, bool val)
        {
            if (key == "weather") showSecWeather = val;
            else if (key == "bulb") showSecBulb = val;
            else if (key == "monitors") showSecMonitors = val;
            else if (key == "wireless") showSecWireless = val;
            else if (key == "telemetry") showSecTelemetry = val;
            else if (key == "clipboard") showSecClipboard = val;
        }

        private static T BindRes<T>(T el, DependencyProperty prop, string key) where T : FrameworkElement
        {
            el.SetResourceReference(prop, key);
            return el;
        }

        private static Brush GetAppBrush(string key, Brush fallback)
        {
            if (Application.Current != null && Application.Current.Resources.Contains(key))
            {
                Brush b = Application.Current.Resources[key] as Brush;
                if (b != null) return b;
            }
            return fallback;
        }

        private Color GetSurfaceTintColor()
        {
            if (!string.IsNullOrEmpty(surfaceTintHex))
            {
                try { return ParseColor(surfaceTintHex); } catch { }
            }
            return ParseColor(accentColorHex);
        }

        private Brush SoftThemeBrush(byte r, byte g, byte b, double tintRatio, byte alpha)
        {
            Color surf = GetSurfaceTintColor();
            SolidColorBrush br = new SolidColorBrush(BlendColors(Color.FromRgb(r, g, b), surf, tintRatio, alpha));
            br.Freeze();
            return br;
        }

        private Brush SoftAccentBrush(byte r, byte g, byte b, double tintRatio, byte alpha)
        {
            Color accent = ParseColor(accentColorHex);
            SolidColorBrush br = new SolidColorBrush(BlendColors(Color.FromRgb(r, g, b), accent, tintRatio, alpha));
            br.Freeze();
            return br;
        }

        private void UpdateAppThemeResources()
        {
            if (Application.Current == null) return;
            try
            {
                ResourceDictionary res = Application.Current.Resources;
                Color surf = GetSurfaceTintColor();
                Color accent = ParseColor(accentColorHex);

                LinearGradientBrush winBg = new LinearGradientBrush(
                    BlendColors(Color.FromRgb(18, 18, 21), surf, 0.12, 247),
                    BlendColors(Color.FromRgb(24, 24, 28), surf, 0.18, 247),
                    new Point(0, 0), new Point(0, 1));
                winBg.Freeze();
                res["SetWindowBg"] = winBg;

                res["SetAccentBorder"] = SoftAccentBrush(82, 82, 90, 0.72, 238);
                res["SetShellBg"] = SoftThemeBrush(14, 14, 17, 0.09, 245);
                res["SetShellBorder"] = SoftThemeBrush(44, 44, 52, 0.25, 210);
                res["SetCardBg"] = SoftThemeBrush(26, 26, 31, 0.12, 244);
                res["SetCardBorder"] = SoftThemeBrush(52, 52, 60, 0.28, 205);
                res["SetActiveCardBg"] = SoftThemeBrush(30, 30, 36, 0.20, 245);
                res["SetActiveBtnBg"] = SoftAccentBrush(34, 34, 42, 0.32, 245);
                res["SetBtnBg"] = SoftThemeBrush(30, 30, 36, 0.14, 245);
                res["SetBtnBorder"] = SoftThemeBrush(60, 60, 68, 0.30, 215);
                res["SetInputBg"] = SoftThemeBrush(20, 20, 24, 0.09, 245);
                res["AppDividerBg"] = SoftThemeBrush(56, 56, 66, 0.28, 195);
                res["AppTrackBg"] = SoftThemeBrush(24, 24, 29, 0.14, 210);

                SolidColorBrush accentFg = new SolidColorBrush(accent);
                accentFg.Freeze();
                res["AppAccentFg"] = accentFg;

                Color cPrim, cSec, cMuted, cDim;
                if (string.IsNullOrEmpty(textColorHex))
                {
                    cPrim = BlendColors(Color.FromRgb(250, 251, 252), surf, 0.04, 255);
                    cSec = BlendColors(Color.FromRgb(226, 230, 236), surf, 0.14, 255);
                    cMuted = BlendColors(Color.FromRgb(172, 178, 188), surf, 0.20, 255);
                    cDim = BlendColors(Color.FromRgb(120, 126, 136), surf, 0.22, 255);
                }
                else
                {
                    Color tc = ParseColor(textColorHex);
                    cPrim = Color.FromArgb(255, tc.R, tc.G, tc.B);
                    cSec = BlendColors(Color.FromRgb(30, 30, 36), tc, 0.86, 255);
                    cMuted = BlendColors(Color.FromRgb(30, 30, 36), tc, 0.66, 255);
                    cDim = BlendColors(Color.FromRgb(30, 30, 36), tc, 0.45, 255);
                }

                SolidColorBrush bPrim = new SolidColorBrush(cPrim); bPrim.Freeze();
                SolidColorBrush bSec = new SolidColorBrush(cSec); bSec.Freeze();
                SolidColorBrush bMuted = new SolidColorBrush(cMuted); bMuted.Freeze();
                SolidColorBrush bDim = new SolidColorBrush(cDim); bDim.Freeze();

                res["AppTextPrimary"] = bPrim;
                res["AppTextSecondary"] = bSec;
                res["AppTextMuted"] = bMuted;
                res["AppTextDim"] = bDim;
                res["SetMutedFg"] = bMuted;
            }
            catch { }
        }

        private void PopulateSettingsThemeResources(Window targetWin)
        {
            UpdateAppThemeResources();
        }

        private Border CreateSettingsSectionCard(string sectionTitle, string subtitle)
        {
            Border secCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = SoftThemeBrush(26, 26, 31, 0.12, 244),
                BorderBrush = SoftThemeBrush(52, 52, 60, 0.28, 205),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            secCard.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
            secCard.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
            StackPanel sp = new StackPanel();
            if (!string.IsNullOrEmpty(sectionTitle))
            {
                sp.Children.Add(BindRes(new TextBlock
                {
                    Text = sectionTitle,
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, string.IsNullOrEmpty(subtitle) ? 8 : 2)
                }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            }
            if (!string.IsNullOrEmpty(subtitle))
            {
                TextBlock subTb = new TextBlock
                {
                    Text = subtitle,
                    FontSize = 10.5,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                };
                subTb.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
                sp.Children.Add(subTb);
            }
            secCard.Child = sp;
            return secCard;
        }

        private void OpenSettingsWindow()
        {
            if (settingsWindow != null && settingsWindow.IsVisible)
            {
                settingsWindow.Activate();
                return;
            }

            if (currentSettingsTab < 0 || currentSettingsTab > 2) currentSettingsTab = 0;

            double maxH = Math.Min(650, SystemParameters.WorkArea.Height - 40);
            settingsWindow = new Window
            {
                Title = "OpenWidget Ayarları",
                Width = 445,
                Height = Math.Max(460, maxH),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TextOptions.SetTextFormattingMode(settingsWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(settingsWindow, TextRenderingMode.ClearType);
            TryApplyWindowIcon(settingsWindow);
            PopulateSettingsThemeResources(settingsWindow);

            Border card = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };
            card.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            card.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, Opacity = 0.68 };

            // Root 3-Row Grid: Fixed Sticky Header + Segmented Tab Bar + Scrollable Content Viewport
            Grid rootLayout = new Grid();
            rootLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Row 0: Draggable Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 11), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { settingsWindow.DragMove(); } catch { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel hdrTitleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            hdrTitleStack.Children.Add(BindRes(new TextBlock
            {
                Text = "⚙ OpenWidget Ayarları",
                FontSize = 15,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock hdrSubTitle = new TextBlock
            {
                Text = "Görünüm, masaüstü eklentileri ve modül düzeni",
                FontSize = 10.5,
                Margin = new Thickness(0, 1, 0, 0)
            };
            hdrSubTitle.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            hdrTitleStack.Children.Add(hdrSubTitle);
            Grid.SetColumn(hdrTitleStack, 0);
            hdr.Children.Add(hdrTitleStack);

            Button btnClose = CreateStyledIconButton("Transparent", "Transparent", "Kapat");
            btnClose.Padding = new Thickness(9, 4, 9, 4);
            btnClose.VerticalAlignment = VerticalAlignment.Center;
            btnClose.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnClose.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnClose.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnClose.Click += (s, e) => settingsWindow.Close();
            Grid.SetColumn(btnClose, 1);
            hdr.Children.Add(btnClose);
            Grid.SetRow(hdr, 0);
            rootLayout.Children.Add(hdr);

            // Row 1: Modern 3-Tab Segmented Bar
            Border tabShell = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(3),
                Margin = new Thickness(0, 0, 0, 10)
            };
            tabShell.SetResourceReference(Border.BackgroundProperty, "SetShellBg");
            tabShell.SetResourceReference(Border.BorderBrushProperty, "SetShellBorder");
            UniformGrid tabBar = new UniformGrid { Columns = 3 };
            Button[] tabBtns = new Button[3];
            TextBlock[] tabLbls = new TextBlock[3];
            string[] tabTitles = { "🎨 Görünüm", "✨ Ek Widget'lar", "🧩 Modül Düzeni" };
            string[] tabTips = {
                "Tema rengi, saydamlık ve boyut ayarları",
                "Google Takvim ve Aktivite Widgeti eklentileri",
                "Ana widget modül sıralaması ve telemetri öğeleri"
            };
            for (int ti = 0; ti < 3; ti++)
            {
                Button tb = CreateStyledIconButton("Transparent", "Transparent", tabTips[ti]);
                tb.Padding = new Thickness(6, 6, 6, 6);
                tb.Margin = new Thickness(ti == 0 ? 0 : 2, 0, ti == 2 ? 0 : 2, 0);
                TextBlock lbl = new TextBlock
                {
                    Text = tabTitles[ti],
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                tb.Content = lbl;
                tabBtns[ti] = tb;
                tabLbls[ti] = lbl;
                tabBar.Children.Add(tb);
            }
            tabShell.Child = tabBar;
            Grid.SetRow(tabShell, 1);
            rootLayout.Children.Add(tabShell);

            // Row 2: Smooth ScrollViewer containing active tab stack
            ScrollViewer settingsScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(0, 0, 4, 0)
            };
            ApplyThinDarkScrollBarStyle(settingsScroll);
            Grid.SetRow(settingsScroll, 2);
            rootLayout.Children.Add(settingsScroll);

            StackPanel scrollContentHost = new StackPanel { Margin = new Thickness(0, 0, 2, 4) };
            settingsScroll.Content = scrollContentHost;

            StackPanel[] tabPanels = new StackPanel[] { new StackPanel(), new StackPanel(), new StackPanel() };
            scrollContentHost.Children.Add(tabPanels[0]);
            scrollContentHost.Children.Add(tabPanels[1]);
            scrollContentHost.Children.Add(tabPanels[2]);

            Action syncAccentControls = null;
            Action syncTabsUi = () =>
            {
                if (syncAccentControls != null) syncAccentControls();
                Brush activeTabBg = SoftThemeBrush(34, 34, 42, 0.32, 245);
                Brush activeTabBd = HexBrush(accentColorHex);
                for (int ti = 0; ti < 3; ti++)
                {
                    bool active = (currentSettingsTab == ti);
                    tabPanels[ti].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
                    tabBtns[ti].Background = active ? activeTabBg : Brushes.Transparent;
                    tabBtns[ti].BorderBrush = active ? activeTabBd : Brushes.Transparent;
                    tabLbls[ti].SetResourceReference(TextBlock.ForegroundProperty, active ? "AppTextPrimary" : "AppTextMuted");
                }
            };
            for (int ti = 0; ti < 3; ti++)
            {
                int capturedTi = ti;
                tabBtns[ti].Click += (s, e) =>
                {
                    currentSettingsTab = capturedTi;
                    syncTabsUi();
                    settingsScroll.ScrollToTop();
                };
            }

            // =========================================================
            // TAB 0: APPEARANCE & THEME
            // =========================================================
            Border colorSecCard = CreateSettingsSectionCard("🎨 Tema Rengi", "Tüm widget çerçeveleri, grafikler ve yıllık ısı haritası bu renge uyarlanır");
            StackPanel colorSecStack = (StackPanel)colorSecCard.Child;

            Border previewSwatch = new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(7),
                Background = HexBrush(accentColorHex),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            TextBox txtHexInput = new TextBox
            {
                Text = accentColorHex,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            txtHexInput.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtHexInput.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            txtHexInput.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtHexInput.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");

            FrameworkElement spectrumPicker = CreateInteractiveSpectrumPicker(accentColorHex, (pickedHex) =>
            {
                txtHexInput.Text = pickedHex;
                previewSwatch.Background = HexBrush(pickedHex);
                ApplyTheme(pickedHex, bgOpacityPercent);
                syncTabsUi();
            });
            spectrumPicker.HorizontalAlignment = HorizontalAlignment.Center;
            colorSecStack.Children.Add(spectrumPicker);

            Grid colorCustomRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            colorCustomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            colorCustomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            colorCustomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            colorCustomRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Grid.SetColumn(previewSwatch, 0);
            colorCustomRow.Children.Add(previewSwatch);

            Grid.SetColumn(txtHexInput, 1);
            colorCustomRow.Children.Add(txtHexInput);

            Button btnApplyHex = CreateStyledIconButton("Transparent", "Transparent", "HEX Kodunu Uygula");
            btnApplyHex.Margin = new Thickness(6, 0, 0, 0);
            btnApplyHex.Padding = new Thickness(10, 5, 10, 5);
            btnApplyHex.SetResourceReference(Button.BackgroundProperty, "SetActiveBtnBg");
            btnApplyHex.SetResourceReference(Button.BorderBrushProperty, "SetAccentBorder");
            btnApplyHex.Content = BindRes(new TextBlock { Text = "Uygula", FontSize = 11.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnApplyHex.Click += (s, e) =>
            {
                string val = txtHexInput.Text.Trim();
                if (!val.StartsWith("#")) val = "#" + val;
                try
                {
                    ParseColor(val);
                    previewSwatch.Background = HexBrush(val);
                    ApplyTheme(val, bgOpacityPercent);
                    syncTabsUi();
                }
                catch
                {
                    ShowToast("Geçersiz renk kodu! Örn: #E2925C");
                }
            };
            Grid.SetColumn(btnApplyHex, 2);
            colorCustomRow.Children.Add(btnApplyHex);

            Button btnWinPalette = CreateStyledIconButton("Transparent", "Transparent", "Gelişmiş Renk Seçici Penceresini Aç");
            btnWinPalette.Margin = new Thickness(6, 0, 0, 0);
            btnWinPalette.Padding = new Thickness(9, 5, 9, 5);
            btnWinPalette.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnWinPalette.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnWinPalette.Content = BindRes(new TextBlock { Text = "🎨 Palet...", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnWinPalette.Click += (s, e) =>
            {
                string origAccent = accentColorHex;
                ShowOpenWidgetColorPicker(
                    settingsWindow,
                    "🎨 Tema Rengi Seç",
                    accentColorHex,
                    (hex) =>
                    {
                        txtHexInput.Text = hex;
                        previewSwatch.Background = HexBrush(hex);
                        ApplyTheme(hex, bgOpacityPercent);
                        syncTabsUi();
                        ShowToast("🎨 Tema rengi uygulandı: " + hex);
                    },
                    (hex) =>
                    {
                        txtHexInput.Text = hex;
                        previewSwatch.Background = HexBrush(hex);
                        ApplyTheme(hex, bgOpacityPercent);
                        syncTabsUi();
                    },
                    () =>
                    {
                        txtHexInput.Text = origAccent;
                        previewSwatch.Background = HexBrush(origAccent);
                        ApplyTheme(origAccent, bgOpacityPercent);
                        syncTabsUi();
                    });
            };
            Grid.SetColumn(btnWinPalette, 3);
            colorCustomRow.Children.Add(btnWinPalette);
            colorSecStack.Children.Add(colorCustomRow);

            Button btnWallpaperAccent = CreateStretchSettingsButton("Transparent", "Transparent", "Masaüstü duvar kağıdından uyumlu vurgu rengi çıkar");
            btnWallpaperAccent.Margin = new Thickness(0, 0, 0, 10);
            btnWallpaperAccent.Padding = new Thickness(10, 6, 10, 6);
            btnWallpaperAccent.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnWallpaperAccent.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnWallpaperAccent.Content = BindRes(new TextBlock
            {
                Text = "🖼 Duvar Kağıdımdan Al",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnWallpaperAccent.Click += (s, e) =>
            {
                string hex = ExtractWallpaperAccentHex();
                if (string.IsNullOrEmpty(hex))
                {
                    ShowToast("⚠ Duvar kağıdı okunamadı");
                    return;
                }
                txtHexInput.Text = hex;
                previewSwatch.Background = HexBrush(hex);
                ApplyTheme(hex, bgOpacityPercent);
                syncTabsUi();
                ShowToast("🖼 Duvar kağıdı rengi uygulandı: " + hex);
            };
            colorSecStack.Children.Add(btnWallpaperAccent);

            string[] presets = { "#E2925C", "#D97706", "#C08457", "#E07A5F", "#10B981", "#38BDF8", "#A78BFA", "#F43F5E" };
            string[] presetNames = { "Varsayılan (#E2925C)", "Kehribar", "Bronz Kahve", "Mercan", "Zümrüt", "Gökyüzü", "Lavanta", "Yakut" };
            UniformGrid swatchGrid = new UniformGrid { Columns = 8 };
            List<Border> accentPresetSwatches = new List<Border>();
            for (int i = 0; i < presets.Length; i++)
            {
                string hex = presets[i];
                Border sw = new Border
                {
                    Width = 28,
                    Height = 28,
                    CornerRadius = new CornerRadius(14),
                    Background = HexBrush(hex),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(hex.Equals(accentColorHex, StringComparison.OrdinalIgnoreCase) ? 2 : 0.5),
                    Cursor = Cursors.Hand,
                    ToolTip = presetNames[i],
                    Tag = hex
                };
                accentPresetSwatches.Add(sw);
                sw.MouseLeftButtonDown += (s, e) =>
                {
                    txtHexInput.Text = hex;
                    previewSwatch.Background = HexBrush(hex);
                    ApplyTheme(hex, bgOpacityPercent);
                    syncTabsUi();
                };
                swatchGrid.Children.Add(sw);
            }
            colorSecStack.Children.Add(swatchGrid);
            tabPanels[0].Children.Add(colorSecCard);

            // Surface Tint Card (Auto from Accent or Independent Custom Tint)
            Border surfaceSecCard = CreateSettingsSectionCard("🖌 Arka Plan / Yüzey Tonu", "Tüm widget kartları, butonlar ve pencerelerin koyu zemin tonu (Varsayılan: Vurgu renginden otomatik türetilir)");
            StackPanel surfaceSecStack = (StackPanel)surfaceSecCard.Child;

            Grid surfBtnRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            surfBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            surfBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            surfBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button btnSurfaceAuto = CreateStretchSettingsButton("Transparent", "Transparent", "Yüzey tonunu seçili vurgu rengine göre otomatik ayarla");
            btnSurfaceAuto.Padding = new Thickness(10, 6, 10, 6);
            btnSurfaceAuto.Content = BindRes(new TextBlock { Text = "✨ Otomatik (Vurgu Rengi)", FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnSurfaceAuto, 0);
            surfBtnRow.Children.Add(btnSurfaceAuto);

            Button btnSurfaceCustom = CreateStyledIconButton("Transparent", "Transparent", "Arka plan yüzey tonu için özel bir renk seç");
            btnSurfaceCustom.Padding = new Thickness(10, 6, 10, 6);
            btnSurfaceCustom.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnSurfaceCustom.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnSurfaceCustom.Content = BindRes(new TextBlock { Text = "🎨 Özel Ton Seç...", FontSize = 11 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnSurfaceCustom, 2);
            surfBtnRow.Children.Add(btnSurfaceCustom);
            surfaceSecStack.Children.Add(surfBtnRow);

            string[] surfPresets = { "#71717A", "#E2925C", "#3B82F6", "#14B8A6", "#10B981", "#8B5CF6", "#E11D48", "#D97706" };
            string[] surfNames = { "Nötr Grafit", "Sıcak Obsidyen", "Gece Laciverti", "Okyanus Turkuazı", "Orman Yeşili", "Alacakaranlık Moru", "Bordo Gece", "Bakır Bronz" };
            UniformGrid surfSwatchGrid = new UniformGrid { Columns = 8 };
            List<Border> surfPresetSwatches = new List<Border>();
            Action syncSurfaceTintUi = () =>
            {
                bool isAuto = string.IsNullOrEmpty(surfaceTintHex);
                btnSurfaceAuto.SetResourceReference(Button.BackgroundProperty, isAuto ? "SetActiveBtnBg" : "SetBtnBg");
                btnSurfaceAuto.SetResourceReference(Button.BorderBrushProperty, isAuto ? "SetAccentBorder" : "SetBtnBorder");
                btnSurfaceCustom.SetResourceReference(Button.BackgroundProperty, !isAuto ? "SetActiveBtnBg" : "SetBtnBg");
                btnSurfaceCustom.SetResourceReference(Button.BorderBrushProperty, !isAuto ? "SetAccentBorder" : "SetBtnBorder");
                for (int i = 0; i < surfPresetSwatches.Count; i++)
                {
                    Border sSw = surfPresetSwatches[i];
                    string sHex = sSw.Tag as string;
                    bool matched = !isAuto && sHex != null && sHex.Equals(surfaceTintHex, StringComparison.OrdinalIgnoreCase);
                    sSw.BorderThickness = new Thickness(matched ? 2 : 0.5);
                }
            };

            btnSurfaceAuto.Click += (s, e) =>
            {
                surfaceTintHex = "";
                ApplyTheme(accentColorHex, bgOpacityPercent);
                syncTabsUi();
                ShowToast("✨ Yüzey tonu otomatik (vurgu rengine uyumlu)");
            };
            btnSurfaceCustom.Click += (s, e) =>
            {
                string origSurface = surfaceTintHex;
                Color cur = GetSurfaceTintColor();
                string initHex = string.Format("#{0:X2}{1:X2}{2:X2}", cur.R, cur.G, cur.B);
                ShowOpenWidgetColorPicker(
                    settingsWindow,
                    "🖌 Yüzey Tonu Seç",
                    initHex,
                    (hex) =>
                    {
                        surfaceTintHex = hex;
                        ApplyTheme(accentColorHex, bgOpacityPercent);
                        syncTabsUi();
                        ShowToast("🖌 Özel yüzey tonu uygulandı: " + hex);
                    },
                    (hex) =>
                    {
                        surfaceTintHex = hex;
                        ApplyTheme(accentColorHex, bgOpacityPercent);
                        syncTabsUi();
                    },
                    () =>
                    {
                        surfaceTintHex = origSurface;
                        ApplyTheme(accentColorHex, bgOpacityPercent);
                        syncTabsUi();
                    });
            };

            for (int i = 0; i < surfPresets.Length; i++)
            {
                string sHex = surfPresets[i];
                Border sw = new Border
                {
                    Width = 28,
                    Height = 28,
                    CornerRadius = new CornerRadius(14),
                    Background = HexBrush(sHex),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(0.5),
                    Cursor = Cursors.Hand,
                    ToolTip = surfNames[i] + " (" + sHex + ")",
                    Tag = sHex
                };
                surfPresetSwatches.Add(sw);
                sw.MouseLeftButtonDown += (s, e) =>
                {
                    surfaceTintHex = sHex;
                    ApplyTheme(accentColorHex, bgOpacityPercent);
                    syncTabsUi();
                };
                surfSwatchGrid.Children.Add(sw);
            }
            syncSurfaceTintUi();
            surfaceSecStack.Children.Add(surfSwatchGrid);
            tabPanels[0].Children.Add(surfaceSecCard);

            // Text & Icon Color Card (Auto crisp white, Pure White, or Custom color)
            Border textSecCard = CreateSettingsSectionCard("🔤 Yazı & İkon Rengi", "Tüm widget yazıları, başlıklar ve ikon rengi (Varsayılan: Tema uyumlu beyaz)");
            StackPanel textSecStack = (StackPanel)textSecCard.Child;

            Grid textBtnRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            textBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            textBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            textBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            textBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            textBtnRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button btnTextAuto = CreateStretchSettingsButton("Transparent", "Transparent", "Yazı ve ikon rengini temaya uyumlu otomatik beyaz yap");
            btnTextAuto.Padding = new Thickness(8, 6, 8, 6);
            btnTextAuto.Content = BindRes(new TextBlock { Text = "✨ Otomatik", FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnTextAuto, 0);
            textBtnRow.Children.Add(btnTextAuto);

            Button btnTextWhite = CreateStretchSettingsButton("Transparent", "Transparent", "Tüm yazı ve ikonları dümdüz saf beyaz (#FFFFFF) yap");
            btnTextWhite.Padding = new Thickness(8, 6, 8, 6);
            btnTextWhite.Content = BindRes(new TextBlock { Text = "⬜ Saf Beyaz", FontSize = 11, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnTextWhite, 2);
            textBtnRow.Children.Add(btnTextWhite);

            Button btnTextCustom = CreateStyledIconButton("Transparent", "Transparent", "Yazı ve ikonlar için özel renk seç");
            btnTextCustom.Padding = new Thickness(10, 6, 10, 6);
            btnTextCustom.Content = BindRes(new TextBlock { Text = "🎨 Özel...", FontSize = 11 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnTextCustom, 4);
            textBtnRow.Children.Add(btnTextCustom);
            textSecStack.Children.Add(textBtnRow);

            string[] textPresets = { "#FFFFFF", "#E2E8F0", "#FAF6F2", "#DCFCE7", "#E0F2FE", "#F3E8FF", "#FEF3C7", "#FFE4E6" };
            string[] textNames = { "Saf Beyaz", "Buz Beyazı", "Sıcak Krem", "Nane Beyazı", "Gökyüzü", "Soft Lavanta", "Altın Krem", "Gül Beyazı" };
            UniformGrid textSwatchGrid = new UniformGrid { Columns = 8 };
            List<Border> textPresetSwatches = new List<Border>();
            Action syncTextColorUi = () =>
            {
                bool isAuto = string.IsNullOrEmpty(textColorHex);
                bool isPureWhite = !isAuto && textColorHex.Equals("#FFFFFF", StringComparison.OrdinalIgnoreCase);
                bool isCustom = !isAuto && !isPureWhite;
                btnTextAuto.SetResourceReference(Button.BackgroundProperty, isAuto ? "SetActiveBtnBg" : "SetBtnBg");
                btnTextAuto.SetResourceReference(Button.BorderBrushProperty, isAuto ? "SetAccentBorder" : "SetBtnBorder");
                btnTextWhite.SetResourceReference(Button.BackgroundProperty, isPureWhite ? "SetActiveBtnBg" : "SetBtnBg");
                btnTextWhite.SetResourceReference(Button.BorderBrushProperty, isPureWhite ? "SetAccentBorder" : "SetBtnBorder");
                btnTextCustom.SetResourceReference(Button.BackgroundProperty, isCustom ? "SetActiveBtnBg" : "SetBtnBg");
                btnTextCustom.SetResourceReference(Button.BorderBrushProperty, isCustom ? "SetAccentBorder" : "SetBtnBorder");
                for (int i = 0; i < textPresetSwatches.Count; i++)
                {
                    Border tSw = textPresetSwatches[i];
                    string tHex = tSw.Tag as string;
                    bool matched = !isAuto && tHex != null && tHex.Equals(textColorHex, StringComparison.OrdinalIgnoreCase);
                    tSw.BorderThickness = new Thickness(matched ? 2 : 0.6);
                }
            };

            btnTextAuto.Click += (s, e) =>
            {
                textColorHex = "";
                ApplyTheme(accentColorHex, bgOpacityPercent);
                syncTabsUi();
                ShowToast("✨ Yazı rengi otomatik (tema uyumlu beyaz)");
            };
            btnTextWhite.Click += (s, e) =>
            {
                textColorHex = "#FFFFFF";
                ApplyTheme(accentColorHex, bgOpacityPercent);
                syncTabsUi();
                ShowToast("⬜ Yazı rengi saf beyaz (#FFFFFF)");
            };
            btnTextCustom.Click += (s, e) =>
            {
                string origText = textColorHex;
                string initHex = string.IsNullOrEmpty(textColorHex) ? "#FFFFFF" : textColorHex;
                ShowOpenWidgetColorPicker(
                    settingsWindow,
                    "🔤 Yazı & İkon Rengi Seç",
                    initHex,
                    (hex) =>
                    {
                        textColorHex = hex;
                        ApplyTheme(accentColorHex, bgOpacityPercent);
                        syncTabsUi();
                        ShowToast("🔤 Özel yazı rengi uygulandı: " + hex);
                    },
                    (hex) =>
                    {
                        textColorHex = hex;
                        ApplyTheme(accentColorHex, bgOpacityPercent);
                        syncTabsUi();
                    },
                    () =>
                    {
                        textColorHex = origText;
                        ApplyTheme(accentColorHex, bgOpacityPercent);
                        syncTabsUi();
                    });
            };

            for (int i = 0; i < textPresets.Length; i++)
            {
                string tHex = textPresets[i];
                Border sw = new Border
                {
                    Width = 28,
                    Height = 28,
                    CornerRadius = new CornerRadius(14),
                    Background = HexBrush(tHex),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(0.6),
                    Cursor = Cursors.Hand,
                    ToolTip = textNames[i] + " (" + tHex + ")",
                    Tag = tHex
                };
                textPresetSwatches.Add(sw);
                sw.MouseLeftButtonDown += (s, e) =>
                {
                    textColorHex = tHex;
                    ApplyTheme(accentColorHex, bgOpacityPercent);
                    syncTabsUi();
                };
                textSwatchGrid.Children.Add(sw);
            }
            syncTextColorUi();
            textSecStack.Children.Add(textSwatchGrid);
            tabPanels[0].Children.Add(textSecCard);

            // Opacity & Window Controls Card
            Border opSecCard = CreateSettingsSectionCard("🪟 Saydamlık & Pencere", "Arka plan opaklığını ve ana widget yüksekliğini buradan ayarlayın");
            StackPanel opSecStack = (StackPanel)opSecCard.Child;

            Grid opRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            opRow.Children.Add(BindRes(new TextBlock { Text = "Arka Plan Opaklığı", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            TextBlock txtOpVal = BindRes(new TextBlock { Text = "%" + bgOpacityPercent, FontSize = 12, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(txtOpVal, 1);
            opRow.Children.Add(txtOpVal);
            opSecStack.Children.Add(opRow);

            Border opSliderHost = new Border();
            Action rebuildOpacitySlider = () =>
            {
                Slider slOpacity = CreateModernSlider(accentColorHex, bgOpacityPercent);
                slOpacity.Minimum = 30;
                slOpacity.Maximum = 100;
                slOpacity.Value = bgOpacityPercent;
                slOpacity.ValueChanged += (s, e) =>
                {
                    int v = (int)Math.Round(e.NewValue);
                    txtOpVal.Text = "%" + v;
                    ApplyTheme(accentColorHex, v);
                };
                opSliderHost.Child = slOpacity;
            };
            string lastSyncedThemeKey = accentColorHex + "|" + (surfaceTintHex ?? "") + "|" + (textColorHex ?? "");
            Action syncTab1AndTab2Theme = null;
            syncAccentControls = () =>
            {
                string curThemeKey = accentColorHex + "|" + (surfaceTintHex ?? "") + "|" + (textColorHex ?? "");
                if (!string.Equals(lastSyncedThemeKey, curThemeKey, StringComparison.OrdinalIgnoreCase))
                {
                    lastSyncedThemeKey = curThemeKey;
                    PopulateSettingsThemeResources(settingsWindow);
                    ApplyThinDarkScrollBarStyle(settingsScroll);
                    rebuildOpacitySlider();
                    for (int si = 0; si < accentPresetSwatches.Count; si++)
                    {
                        Border swB = accentPresetSwatches[si];
                        string sHex = swB.Tag as string;
                        swB.BorderThickness = new Thickness(sHex != null && sHex.Equals(accentColorHex, StringComparison.OrdinalIgnoreCase) ? 2 : 0.5);
                    }
                    syncSurfaceTintUi();
                    syncTextColorUi();
                    if (syncTab1AndTab2Theme != null) syncTab1AndTab2Theme();
                }
            };
            rebuildOpacitySlider();
            opSecStack.Children.Add(opSliderHost);

            Button btnFit = CreateStyledIconButton("Transparent", "Transparent", "Widget boyunu içerik kadar küçült/sığdır");
            btnFit.Margin = new Thickness(0, 4, 0, 0);
            btnFit.Padding = new Thickness(10, 7, 10, 7);
            btnFit.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnFit.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnFit.Content = BindRes(new TextBlock { Text = "📐 Widget Yüksekliğini İçeriğe Sığdır", FontSize = 11.5, FontWeight = FontWeights.Medium }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnFit.Click += (s, e) =>
            {
                FitHeightToContentIfCompact();
                ShowToast("Yükseklik içeriğe göre optimize edildi");
            };
            opSecStack.Children.Add(btnFit);
            tabPanels[0].Children.Add(opSecCard);

            // =========================================================
            // TAB 1: COMPANION WIDGETS (CALENDAR & TIMER)
            // =========================================================
            Border calCompanionCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            calCompanionCard.SetResourceReference(Border.BackgroundProperty, showCalendarWidget ? "SetActiveCardBg" : "SetCardBg");
            calCompanionCard.SetResourceReference(Border.BorderBrushProperty, showCalendarWidget ? "SetAccentBorder" : "SetCardBorder");
            StackPanel calCompanionStack = new StackPanel();
            Grid calCompanionTop = new Grid();
            calCompanionTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            calCompanionTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel calCompanionInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            calCompanionInfo.Children.Add(BindRes(new TextBlock
            {
                Text = "📅 Google Takvim Widget'ı",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock calInfoSub = new TextBlock
            {
                Text = "Aylık takvim ve günlük etkinlik/sınav takibi için ayrı masaüstü penceresi",
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            calInfoSub.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            calCompanionInfo.Children.Add(calInfoSub);
            Grid.SetColumn(calCompanionInfo, 0);
            calCompanionTop.Children.Add(calCompanionInfo);

            Button btnToggleCalWidget = CreateStyledIconButton("Transparent", "Transparent", "Ayrı Google Takvim masaüstü widget'ını aç veya kapat");
            btnToggleCalWidget.Padding = new Thickness(11, 5, 11, 5);
            btnToggleCalWidget.MinWidth = 72;
            btnToggleCalWidget.VerticalAlignment = VerticalAlignment.Center;
            btnToggleCalWidget.SetResourceReference(Button.BackgroundProperty, showCalendarWidget ? "SetActiveBtnBg" : "SetInputBg");
            btnToggleCalWidget.SetResourceReference(Button.BorderBrushProperty, showCalendarWidget ? "SetAccentBorder" : "SetBtnBorder");
            TextBlock txtToggleCalWidget = BindRes(new TextBlock
            {
                Text = showCalendarWidget ? "✓ Açık" : "Kapalı",
                FontSize = 11,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, showCalendarWidget ? "AppTextPrimary" : "AppTextMuted");
            btnToggleCalWidget.Content = txtToggleCalWidget;
            btnToggleCalWidget.Click += (s, e) =>
            {
                SetCalendarWidgetVisible(!showCalendarWidget);
                calCompanionCard.SetResourceReference(Border.BackgroundProperty, showCalendarWidget ? "SetActiveCardBg" : "SetCardBg");
                calCompanionCard.SetResourceReference(Border.BorderBrushProperty, showCalendarWidget ? "SetAccentBorder" : "SetCardBorder");
                btnToggleCalWidget.SetResourceReference(Button.BackgroundProperty, showCalendarWidget ? "SetActiveBtnBg" : "SetInputBg");
                btnToggleCalWidget.SetResourceReference(Button.BorderBrushProperty, showCalendarWidget ? "SetAccentBorder" : "SetBtnBorder");
                txtToggleCalWidget.Text = showCalendarWidget ? "✓ Açık" : "Kapalı";
                txtToggleCalWidget.SetResourceReference(TextBlock.ForegroundProperty, showCalendarWidget ? "AppTextPrimary" : "AppTextMuted");
            };
            Grid.SetColumn(btnToggleCalWidget, 1);
            calCompanionTop.Children.Add(btnToggleCalWidget);
            calCompanionStack.Children.Add(calCompanionTop);

            TextBlock calIcalLbl = new TextBlock
            {
                Text = "Google Takvim Gizli iCal (.ics) Adresi",
                FontSize = 10.5,
                Margin = new Thickness(0, 10, 0, 4)
            };
            calIcalLbl.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            calCompanionStack.Children.Add(calIcalLbl);
            Grid calIcalRow = new Grid();
            calIcalRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            calIcalRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox txtIcalUrl = new TextBox
            {
                Text = string.IsNullOrEmpty(calendarSecretIcalUrl) ? "" : calendarSecretIcalUrl,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 4, 7, 4),
                FontSize = 10.5,
                VerticalContentAlignment = VerticalAlignment.Center,
                ToolTip = "Google Takvim Ayarları -> 'iCal biçimindeki gizli adres' (.ics) linkini buraya yapıştırabilirsiniz"
            };
            txtIcalUrl.SetResourceReference(TextBox.ForegroundProperty, "AppTextSecondary");
            txtIcalUrl.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            txtIcalUrl.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtIcalUrl.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            Grid.SetColumn(txtIcalUrl, 0);
            calIcalRow.Children.Add(txtIcalUrl);

            Button btnSaveIcal = CreateStyledIconButton("Transparent", "Transparent", "Gizli iCal (.ics) adresini kaydet ve senkronize et");
            btnSaveIcal.Margin = new Thickness(6, 0, 0, 0);
            btnSaveIcal.Padding = new Thickness(10, 4, 10, 4);
            btnSaveIcal.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnSaveIcal.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnSaveIcal.Content = BindRes(new TextBlock { Text = "🔗 Kaydet", FontSize = 10.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnSaveIcal.Click += (s, e) =>
            {
                calendarSecretIcalUrl = txtIcalUrl.Text.Trim();
                SaveSettings();
                Task.Run(() => LoadAndSyncCalendarEventsAsync(true));
                ShowToast("Google Takvim bağlantısı kaydedildi ve yenileniyor...");
            };
            Grid.SetColumn(btnSaveIcal, 1);
            calIcalRow.Children.Add(btnSaveIcal);
            calCompanionStack.Children.Add(calIcalRow);

            calCompanionCard.Child = calCompanionStack;
            tabPanels[1].Children.Add(calCompanionCard);

            // Standalone Aktivite Widgeti Companion Card
            Border timerCompanionCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            timerCompanionCard.SetResourceReference(Border.BackgroundProperty, showTimerWidget ? "SetActiveCardBg" : "SetCardBg");
            timerCompanionCard.SetResourceReference(Border.BorderBrushProperty, showTimerWidget ? "SetAccentBorder" : "SetCardBorder");
            StackPanel timerCompStack = new StackPanel();
            Grid timerCompanionTop = new Grid();
            timerCompanionTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            timerCompanionTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel timerCompanionInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            timerCompanionInfo.Children.Add(BindRes(new TextBlock
            {
                Text = "⏱ Aktivite Widgeti",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock timerInfoSub = new TextBlock
            {
                Text = "Zamanlayıcı, otomatik oyun algılayan Eğlence Modu, Pomodoro, günlük not ve yıllık aktivite haritası",
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            timerInfoSub.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            timerCompanionInfo.Children.Add(timerInfoSub);
            Grid.SetColumn(timerCompanionInfo, 0);
            timerCompanionTop.Children.Add(timerCompanionInfo);

            Button btnToggleTimerWidget = CreateStyledIconButton("Transparent", "Transparent", "Ayrı Aktivite Widgeti penceresini aç veya kapat");
            btnToggleTimerWidget.Padding = new Thickness(11, 5, 11, 5);
            btnToggleTimerWidget.MinWidth = 72;
            btnToggleTimerWidget.VerticalAlignment = VerticalAlignment.Center;
            btnToggleTimerWidget.SetResourceReference(Button.BackgroundProperty, showTimerWidget ? "SetActiveBtnBg" : "SetInputBg");
            btnToggleTimerWidget.SetResourceReference(Button.BorderBrushProperty, showTimerWidget ? "SetAccentBorder" : "SetBtnBorder");
            TextBlock txtToggleTimerWidget = BindRes(new TextBlock
            {
                Text = showTimerWidget ? "✓ Açık" : "Kapalı",
                FontSize = 11,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, showTimerWidget ? "AppTextPrimary" : "AppTextMuted");
            btnToggleTimerWidget.Content = txtToggleTimerWidget;
            btnToggleTimerWidget.Click += (s, e) =>
            {
                SetTimerWidgetVisible(!showTimerWidget);
                timerCompanionCard.SetResourceReference(Border.BackgroundProperty, showTimerWidget ? "SetActiveCardBg" : "SetCardBg");
                timerCompanionCard.SetResourceReference(Border.BorderBrushProperty, showTimerWidget ? "SetAccentBorder" : "SetCardBorder");
                btnToggleTimerWidget.SetResourceReference(Button.BackgroundProperty, showTimerWidget ? "SetActiveBtnBg" : "SetInputBg");
                btnToggleTimerWidget.SetResourceReference(Button.BorderBrushProperty, showTimerWidget ? "SetAccentBorder" : "SetBtnBorder");
                txtToggleTimerWidget.Text = showTimerWidget ? "✓ Açık" : "Kapalı";
                txtToggleTimerWidget.SetResourceReference(TextBlock.ForegroundProperty, showTimerWidget ? "AppTextPrimary" : "AppTextMuted");
            };
            Grid.SetColumn(btnToggleTimerWidget, 1);
            timerCompanionTop.Children.Add(btnToggleTimerWidget);
            timerCompStack.Children.Add(timerCompanionTop);
            timerCompanionCard.Child = timerCompStack;
            tabPanels[1].Children.Add(timerCompanionCard);

            // Standalone Smart To-Do List Companion Card
            Border todoCompanionCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            todoCompanionCard.SetResourceReference(Border.BackgroundProperty, todoWidgetMode != 2 ? "SetActiveCardBg" : "SetCardBg");
            todoCompanionCard.SetResourceReference(Border.BorderBrushProperty, todoWidgetMode != 2 ? "SetAccentBorder" : "SetCardBorder");
            StackPanel todoCompStack = new StackPanel();
            Grid todoCompanionTop = new Grid();
            todoCompanionTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            todoCompanionTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel todoCompanionInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            todoCompanionInfo.Children.Add(BindRes(new TextBlock
            {
                Text = "✓ Yapılacaklar (To-Do List)",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock todoInfoSub = new TextBlock
            {
                Text = "Öncelik kademeli akıllı masaüstü yapılacaklar listesi ve tamamlanan görev arşivi",
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            todoInfoSub.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            todoCompanionInfo.Children.Add(todoInfoSub);
            Grid.SetColumn(todoCompanionInfo, 0);
            todoCompanionTop.Children.Add(todoCompanionInfo);

            Button btnOpenTodoModalFromSettings = CreateStyledIconButton("Transparent", "Transparent", "Görev Ekle / Tamamlananlar Geçmişini Aç");
            btnOpenTodoModalFromSettings.Padding = new Thickness(10, 5, 10, 5);
            btnOpenTodoModalFromSettings.VerticalAlignment = VerticalAlignment.Center;
            btnOpenTodoModalFromSettings.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnOpenTodoModalFromSettings.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnOpenTodoModalFromSettings.Content = BindRes(new TextBlock { Text = "+ Görev / Geçmiş", FontSize = 10.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnOpenTodoModalFromSettings.Click += (s, e) => OpenTodoEditorWindow(null, 0);
            Grid.SetColumn(btnOpenTodoModalFromSettings, 1);
            todoCompanionTop.Children.Add(btnOpenTodoModalFromSettings);
            todoCompStack.Children.Add(todoCompanionTop);

            // 3-State Visibility Selector
            TextBlock todoModeLbl = new TextBlock
            {
                Text = "Masaüstü Görünürlük Modu",
                FontSize = 10.5,
                Margin = new Thickness(0, 10, 0, 5)
            };
            todoModeLbl.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            todoCompStack.Children.Add(todoModeLbl);
            UniformGrid todoModeGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 8) };
            string[] todoModeNames = { "Akıllı (Görev varken)", "Her Zaman Açık", "Kapalı" };
            Button[] todoModeBtns = new Button[3];
            Action refreshTodoModeBtns = () =>
            {
                for (int mi = 0; mi < 3; mi++)
                {
                    bool active = (todoWidgetMode == mi);
                    todoModeBtns[mi].SetResourceReference(Button.BackgroundProperty, active ? "SetActiveBtnBg" : "SetInputBg");
                    todoModeBtns[mi].SetResourceReference(Button.BorderBrushProperty, active ? "SetAccentBorder" : "SetBtnBorder");
                    TextBlock tb = todoModeBtns[mi].Content as TextBlock;
                    if (tb != null) tb.SetResourceReference(TextBlock.ForegroundProperty, active ? "AppTextPrimary" : "AppTextMuted");
                }
                todoCompanionCard.SetResourceReference(Border.BackgroundProperty, todoWidgetMode != 2 ? "SetActiveCardBg" : "SetCardBg");
                todoCompanionCard.SetResourceReference(Border.BorderBrushProperty, todoWidgetMode != 2 ? "SetAccentBorder" : "SetCardBorder");
            };
            for (int mi = 0; mi < 3; mi++)
            {
                int idx = mi;
                Button mb = CreateStretchSettingsButton("Transparent", "Transparent", todoModeNames[mi]);
                mb.Padding = new Thickness(6, 5, 6, 5);
                mb.Margin = new Thickness(mi == 0 ? 0 : 3, 0, mi == 2 ? 0 : 3, 0);
                mb.Content = new TextBlock { Text = todoModeNames[mi], FontSize = 10, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                mb.Click += (s, e) =>
                {
                    todoWidgetMode = idx;
                    SaveSettings();
                    UpdateTodoWidgetVisibility();
                    refreshTodoModeBtns();
                };
                todoModeBtns[mi] = mb;
                todoModeGrid.Children.Add(mb);
            }
            refreshTodoModeBtns();
            todoCompStack.Children.Add(todoModeGrid);

            // Priority Color Pickers
            Grid todoColorsHdr = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            todoColorsHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            todoColorsHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock todoPriColorLbl = new TextBlock { Text = "Öncelik Kademesi Renkleri", Foreground = SoftThemeBrush(160, 160, 170, 0.18, 255), FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center };
            todoPriColorLbl.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            todoColorsHdr.Children.Add(todoPriColorLbl);
            Button btnResetTodoColors = CreateStyledIconButton("Transparent", "Transparent", "Renkleri varsayılanlara döndür (Kırmızı / Yeşil / Mavi)");
            btnResetTodoColors.Padding = new Thickness(7, 2, 7, 2);
            btnResetTodoColors.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnResetTodoColors.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnResetTodoColors.Content = BindRes(new TextBlock { Text = "↺ Varsayılanlar", FontSize = 9.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            Grid.SetColumn(btnResetTodoColors, 1);
            todoColorsHdr.Children.Add(btnResetTodoColors);
            todoCompStack.Children.Add(todoColorsHdr);

            string[] urgentPresets = { "#EF4444", "#F43F5E", "#DC2626", "#F97316", "#E11D48", "#EC4899", "#FB7185" };
            string[] normalPresets = { "#22C55E", "#10B981", "#2EA043", "#14B8A6", "#84CC16", "#E2925C", "#F59E0B" };
            string[] somedayPresets = { "#38BDF8", "#3B82F6", "#60A5FA", "#6366F1", "#A78BFA", "#06B6D4", "#94A3B8" };
            List<Border> urgentSwatches = new List<Border>();
            List<Border> normalSwatches = new List<Border>();
            List<Border> somedaySwatches = new List<Border>();

            Action applyTodoColorChange = () =>
            {
                SaveSettings();
                RebuildTodoWidgetList();
                if (refreshTodoEditorAction != null) refreshTodoEditorAction();
                if (refreshTimerDetailedViewAction != null) refreshTimerDetailedViewAction();
            };

            Action<string, string[], List<Border>, Func<string>, Action<string>> buildTodoColorRow = (lbl, todoPaletteHexes, swList, getHex, setHex) =>
            {
                todoCompStack.Children.Add(BindRes(new TextBlock { Text = lbl, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 3, 0, 4) }, TextBlock.ForegroundProperty, "AppTextPrimary"));
                Grid crow = new Grid { Margin = new Thickness(0, 0, 0, 5) };
                crow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                crow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                UniformGrid ug = new UniformGrid { Columns = 7, VerticalAlignment = VerticalAlignment.Center };
                for (int si = 0; si < todoPaletteHexes.Length; si++)
                {
                    string hex = todoPaletteHexes[si];
                    Border sw = new Border
                    {
                        Width = 20,
                        Height = 20,
                        CornerRadius = new CornerRadius(10),
                        Background = HexBrush(hex),
                        BorderBrush = Brushes.White,
                        BorderThickness = new Thickness(hex.Equals(getHex(), StringComparison.OrdinalIgnoreCase) ? 2 : 0.6),
                        Cursor = Cursors.Hand,
                        ToolTip = hex
                    };
                    swList.Add(sw);
                    sw.MouseLeftButtonDown += (s, e) =>
                    {
                        setHex(hex);
                        foreach (Border b in swList) b.BorderThickness = new Thickness(0.6);
                        sw.BorderThickness = new Thickness(2);
                        applyTodoColorChange();
                    };
                    ug.Children.Add(sw);
                }
                Grid.SetColumn(ug, 0);
                crow.Children.Add(ug);

                Button btnPick = CreateStyledIconButton("Transparent", "Transparent", "Özel renk seç");
                btnPick.Margin = new Thickness(8, 0, 0, 0);
                btnPick.Padding = new Thickness(8, 3, 8, 3);
                btnPick.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
                btnPick.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
                btnPick.Content = BindRes(new TextBlock { Text = "🎨 Seç...", FontSize = 10 }, TextBlock.ForegroundProperty, "AppTextPrimary");
                btnPick.Click += (s, e) =>
                {
                    string origHex = getHex();
                    Action<string> updateSwatchesAndApply = (hex) =>
                    {
                        setHex(hex);
                        foreach (Border b in swList)
                        {
                            string t = b.ToolTip as string;
                            b.BorderThickness = new Thickness(t != null && t.Equals(hex, StringComparison.OrdinalIgnoreCase) ? 2 : 0.6);
                        }
                        applyTodoColorChange();
                    };
                    ShowOpenWidgetColorPicker(
                        settingsWindow,
                        "✓ " + lbl + " Rengi Seç",
                        origHex,
                        (hex) => updateSwatchesAndApply(hex),
                        (hex) => updateSwatchesAndApply(hex),
                        () => updateSwatchesAndApply(origHex));
                };
                Grid.SetColumn(btnPick, 1);
                crow.Children.Add(btnPick);
                todoCompStack.Children.Add(crow);
            };

            buildTodoColorRow("🔴 Acil", urgentPresets, urgentSwatches, () => todoColorUrgentHex, (h) => todoColorUrgentHex = h);
            buildTodoColorRow("🟢 Yapılacaklar", normalPresets, normalSwatches, () => todoColorNormalHex, (h) => todoColorNormalHex = h);
            buildTodoColorRow("🔵 Bi ara yapılacaklar", somedayPresets, somedaySwatches, () => todoColorSomedayHex, (h) => todoColorSomedayHex = h);

            btnResetTodoColors.Click += (s, e) =>
            {
                todoColorUrgentHex = "#EF4444";
                todoColorNormalHex = "#22C55E";
                todoColorSomedayHex = "#38BDF8";
                for (int i = 0; i < urgentSwatches.Count; i++) urgentSwatches[i].BorderThickness = new Thickness(i == 0 ? 2 : 0.6);
                for (int i = 0; i < normalSwatches.Count; i++) normalSwatches[i].BorderThickness = new Thickness(i == 0 ? 2 : 0.6);
                for (int i = 0; i < somedaySwatches.Count; i++) somedaySwatches[i].BorderThickness = new Thickness(i == 0 ? 2 : 0.6);
                applyTodoColorChange();
                ShowToast("To-Do renkleri varsayılanlara döndürüldü");
            };

            todoCompanionCard.Child = todoCompStack;
            tabPanels[1].Children.Add(todoCompanionCard);

            // Taskbar Wireless Battery Overlay Card
            Border taskbarDevCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            taskbarDevCard.SetResourceReference(Border.BackgroundProperty, showTaskbarDevices ? "SetActiveCardBg" : "SetCardBg");
            taskbarDevCard.SetResourceReference(Border.BorderBrushProperty, showTaskbarDevices ? "SetAccentBorder" : "SetCardBorder");
            StackPanel tbDevStack = new StackPanel();
            Grid tbDevTop = new Grid();
            tbDevTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            tbDevTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel tbDevInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            tbDevInfo.Children.Add(BindRes(new TextBlock
            {
                Text = "🔋 Görev Çubuğu Cihaz Şarjları",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock tbDevSub = new TextBlock
            {
                Text = "Tespit edilen kablosuz kulaklık, fare ve kumanda şarj yüzdelerini görev çubuğunun sağında gösterir",
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            tbDevSub.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            tbDevInfo.Children.Add(tbDevSub);
            Grid.SetColumn(tbDevInfo, 0);
            tbDevTop.Children.Add(tbDevInfo);

            Button btnToggleTbDev = CreateStyledIconButton("Transparent", "Transparent", "Görev çubuğunda kablosuz cihaz şarj yüzdelerini aç veya kapat");
            btnToggleTbDev.Padding = new Thickness(11, 5, 11, 5);
            btnToggleTbDev.MinWidth = 72;
            btnToggleTbDev.VerticalAlignment = VerticalAlignment.Center;
            btnToggleTbDev.SetResourceReference(Button.BackgroundProperty, showTaskbarDevices ? "SetActiveBtnBg" : "SetInputBg");
            btnToggleTbDev.SetResourceReference(Button.BorderBrushProperty, showTaskbarDevices ? "SetAccentBorder" : "SetBtnBorder");
            TextBlock txtToggleTbDev = BindRes(new TextBlock
            {
                Text = showTaskbarDevices ? "✓ Açık" : "Kapalı",
                FontSize = 11,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, showTaskbarDevices ? "AppTextPrimary" : "AppTextMuted");
            btnToggleTbDev.Content = txtToggleTbDev;
            btnToggleTbDev.Click += (s, e) =>
            {
                SetTaskbarDevicesVisible(!showTaskbarDevices);
                taskbarDevCard.SetResourceReference(Border.BackgroundProperty, showTaskbarDevices ? "SetActiveCardBg" : "SetCardBg");
                taskbarDevCard.SetResourceReference(Border.BorderBrushProperty, showTaskbarDevices ? "SetAccentBorder" : "SetCardBorder");
                btnToggleTbDev.SetResourceReference(Button.BackgroundProperty, showTaskbarDevices ? "SetActiveBtnBg" : "SetInputBg");
                btnToggleTbDev.SetResourceReference(Button.BorderBrushProperty, showTaskbarDevices ? "SetAccentBorder" : "SetBtnBorder");
                txtToggleTbDev.Text = showTaskbarDevices ? "✓ Açık" : "Kapalı";
                txtToggleTbDev.SetResourceReference(TextBlock.ForegroundProperty, showTaskbarDevices ? "AppTextPrimary" : "AppTextMuted");
            };
            Grid.SetColumn(btnToggleTbDev, 1);
            tbDevTop.Children.Add(btnToggleTbDev);
            tbDevStack.Children.Add(tbDevTop);
            taskbarDevCard.Child = tbDevStack;
            tabPanels[1].Children.Add(taskbarDevCard);

            // Low Battery Notification Toggle Card (<= 10%)
            Border lowBatCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            lowBatCard.SetResourceReference(Border.BackgroundProperty, notifyLowBattery ? "SetActiveCardBg" : "SetCardBg");
            lowBatCard.SetResourceReference(Border.BorderBrushProperty, notifyLowBattery ? "SetAccentBorder" : "SetCardBorder");
            Grid lowBatTop = new Grid();
            lowBatTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            lowBatTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel lowBatInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
            lowBatInfo.Children.Add(BindRes(new TextBlock
            {
                Text = "🔔 Düşük Pil Bildirimi (%10 ve altı)",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock lowBatSub = new TextBlock
            {
                Text = "Kablosuz cihazların pili %10 veya altına düştüğünde Windows bildirimi gönderir (şarjda yeşil, %10 altında kırmızı görünür)",
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            lowBatSub.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            lowBatInfo.Children.Add(lowBatSub);
            Grid.SetColumn(lowBatInfo, 0);
            lowBatTop.Children.Add(lowBatInfo);

            Button btnToggleLowBat = CreateStyledIconButton("Transparent", "Transparent", "Düşük pil bildirimlerini aç veya kapat");
            btnToggleLowBat.Padding = new Thickness(11, 5, 11, 5);
            btnToggleLowBat.MinWidth = 72;
            btnToggleLowBat.VerticalAlignment = VerticalAlignment.Center;
            btnToggleLowBat.SetResourceReference(Button.BackgroundProperty, notifyLowBattery ? "SetActiveBtnBg" : "SetInputBg");
            btnToggleLowBat.SetResourceReference(Button.BorderBrushProperty, notifyLowBattery ? "SetAccentBorder" : "SetBtnBorder");
            TextBlock txtToggleLowBat = BindRes(new TextBlock
            {
                Text = notifyLowBattery ? "✓ Açık" : "Kapalı",
                FontSize = 11,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, notifyLowBattery ? "AppTextPrimary" : "AppTextMuted");
            btnToggleLowBat.Content = txtToggleLowBat;
            btnToggleLowBat.Click += (s, e) =>
            {
                notifyLowBattery = !notifyLowBattery;
                SaveSettings();
                lowBatCard.SetResourceReference(Border.BackgroundProperty, notifyLowBattery ? "SetActiveCardBg" : "SetCardBg");
                lowBatCard.SetResourceReference(Border.BorderBrushProperty, notifyLowBattery ? "SetAccentBorder" : "SetCardBorder");
                btnToggleLowBat.SetResourceReference(Button.BackgroundProperty, notifyLowBattery ? "SetActiveBtnBg" : "SetInputBg");
                btnToggleLowBat.SetResourceReference(Button.BorderBrushProperty, notifyLowBattery ? "SetAccentBorder" : "SetBtnBorder");
                txtToggleLowBat.Text = notifyLowBattery ? "✓ Açık" : "Kapalı";
                txtToggleLowBat.SetResourceReference(TextBlock.ForegroundProperty, notifyLowBattery ? "AppTextPrimary" : "AppTextMuted");
            };
            Grid.SetColumn(btnToggleLowBat, 1);
            lowBatTop.Children.Add(btnToggleLowBat);
            lowBatCard.Child = lowBatTop;
            tabPanels[1].Children.Add(lowBatCard);

            // safeapricot.com Live Activity Heatmap Sync Card
            Border siteSyncCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1.2),
                Padding = new Thickness(13, 11, 13, 11),
                Margin = new Thickness(0, 0, 0, 10)
            };
            siteSyncCard.SetResourceReference(Border.BackgroundProperty, syncActivityToSite ? "SetActiveCardBg" : "SetCardBg");
            siteSyncCard.SetResourceReference(Border.BorderBrushProperty, syncActivityToSite ? "SetAccentBorder" : "SetCardBorder");
            Grid siteSyncTop = new Grid();
            siteSyncTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            siteSyncTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel siteSyncInfo = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            siteSyncInfo.Children.Add(BindRes(new TextBlock
            {
                Text = "☁ safeapricot.com Aktivite Senkronizasyonu",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock siteSyncSub = new TextBlock
            {
                Text = "Timer aktivite verilerini 15 dakikada bir (sadece değiştiğinde) sitendeki heatmap akışına otomatik gönderir",
                FontSize = 10.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            };
            siteSyncSub.SetResourceReference(TextBlock.ForegroundProperty, "SetMutedFg");
            siteSyncInfo.Children.Add(siteSyncSub);
            Grid.SetColumn(siteSyncInfo, 0);
            siteSyncTop.Children.Add(siteSyncInfo);

            StackPanel siteSyncBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button btnSyncNow = CreateStyledIconButton("Transparent", "Transparent", "Aktivite verisini hemen safeapricot.com'a gönder");
            btnSyncNow.Padding = new Thickness(9, 5, 9, 5);
            btnSyncNow.Margin = new Thickness(0, 0, 6, 0);
            btnSyncNow.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnSyncNow.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnSyncNow.Content = BindRes(new TextBlock { Text = "↻ Gönder", FontSize = 10.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnSyncNow.Click += (s, e) =>
            {
                ShowToast("☁ Aktivite verisi gönderiliyor...");
                Task.Run(() => SyncTimerActivityToSiteAsync(true, true));
            };
            siteSyncBtns.Children.Add(btnSyncNow);

            Button btnToggleSiteSync = CreateStyledIconButton("Transparent", "Transparent", "Otomatik site senkronizasyonunu aç veya kapat");
            btnToggleSiteSync.Padding = new Thickness(11, 5, 11, 5);
            btnToggleSiteSync.MinWidth = 68;
            btnToggleSiteSync.SetResourceReference(Button.BackgroundProperty, syncActivityToSite ? "SetActiveBtnBg" : "SetInputBg");
            btnToggleSiteSync.SetResourceReference(Button.BorderBrushProperty, syncActivityToSite ? "SetAccentBorder" : "SetBtnBorder");
            TextBlock txtToggleSiteSync = BindRes(new TextBlock
            {
                Text = syncActivityToSite ? "✓ Açık" : "Kapalı",
                FontSize = 11,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, syncActivityToSite ? "AppTextPrimary" : "AppTextMuted");
            btnToggleSiteSync.Content = txtToggleSiteSync;
            btnToggleSiteSync.Click += (s, e) =>
            {
                syncActivityToSite = !syncActivityToSite;
                SaveSettings();
                siteSyncCard.SetResourceReference(Border.BackgroundProperty, syncActivityToSite ? "SetActiveCardBg" : "SetCardBg");
                siteSyncCard.SetResourceReference(Border.BorderBrushProperty, syncActivityToSite ? "SetAccentBorder" : "SetCardBorder");
                btnToggleSiteSync.SetResourceReference(Button.BackgroundProperty, syncActivityToSite ? "SetActiveBtnBg" : "SetInputBg");
                btnToggleSiteSync.SetResourceReference(Button.BorderBrushProperty, syncActivityToSite ? "SetAccentBorder" : "SetBtnBorder");
                txtToggleSiteSync.Text = syncActivityToSite ? "✓ Açık" : "Kapalı";
                txtToggleSiteSync.SetResourceReference(TextBlock.ForegroundProperty, syncActivityToSite ? "AppTextPrimary" : "AppTextMuted");
                if (syncActivityToSite) Task.Run(() => SyncTimerActivityToSiteAsync(false, false));
            };
            siteSyncBtns.Children.Add(btnToggleSiteSync);
            Grid.SetColumn(siteSyncBtns, 1);
            siteSyncTop.Children.Add(siteSyncBtns);
            siteSyncCard.Child = siteSyncTop;
            tabPanels[1].Children.Add(siteSyncCard);

            // =========================================================
            // TAB 2: MODULE ORDER, VISIBILITY & TELEMETRY SUB-TOGGLES
            // =========================================================
            Border modulesOrderCard = CreateSettingsSectionCard("🧩 Ana Widget Modülleri", "Tut-sürükle veya ▲/▼ ile modülleri sıralayın, sağdaki butonla gizleyip açın");
            StackPanel modulesOrderCardStack = (StackPanel)modulesOrderCard.Child;

            StackPanel modulesOrderList = new StackPanel();
            int draggingModuleIdx = -1;
            Action rebuildModulesOrderUi = null;

            rebuildModulesOrderUi = () =>
            {
                modulesOrderList.Children.Clear();
                for (int i = 0; i < sectionOrder.Count; i++)
                {
                    int idx = i;
                    string key = sectionOrder[idx];
                    bool enabled = IsSectionEnabled(key);
                    bool isDraggingThis = (draggingModuleIdx == idx);

                    Border rowBorder = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Background = isDraggingThis ? SoftThemeBrush(34, 34, 42, 0.34, 245) : (enabled ? SoftThemeBrush(22, 22, 26, 0.11, 244) : SoftThemeBrush(18, 18, 21, 0.06, 240)),
                        BorderBrush = isDraggingThis ? HexBrush(accentColorHex) : (enabled ? SoftThemeBrush(58, 58, 66, 0.30, 215) : SoftThemeBrush(42, 42, 48, 0.16, 180)),
                        BorderThickness = new Thickness(isDraggingThis ? 1.5 : 1),
                        Padding = new Thickness(10, 6, 8, 6),
                        Margin = new Thickness(0, 0, 0, 5),
                        Cursor = Cursors.SizeNS,
                        ToolTip = "Sıralamayı değiştirmek için basılı tutup yukarı/aşağı sürükleyin"
                    };

                    Grid rg = new Grid();
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    TextBlock grip = BindRes(new TextBlock
                    {
                        Text = "⠿",
                        FontSize = 13.5,
                        Margin = new Thickness(0, 0, 8, 0),
                        VerticalAlignment = VerticalAlignment.Center
                    }, TextBlock.ForegroundProperty, isDraggingThis ? "AppAccentFg" : "AppTextMuted");
                    Grid.SetColumn(grip, 0);
                    rg.Children.Add(grip);

                    TextBlock title = BindRes(new TextBlock
                    {
                        Text = (idx + 1) + ". " + GetSectionDisplayName(key),
                        FontSize = 11.5,
                        FontWeight = FontWeights.SemiBold,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 0, 8, 0)
                    }, TextBlock.ForegroundProperty, enabled ? "AppTextPrimary" : "AppTextDim");
                    Grid.SetColumn(title, 1);
                    rg.Children.Add(title);

                    Button btnUp = CreateStyledIconButton("Transparent", "Transparent", "Yukarı Taşı");
                    btnUp.Padding = new Thickness(6, 3, 6, 3);
                    btnUp.Margin = new Thickness(0, 0, 3, 0);
                    btnUp.Background = SoftThemeBrush(30, 30, 36, 0.14, 245);
                    btnUp.BorderBrush = SoftThemeBrush(58, 58, 66, 0.25, 210);
                    btnUp.IsEnabled = (idx > 0);
                    btnUp.Opacity = (idx > 0) ? 1.0 : 0.35;
                    btnUp.Content = BindRes(new TextBlock { Text = "▲", FontSize = 9.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnUp.Click += (s, e) =>
                    {
                        if (idx > 0)
                        {
                            string tmp = sectionOrder[idx - 1];
                            sectionOrder[idx - 1] = sectionOrder[idx];
                            sectionOrder[idx] = tmp;
                            ApplyLayoutAndVisibility();
                            SaveSettings();
                            rebuildModulesOrderUi();
                        }
                        e.Handled = true;
                    };
                    Grid.SetColumn(btnUp, 2);
                    rg.Children.Add(btnUp);

                    Button btnDown = CreateStyledIconButton("Transparent", "Transparent", "Aşağı Taşı");
                    btnDown.Padding = new Thickness(6, 3, 6, 3);
                    btnDown.Margin = new Thickness(0, 0, 6, 0);
                    btnDown.Background = SoftThemeBrush(30, 30, 36, 0.14, 245);
                    btnDown.BorderBrush = SoftThemeBrush(58, 58, 66, 0.25, 210);
                    btnDown.IsEnabled = (idx < sectionOrder.Count - 1);
                    btnDown.Opacity = (idx < sectionOrder.Count - 1) ? 1.0 : 0.35;
                    btnDown.Content = BindRes(new TextBlock { Text = "▼", FontSize = 9.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnDown.Click += (s, e) =>
                    {
                        if (idx < sectionOrder.Count - 1)
                        {
                            string tmp = sectionOrder[idx + 1];
                            sectionOrder[idx + 1] = sectionOrder[idx];
                            sectionOrder[idx] = tmp;
                            ApplyLayoutAndVisibility();
                            SaveSettings();
                            rebuildModulesOrderUi();
                        }
                        e.Handled = true;
                    };
                    Grid.SetColumn(btnDown, 3);
                    rg.Children.Add(btnDown);

                    Button btnToggle = CreateStyledIconButton("Transparent", "Transparent", "Bu modülü göster veya gizle");
                    btnToggle.Background = enabled ? SoftThemeBrush(34, 34, 42, 0.32, 245) : SoftThemeBrush(20, 20, 24, 0.09, 245);
                    btnToggle.BorderBrush = enabled ? HexBrush(accentColorHex) : SoftThemeBrush(58, 58, 66, 0.25, 210);
                    btnToggle.Padding = new Thickness(9, 3, 9, 3);
                    btnToggle.MinWidth = 60;
                    btnToggle.Content = BindRes(new TextBlock
                    {
                        Text = enabled ? "✓ Açık" : "Kapalı",
                        FontSize = 10.5,
                        FontWeight = FontWeights.SemiBold
                    }, TextBlock.ForegroundProperty, enabled ? "AppTextPrimary" : "AppTextMuted");
                    btnToggle.Click += (s, e) =>
                    {
                        SetSectionEnabled(key, !IsSectionEnabled(key));
                        ApplyLayoutAndVisibility();
                        FitHeightToContentIfCompact();
                        SaveSettings();
                        rebuildModulesOrderUi();
                        e.Handled = true;
                    };
                    Grid.SetColumn(btnToggle, 4);
                    rg.Children.Add(btnToggle);

                    rowBorder.Child = rg;

                    rowBorder.MouseLeftButtonDown += (s, e) =>
                    {
                        draggingModuleIdx = idx;
                        modulesOrderList.CaptureMouse();
                        rebuildModulesOrderUi();
                        e.Handled = true;
                    };

                    modulesOrderList.Children.Add(rowBorder);
                }
            };

            modulesOrderList.MouseMove += (s, e) =>
            {
                if (draggingModuleIdx >= 0 && e.LeftButton == MouseButtonState.Pressed)
                {
                    Point pt = e.GetPosition(modulesOrderList);
                    double rowH = Math.Max(30.0, modulesOrderList.ActualHeight / Math.Max(1, sectionOrder.Count));
                    int targetIdx = (int)(pt.Y / rowH);
                    if (targetIdx < 0) targetIdx = 0;
                    if (targetIdx >= sectionOrder.Count) targetIdx = sectionOrder.Count - 1;

                    if (targetIdx != draggingModuleIdx)
                    {
                        string item = sectionOrder[draggingModuleIdx];
                        sectionOrder.RemoveAt(draggingModuleIdx);
                        sectionOrder.Insert(targetIdx, item);
                        draggingModuleIdx = targetIdx;
                        ApplyLayoutAndVisibility();
                        SaveSettings();
                        rebuildModulesOrderUi();
                    }
                }
            };

            modulesOrderList.MouseLeftButtonUp += (s, e) =>
            {
                if (draggingModuleIdx >= 0)
                {
                    draggingModuleIdx = -1;
                    if (modulesOrderList.IsMouseCaptured) modulesOrderList.ReleaseMouseCapture();
                    rebuildModulesOrderUi();
                }
            };

            rebuildModulesOrderUi();
            modulesOrderCardStack.Children.Add(modulesOrderList);
            tabPanels[2].Children.Add(modulesOrderCard);

            // Telemetry Sub-Items Visibility Section
            Border teleSubCard = CreateSettingsSectionCard("📊 Telemetri İçeriği", "Ana widget içindeki hangi donanım sensörlerinin gösterileceğini seçin");
            StackPanel teleSubStack = (StackPanel)teleSubCard.Child;

            UniformGrid teleSubGrid = new UniformGrid { Columns = 2 };
            Action rebuildTeleSubGrid = null;
            rebuildTeleSubGrid = () =>
            {
                teleSubGrid.Children.Clear();
                string[] tKeys = { "cpu", "ram", "gpu", "vram", "net", "disks" };
                string[] tLabels = {
                    "⚙ İşlemci (CPU)",
                    "📟 Bellek (RAM)",
                    "🎮 Ekran Kartı (GPU)",
                    "🎞 Video Belleği (VRAM)",
                    "⇄ Ağ Trafiği & Ping",
                    "💾 Diskler (C: & D:)"
                };
                bool[] tStates = { showTeleCpu, showTeleRam, showTeleGpu, showTeleVram, showTeleNet, showTeleDisks };

                for (int i = 0; i < tKeys.Length; i++)
                {
                    int idx = i;
                    string tk = tKeys[idx];
                    bool on = tStates[idx];

                    Button bSub = CreateStretchSettingsButton("Transparent", "Transparent", tLabels[idx]);
                    bSub.Background = on ? SoftThemeBrush(34, 34, 42, 0.32, 245) : SoftThemeBrush(20, 20, 24, 0.09, 245);
                    bSub.BorderBrush = on ? HexBrush(accentColorHex) : SoftThemeBrush(58, 58, 66, 0.25, 210);
                    bSub.Margin = new Thickness(idx % 2 == 0 ? 0 : 3, 0, idx % 2 == 0 ? 3 : 0, 6);
                    bSub.Padding = new Thickness(9, 6, 9, 6);

                    Grid bg = new Grid();
                    bg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    bg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    TextBlock lbl = BindRes(new TextBlock
                    {
                        Text = tLabels[idx],
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        VerticalAlignment = VerticalAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        Margin = new Thickness(0, 0, 8, 0)
                    }, TextBlock.ForegroundProperty, on ? "AppTextPrimary" : "AppTextMuted");
                    Grid.SetColumn(lbl, 0);
                    bg.Children.Add(lbl);

                    TextBlock stateBadge = BindRes(new TextBlock
                    {
                        Text = on ? "✓" : "✕",
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center
                    }, TextBlock.ForegroundProperty, on ? "AppAccentFg" : "AppTextDim");
                    Grid.SetColumn(stateBadge, 1);
                    bg.Children.Add(stateBadge);

                    bSub.Content = bg;
                    bSub.Click += (s, e) =>
                    {
                        if (tk == "cpu") showTeleCpu = !showTeleCpu;
                        else if (tk == "ram") showTeleRam = !showTeleRam;
                        else if (tk == "gpu") showTeleGpu = !showTeleGpu;
                        else if (tk == "vram") showTeleVram = !showTeleVram;
                        else if (tk == "net") showTeleNet = !showTeleNet;
                        else if (tk == "disks") showTeleDisks = !showTeleDisks;

                        ApplyLayoutAndVisibility();
                        FitHeightToContentIfCompact();
                        SaveSettings();
                        rebuildTeleSubGrid();
                    };
                    teleSubGrid.Children.Add(bSub);
                }
            };
            rebuildTeleSubGrid();
            teleSubStack.Children.Add(teleSubGrid);

            Button btnFitLayout = CreateStyledIconButton("Transparent", "Transparent", "Widget boyunu seçili modüllere göre otomatik sığdır");
            btnFitLayout.Margin = new Thickness(0, 4, 0, 0);
            btnFitLayout.Padding = new Thickness(10, 7, 10, 7);
            btnFitLayout.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnFitLayout.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnFitLayout.Content = BindRes(new TextBlock { Text = "📐 Widget Yüksekliğini Modüllere Göre Sığdır", FontSize = 11.5, FontWeight = FontWeights.Medium }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnFitLayout.Click += (s, e) =>
            {
                FitHeightToContentIfCompact();
                ShowToast("Yükseklik aktif modüllere göre optimize edildi");
            };
            teleSubStack.Children.Add(btnFitLayout);
            tabPanels[2].Children.Add(teleSubCard);

            syncTab1AndTab2Theme = () =>
            {
                rebuildModulesOrderUi();
                rebuildTeleSubGrid();
            };

            syncTabsUi();
            card.Child = rootLayout;
            settingsWindow.Content = card;
            settingsWindow.Show();
        }

        private void ShowOpenWidgetColorPicker(
            Window ownerWin,
            string title,
            string initialHex,
            Action<string> onApply,
            Action<string> onLivePreview = null,
            Action onCancelRevert = null)
        {
            if (colorPickerWindow != null)
            {
                try { colorPickerWindow.Close(); } catch { }
                colorPickerWindow = null;
            }

            UpdateAppThemeResources();

            Color initCol = ParseColor("#E2925C");
            try
            {
                if (!string.IsNullOrEmpty(initialHex))
                    initCol = ParseColor(initialHex);
            }
            catch { }
            string origHex = string.Format("#{0:X2}{1:X2}{2:X2}", initCol.R, initCol.G, initCol.B);

            double curH = 24.0, curS = 0.70, curV = 0.89;
            RgbToHsv(initCol.R, initCol.G, initCol.B, out curH, out curS, out curV);
            string currentHex = origHex;
            bool isSyncingInputs = false;
            bool applied = false;
            DateTime lastPreviewUtc = DateTime.MinValue;

            colorPickerWindow = new Window
            {
                Title = string.IsNullOrEmpty(title) ? "Renk Seçici" : title,
                Width = 372,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = (ownerWin != null && ownerWin.IsVisible) ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                ShowInTaskbar = false,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            if (ownerWin != null && ownerWin.IsVisible)
            {
                try { colorPickerWindow.Owner = ownerWin; } catch { }
            }
            TextOptions.SetTextFormattingMode(colorPickerWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(colorPickerWindow, TextRenderingMode.ClearType);
            TryApplyWindowIcon(colorPickerWindow);

            Border card = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };
            card.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            card.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 18, Opacity = 0.74 };

            StackPanel root = new StackPanel();

            // Draggable Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { colorPickerWindow.DragMove(); } catch { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel hdrLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            hdrLeft.Children.Add(BindRes(new TextBlock
            {
                Text = string.IsNullOrEmpty(title) ? "🎨 Renk Seç" : title,
                FontSize = 13.5,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            hdrLeft.Children.Add(BindRes(new TextBlock
            {
                Text = "Spektrum, HEX, RGB veya ekrandan hassas seçim",
                FontSize = 10,
                Margin = new Thickness(0, 1, 0, 0)
            }, TextBlock.ForegroundProperty, "AppTextMuted"));
            Grid.SetColumn(hdrLeft, 0);
            hdr.Children.Add(hdrLeft);

            Button btnClose = CreateStyledIconButton("Transparent", "Transparent", "Kapat (Esc)");
            btnClose.Padding = new Thickness(8, 3, 8, 3);
            btnClose.VerticalAlignment = VerticalAlignment.Top;
            btnClose.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnClose.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnClose.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnClose.Click += (s, e) => colorPickerWindow.Close();
            Grid.SetColumn(btnClose, 1);
            hdr.Children.Add(btnClose);
            root.Children.Add(hdr);

            // 1. 2D Saturation-Value Canvas (324 x 150)
            double svWidth = 324.0;
            double svHeight = 150.0;
            Border svBorder = BindRes(new Border
            {
                Width = svWidth,
                Height = svHeight,
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Cross,
                Margin = new Thickness(0, 0, 0, 9),
                HorizontalAlignment = HorizontalAlignment.Center
            }, Border.BorderBrushProperty, "SetBtnBorder");

            Grid svGrid = new Grid();
            Border hueBaseLayer = new Border { Background = new SolidColorBrush(HsvToRgb(curH, 1.0, 1.0)) };

            LinearGradientBrush whiteHoriz = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(1, 0));
            whiteHoriz.Freeze();
            Border satLayer = new Border { Background = whiteHoriz };

            LinearGradientBrush blackVert = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0, 0), new Point(0, 1));
            blackVert.Freeze();
            Border valLayer = new Border { Background = blackVert };

            Canvas svCanvas = new Canvas { Width = svWidth, Height = svHeight };
            Border svThumb = new Border
            {
                Width = 16,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2.2),
                Background = new SolidColorBrush(initCol),
                IsHitTestVisible = false
            };
            svThumb.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 5, ShadowDepth = 0, Opacity = 0.92 };
            svCanvas.Children.Add(svThumb);

            svGrid.Children.Add(hueBaseLayer);
            svGrid.Children.Add(satLayer);
            svGrid.Children.Add(valLayer);
            svGrid.Children.Add(svCanvas);
            svBorder.Child = svGrid;
            root.Children.Add(svBorder);

            // 2. Rainbow Hue Bar (324 x 16)
            Border hueBarBorder = BindRes(new Border
            {
                Width = svWidth,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 0, 10),
                HorizontalAlignment = HorizontalAlignment.Center
            }, Border.BorderBrushProperty, "SetBtnBorder");

            LinearGradientBrush rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 0.00));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 0), 0.17));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 0), 0.33));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 255), 0.50));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 0, 255), 0.67));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 255), 0.83));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 1.00));
            rainbow.Freeze();

            Canvas hueCanvas = new Canvas { Width = svWidth, Height = 16, Background = rainbow };
            Border hueThumb = new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(7),
                Background = new SolidColorBrush(HsvToRgb(curH, 1.0, 1.0)),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                IsHitTestVisible = false
            };
            hueThumb.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 0, Opacity = 0.85 };
            hueCanvas.Children.Add(hueThumb);
            hueBarBorder.Child = hueCanvas;
            root.Children.Add(hueBarBorder);

            // 3. Preview + HEX + Eyedropper + Copy Card
            Border infoCard = BindRes(BindRes(new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 8)
            }, Border.BackgroundProperty, "SetCardBg"), Border.BorderBrushProperty, "SetCardBorder");

            Grid infoRow = new Grid();
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5) });
            infoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border swatchHost = BindRes(new Border
            {
                Width = 56,
                Height = 30,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1),
                ClipToBounds = true
            }, Border.BorderBrushProperty, "SetBtnBorder");
            UniformGrid splitSwatch = new UniformGrid { Columns = 2 };
            Border oldSwatch = new Border
            {
                Background = new SolidColorBrush(initCol),
                Cursor = Cursors.Hand,
                ToolTip = "Önceki renk: " + origHex + " (geri dönmek için tıkla)"
            };
            Border newSwatch = new Border
            {
                Background = new SolidColorBrush(initCol),
                ToolTip = "Seçilen yeni renk"
            };
            splitSwatch.Children.Add(oldSwatch);
            splitSwatch.Children.Add(newSwatch);
            swatchHost.Child = splitSwatch;
            Grid.SetColumn(swatchHost, 0);
            infoRow.Children.Add(swatchHost);

            TextBox txtHex = new TextBox
            {
                Text = origHex,
                Height = 30,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 4, 8, 4),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                FontFamily = new FontFamily("Consolas"),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            txtHex.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtHex.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            txtHex.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtHex.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            Grid.SetColumn(txtHex, 2);
            infoRow.Children.Add(txtHex);

            Button btnEyedropper = CreateStyledIconButton("Transparent", "Transparent", "Ekrandan herhangi bir pikseli seç");
            btnEyedropper.Width = 30;
            btnEyedropper.Height = 30;
            btnEyedropper.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnEyedropper.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnEyedropper.Content = BindRes(new TextBlock { Text = "💧", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnEyedropper, 4);
            infoRow.Children.Add(btnEyedropper);

            Button btnCopyHex = CreateStyledIconButton("Transparent", "Transparent", "HEX kodunu panoya kopyala");
            btnCopyHex.Width = 30;
            btnCopyHex.Height = 30;
            btnCopyHex.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnCopyHex.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnCopyHex.Content = BindRes(new TextBlock { Text = "📋", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            Grid.SetColumn(btnCopyHex, 6);
            infoRow.Children.Add(btnCopyHex);

            infoCard.Child = infoRow;
            root.Children.Add(infoCard);

            // 4. RGB Precision Row (3 equal columns)
            Grid rgbGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            rgbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rgbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            rgbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rgbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
            rgbGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            TextBox txtR = null, txtG = null, txtB = null;
            Func<string, string, byte, int, TextBox> createRgbBox = (tagText, labelHex, initByte, colIdx) =>
            {
                Border box = BindRes(BindRes(new Border
                {
                    CornerRadius = new CornerRadius(7),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(8, 4, 8, 4)
                }, Border.BackgroundProperty, "SetInputBg"), Border.BorderBrushProperty, "SetBtnBorder");

                Grid g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                TextBlock lbl = new TextBlock
                {
                    Text = tagText,
                    Foreground = HexBrush(labelHex),
                    FontSize = 10.5,
                    FontWeight = FontWeights.Bold,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0)
                };
                Grid.SetColumn(lbl, 0);
                g.Children.Add(lbl);

                TextBox tb = new TextBox
                {
                    Text = initByte.ToString(),
                    Background = Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    FontFamily = new FontFamily("Consolas"),
                    HorizontalContentAlignment = HorizontalAlignment.Right,
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                tb.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
                tb.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
                Grid.SetColumn(tb, 1);
                g.Children.Add(tb);

                box.Child = g;
                Grid.SetColumn(box, colIdx);
                rgbGrid.Children.Add(box);
                return tb;
            };
            txtR = createRgbBox("R", "#F87171", initCol.R, 0);
            txtG = createRgbBox("G", "#4ADE80", initCol.G, 2);
            txtB = createRgbBox("B", "#60A5FA", initCol.B, 4);
            root.Children.Add(rgbGrid);

            // 5. Curated Quick Palette (2 rows x 8 = 16 swatches)
            string[] quickPalette = {
                "#FFFFFF", "#FAF6F2", "#E2E8F0", "#94A3B8", "#E2925C", "#F97316", "#F59E0B", "#EF4444",
                "#F43F5E", "#EC4899", "#A78BFA", "#8B5CF6", "#6366F1", "#3B82F6", "#38BDF8", "#10B981"
            };
            UniformGrid paletteGrid = new UniformGrid { Columns = 8, Margin = new Thickness(0, 0, 0, 12) };
            List<Border> quickSwatches = new List<Border>();
            for (int pi = 0; pi < quickPalette.Length; pi++)
            {
                string qHex = quickPalette[pi];
                Border qSw = new Border
                {
                    Width = 24,
                    Height = 24,
                    CornerRadius = new CornerRadius(12),
                    Background = HexBrush(qHex),
                    BorderBrush = Brushes.White,
                    BorderThickness = new Thickness(qHex.Equals(origHex, StringComparison.OrdinalIgnoreCase) ? 2 : 0.6),
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(0, 3, 0, 3),
                    ToolTip = qHex,
                    Tag = qHex
                };
                quickSwatches.Add(qSw);
                paletteGrid.Children.Add(qSw);
            }
            root.Children.Add(paletteGrid);

            // 6. Footer Row
            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });

            Button btnCancel = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", "İptal et ve önceki renge dön (Esc)"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnCancel.Padding = new Thickness(8, 7, 8, 7);
            btnCancel.Content = BindRes(new TextBlock { Text = "İptal", FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnCancel.Click += (s, e) => colorPickerWindow.Close();
            Grid.SetColumn(btnCancel, 0);
            footer.Children.Add(btnCancel);

            Button btnConfirm = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", "Seçilen rengi uygula (Enter)"), Button.BackgroundProperty, "SetActiveBtnBg"), Button.BorderBrushProperty, "SetAccentBorder");
            btnConfirm.Padding = new Thickness(8, 7, 8, 7);
            btnConfirm.Content = BindRes(new TextBlock { Text = "✓ Uygula", FontSize = 11.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnConfirm, 2);
            footer.Children.Add(btnConfirm);
            root.Children.Add(footer);

            Action<bool> applyCurrentColor = (triggerImmediatePreview) =>
            {
                Color c = HsvToRgb(curH, curS, curV);
                currentHex = string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
                Color pureHue = HsvToRgb(curH, 1.0, 1.0);

                Canvas.SetLeft(svThumb, Math.Max(0, Math.Min(svWidth - 16, curS * svWidth - 8)));
                Canvas.SetTop(svThumb, Math.Max(0, Math.Min(svHeight - 16, (1.0 - curV) * svHeight - 8)));
                svThumb.Background = new SolidColorBrush(c);

                Canvas.SetLeft(hueThumb, Math.Max(0, Math.Min(svWidth - 14, (curH / 360.0) * svWidth - 7)));
                Canvas.SetTop(hueThumb, 0);
                hueThumb.Background = new SolidColorBrush(pureHue);
                hueBaseLayer.Background = new SolidColorBrush(pureHue);

                newSwatch.Background = new SolidColorBrush(c);

                isSyncingInputs = true;
                try
                {
                    if (!txtHex.IsFocused) txtHex.Text = currentHex;
                    if (!txtR.IsFocused) txtR.Text = c.R.ToString();
                    if (!txtG.IsFocused) txtG.Text = c.G.ToString();
                    if (!txtB.IsFocused) txtB.Text = c.B.ToString();
                }
                finally
                {
                    isSyncingInputs = false;
                }

                for (int i = 0; i < quickSwatches.Count; i++)
                {
                    Border qSw = quickSwatches[i];
                    string qHex = qSw.Tag as string;
                    bool matched = qHex != null && qHex.Equals(currentHex, StringComparison.OrdinalIgnoreCase);
                    qSw.BorderThickness = new Thickness(matched ? 2 : 0.6);
                }

                if (onLivePreview != null)
                {
                    DateTime nowUtc = DateTime.UtcNow;
                    if (triggerImmediatePreview || (nowUtc - lastPreviewUtc).TotalMilliseconds >= 45)
                    {
                        lastPreviewUtc = nowUtc;
                        onLivePreview(currentHex);
                    }
                }
            };

            // Initial thumb placement (no extra save/preview on open)
            Canvas.SetLeft(svThumb, Math.Max(0, Math.Min(svWidth - 16, curS * svWidth - 8)));
            Canvas.SetTop(svThumb, Math.Max(0, Math.Min(svHeight - 16, (1.0 - curV) * svHeight - 8)));
            Canvas.SetLeft(hueThumb, Math.Max(0, Math.Min(svWidth - 14, (curH / 360.0) * svWidth - 7)));
            Canvas.SetTop(hueThumb, 0);

            // SV Mouse Interaction
            Action<Point, bool> handleSvMouse = (pt, forcePreview) =>
            {
                curS = Math.Max(0.0, Math.Min(1.0, pt.X / svWidth));
                curV = Math.Max(0.0, Math.Min(1.0, 1.0 - (pt.Y / svHeight)));
                applyCurrentColor(forcePreview);
            };
            svBorder.MouseLeftButtonDown += (s, e) =>
            {
                svBorder.CaptureMouse();
                handleSvMouse(e.GetPosition(svCanvas), false);
                e.Handled = true;
            };
            svBorder.MouseMove += (s, e) =>
            {
                if (svBorder.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                {
                    handleSvMouse(e.GetPosition(svCanvas), false);
                    e.Handled = true;
                }
            };
            svBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (svBorder.IsMouseCaptured)
                {
                    svBorder.ReleaseMouseCapture();
                    handleSvMouse(e.GetPosition(svCanvas), true);
                }
                e.Handled = true;
            };

            // Hue Bar Interaction
            Action<Point, bool> handleHueMouse = (pt, forcePreview) =>
            {
                curH = Math.Max(0.0, Math.Min(360.0, (pt.X / svWidth) * 360.0));
                applyCurrentColor(forcePreview);
            };
            hueBarBorder.MouseLeftButtonDown += (s, e) =>
            {
                hueBarBorder.CaptureMouse();
                handleHueMouse(e.GetPosition(hueCanvas), false);
                e.Handled = true;
            };
            hueBarBorder.MouseMove += (s, e) =>
            {
                if (hueBarBorder.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                {
                    handleHueMouse(e.GetPosition(hueCanvas), false);
                    e.Handled = true;
                }
            };
            hueBarBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (hueBarBorder.IsMouseCaptured)
                {
                    hueBarBorder.ReleaseMouseCapture();
                    handleHueMouse(e.GetPosition(hueCanvas), true);
                }
                e.Handled = true;
            };

            // Reset to original color when clicking Before half
            oldSwatch.MouseLeftButtonDown += (s, e) =>
            {
                RgbToHsv(initCol.R, initCol.G, initCol.B, out curH, out curS, out curV);
                isSyncingInputs = true;
                txtHex.Text = origHex;
                txtR.Text = initCol.R.ToString();
                txtG.Text = initCol.G.ToString();
                txtB.Text = initCol.B.ToString();
                isSyncingInputs = false;
                applyCurrentColor(true);
            };

            // Quick palette clicks
            for (int i = 0; i < quickSwatches.Count; i++)
            {
                Border qSw = quickSwatches[i];
                string qHex = qSw.Tag as string;
                qSw.MouseLeftButtonDown += (s, e) =>
                {
                    try
                    {
                        Color qc = ParseColor(qHex);
                        RgbToHsv(qc.R, qc.G, qc.B, out curH, out curS, out curV);
                        isSyncingInputs = true;
                        txtHex.Text = qHex;
                        txtR.Text = qc.R.ToString();
                        txtG.Text = qc.G.ToString();
                        txtB.Text = qc.B.ToString();
                        isSyncingInputs = false;
                        applyCurrentColor(true);
                    }
                    catch { }
                };
            }

            // HEX TextChanged
            txtHex.TextChanged += (s, e) =>
            {
                if (isSyncingInputs) return;
                string raw = (txtHex.Text ?? "").Trim();
                if (!raw.StartsWith("#")) raw = "#" + raw;
                if (raw.Length == 7)
                {
                    try
                    {
                        Color hc = ParseColor(raw);
                        RgbToHsv(hc.R, hc.G, hc.B, out curH, out curS, out curV);
                        applyCurrentColor(true);
                    }
                    catch { }
                }
            };

            // RGB TextChanged
            Action handleRgbChanged = () =>
            {
                if (isSyncingInputs) return;
                int rv, gv, bv;
                if (int.TryParse((txtR.Text ?? "").Trim(), out rv) &&
                    int.TryParse((txtG.Text ?? "").Trim(), out gv) &&
                    int.TryParse((txtB.Text ?? "").Trim(), out bv))
                {
                    if (rv >= 0 && rv <= 255 && gv >= 0 && gv <= 255 && bv >= 0 && bv <= 255)
                    {
                        RgbToHsv((byte)rv, (byte)gv, (byte)bv, out curH, out curS, out curV);
                        applyCurrentColor(true);
                    }
                }
            };
            txtR.TextChanged += (s, e) => handleRgbChanged();
            txtG.TextChanged += (s, e) => handleRgbChanged();
            txtB.TextChanged += (s, e) => handleRgbChanged();

            // Copy HEX button
            btnCopyHex.Click += (s, e) =>
            {
                try
                {
                    System.Windows.Clipboard.SetDataObject(currentHex, false);
                    ShowToast("📋 Kopyalandı: " + currentHex);
                }
                catch { }
            };

            // Screen Eyedropper button
            btnEyedropper.Click += (s, e) =>
            {
                try
                {
                    colorPickerWindow.Hide();
                    System.Threading.Thread.Sleep(75);
                    System.Drawing.Rectangle vs = System.Windows.Forms.SystemInformation.VirtualScreen;
                    string pickedFromScreen = null;
                    using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(vs.Width, vs.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                    {
                        using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
                        {
                            g.CopyFromScreen(vs.Left, vs.Top, 0, 0, vs.Size, System.Drawing.CopyPixelOperation.SourceCopy);
                        }
                        using (ScreenEyedropperForm eye = new ScreenEyedropperForm(bmp, vs))
                        {
                            if (eye.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrEmpty(eye.PickedHex))
                            {
                                pickedFromScreen = eye.PickedHex;
                            }
                        }
                    }

                    colorPickerWindow.Show();
                    colorPickerWindow.Activate();

                    if (!string.IsNullOrEmpty(pickedFromScreen))
                    {
                        Color ec = ParseColor(pickedFromScreen);
                        RgbToHsv(ec.R, ec.G, ec.B, out curH, out curS, out curV);
                        isSyncingInputs = true;
                        txtHex.Text = pickedFromScreen;
                        txtR.Text = ec.R.ToString();
                        txtG.Text = ec.G.ToString();
                        txtB.Text = ec.B.ToString();
                        isSyncingInputs = false;
                        applyCurrentColor(true);
                    }
                }
                catch
                {
                    try
                    {
                        if (colorPickerWindow != null)
                        {
                            colorPickerWindow.Show();
                            colorPickerWindow.Activate();
                        }
                    }
                    catch { }
                }
            };

            Action confirmAndClose = () =>
            {
                applied = true;
                if (onApply != null) onApply(currentHex);
                try { colorPickerWindow.Close(); } catch { }
            };
            btnConfirm.Click += (s, e) => confirmAndClose();

            colorPickerWindow.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    colorPickerWindow.Close();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter)
                {
                    confirmAndClose();
                    e.Handled = true;
                }
            };

            colorPickerWindow.Closed += (s, e) =>
            {
                colorPickerWindow = null;
                if (!applied && onCancelRevert != null)
                {
                    onCancelRevert();
                }
            };

            card.Child = root;
            colorPickerWindow.Content = card;
            colorPickerWindow.Show();
            colorPickerWindow.Activate();
        }

        private FrameworkElement CreateInteractiveSpectrumPicker(string initialHex, Action<string> onColorPicked)
        {
            double currentH = 24, currentS = 0.70, currentV = 0.89;
            try
            {
                Color c = ParseColor(initialHex);
                RgbToHsv(c.R, c.G, c.B, out currentH, out currentS, out currentV);
            }
            catch { }

            StackPanel container = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };

            double svWidth = 322;
            double svHeight = 96;

            // 1. 2D Saturation-Brightness (SV) Box
            Border svBorder = BindRes(new Border
            {
                Width = svWidth,
                Height = svHeight,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Cross,
                Margin = new Thickness(0, 0, 0, 8)
            }, Border.BorderBrushProperty, "SetBtnBorder");

            Grid svGrid = new Grid();
            Border hueBaseLayer = new Border { Background = new SolidColorBrush(HsvToRgb(currentH, 1.0, 1.0)) };

            LinearGradientBrush whiteHoriz = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(1, 0));
            whiteHoriz.Freeze();
            Border satLayer = new Border { Background = whiteHoriz };

            LinearGradientBrush blackVert = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0, 0), new Point(0, 1));
            blackVert.Freeze();
            Border valLayer = new Border { Background = blackVert };

            Canvas svCanvas = new Canvas { Width = svWidth, Height = svHeight };
            Border svThumb = new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(7),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                Background = Brushes.Transparent,
                IsHitTestVisible = false
            };
            svThumb.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 0, Opacity = 0.9 };
            svCanvas.Children.Add(svThumb);

            svGrid.Children.Add(hueBaseLayer);
            svGrid.Children.Add(satLayer);
            svGrid.Children.Add(valLayer);
            svGrid.Children.Add(svCanvas);
            svBorder.Child = svGrid;

            // 2. Rainbow Hue Bar
            Border hueBarBorder = BindRes(new Border
            {
                Width = svWidth,
                Height = 16,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Hand
            }, Border.BorderBrushProperty, "SetBtnBorder");

            LinearGradientBrush rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 0.00));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 0), 0.17));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 0), 0.33));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 255), 0.50));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 0, 255), 0.67));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 255), 0.83));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 1.00));
            rainbow.Freeze();

            Canvas hueCanvas = new Canvas { Width = svWidth, Height = 16, Background = rainbow };
            Border hueThumb = new Border
            {
                Width = 8,
                Height = 16,
                CornerRadius = new CornerRadius(3),
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                IsHitTestVisible = false
            };
            hueCanvas.Children.Add(hueThumb);
            hueBarBorder.Child = hueCanvas;

            Action updateThumbsAndNotify = () =>
            {
                Canvas.SetLeft(svThumb, Math.Max(0, Math.Min(svWidth - 14, currentS * svWidth - 7)));
                Canvas.SetTop(svThumb, Math.Max(0, Math.Min(svHeight - 14, (1.0 - currentV) * svHeight - 7)));
                Canvas.SetLeft(hueThumb, Math.Max(0, Math.Min(svWidth - 8, (currentH / 360.0) * svWidth - 4)));

                hueBaseLayer.Background = new SolidColorBrush(HsvToRgb(currentH, 1.0, 1.0));
                Color picked = HsvToRgb(currentH, currentS, currentV);
                string hex = string.Format("#{0:X2}{1:X2}{2:X2}", picked.R, picked.G, picked.B);
                if (onColorPicked != null) onColorPicked(hex);
            };

            // Position thumbs initially without triggering redundant save
            Canvas.SetLeft(svThumb, Math.Max(0, Math.Min(svWidth - 14, currentS * svWidth - 7)));
            Canvas.SetTop(svThumb, Math.Max(0, Math.Min(svHeight - 14, (1.0 - currentV) * svHeight - 7)));
            Canvas.SetLeft(hueThumb, Math.Max(0, Math.Min(svWidth - 8, (currentH / 360.0) * svWidth - 4)));

            Action<Point> handleSvMouse = (pt) =>
            {
                currentS = Math.Max(0.0, Math.Min(1.0, pt.X / svWidth));
                currentV = Math.Max(0.05, Math.Min(1.0, 1.0 - (pt.Y / svHeight)));
                updateThumbsAndNotify();
            };

            svBorder.MouseLeftButtonDown += (s, e) =>
            {
                svBorder.CaptureMouse();
                handleSvMouse(e.GetPosition(svCanvas));
                e.Handled = true;
            };
            svBorder.MouseMove += (s, e) =>
            {
                if (svBorder.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                {
                    handleSvMouse(e.GetPosition(svCanvas));
                    e.Handled = true;
                }
            };
            svBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (svBorder.IsMouseCaptured) svBorder.ReleaseMouseCapture();
                e.Handled = true;
            };

            Action<Point> handleHueMouse = (pt) =>
            {
                currentH = Math.Max(0.0, Math.Min(360.0, (pt.X / svWidth) * 360.0));
                updateThumbsAndNotify();
            };

            hueBarBorder.MouseLeftButtonDown += (s, e) =>
            {
                hueBarBorder.CaptureMouse();
                handleHueMouse(e.GetPosition(hueCanvas));
                e.Handled = true;
            };
            hueBarBorder.MouseMove += (s, e) =>
            {
                if (hueBarBorder.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                {
                    handleHueMouse(e.GetPosition(hueCanvas));
                    e.Handled = true;
                }
            };
            hueBarBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (hueBarBorder.IsMouseCaptured) hueBarBorder.ReleaseMouseCapture();
                e.Handled = true;
            };

            container.Children.Add(svBorder);
            container.Children.Add(hueBarBorder);
            return container;
        }

        private class ScreenEyedropperForm : System.Windows.Forms.Form
        {
            private readonly System.Drawing.Bitmap snapshot;
            private System.Drawing.Point hoverPt;
            private System.Drawing.Color hoverColor;
            public string PickedHex;

            public ScreenEyedropperForm(System.Drawing.Bitmap bmp, System.Drawing.Rectangle bounds)
            {
                this.snapshot = bmp;
                this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
                this.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
                this.Bounds = bounds;
                this.TopMost = true;
                this.ShowInTaskbar = false;
                this.DoubleBuffered = true;
                this.KeyPreview = true;
                this.Cursor = System.Windows.Forms.Cursors.Cross;

                System.Drawing.Point curScreen = System.Windows.Forms.Cursor.Position;
                this.hoverPt = new System.Drawing.Point(curScreen.X - bounds.Left, curScreen.Y - bounds.Top);
                UpdateHoverSample(this.hoverPt.X, this.hoverPt.Y);
            }

            private void UpdateHoverSample(int x, int y)
            {
                int px = Math.Max(0, Math.Min(snapshot.Width - 1, x));
                int py = Math.Max(0, Math.Min(snapshot.Height - 1, y));
                hoverPt = new System.Drawing.Point(px, py);
                hoverColor = snapshot.GetPixel(px, py);
                PickedHex = string.Format("#{0:X2}{1:X2}{2:X2}", hoverColor.R, hoverColor.G, hoverColor.B);
            }

            protected override void OnMouseMove(System.Windows.Forms.MouseEventArgs e)
            {
                UpdateHoverSample(e.X, e.Y);
                Invalidate();
                base.OnMouseMove(e);
            }

            protected override void OnMouseDown(System.Windows.Forms.MouseEventArgs e)
            {
                if (e.Button == System.Windows.Forms.MouseButtons.Left)
                {
                    UpdateHoverSample(e.X, e.Y);
                    this.DialogResult = System.Windows.Forms.DialogResult.OK;
                    this.Close();
                }
                else if (e.Button == System.Windows.Forms.MouseButtons.Right)
                {
                    this.DialogResult = System.Windows.Forms.DialogResult.Cancel;
                    this.Close();
                }
                base.OnMouseDown(e);
            }

            protected override void OnKeyDown(System.Windows.Forms.KeyEventArgs e)
            {
                if (e.KeyCode == System.Windows.Forms.Keys.Escape)
                {
                    this.DialogResult = System.Windows.Forms.DialogResult.Cancel;
                    this.Close();
                }
                base.OnKeyDown(e);
            }

            protected override void OnPaint(System.Windows.Forms.PaintEventArgs e)
            {
                e.Graphics.DrawImageUnscaled(snapshot, 0, 0);
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                int badgeW = 132;
                int badgeH = 38;
                int bx = hoverPt.X + 18;
                int by = hoverPt.Y + 18;
                if (bx + badgeW > this.ClientSize.Width - 8) bx = hoverPt.X - badgeW - 14;
                if (by + badgeH > this.ClientSize.Height - 8) by = hoverPt.Y - badgeH - 14;
                if (bx < 4) bx = 4;
                if (by < 4) by = 4;

                using (var bgBr = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(236, 18, 18, 22)))
                using (var bdPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(215, 255, 255, 255), 1f))
                using (var swBr = new System.Drawing.SolidBrush(hoverColor))
                using (var swPen = new System.Drawing.Pen(System.Drawing.Color.White, 1.2f))
                using (var fHex = new System.Drawing.Font("Consolas", 9.5f, System.Drawing.FontStyle.Bold))
                using (var fHint = new System.Drawing.Font("Segoe UI", 7.5f))
                using (var fgBr = new System.Drawing.SolidBrush(System.Drawing.Color.White))
                using (var hintBr = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(185, 192, 204)))
                {
                    e.Graphics.FillRectangle(bgBr, bx, by, badgeW, badgeH);
                    e.Graphics.DrawRectangle(bdPen, bx, by, badgeW, badgeH);
                    e.Graphics.FillRectangle(swBr, bx + 8, by + 9, 20, 20);
                    e.Graphics.DrawRectangle(swPen, bx + 8, by + 9, 20, 20);
                    e.Graphics.DrawString(PickedHex ?? "#000000", fHex, fgBr, bx + 35, by + 5);
                    e.Graphics.DrawString("Tıkla · Esc", fHint, hintBr, bx + 35, by + 21);
                }
            }
        }

        private static Color HsvToRgb(double h, double s, double v)
        {
            double c = v * s;
            double x = c * (1.0 - Math.Abs(((h / 60.0) % 2.0) - 1.0));
            double m = v - c;
            double r1 = 0, g1 = 0, b1 = 0;

            if (h < 60) { r1 = c; g1 = x; b1 = 0; }
            else if (h < 120) { r1 = x; g1 = c; b1 = 0; }
            else if (h < 180) { r1 = 0; g1 = c; b1 = x; }
            else if (h < 240) { r1 = 0; g1 = x; b1 = c; }
            else if (h < 300) { r1 = x; g1 = 0; b1 = c; }
            else { r1 = c; g1 = 0; b1 = x; }

            byte r = (byte)Math.Round(Math.Max(0, Math.Min(255, (r1 + m) * 255.0)));
            byte g = (byte)Math.Round(Math.Max(0, Math.Min(255, (g1 + m) * 255.0)));
            byte b = (byte)Math.Round(Math.Max(0, Math.Min(255, (b1 + m) * 255.0)));
            return Color.FromRgb(r, g, b);
        }

        private static void RgbToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
        {
            double rd = r / 255.0;
            double gd = g / 255.0;
            double bd = b / 255.0;
            double max = Math.Max(rd, Math.Max(gd, bd));
            double min = Math.Min(rd, Math.Min(gd, bd));
            double delta = max - min;

            h = 0;
            if (delta > 0.0001)
            {
                if (max == rd) h = 60.0 * (((gd - bd) / delta) % 6.0);
                else if (max == gd) h = 60.0 * (((bd - rd) / delta) + 2.0);
                else h = 60.0 * (((rd - gd) / delta) + 4.0);
                if (h < 0) h += 360.0;
            }
            s = max <= 0.0001 ? 0 : delta / max;
            v = max;
        }

        private string ResolveCurrentWallpaperPath()
        {
            try
            {
                StringBuilder sb = new StringBuilder(1024);
                if (SystemParametersInfo(SPI_GETDESKWALLPAPER, (uint)sb.Capacity, sb, 0))
                {
                    string p = sb.ToString().Trim();
                    if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
                }
            }
            catch { }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"))
                {
                    if (key != null)
                    {
                        string regPath = key.GetValue("WallPaper") as string;
                        if (!string.IsNullOrEmpty(regPath))
                        {
                            regPath = regPath.Trim();
                            if (File.Exists(regPath)) return regPath;
                        }
                    }
                }
            }
            catch { }

            try
            {
                string transcoded = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Microsoft", "Windows", "Themes", "TranscodedWallpaper");
                if (File.Exists(transcoded)) return transcoded;
            }
            catch { }

            return null;
        }

        private string ExtractWallpaperAccentHex()
        {
            string wallpaperPath = ResolveCurrentWallpaperPath();
            if (string.IsNullOrEmpty(wallpaperPath)) return null;

            try
            {
                const int sampleSize = 48;
                const int hueBins = 24;
                double[] binWeight = new double[hueBins];
                double[] binR = new double[hueBins];
                double[] binG = new double[hueBins];
                double[] binB = new double[hueBins];

                double fallbackWeight = 0;
                double fallbackR = 0, fallbackG = 0, fallbackB = 0;

                using (FileStream fs = new FileStream(wallpaperPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (System.Drawing.Image srcImg = System.Drawing.Image.FromStream(fs, false, false))
                using (System.Drawing.Bitmap smallBmp = new System.Drawing.Bitmap(sampleSize, sampleSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(smallBmp))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                        g.DrawImage(srcImg, 0, 0, sampleSize, sampleSize);
                    }

                    for (int y = 0; y < sampleSize; y++)
                    {
                        for (int x = 0; x < sampleSize; x++)
                        {
                            System.Drawing.Color px = smallBmp.GetPixel(x, y);
                            if (px.A < 128) continue;

                            double lum = (0.299 * px.R + 0.587 * px.G + 0.114 * px.B) / 255.0;
                            double h, s, v;
                            RgbToHsv(px.R, px.G, px.B, out h, out s, out v);

                            // Keep a mid-tone fallback in case the wallpaper is nearly monochrome
                            if (lum >= 0.10 && lum <= 0.90)
                            {
                                double fw = 0.2 + s;
                                fallbackWeight += fw;
                                fallbackR += px.R * fw;
                                fallbackG += px.G * fw;
                                fallbackB += px.B * fw;
                            }

                            // Skip near-black, near-white, and dull grays for primary vibrant accent
                            if (v < 0.15 || lum < 0.08) continue;
                            if (lum > 0.92 && s < 0.18) continue;
                            if (s < 0.18) continue;

                            int bin = ((int)Math.Floor(h / (360.0 / hueBins))) % hueBins;
                            if (bin < 0) bin += hueBins;

                            double w = (0.35 + s * 1.45) * (0.40 + v * 0.60);
                            binWeight[bin] += w;
                            binR[bin] += px.R * w;
                            binG[bin] += px.G * w;
                            binB[bin] += px.B * w;
                        }
                    }
                }

                int bestBin = -1;
                double bestWeight = 0;
                for (int i = 0; i < hueBins; i++)
                {
                    if (binWeight[i] > bestWeight)
                    {
                        bestWeight = binWeight[i];
                        bestBin = i;
                    }
                }

                byte baseR, baseG, baseB;
                if (bestBin >= 0 && bestWeight > 0)
                {
                    baseR = (byte)Math.Round(Math.Max(0, Math.Min(255, binR[bestBin] / bestWeight)));
                    baseG = (byte)Math.Round(Math.Max(0, Math.Min(255, binG[bestBin] / bestWeight)));
                    baseB = (byte)Math.Round(Math.Max(0, Math.Min(255, binB[bestBin] / bestWeight)));
                }
                else if (fallbackWeight > 0)
                {
                    baseR = (byte)Math.Round(Math.Max(0, Math.Min(255, fallbackR / fallbackWeight)));
                    baseG = (byte)Math.Round(Math.Max(0, Math.Min(255, fallbackG / fallbackWeight)));
                    baseB = (byte)Math.Round(Math.Max(0, Math.Min(255, fallbackB / fallbackWeight)));
                }
                else
                {
                    return accentColorHex;
                }

                double finalH, finalS, finalV;
                RgbToHsv(baseR, baseG, baseB, out finalH, out finalS, out finalV);
                if (finalS < 0.12)
                {
                    finalV = Math.Max(0.65, Math.Min(0.85, finalV));
                }
                else
                {
                    finalS = Math.Max(0.42, Math.Min(0.85, finalS));
                    finalV = Math.Max(0.68, Math.Min(0.94, finalV));
                }

                Color col = HsvToRgb(finalH, finalS, finalV);
                double finalLum = (0.299 * col.R + 0.587 * col.G + 0.114 * col.B) / 255.0;
                if (finalLum < 0.46)
                {
                    double lift = Math.Min(0.55, (0.46 - finalLum) / Math.Max(0.15, 1.0 - finalLum));
                    col = Color.FromRgb(
                        (byte)Math.Round(col.R + (255 - col.R) * lift),
                        (byte)Math.Round(col.G + (255 - col.G) * lift),
                        (byte)Math.Round(col.B + (255 - col.B) * lift));
                }
                else if (finalLum > 0.84)
                {
                    double scale = 0.84 / finalLum;
                    col = Color.FromRgb(
                        (byte)Math.Round(col.R * scale),
                        (byte)Math.Round(col.G * scale),
                        (byte)Math.Round(col.B * scale));
                }

                return string.Format("#{0:X2}{1:X2}{2:X2}", col.R, col.G, col.B);
            }
            catch
            {
                return null;
            }
        }

        // ==========================================
        // MATTER / WiZ SMART BULB LAN CONTROLLER
        // ==========================================
        private StackPanel CreateBulbInlineSpectrumPanel()
        {
            StackPanel panel = new StackPanel
            {
                Visibility = Visibility.Collapsed,
                Margin = new Thickness(0, 8, 0, 0),
                Tag = "Interactive"
            };

            Border innerBox = BindRes(BindRes(new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 7, 8, 8),
                Tag = "Interactive"
            }, Border.BackgroundProperty, "SetInputBg"), Border.BorderBrushProperty, "SetCardBorder");

            StackPanel innerStack = new StackPanel { Tag = "Interactive" };

            // Header row: title + active hex preview + 6500K cool white quick button + close
            Grid topRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel leftInfo = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            bulbSpectrumPreviewSwatch = new Border
            {
                Width = 12,
                Height = 12,
                CornerRadius = new CornerRadius(3),
                Background = HexBrush(bulbCustomColorHex),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            txtBulbCustomHexLabel = BindRes(new TextBlock
            {
                Text = "Renk Spektrumu (" + bulbCustomColorHex + ")",
                FontSize = 10.5,
                FontWeight = FontWeights.Medium,
                VerticalAlignment = VerticalAlignment.Center
            }, TextBlock.ForegroundProperty, "AppTextSecondary");
            leftInfo.Children.Add(bulbSpectrumPreviewSwatch);
            leftInfo.Children.Add(txtBulbCustomHexLabel);
            Grid.SetColumn(leftInfo, 0);
            topRow.Children.Add(leftInfo);

            Button btnCoolWhite = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Soğuk Beyaz (6500K) uygula"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnCoolWhite.Padding = new Thickness(6, 2, 6, 2);
            btnCoolWhite.Margin = new Thickness(0, 0, 4, 0);
            btnCoolWhite.Content = new TextBlock { Text = "❄ 6500K", Foreground = HexBrush("#D8E8F8"), FontSize = 9.5 };
            btnCoolWhite.Click += (s, e) =>
            {
                bulbTemp = 6500;
                bulbIsCustomColor = false;
                bulbOn = true;
                UpdateBulbPowerButtonUi();
                UpdateBulbSceneButtonsUi();
                int targetDim = (int)Math.Round(sliderBulbDim.Value);
                Task.Run(() => SendWizPilotCommand(true, targetDim, 6500));
            };
            Grid.SetColumn(btnCoolWhite, 1);
            topRow.Children.Add(btnCoolWhite);

            Button btnCloseSpec = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Spektrumu gizle"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnCloseSpec.Padding = new Thickness(6, 1, 6, 1);
            btnCloseSpec.Content = BindRes(new TextBlock { Text = "✕", FontSize = 9.5 }, TextBlock.ForegroundProperty, "AppTextMuted");
            btnCloseSpec.Click += (s, e) => panel.Visibility = Visibility.Collapsed;
            Grid.SetColumn(btnCloseSpec, 2);
            topRow.Children.Add(btnCloseSpec);

            innerStack.Children.Add(topRow);

            // Responsive 2D Saturation-Brightness + Rainbow Hue Picker
            double currentH = 22, currentS = 0.82, currentV = 1.0;
            try
            {
                Color initC = ParseColor(bulbCustomColorHex);
                RgbToHsv(initC.R, initC.G, initC.B, out currentH, out currentS, out currentV);
            }
            catch { }

            double svHeight = 82;
            Border svBorder = BindRes(new Border
            {
                Height = svHeight,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Cross,
                Margin = new Thickness(0, 0, 0, 6),
                Tag = "Interactive"
            }, Border.BorderBrushProperty, "SetBtnBorder");

            Grid svGrid = new Grid();
            Border hueBaseLayer = new Border { Background = new SolidColorBrush(HsvToRgb(currentH, 1.0, 1.0)) };

            LinearGradientBrush whiteHoriz = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), new Point(0, 0), new Point(1, 0));
            whiteHoriz.Freeze();
            Border satLayer = new Border { Background = whiteHoriz };

            LinearGradientBrush blackVert = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, new Point(0, 0), new Point(0, 1));
            blackVert.Freeze();
            Border valLayer = new Border { Background = blackVert };

            Canvas svCanvas = new Canvas { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
            Border svThumb = new Border
            {
                Width = 13,
                Height = 13,
                CornerRadius = new CornerRadius(6.5),
                BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2),
                Background = Brushes.Transparent,
                IsHitTestVisible = false
            };
            svThumb.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 4, ShadowDepth = 0, Opacity = 0.9 };
            svCanvas.Children.Add(svThumb);

            svGrid.Children.Add(hueBaseLayer);
            svGrid.Children.Add(satLayer);
            svGrid.Children.Add(valLayer);
            svGrid.Children.Add(svCanvas);
            svBorder.Child = svGrid;

            Border hueBarBorder = BindRes(new Border
            {
                Height = 14,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 0, 6),
                Tag = "Interactive"
            }, Border.BorderBrushProperty, "SetBtnBorder");

            LinearGradientBrush rainbow = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 0.00));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 255, 0), 0.17));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 0), 0.33));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 255, 255), 0.50));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(0, 0, 255), 0.67));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 255), 0.83));
            rainbow.GradientStops.Add(new GradientStop(Color.FromRgb(255, 0, 0), 1.00));
            rainbow.Freeze();

            Canvas hueCanvas = new Canvas { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, Background = rainbow };
            Border hueThumb = new Border
            {
                Width = 8,
                Height = 14,
                CornerRadius = new CornerRadius(3),
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                IsHitTestVisible = false
            };
            hueCanvas.Children.Add(hueThumb);
            hueBarBorder.Child = hueCanvas;

            Action updateThumbsOnly = () =>
            {
                double w = svBorder.ActualWidth > 20 ? svBorder.ActualWidth : 290;
                double h = svBorder.ActualHeight > 20 ? svBorder.ActualHeight : svHeight;
                double hw = hueBarBorder.ActualWidth > 20 ? hueBarBorder.ActualWidth : w;

                Canvas.SetLeft(svThumb, Math.Max(0, Math.Min(w - 13, currentS * w - 6.5)));
                Canvas.SetTop(svThumb, Math.Max(0, Math.Min(h - 13, (1.0 - currentV) * h - 6.5)));
                Canvas.SetLeft(hueThumb, Math.Max(0, Math.Min(hw - 8, (currentH / 360.0) * hw - 4)));
                hueBaseLayer.Background = new SolidColorBrush(HsvToRgb(currentH, 1.0, 1.0));
            };

            svBorder.SizeChanged += (s, e) => updateThumbsOnly();
            hueBarBorder.SizeChanged += (s, e) => updateThumbsOnly();

            syncBulbSpectrumPosition = (hexToSync) =>
            {
                try
                {
                    Color c = ParseColor(hexToSync);
                    RgbToHsv(c.R, c.G, c.B, out currentH, out currentS, out currentV);
                    updateThumbsOnly();
                    if (bulbSpectrumPreviewSwatch != null) bulbSpectrumPreviewSwatch.Background = HexBrush(hexToSync);
                    if (bulbCustomColorDot != null) bulbCustomColorDot.Background = HexBrush(hexToSync);
                    if (txtBulbCustomHexLabel != null) txtBulbCustomHexLabel.Text = "Renk Spektrumu (" + hexToSync + ")";
                }
                catch { }
            };

            Action<bool> applyPickedBulbColor = (forceSendNow) =>
            {
                updateThumbsOnly();
                Color picked = HsvToRgb(currentH, currentS, currentV);
                string hex = string.Format("#{0:X2}{1:X2}{2:X2}", picked.R, picked.G, picked.B);
                bulbCustomColorHex = hex;
                bulbIsCustomColor = true;
                bulbOn = true;

                if (bulbSpectrumPreviewSwatch != null) bulbSpectrumPreviewSwatch.Background = HexBrush(hex);
                if (bulbCustomColorDot != null) bulbCustomColorDot.Background = HexBrush(hex);
                if (txtBulbCustomHexLabel != null) txtBulbCustomHexLabel.Text = "Renk Spektrumu (" + hex + ")";
                UpdateBulbPowerButtonUi();
                UpdateBulbSceneButtonsUi();

                if (forceSendNow || (DateTime.Now - lastBulbCommandSent).TotalMilliseconds > 70)
                {
                    lastBulbCommandSent = DateTime.Now;
                    int dimCopy = (int)Math.Round(sliderBulbDim.Value);
                    string hexCopy = hex;
                    Task.Run(() => SendWizPilotCustomHexCommand(true, dimCopy, hexCopy));
                    if (forceSendNow) SaveSettings();
                }
            };

            Action<Point, bool> handleSvMouse = (pt, isFinal) =>
            {
                double w = svBorder.ActualWidth > 20 ? svBorder.ActualWidth : 290;
                double h = svBorder.ActualHeight > 20 ? svBorder.ActualHeight : svHeight;
                currentS = Math.Max(0.0, Math.Min(1.0, pt.X / w));
                currentV = Math.Max(0.10, Math.Min(1.0, 1.0 - (pt.Y / h)));
                applyPickedBulbColor(isFinal);
            };

            svBorder.MouseLeftButtonDown += (s, e) =>
            {
                svBorder.CaptureMouse();
                handleSvMouse(e.GetPosition(svBorder), true);
                e.Handled = true;
            };
            svBorder.MouseMove += (s, e) =>
            {
                if (svBorder.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                {
                    handleSvMouse(e.GetPosition(svBorder), false);
                    e.Handled = true;
                }
            };
            svBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (svBorder.IsMouseCaptured)
                {
                    handleSvMouse(e.GetPosition(svBorder), true);
                    svBorder.ReleaseMouseCapture();
                }
                e.Handled = true;
            };

            Action<Point, bool> handleHueMouse = (pt, isFinal) =>
            {
                double hw = hueBarBorder.ActualWidth > 20 ? hueBarBorder.ActualWidth : 290;
                currentH = Math.Max(0.0, Math.Min(360.0, (pt.X / hw) * 360.0));
                applyPickedBulbColor(isFinal);
            };

            hueBarBorder.MouseLeftButtonDown += (s, e) =>
            {
                hueBarBorder.CaptureMouse();
                handleHueMouse(e.GetPosition(hueBarBorder), true);
                e.Handled = true;
            };
            hueBarBorder.MouseMove += (s, e) =>
            {
                if (hueBarBorder.IsMouseCaptured && e.LeftButton == MouseButtonState.Pressed)
                {
                    handleHueMouse(e.GetPosition(hueBarBorder), false);
                    e.Handled = true;
                }
            };
            hueBarBorder.MouseLeftButtonUp += (s, e) =>
            {
                if (hueBarBorder.IsMouseCaptured)
                {
                    handleHueMouse(e.GetPosition(hueBarBorder), true);
                    hueBarBorder.ReleaseMouseCapture();
                }
                e.Handled = true;
            };

            innerStack.Children.Add(svBorder);
            innerStack.Children.Add(hueBarBorder);

            // Quick Favorite RGB Swatches
            string[] quickColors = { "#FF2A2A", "#FF7A18", "#FFB800", "#10E868", "#00E5FF", "#2979FF", "#AA00FF", "#FF1493" };
            string[] quickNames = { "Kırmızı", "Kehribar Turuncu", "Altın Sarısı", "Zümrüt Yeşili", "Buz Camgöbeği", "Derin Mavi", "Neon Mor", "Fuşya Pembe" };
            UniformGrid quickGrid = new UniformGrid { Columns = 8, Margin = new Thickness(0, 2, 0, 0) };
            for (int i = 0; i < quickColors.Length; i++)
            {
                string qHex = quickColors[i];
                Border sw = BindRes(new Border
                {
                    Width = 22,
                    Height = 16,
                    CornerRadius = new CornerRadius(5),
                    Background = HexBrush(qHex),
                    BorderThickness = new Thickness(1),
                    Cursor = Cursors.Hand,
                    ToolTip = quickNames[i],
                    HorizontalAlignment = HorizontalAlignment.Center
                }, Border.BorderBrushProperty, "SetBtnBorder");
                sw.MouseLeftButtonDown += (s, e) =>
                {
                    bulbCustomColorHex = qHex;
                    if (syncBulbSpectrumPosition != null) syncBulbSpectrumPosition(qHex);
                    bulbIsCustomColor = true;
                    bulbOn = true;
                    UpdateBulbPowerButtonUi();
                    UpdateBulbSceneButtonsUi();
                    SaveSettings();
                    int dimCopy = (int)Math.Round(sliderBulbDim.Value);
                    Task.Run(() => SendWizPilotCustomHexCommand(true, dimCopy, qHex));
                    e.Handled = true;
                };
                quickGrid.Children.Add(sw);
            }
            innerStack.Children.Add(quickGrid);

            innerBox.Child = innerStack;
            panel.Children.Add(innerBox);
            return panel;
        }

        private void UpdateBulbSceneButtonsUi()
        {
            Dispatcher.Invoke(() =>
            {
                Brush idleBg = SoftThemeBrush(28, 28, 34, 0.15, 225);
                Brush idleBd = SoftThemeBrush(58, 58, 68, 0.28, 185);
                Brush selBg = SoftAccentBrush(34, 34, 42, 0.30, 235);
                for (int i = 0; i < 4; i++)
                {
                    if (btnScenes[i] == null) continue;
                    bool isSelected = (i == 3 && bulbIsCustomColor);
                    btnScenes[i].BorderBrush = isSelected ? HexBrush(bulbCustomColorHex) : idleBd;
                    btnScenes[i].Background = isSelected ? selBg : idleBg;
                }
            });
        }

        private void SliderBulbDim_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (isUpdatingBulbUi) return;
            int val = (int)Math.Round(e.NewValue);
            bulbDimming = val;
            if (txtBulbPercent != null) txtBulbPercent.Text = "%" + val;

            if (!bulbOn)
            {
                bulbOn = true;
                UpdateBulbPowerButtonUi();
            }

            if ((DateTime.Now - lastBulbCommandSent).TotalMilliseconds > 90)
            {
                lastBulbCommandSent = DateTime.Now;
                if (bulbIsCustomColor)
                {
                    string hexCopy = bulbCustomColorHex;
                    Task.Run(() => SendWizPilotCustomHexCommand(true, val, hexCopy));
                }
                else
                {
                    int tempCopy = bulbTemp;
                    Task.Run(() => SendWizPilotCommand(true, val, tempCopy));
                }
            }
        }

        private void ToggleBulbPower()
        {
            bulbOn = !bulbOn;
            UpdateBulbPowerButtonUi();
            bool targetState = bulbOn;
            int targetDim = bulbDimming;
            if (targetState && bulbIsCustomColor)
            {
                string hexCopy = bulbCustomColorHex;
                Task.Run(() => SendWizPilotCustomHexCommand(true, targetDim, hexCopy));
            }
            else
            {
                int targetTemp = bulbTemp;
                Task.Run(() => SendWizPilotCommand(targetState, targetDim, targetTemp));
            }
        }

        private void UpdateBulbPowerButtonUi()
        {
            Dispatcher.Invoke(() =>
            {
                if (btnBulbPower == null) return;
                if (bulbOn)
                {
                    btnBulbPower.Background = SoftAccentBrush(34, 34, 42, 0.32, 235);
                    btnBulbPower.BorderBrush = HexBrush(accentColorHex);
                    btnBulbPower.Content = BindRes(new TextBlock { Text = "⚡ Açık", FontSize = 11.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppAccentFg");
                }
                else
                {
                    btnBulbPower.Background = SoftThemeBrush(28, 28, 34, 0.15, 225);
                    btnBulbPower.BorderBrush = SoftThemeBrush(58, 58, 68, 0.28, 185);
                    btnBulbPower.Content = BindRes(new TextBlock { Text = "⭕ Kapalı", FontSize = 11.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextMuted");
                }
            });
        }

        private void SendWizPilotCustomHexCommand(bool state, int dimming, string hexColor)
        {
            try
            {
                if (sharedUdpClient == null) return;
                string payload;
                if (state)
                {
                    Color c = ParseColor(hexColor);
                    payload = string.Format("{{\"method\":\"setPilot\",\"params\":{{\"state\":true,\"dimming\":{0},\"r\":{1},\"g\":{2},\"b\":{3}}}}}",
                        Math.Max(10, Math.Min(100, dimming)), c.R, c.G, c.B);
                }
                else
                {
                    payload = "{\"method\":\"setPilot\",\"params\":{\"state\":false}}";
                }
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                lock (udpLock)
                {
                    sharedUdpClient.Send(bytes, bytes.Length, bulbIp, 38899);
                }
            }
            catch { }
        }

        private void SendWizPilotCommand(bool state, int dimming, int temp)
        {
            try
            {
                if (sharedUdpClient == null) return;
                string payload;
                if (state)
                {
                    if (temp > 0)
                        payload = string.Format("{{\"method\":\"setPilot\",\"params\":{{\"state\":true,\"dimming\":{0},\"temp\":{1}}}}}", Math.Max(10, Math.Min(100, dimming)), temp);
                    else
                        payload = string.Format("{{\"method\":\"setPilot\",\"params\":{{\"state\":true,\"dimming\":{0}}}}}", Math.Max(10, Math.Min(100, dimming)));
                }
                else
                {
                    payload = "{\"method\":\"setPilot\",\"params\":{\"state\":false}}";
                }
                byte[] bytes = Encoding.UTF8.GetBytes(payload);
                lock (udpLock)
                {
                    sharedUdpClient.Send(bytes, bytes.Length, bulbIp, 38899);
                }
            }
            catch { }
        }

        private void QueryWizBulbStateAsync()
        {
            try
            {
                if (sharedUdpClient == null) return;
                byte[] msg = Encoding.UTF8.GetBytes("{\"method\":\"getPilot\",\"params\":{}}");
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] resp;
                lock (udpLock)
                {
                    sharedUdpClient.Send(msg, msg.Length, new IPEndPoint(IPAddress.Parse(bulbIp), 38899));
                    resp = sharedUdpClient.Receive(ref remote);
                }
                string json = Encoding.UTF8.GetString(resp);
                bulbIp = remote.Address.ToString();

                bool state = json.Contains("\"state\":true");
                int dim = bulbDimming;
                Match mDim = Regex.Match(json, "\"dimming\"\\s*:\\s*(\\d+)");
                if (mDim.Success) int.TryParse(mDim.Groups[1].Value, out dim);

                Match mR = Regex.Match(json, "\"r\"\\s*:\\s*(\\d+)");
                Match mG = Regex.Match(json, "\"g\"\\s*:\\s*(\\d+)");
                Match mB = Regex.Match(json, "\"b\"\\s*:\\s*(\\d+)");
                bool hasRgb = mR.Success && mG.Success && mB.Success;
                string detectedHex = null;
                if (hasRgb)
                {
                    int rVal, gVal, bVal;
                    if (int.TryParse(mR.Groups[1].Value, out rVal) &&
                        int.TryParse(mG.Groups[1].Value, out gVal) &&
                        int.TryParse(mB.Groups[1].Value, out bVal))
                    {
                        detectedHex = string.Format("#{0:X2}{1:X2}{2:X2}",
                            Math.Max(0, Math.Min(255, rVal)),
                            Math.Max(0, Math.Min(255, gVal)),
                            Math.Max(0, Math.Min(255, bVal)));
                    }
                }

                Dispatcher.Invoke(() =>
                {
                    bulbOn = state;
                    bulbDimming = dim;
                    if (detectedHex != null)
                    {
                        bulbIsCustomColor = true;
                        bulbCustomColorHex = detectedHex;
                        if (syncBulbSpectrumPosition != null) syncBulbSpectrumPosition(detectedHex);
                    }
                    else if (json.Contains("\"temp\""))
                    {
                        bulbIsCustomColor = false;
                    }
                    isUpdatingBulbUi = true;
                    if (sliderBulbDim != null) sliderBulbDim.Value = Math.Max(10, Math.Min(100, dim));
                    if (txtBulbPercent != null) txtBulbPercent.Text = "%" + dim;
                    isUpdatingBulbUi = false;
                    UpdateBulbPowerButtonUi();
                    UpdateBulbSceneButtonsUi();
                    txtBulbStatus.Text = "Bağlı (" + bulbIp + ")";
                });
            }
            catch { }
        }

        // ==========================================
        // MONITOR DDC/CI HARDWARE BRIGHTNESS ENGINE
        // ==========================================
        private void UpdateMonitorLinkButtonUi()
        {
            if (btnMonitorLink == null) return;
            if (monitorLinkSync)
            {
                btnMonitorLink.Background = SoftAccentBrush(34, 34, 42, 0.32, 235);
                btnMonitorLink.BorderBrush = HexBrush(accentColorHex);
                btnMonitorLink.Content = BindRes(new TextBlock { Text = "🔗 Birlikte", FontSize = 10, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppAccentFg");
            }
            else
            {
                btnMonitorLink.Background = SoftThemeBrush(28, 28, 34, 0.15, 225);
                btnMonitorLink.BorderBrush = SoftThemeBrush(58, 58, 68, 0.28, 185);
                btnMonitorLink.Content = BindRes(new TextBlock { Text = "🔗 Ayrı", FontSize = 10 }, TextBlock.ForegroundProperty, "AppTextMuted");
            }
        }

        private void AttachMonitorSliderWheel(Slider slider, int idx)
        {
            slider.PreviewMouseWheel += (s, e) =>
            {
                e.Handled = true;
                int step = e.Delta > 0 ? 5 : -5;
                int newVal = Math.Max(0, Math.Min(100, (int)Math.Round(slider.Value) + step));
                SetMonitorBrightnessFromUi(idx, newVal, monitorLinkSync);
            };
        }

        private void OnMonitorSliderValueChanged(int idx, double newVal)
        {
            if (isUpdatingMonitorUi) return;
            int val = Math.Max(0, Math.Min(100, (int)Math.Round(newVal)));
            SetMonitorBrightnessFromUi(idx, val, monitorLinkSync);
        }

        private void SetMonitorBrightnessFromUi(int sourceIdx, int val, bool applyToAll)
        {
            isUpdatingMonitorUi = true;
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    if (applyToAll || i == sourceIdx)
                    {
                        if (sliderMonitors[i] != null && Math.Abs(sliderMonitors[i].Value - val) >= 0.5)
                            sliderMonitors[i].Value = val;
                        if (txtMonitorPercents[i] != null)
                            txtMonitorPercents[i].Text = "%" + val;

                        QueueMonitorBrightness(i, val);
                    }
                }
            }
            finally
            {
                isUpdatingMonitorUi = false;
            }
        }

        private void ScheduleMonitorRediscovery(int delayMs)
        {
            try
            {
                CancellationTokenSource cts;
                lock (monitorRefreshLock)
                {
                    if (monitorRefreshCts != null)
                    {
                        try { monitorRefreshCts.Cancel(); monitorRefreshCts.Dispose(); } catch { }
                    }
                    monitorRefreshCts = new CancellationTokenSource();
                    cts = monitorRefreshCts;
                }
                Task.Delay(delayMs, cts.Token).ContinueWith(t =>
                {
                    if (!t.IsCanceled)
                    {
                        DiscoverAndSyncMonitors(true);
                    }
                }, TaskScheduler.Default);
            }
            catch { }
        }

        private void QueueMonitorBrightness(int idx, int val)
        {
            if (idx < 0 || idx >= monitorSlots.Count) return;
            PhysicalMonitorSlot slot = monitorSlots[idx];

            // Fast-path: When HDR is active, Windows SDR White Level (DisplayConfigSetDeviceInfo -18)
            // takes <0.1ms and bypasses the monitor's locked hardware DDC backlight!
            if (slot.HdrSdrMode && slot.TargetId != 0)
            {
                var pkt = new MonitorDdcNative.DISPLAYCONFIG_SET_SDR_WHITE_LEVEL();
                pkt.header.type = -18; // DISPLAYCONFIG_DEVICE_INFO_SET_SDR_WHITE_LEVEL
                pkt.header.size = (uint)Marshal.SizeOf(typeof(MonitorDdcNative.DISPLAYCONFIG_SET_SDR_WHITE_LEVEL));
                pkt.header.adapterId = slot.AdapterId;
                pkt.header.id = slot.TargetId;
                pkt.SDRWhiteLevel = (uint)(1000 + Math.Max(0, Math.Min(100, val)) * 50);
                pkt.finalValue = 1;
                if (MonitorDdcNative.DisplayConfigSetDeviceInfo(ref pkt) == 0)
                {
                    slot.CurrentBrightness = val;
                    return;
                }
            }

            // Built-in panel WMI or external DDC/CI background worker
            slot.PendingBrightness = val;
            if (Interlocked.CompareExchange(ref slot.WorkerBusy, 1, 0) == 0)
            {
                Task.Run(() => RunMonitorDdcWorker(slot));
            }
        }

        private bool TrySetPhysicalDdcBrightness(PhysicalMonitorSlot slot, uint rawVal)
        {
            if (slot.Handle == IntPtr.Zero) return false;
            if (slot.PreferHighLevelDdc)
            {
                if (MonitorDdcNative.SetMonitorBrightness(slot.Handle, rawVal)) return true;
                if (MonitorDdcNative.SetVCPFeature(slot.Handle, 0x10, rawVal))
                {
                    slot.PreferHighLevelDdc = false;
                    return true;
                }
            }
            else
            {
                if (MonitorDdcNative.SetVCPFeature(slot.Handle, 0x10, rawVal)) return true;
                if (MonitorDdcNative.SetMonitorBrightness(slot.Handle, rawVal))
                {
                    slot.PreferHighLevelDdc = true;
                    return true;
                }
            }
            return false;
        }

        private void RunMonitorDdcWorker(PhysicalMonitorSlot slot)
        {
            try
            {
                while (true)
                {
                    int nextVal = Interlocked.Exchange(ref slot.PendingBrightness, -1);
                    if (nextVal < 0) break;

                    if (slot.UseWmiBrightness)
                    {
                        MonitorDdcNative.SetWmiBrightness(slot.WmiInstanceName, nextVal);
                        slot.CurrentBrightness = nextVal;
                        Thread.Sleep(12);
                        continue;
                    }

                    uint span = (slot.MaxVal > slot.MinVal) ? (slot.MaxVal - slot.MinVal) : 100u;
                    uint rawVal = slot.MinVal + (uint)Math.Round((nextVal / 100.0) * span);

                    bool ok = false;
                    lock (monitorHandleLock)
                    {
                        ok = TrySetPhysicalDdcBrightness(slot, rawVal);
                    }
                    if (!ok)
                    {
                        DiscoverAndSyncMonitors(false);
                        lock (monitorHandleLock)
                        {
                            span = (slot.MaxVal > slot.MinVal) ? (slot.MaxVal - slot.MinVal) : 100u;
                            rawVal = slot.MinVal + (uint)Math.Round((nextVal / 100.0) * span);
                            TrySetPhysicalDdcBrightness(slot, rawVal);
                        }
                    }
                    slot.CurrentBrightness = nextVal;
                    Thread.Sleep(25);
                }
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref slot.WorkerBusy, 0);
                if (slot.PendingBrightness >= 0 && Interlocked.CompareExchange(ref slot.WorkerBusy, 1, 0) == 0)
                {
                    Task.Run(() => RunMonitorDdcWorker(slot));
                }
            }
        }

        private static string FormatFriendlyMonitorName(string rawDesc)
        {
            if (string.IsNullOrEmpty(rawDesc)) return "Monitör";
            string d = rawDesc.Trim();
            if (d.IndexOf("27Q-11", StringComparison.OrdinalIgnoreCase) >= 0) return "Lenovo 27Q-11";
            if (d.IndexOf("VX2428", StringComparison.OrdinalIgnoreCase) >= 0) return "ViewSonic VX2428";
            d = d.Replace("-FHD", "").Replace("-QHD", "").Replace("Generic PnP Monitor", "Monitör").Trim();
            return d;
        }

        private void DiscoverAndSyncMonitors(bool readHardwareValues)
        {
            lock (monitorHandleLock)
            {
                try
                {
                    // 1. Query Windows DisplayConfig for HDR state & SDRWhiteLevel (1000..6000)
                    Dictionary<string, PhysicalMonitorSlot> displayConfigByModel = new Dictionary<string, PhysicalMonitorSlot>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        uint numPath, numMode;
                        if (MonitorDdcNative.GetDisplayConfigBufferSizes(2, out numPath, out numMode) == 0 && numPath > 0)
                        {
                            var paths = new MonitorDdcNative.DISPLAYCONFIG_PATH_INFO[numPath];
                            var modes = new MonitorDdcNative.DISPLAYCONFIG_MODE_INFO[numMode];
                            if (MonitorDdcNative.QueryDisplayConfig(2, ref numPath, paths, ref numMode, modes, IntPtr.Zero) == 0)
                            {
                                for (int i = 0; i < numPath; i++)
                                {
                                    var tName = new MonitorDdcNative.DISPLAYCONFIG_TARGET_DEVICE_NAME();
                                    tName.header.type = 2;
                                    tName.header.size = (uint)Marshal.SizeOf(typeof(MonitorDdcNative.DISPLAYCONFIG_TARGET_DEVICE_NAME));
                                    tName.header.adapterId = paths[i].targetInfo.adapterId;
                                    tName.header.id = paths[i].targetInfo.id;
                                    MonitorDdcNative.DisplayConfigGetDeviceInfo(ref tName);

                                    bool hdrEnabled = false;
                                    var adv2 = new MonitorDdcNative.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2();
                                    adv2.header.type = 15;
                                    adv2.header.size = (uint)Marshal.SizeOf(typeof(MonitorDdcNative.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2));
                                    adv2.header.adapterId = paths[i].targetInfo.adapterId;
                                    adv2.header.id = paths[i].targetInfo.id;
                                    if (MonitorDdcNative.DisplayConfigGetDeviceInfo(ref adv2) == 0)
                                    {
                                        hdrEnabled = (adv2.activeColorMode == 2);
                                    }
                                    else
                                    {
                                        var adv = new MonitorDdcNative.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
                                        adv.header.type = 9;
                                        adv.header.size = (uint)Marshal.SizeOf(typeof(MonitorDdcNative.DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO));
                                        adv.header.adapterId = paths[i].targetInfo.adapterId;
                                        adv.header.id = paths[i].targetInfo.id;
                                        if (MonitorDdcNative.DisplayConfigGetDeviceInfo(ref adv) == 0)
                                        {
                                            hdrEnabled = ((adv.value & 0x2) != 0) && ((adv.value & 0x4) == 0) && ((adv.value & 0x8) == 0);
                                        }
                                    }

                                    int sdrPct = 60;
                                    if (hdrEnabled)
                                    {
                                        var sdr = new MonitorDdcNative.DISPLAYCONFIG_SDR_WHITE_LEVEL();
                                        sdr.header.type = 11;
                                        sdr.header.size = (uint)Marshal.SizeOf(typeof(MonitorDdcNative.DISPLAYCONFIG_SDR_WHITE_LEVEL));
                                        sdr.header.adapterId = paths[i].targetInfo.adapterId;
                                        sdr.header.id = paths[i].targetInfo.id;
                                        if (MonitorDdcNative.DisplayConfigGetDeviceInfo(ref sdr) == 0 && sdr.SDRWhiteLevel >= 1000)
                                        {
                                            sdrPct = (int)Math.Round(Math.Max(0, Math.Min(100, (sdr.SDRWhiteLevel - 1000.0) / 50.0)));
                                        }
                                    }

                                    string model = (tName.monitorFriendlyDeviceName ?? "").Trim();
                                    if (!string.IsNullOrEmpty(model))
                                    {
                                        displayConfigByModel[model] = new PhysicalMonitorSlot
                                        {
                                            AdapterId = paths[i].targetInfo.adapterId,
                                            TargetId = paths[i].targetInfo.id,
                                            HdrSdrMode = hdrEnabled,
                                            RawModel = model,
                                            FriendlyName = FormatFriendlyMonitorName(model),
                                            IsPrimary = (paths[i].sourceInfo.id == 0),
                                            CurrentBrightness = sdrPct
                                        };
                                    }
                                }
                            }
                        }
                    }
                    catch { }

                    List<MonitorDdcNative.WmiBrightnessInfo> wmiDisplays = MonitorDdcNative.QueryWmiBrightnessDisplays();
                    HashSet<string> usedWmi = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    // 2. Enumerate Physical Monitors (for primary/secondary ordering and DDC/CI / WMI fallback)
                    List<PhysicalMonitorSlot> found = new List<PhysicalMonitorSlot>();
                    MonitorDdcNative.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMon, IntPtr hdc, ref MonitorDdcNative.RECT r, IntPtr data) =>
                    {
                        try
                        {
                            MonitorDdcNative.MONITORINFOEX mi = new MonitorDdcNative.MONITORINFOEX();
                            mi.cbSize = Marshal.SizeOf(typeof(MonitorDdcNative.MONITORINFOEX));
                            MonitorDdcNative.GetMonitorInfo(hMon, ref mi);
                            string gdiName = mi.szDevice ?? "";
                            bool isPrimary = (mi.dwFlags & 1) != 0 || (r.left == 0 && r.top == 0);

                            uint count = 0;
                            if (MonitorDdcNative.GetNumberOfPhysicalMonitorsFromHMONITOR(hMon, out count) && count > 0)
                            {
                                MonitorDdcNative.PHYSICAL_MONITOR[] arr = new MonitorDdcNative.PHYSICAL_MONITOR[count];
                                if (MonitorDdcNative.GetPhysicalMonitorsFromHMONITOR(hMon, count, arr))
                                {
                                    for (int i = 0; i < count; i++)
                                    {
                                        string rawDesc = (arr[i].szPhysicalMonitorDescription ?? "").Trim();
                                        PhysicalMonitorSlot s = new PhysicalMonitorSlot
                                        {
                                            Handle = arr[i].hPhysicalMonitor,
                                            GdiDeviceName = gdiName,
                                            RawModel = rawDesc,
                                            FriendlyName = FormatFriendlyMonitorName(rawDesc),
                                            IsPrimary = isPrimary
                                        };

                                        // Match with DisplayConfig target
                                        foreach (var kvp in displayConfigByModel)
                                        {
                                            if (rawDesc.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                kvp.Key.IndexOf(rawDesc, StringComparison.OrdinalIgnoreCase) >= 0)
                                            {
                                                s.AdapterId = kvp.Value.AdapterId;
                                                s.TargetId = kvp.Value.TargetId;
                                                s.HdrSdrMode = kvp.Value.HdrSdrMode;
                                                if (s.HdrSdrMode)
                                                {
                                                    s.CurrentBrightness = kvp.Value.CurrentBrightness;
                                                }
                                                break;
                                            }
                                        }

                                        if (!s.HdrSdrMode && s.Handle != IntPtr.Zero)
                                        {
                                            uint hlMin = 0, hlCur = 0, hlMax = 100;
                                            bool ddcOk = false;
                                            if (MonitorDdcNative.GetMonitorBrightness(s.Handle, out hlMin, out hlCur, out hlMax) && hlMax > hlMin)
                                            {
                                                s.MinVal = hlMin;
                                                s.MaxVal = hlMax;
                                                s.PreferHighLevelDdc = true;
                                                if (readHardwareValues)
                                                {
                                                    s.CurrentBrightness = Math.Max(0, Math.Min(100, (int)Math.Round(((hlCur - hlMin) * 100.0) / (hlMax - hlMin))));
                                                }
                                                ddcOk = true;
                                            }
                                            else
                                            {
                                                uint vct, cur, max;
                                                if (MonitorDdcNative.GetVCPFeatureAndVCPFeatureReply(s.Handle, 0x10, out vct, out cur, out max) && max > 0)
                                                {
                                                    s.MinVal = 0;
                                                    s.MaxVal = max;
                                                    s.PreferHighLevelDdc = false;
                                                    if (readHardwareValues)
                                                    {
                                                        s.CurrentBrightness = Math.Max(0, Math.Min(100, (int)Math.Round((cur * 100.0) / max)));
                                                    }
                                                    ddcOk = true;
                                                }
                                            }

                                            if (!ddcOk && wmiDisplays.Count > 0)
                                            {
                                                for (int w = 0; w < wmiDisplays.Count; w++)
                                                {
                                                    if (!usedWmi.Contains(wmiDisplays[w].InstanceName))
                                                    {
                                                        s.UseWmiBrightness = true;
                                                        s.WmiInstanceName = wmiDisplays[w].InstanceName;
                                                        usedWmi.Add(s.WmiInstanceName);
                                                        if (readHardwareValues) s.CurrentBrightness = wmiDisplays[w].CurrentBrightness;
                                                        break;
                                                    }
                                                }
                                            }
                                        }
                                        found.Add(s);
                                    }
                                }
                            }
                        }
                        catch { }
                        return true;
                    }, IntPtr.Zero);

                    // Sort so Primary (Lenovo 27Q-11) is always index 0, Secondary (ViewSonic VX2428) is index 1
                    found.Sort((a, b) => b.IsPrimary.CompareTo(a.IsPrimary));

                    if (monitorSlots.Count == 0)
                    {
                        foreach (var s in found) monitorSlots.Add(s);
                    }
                    else
                    {
                        for (int i = 0; i < monitorSlots.Count; i++)
                        {
                            if (monitorSlots[i].Handle != IntPtr.Zero)
                            {
                                try { MonitorDdcNative.DestroyPhysicalMonitor(monitorSlots[i].Handle); } catch { }
                                monitorSlots[i].Handle = IntPtr.Zero;
                            }
                        }
                        for (int i = 0; i < found.Count; i++)
                        {
                            if (i < monitorSlots.Count)
                            {
                                monitorSlots[i].Handle = found[i].Handle;
                                monitorSlots[i].GdiDeviceName = found[i].GdiDeviceName;
                                monitorSlots[i].AdapterId = found[i].AdapterId;
                                monitorSlots[i].TargetId = found[i].TargetId;
                                monitorSlots[i].HdrSdrMode = found[i].HdrSdrMode;
                                monitorSlots[i].UseWmiBrightness = found[i].UseWmiBrightness;
                                monitorSlots[i].WmiInstanceName = found[i].WmiInstanceName;
                                monitorSlots[i].PreferHighLevelDdc = found[i].PreferHighLevelDdc;
                                monitorSlots[i].MinVal = found[i].MinVal;
                                monitorSlots[i].MaxVal = found[i].MaxVal;
                                monitorSlots[i].RawModel = found[i].RawModel;
                                monitorSlots[i].FriendlyName = found[i].FriendlyName;
                                if (readHardwareValues) monitorSlots[i].CurrentBrightness = found[i].CurrentBrightness;
                            }
                            else
                            {
                                monitorSlots.Add(found[i]);
                            }
                        }
                    }

                    if (readHardwareValues)
                    {
                        Dispatcher.Invoke(() =>
                        {
                            isUpdatingMonitorUi = true;
                            try
                            {
                                for (int i = 0; i < 2; i++)
                                {
                                    if (i < monitorSlots.Count)
                                    {
                                        if (rowMonitors[i] != null) rowMonitors[i].Visibility = Visibility.Visible;
                                        if (txtMonitorNames[i] != null) txtMonitorNames[i].Text = monitorSlots[i].FriendlyName;
                                        int bVal = Math.Max(0, Math.Min(100, monitorSlots[i].CurrentBrightness));
                                        if (sliderMonitors[i] != null) sliderMonitors[i].Value = bVal;
                                        if (txtMonitorPercents[i] != null) txtMonitorPercents[i].Text = "%" + bVal;
                                    }
                                    else
                                    {
                                        if (rowMonitors[i] != null) rowMonitors[i].Visibility = Visibility.Collapsed;
                                    }
                                }
                            }
                            finally
                            {
                                isUpdatingMonitorUi = false;
                            }
                        });
                    }
                }
                catch { }
            }
        }

        private void CleanupMonitorHandles()
        {
            lock (monitorHandleLock)
            {
                foreach (var s in monitorSlots)
                {
                    if (s.Handle != IntPtr.Zero)
                    {
                        try { MonitorDdcNative.DestroyPhysicalMonitor(s.Handle); } catch { }
                        s.Handle = IntPtr.Zero;
                    }
                }
            }
        }

        // ==========================================
        // ULTRA-LIGHT TIMERS, NVML GPU & TELEMETRY
        // ==========================================
        private void InitializeTimers()
        {
            Task.Run(() =>
            {
                // Initialize Direct NVML C-API off UI thread so cold boot is never stalled by GPU driver init
                try
                {
                    if (NvmlNative.nvmlInit_v2() == 0)
                    {
                        if (NvmlNative.nvmlDeviceGetHandleByIndex_v2(0, out nvmlDeviceHandle) == 0)
                        {
                            nvmlInitialized = true;
                        }
                    }
                }
                catch { }
                try
                {
                    cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                    cpuCounter.NextValue();
                }
                catch { }
                QueryWizBulbStateAsync();
                DiscoverAndSyncMonitors(true);
                FetchWeatherAsync();
                UpdatePingAsync();
                PollWirelessDevicesAsync(true);
            });

            clipboardHistory.Add(new ClipboardEntry { Text = "OpenWidget Masaüstü Hazır • Kütahya", Time = DateTime.Now.ToString("HH:mm") });
            RefreshClipboardUi();
            Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        string initText = Clipboard.GetText().Trim();
                        if (!string.IsNullOrEmpty(initText))
                        {
                            clipboardHistory.Clear();
                            lastClipboardText = initText;
                            clipboardHistory.Add(new ClipboardEntry { Text = initText, Time = DateTime.Now.ToString("HH:mm") });
                            RefreshClipboardUi();
                        }
                    }
                }
                catch { }
            }), DispatcherPriority.ApplicationIdle);

            // 1. Fast Timer (250ms): Enforces Win+D Show Desktop immunity so widget immediately stays visible
            DispatcherTimer desktopGuardTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            desktopGuardTimer.Tick += (s, e) => CheckAndEnforceShowDesktopImmunity();
            desktopGuardTimer.Start();

            // 2. Telemetry Timer (1.5s): Zero-allocation updates for CPU, NVML GPU, RAM, Network, Disk, Mic
            DispatcherTimer fastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            fastTimer.Tick += (s, e) =>
            {
                UpdateClockAndUptime();
                UpdateTelemetryFast();
                SyncMicrophoneStateFromOs(false);
            };
            fastTimer.Start();

            // 3. Medium Timer (6s): Ping, WiZ Bulb & Wireless Peripherals Battery sync (every 18s)
            int mediumTickCount = 0;
            DispatcherTimer mediumTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };
            mediumTimer.Tick += (s, e) =>
            {
                mediumTickCount++;
                bool pollWirelessNow = (mediumTickCount % 3 == 0);
                bool trimNow = (mediumTickCount % 20 == 0);
                Task.Run(() =>
                {
                    UpdatePingAsync();
                    if ((DateTime.Now - lastBulbCommandSent).TotalSeconds > 4)
                    {
                        QueryWizBulbStateAsync();
                    }
                    if (pollWirelessNow)
                    {
                        PollWirelessDevicesAsync(false);
                    }
                    if (trimNow)
                    {
                        TrimProcessMemory();
                    }
                });
            };
            mediumTimer.Start();

            // 4. Weather & Memory Trim Timer (15 mins)
            DispatcherTimer weatherTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(15) };
            weatherTimer.Tick += (s, e) =>
            {
                Task.Run(() => FetchWeatherAsync());
                TrimProcessMemory();
            };
            weatherTimer.Start();

            UpdateClockAndUptime();
            Dispatcher.BeginInvoke(new Action(() => UpdateTelemetryFast()), DispatcherPriority.Background);
        }

        private void UpdateClockAndUptime()
        {
            DateTime now = DateTime.Now;
            string[] aylar = { "", "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
            string[] gunler = { "Pazar", "Pzt", "Salı", "Çar", "Per", "Cuma", "Cmt" };

            ulong tickMs = GetTickCount64();
            TimeSpan up = TimeSpan.FromMilliseconds(tickMs);
            int totalHours = (int)up.TotalHours;

            txtClockAndUptime.Text = string.Format("{0:HH:mm} · {1} {2} {3}  Açık: {4}s {5}dk",
                now, now.Day, aylar[now.Month], gunler[(int)now.DayOfWeek], totalHours, up.Minutes);
        }

        private void PollGpuDirectNvml()
        {
            if (!nvmlInitialized || nvmlDeviceHandle == IntPtr.Zero) return;
            try
            {
                uint temp;
                if (NvmlNative.nvmlDeviceGetTemperature(nvmlDeviceHandle, 0, out temp) == 0)
                {
                    gpuTemp = temp;
                }
                NvmlNative.nvmlUtilization_t util;
                if (NvmlNative.nvmlDeviceGetUtilizationRates(nvmlDeviceHandle, out util) == 0)
                {
                    gpuLoad = util.gpu;
                    gpuHistory.Add(gpuLoad);
                    if (gpuHistory.Count > 20) gpuHistory.RemoveAt(0);
                }
                NvmlNative.nvmlMemory_t mem;
                if (NvmlNative.nvmlDeviceGetMemoryInfo(nvmlDeviceHandle, out mem) == 0)
                {
                    vramUsedGb = mem.used / (1024.0 * 1024.0 * 1024.0);
                    vramTotalGb = mem.total / (1024.0 * 1024.0 * 1024.0);
                }
            }
            catch { }
        }

        private double ReadCpuTemperature(double currentCpuLoad)
        {
            double baseAmbient = Math.Max(38.0, gpuTemp - 4.0);
            double targetTemp = baseAmbient + (currentCpuLoad * 0.34);
            cpuTemp = (cpuTemp * 0.70) + (targetTemp * 0.30);
            return Math.Round(Math.Max(36, Math.Min(95, cpuTemp)));
        }

        private void UpdateTelemetryFast()
        {
            if (!showSecTelemetry) return;
            telemetryTickCounter++;

            // Direct C-API GPU poll (takes ~10 microseconds, zero process creation!)
            if (showTeleGpu || showTeleVram || showTeleCpu)
            {
                PollGpuDirectNvml();
            }

            // CPU Load & Temperature
            if (showTeleCpu)
            {
                double cpuVal = 8;
                try
                {
                    if (cpuCounter != null) cpuVal = Math.Round(cpuCounter.NextValue());
                }
                catch { }
                cpuVal = Math.Max(1, Math.Min(100, cpuVal));
                cpuHistory.Add(cpuVal);
                if (cpuHistory.Count > 20) cpuHistory.RemoveAt(0);

                double cTemp = ReadCpuTemperature(cpuVal);
                txtCpuDetail.Text = string.Format("Ryzen 5 7500F • {0:0}°C", cTemp);
                txtCpuPct.Text = "%" + (int)cpuVal;
                DrawSparkline(sparkCpu, cpuHistory, 46, 16);
            }

            // RAM (Reuses single sharedMemStatus buffer)
            if (showTeleRam)
            {
                try
                {
                    if (GlobalMemoryStatusEx(sharedMemStatus))
                    {
                        double totalGb = sharedMemStatus.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                        double usedGb = (sharedMemStatus.ullTotalPhys - sharedMemStatus.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                        int pct = (int)sharedMemStatus.dwMemoryLoad;
                        txtRamDetail.Text = string.Format("{0:0.0} / {1:0} GB", usedGb, Math.Round(totalGb));
                        txtRamPct.Text = "%" + pct;
                        barRamFill.Width = Math.Max(3, (42.0 * pct) / 100.0);
                    }
                }
                catch { }
            }

            // GPU & VRAM UI
            if (showTeleGpu)
            {
                txtGpuDetail.Text = string.Format("{0} • {1:0}°C", gpuModelName, gpuTemp);
                txtGpuPct.Text = "%" + (int)gpuLoad;
                DrawSparkline(sparkGpu, gpuHistory, 46, 16);
            }

            if (showTeleVram)
            {
                int vramPct = vramTotalGb > 0 ? (int)Math.Round((vramUsedGb / vramTotalGb) * 100.0) : 0;
                txtVramDetail.Text = string.Format("{0:0.0} / {1:0} GB", vramUsedGb, vramTotalGb);
                txtVramPct.Text = "%" + vramPct;
                barVramFill.Width = Math.Max(3, (42.0 * vramPct) / 100.0);
            }

            // Network throughput (caches active NICs for 30s to avoid per-tick GetAdaptersAddresses allocations)
            if (showTeleNet)
            {
                try
                {
                    if (cachedActiveNics == null || (telemetryTickCounter % 20 == 1))
                    {
                        List<NetworkInterface> activeList = new List<NetworkInterface>(4);
                        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                        {
                            if (ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                            {
                                activeList.Add(ni);
                            }
                        }
                        cachedActiveNics = activeList.ToArray();
                    }

                    long totalRecv = 0;
                    long totalSent = 0;
                    for (int i = 0; i < cachedActiveNics.Length; i++)
                    {
                        var stats = cachedActiveNics[i].GetIPv4Statistics();
                        totalRecv += stats.BytesReceived;
                        totalSent += stats.BytesSent;
                    }

                    DateTime now = DateTime.Now;
                    double elapsedSec = (now - lastNetTime).TotalSeconds;
                    if (lastBytesRecv > 0 && elapsedSec > 0.2)
                    {
                        double downKbps = ((totalRecv - lastBytesRecv) * 8.0 / 1000.0) / elapsedSec;
                        double upKbps = ((totalSent - lastBytesSent) * 8.0 / 1000.0) / elapsedSec;
                        txtNetSpeed.Text = string.Format("↓ {0} ↑ {1}", FormatBitrate(downKbps), FormatBitrate(upKbps));
                    }
                    lastBytesRecv = totalRecv;
                    lastBytesSent = totalSent;
                    lastNetTime = now;
                }
                catch { cachedActiveNics = null; }

                txtNetPing.Text = string.Format("{0:0} ms", lastPingMs);
                txtNetBadge.Text = lastPingMs < 40 ? "Harika" : (lastPingMs < 90 ? "İyi" : "Orta");
            }

            // Disks C & D (Queried every 15s / 10th tick or on first tick, since GB disk space changes slowly)
            if (showTeleDisks && (telemetryTickCounter == 1 || telemetryTickCounter % 10 == 0))
            {
                UpdateDiskRow(driveC, txtDiskCDetail, barDiskCFill, txtDiskCPct);
                UpdateDiskRow(driveD, txtDiskDDetail, barDiskDFill, txtDiskDPct);
            }
        }

        private string FormatBitrate(double kbps)
        {
            if (kbps >= 1000.0)
                return string.Format("{0:0.0} Mbps", kbps / 1000.0);
            return string.Format("{0:0} Kbps", Math.Max(0, kbps));
        }

        private void UpdateDiskRow(DriveInfo d, TextBlock detail, Border fill, TextBlock pctBlock)
        {
            try
            {
                if (d != null && d.IsReady)
                {
                    double freeGb = d.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
                    double totalGb = d.TotalSize / (1024.0 * 1024.0 * 1024.0);
                    int usedPct = (int)Math.Round(((totalGb - freeGb) / totalGb) * 100.0);
                    detail.Text = string.Format("{0:0} GB Boş / {1:0} GB", freeGb, totalGb);
                    pctBlock.Text = "%" + usedPct + " Dolu";
                    fill.Width = Math.Max(3, (42.0 * usedPct) / 100.0);
                }
            }
            catch { }
        }

        private void DrawSparkline(Polyline poly, List<double> values, double width, double height)
        {
            if (values == null || values.Count < 2) return;
            PointCollection pts = new PointCollection(values.Count);
            double step = width / (values.Count - 1);
            for (int i = 0; i < values.Count; i++)
            {
                double v = Math.Max(0, Math.Min(100, values[i]));
                double x = i * step;
                double y = height - ((v / 100.0) * (height - 4)) - 2;
                pts.Add(new Point(x, y));
            }
            pts.Freeze();
            poly.Points = pts;
        }

        private void UpdatePingAsync()
        {
            try
            {
                if (sharedPing != null)
                {
                    PingReply reply = sharedPing.Send("1.1.1.1", 1000);
                    if (reply != null && reply.Status == IPStatus.Success)
                    {
                        lastPingMs = reply.RoundtripTime;
                    }
                }
            }
            catch { }
        }

        // ==========================================
        // WIRELESS PERIPHERALS BATTERY TELEMETRY
        // ==========================================
        private void PollWirelessDevicesAsync(bool forceRescan)
        {
            if (Interlocked.CompareExchange(ref wirelessPollingBusy, 1, 0) != 0) return;
            try
            {
                List<WirelessDeviceReading> activeList = WirelessBatteryNative.ScanActiveWirelessDevices(false, wirelessLastPcts, wirelessLastHz);

                Dispatcher.Invoke(() =>
                {
                    if (panelWirelessContent == null || wirelessHeaderGrid == null) return;

                    bool visChanged = (activeList.Count != lastWirelessCount);
                    lastWirelessCount = activeList.Count;

                    foreach (var kv in wirelessRowCache)
                    {
                        kv.Value.Row.Visibility = Visibility.Collapsed;
                    }

                    foreach (WirelessDeviceReading dev in activeList)
                    {
                        WirelessRowUi ui;
                        if (!wirelessRowCache.TryGetValue(dev.IdKey, out ui))
                        {
                            ui = new WirelessRowUi();
                            ui.Row = CreateWirelessBarRow(dev.Icon, dev.Name, dev.Detail, out ui.Label, out ui.Detail, out ui.Fill, out ui.Pct);
                            wirelessRowCache[dev.IdKey] = ui;
                            panelWirelessContent.Children.Add(ui.Row);
                        }
                        if (ui.Row.Visibility != Visibility.Visible) visChanged = true;
                        ui.Row.Visibility = Visibility.Visible;
                        ui.HasBatteryPct = dev.HasBatteryPct;
                        ui.IsCharging = dev.HasBatteryPct && dev.IsCharging;
                        ui.BarPct = dev.HasBatteryPct ? dev.BarPct : 0;

                        Brush statusBrush = GetWirelessStatusBrush(ui.HasBatteryPct ? ui.BarPct : -1, ui.IsCharging);
                        ui.Label.Text = dev.Name;
                        ui.Label.ToolTip = dev.Name;
                        ui.Detail.Text = dev.Detail;
                        string tip = dev.HasBatteryPct
                            ? dev.Detail
                            : (dev.Detail + " — Bu kumanda/bağlantı Windows'a pil yüzdesi iletmiyor.");
                        ui.Detail.ToolTip = tip;
                        ui.Row.ToolTip = dev.HasBatteryPct ? null : tip;
                        ui.Pct.Text = dev.PctText;
                        ui.Pct.Foreground = statusBrush;
                        ui.Fill.Background = statusBrush;
                        Border trackBorder = ui.Fill != null ? (ui.Fill.Parent as Border) : null;
                        if (trackBorder != null) trackBorder.Visibility = dev.HasBatteryPct ? Visibility.Visible : Visibility.Collapsed;
                        ui.Fill.Width = (dev.HasBatteryPct && dev.BarPct > 0) ? Math.Max(3, (42.0 * dev.BarPct) / 100.0) : 0;

                        if (dev.HasBatteryPct && !dev.IsAsleep)
                        {
                            CheckAndNotifyLowBattery(dev.IdKey, dev.Name, dev.BarPct, dev.IsCharging);
                        }
                    }

                    bool anyDeviceVisible = activeList.Count > 0;
                    anyWirelessDeviceActive = anyDeviceVisible;
                    Visibility targetSecVis = (showSecWireless && anyDeviceVisible) ? Visibility.Visible : Visibility.Collapsed;
                    if (secContainerWireless != null && secContainerWireless.Visibility != targetSecVis)
                    {
                        ApplyLayoutAndVisibility();
                        visChanged = true;
                    }

                    if (visChanged && isWindowInitialized)
                    {
                        FitHeightToContentIfCompact();
                    }

                    latestTaskbarDevices.Clear();
                    List<TaskbarDeviceItem> orderedTaskbar = new List<TaskbarDeviceItem>();
                    foreach (WirelessDeviceReading dev in activeList)
                    {
                        if (!dev.HasBatteryPct || dev.BarPct <= 0) continue;
                        string kind = "Gamepad";
                        if (dev.Icon == "🎧") kind = "Headset";
                        else if (dev.Icon == "🖱") kind = "Mouse";
                        else if (dev.Icon == "⌨") kind = "Keyboard";
                        else if (dev.Name != null)
                        {
                            string ln = dev.Name.ToLowerInvariant();
                            if (ln.Contains("mouse") || ln.Contains("scyrox") || ln.Contains("viper") || ln.Contains("superlight")) kind = "Mouse";
                            else if (ln.Contains("head") || ln.Contains("audio") || ln.Contains("hyperx") || ln.Contains("buds") || ln.Contains("airpod")) kind = "Headset";
                            else if (ln.Contains("key")) kind = "Keyboard";
                        }
                        orderedTaskbar.Add(new TaskbarDeviceItem
                        {
                            Kind = kind,
                            Name = dev.Name,
                            Pct = dev.BarPct,
                            Detail = dev.Detail,
                            IsCharging = dev.IsCharging
                        });
                    }
                    orderedTaskbar.Sort((a, b) =>
                    {
                        Func<string, int> rank = k => k == "Headset" ? 0 : (k == "Mouse" ? 1 : (k == "Keyboard" ? 2 : 3));
                        return rank(a.Kind).CompareTo(rank(b.Kind));
                    });
                    latestTaskbarDevices.AddRange(orderedTaskbar);
                    RefreshTaskbarDevicesOverlayUi();
                });
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref wirelessPollingBusy, 0);
            }
        }

        private Brush GetWirelessStatusBrush(int pct, bool isCharging)
        {
            if (isCharging) return HexBrush("#22C55E");
            if (pct > 0 && pct <= 10) return HexBrush("#EF4444");
            return HexBrush(accentColorHex);
        }

        private void RefreshWirelessRowColors()
        {
            foreach (WirelessRowUi wui in wirelessRowCache.Values)
            {
                Brush br = GetWirelessStatusBrush(wui.HasBatteryPct ? wui.BarPct : -1, wui.HasBatteryPct && wui.IsCharging);
                if (wui.Fill != null) wui.Fill.Background = br;
                if (wui.Pct != null) wui.Pct.Foreground = br;
            }
        }

        private void CheckAndNotifyLowBattery(string key, string displayName, int pct, bool isCharging)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (isCharging || pct > 20)
            {
                lowBatteryNotifiedKeys.Remove(key);
                return;
            }
            if (!notifyLowBattery || pct <= 0 || pct > 10) return;
            if (lowBatteryNotifiedKeys.Add(key))
            {
                try
                {
                    if (trayIcon != null)
                    {
                        trayIcon.ShowBalloonTip(
                            5000,
                            "Düşük Pil Uyarısı",
                            string.Format("{0} şarjı %{1} seviyesine düştü. Şarja takmanız önerilir.", displayName, pct),
                            System.Windows.Forms.ToolTipIcon.Warning);
                    }
                }
                catch { }
            }
        }

        public void SetTaskbarDevicesVisible(bool visible)
        {
            showTaskbarDevices = visible;
            SaveSettings();
            if (trayTaskbarDevicesItem != null)
            {
                trayTaskbarDevicesItem.Text = showTaskbarDevices
                    ? "🔋 Görev Çubuğu Cihaz Şarjlarını Gizle"
                    : "🔋 Görev Çubuğu Cihaz Şarjlarını Göster";
            }
            if (!showTaskbarDevices)
            {
                if (cachedTaskbarOverlayHwnd != IntPtr.Zero) ShowWindow(cachedTaskbarOverlayHwnd, SW_HIDE);
                return;
            }
            if (taskbarDevicesWindow == null) InitializeTaskbarDevicesOverlay();
            else if (!taskbarDevicesWindow.IsVisible) taskbarDevicesWindow.Show();
            lastTaskbarDevicesSignature = "";
            lastTaskbarOverlayX = int.MinValue;
            lastTaskbarOverlayY = int.MinValue;
            lastTaskbarOverlayW = int.MinValue;
            RefreshTaskbarDevicesOverlayUi();
            Task.Run(() => PollWirelessDevicesAsync(true));
        }

        private void InitializeTaskbarDevicesOverlay()
        {
            if (taskbarDevicesWindow != null) return;
            taskbarDevicesWindow = new Window
            {
                Title = "OpenWidget Taskbar Devices",
                Width = 10,
                Height = 40,
                Left = -20000,
                Top = -20000,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false,
                Topmost = true,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TextOptions.SetTextFormattingMode(taskbarDevicesWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(taskbarDevicesWindow, TextRenderingMode.ClearType);

            Grid host = new Grid
            {
                Background = Brushes.Transparent,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            taskbarDevicesPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };
            host.Children.Add(taskbarDevicesPanel);
            taskbarDevicesWindow.Content = host;

            taskbarDevicesWindow.Loaded += (s, e) =>
            {
                IntPtr h = new WindowInteropHelper(taskbarDevicesWindow).Handle;
                cachedTaskbarOverlayHwnd = h;
                int exStyle = GetWindowLong(h, GWL_EXSTYLE);
                SetWindowLong(h, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST);
                HwndSource src = HwndSource.FromHwnd(h);
                if (src != null) src.AddHook(TaskbarOverlayWndProc);
                lastTaskbarOverlayX = int.MinValue;
                lastTaskbarOverlayW = int.MinValue;
                UpdateTaskbarDevicesOverlayState();
            };

            taskbarDevicesWindow.Show();
            cachedTaskbarOverlayHwnd = new WindowInteropHelper(taskbarDevicesWindow).Handle;
            if (!showTaskbarDevices || latestTaskbarDevices.Count == 0)
            {
                if (cachedTaskbarOverlayHwnd != IntPtr.Zero) ShowWindow(cachedTaskbarOverlayHwnd, SW_HIDE);
            }
            RefreshTaskbarDevicesOverlayUi();
        }

        private bool IsWindowsTaskbarLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("SystemUsesLightTheme");
                        if (v is int && (int)v == 1) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private UIElement CreateTaskbarDeviceVectorIcon(string kind, Brush strokeBrush)
        {
            Canvas c = new Canvas { Width = 15, Height = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            Action<string> addStrokePath = (geom) =>
            {
                System.Windows.Shapes.Path p = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse(geom),
                    Stroke = strokeBrush,
                    StrokeThickness = 1.35,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round
                };
                c.Children.Add(p);
            };
            if (kind == "Headset")
            {
                addStrokePath("M 2.5,8.5 V 7 A 5,5 0 0 1 12.5,7 V 8.5");
                addStrokePath("M 2.2,8 H 4.2 A 1,1 0 0 1 5.2,9 V 12 A 1,1 0 0 1 4.2,13 H 2.7 A 1.2,1.2 0 0 1 1.5,11.8 V 9.2 A 1.2,1.2 0 0 1 2.2,8 Z");
                addStrokePath("M 10.8,8 H 12.8 A 1.2,1.2 0 0 1 13.5,9.2 V 11.8 A 1.2,1.2 0 0 1 12.3,13 H 10.8 A 1,1 0 0 1 9.8,12 V 9 A 1,1 0 0 1 10.8,8 Z");
            }
            else if (kind == "Mouse")
            {
                addStrokePath("M 7.5,1.6 C 5.1,1.6 3.5,3.2 3.5,5.5 V 9.8 C 3.5,12.1 5.1,13.6 7.5,13.6 C 9.9,13.6 11.5,12.1 11.5,9.8 V 5.5 C 11.5,3.2 9.9,1.6 7.5,1.6 Z");
                addStrokePath("M 7.5,4.1 V 6.6");
            }
            else if (kind == "Keyboard")
            {
                addStrokePath("M 1.6,4.2 H 13.4 A 1.1,1.1 0 0 1 14.5,5.3 V 10.4 A 1.1,1.1 0 0 1 13.4,11.5 H 1.6 A 1.1,1.1 0 0 1 0.5,10.4 V 5.3 A 1.1,1.1 0 0 1 1.6,4.2 Z");
                addStrokePath("M 3.2,6.6 H 4.6 M 6.4,6.6 H 7.8 M 9.6,6.6 H 11.6 M 4.2,9.1 H 10.6");
            }
            else
            {
                addStrokePath("M 4.1,4.6 H 10.9 C 12.4,4.6 13.6,6.0 13.8,8.1 L 14.1,10.6 C 14.2,11.6 13.4,12.3 12.4,12.1 C 11.7,12.0 11.2,11.4 10.7,10.6 H 4.3 C 3.8,11.4 3.3,12.0 2.6,12.1 C 1.6,12.3 0.8,11.6 0.9,10.6 L 1.2,8.1 C 1.4,6.0 2.6,4.6 4.1,4.6 Z");
                addStrokePath("M 3.7,7.6 H 5.5 M 4.6,6.7 V 8.5 M 9.7,7.1 H 10.1 M 11.0,8.1 H 11.4");
            }
            return c;
        }

        private void RefreshTaskbarDevicesOverlayUi()
        {
            if (taskbarDevicesWindow == null || taskbarDevicesPanel == null) return;
            bool lightTheme = IsWindowsTaskbarLightTheme();
            StringBuilder sigSb = new StringBuilder();
            sigSb.Append(lightTheme ? "L|" : "D|");
            for (int i = 0; i < latestTaskbarDevices.Count; i++)
            {
                sigSb.Append(latestTaskbarDevices[i].Kind).Append(':').Append(latestTaskbarDevices[i].Pct).Append(':').Append(latestTaskbarDevices[i].IsCharging ? 'C' : 'N').Append(':').Append(latestTaskbarDevices[i].Detail).Append('|');
            }
            string sig = sigSb.ToString();
            if (string.Equals(sig, lastTaskbarDevicesSignature, StringComparison.Ordinal))
            {
                UpdateTaskbarDevicesOverlayState();
                return;
            }
            lastTaskbarDevicesSignature = sig;

            taskbarDevicesPanel.Children.Clear();
            Brush normalFg = HexBrush(lightTheme ? "#1B1B1B" : "#F3F3F3");
            Brush lowFg = HexBrush(lightTheme ? "#C42B1C" : "#FF5A5A");
            Brush chgFg = HexBrush(lightTheme ? "#16A34A" : "#4ADE80");
            Brush hoverBg = HexBrush(lightTheme ? "#16000000" : "#1CFFFFFF");

            for (int i = 0; i < latestTaskbarDevices.Count; i++)
            {
                TaskbarDeviceItem d = latestTaskbarDevices[i];
                bool low = !d.IsCharging && d.Pct > 0 && d.Pct <= 10;
                Brush fg = d.IsCharging ? chgFg : (low ? lowFg : normalFg);

                Border pill = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    Background = HexBrush("#01000000"),
                    Padding = new Thickness(7, 4, 7, 4),
                    Margin = new Thickness(i == 0 ? 0 : 2, 0, 0, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = string.Format("{0}\n%{1} • {2}\n(Yenile: Sol tık • Ayarlar: Sağ tık)", d.Name, d.Pct, d.Detail)
                };
                pill.MouseEnter += (s, e) => pill.Background = hoverBg;
                pill.MouseLeave += (s, e) => pill.Background = HexBrush("#01000000");
                pill.MouseLeftButtonDown += (s, e) =>
                {
                    Task.Run(() => PollWirelessDevicesAsync(true));
                    ShowToast("🔋 Cihaz şarjları yenileniyor...");
                    e.Handled = true;
                };
                pill.MouseRightButtonUp += (s, e) =>
                {
                    OpenSettingsWindow();
                    e.Handled = true;
                };

                StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.Children.Add(CreateTaskbarDeviceVectorIcon(d.Kind, fg));
                sp.Children.Add(new TextBlock
                {
                    Text = d.Pct + "%",
                    Foreground = fg,
                    FontSize = 12.2,
                    FontWeight = FontWeights.Normal,
                    VerticalAlignment = VerticalAlignment.Center
                });
                pill.Child = sp;
                taskbarDevicesPanel.Children.Add(pill);
            }

            taskbarDevicesPanel.Measure(new Size(double.PositiveInfinity, 48));
            lastTaskbarOverlayX = int.MinValue;
            UpdateTaskbarDevicesOverlayState();
        }

        private bool IsForegroundFullscreenOnPrimary(IntPtr fg, IntPtr shellTray)
        {
            if (fg == IntPtr.Zero || fg == shellTray || fg == cachedMainHwnd || fg == cachedCalHwnd || fg == cachedTimerHwnd || fg == cachedTaskbarOverlayHwnd)
                return false;
            if (!IsWindowVisible(fg)) return false;

            fgClassBuilder.Length = 0;
            GetClassName(fg, fgClassBuilder, 64);
            string cls = fgClassBuilder.ToString();
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd" ||
                cls == "NotifyIconOverflowWindow" || cls == "TopLevelWindowForOverflowXamlIsland")
                return false;

            MonitorDdcNative.RECT r;
            if (!GetWindowRect(fg, out r)) return false;
            var pBounds = System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            return r.left <= pBounds.Left + 2 && r.top <= pBounds.Top + 2 &&
                   r.right >= pBounds.Right - 2 && r.bottom >= pBounds.Bottom - 2;
        }

        private void UpdateTaskbarDevicesOverlayState()
        {
            if (taskbarDevicesWindow == null) return;
            IntPtr h = cachedTaskbarOverlayHwnd != IntPtr.Zero ? cachedTaskbarOverlayHwnd : new WindowInteropHelper(taskbarDevicesWindow).Handle;
            if (h == IntPtr.Zero) return;
            cachedTaskbarOverlayHwnd = h;

            if (!showTaskbarDevices || latestTaskbarDevices.Count == 0)
            {
                if (IsWindowVisible(h)) ShowWindow(h, SW_HIDE);
                return;
            }

            IntPtr shellTray = FindWindow("Shell_TrayWnd", null);
            if (shellTray == IntPtr.Zero || !IsWindowVisible(shellTray))
            {
                if (IsWindowVisible(h)) ShowWindow(h, SW_HIDE);
                return;
            }

            IntPtr fg = GetForegroundWindow();
            if (IsForegroundFullscreenOnPrimary(fg, shellTray))
            {
                taskbarOverlayHiddenByFullscreen = true;
                if (IsWindowVisible(h)) ShowWindow(h, SW_HIDE);
                return;
            }

            MonitorDdcNative.RECT trayRect;
            if (!GetWindowRect(shellTray, out trayRect) || (trayRect.bottom - trayRect.top) <= 8) return;

            double scaleX = 1.0, scaleY = 1.0;
            PresentationSource src = PresentationSource.FromVisual(taskbarDevicesWindow) ?? PresentationSource.FromVisual(this);
            if (src != null && src.CompositionTarget != null)
            {
                scaleX = src.CompositionTarget.TransformToDevice.M11;
                scaleY = src.CompositionTarget.TransformToDevice.M22;
            }
            if (scaleX <= 0.1) scaleX = 1.0;
            if (scaleY <= 0.1) scaleY = 1.0;

            if (!taskbarDevicesWindow.IsVisible)
                taskbarDevicesWindow.Show();

            double targetDipH = Math.Max(28.0, (trayRect.bottom - trayRect.top) / scaleY);
            if (taskbarDevicesPanel != null)
                taskbarDevicesPanel.Measure(new Size(double.PositiveInfinity, targetDipH));
            double desiredW = taskbarDevicesPanel != null ? taskbarDevicesPanel.DesiredSize.Width + 6.0 : 80.0;
            double targetDipW = Math.Max(28.0, Math.Ceiling(desiredW));
            if (Math.Abs(taskbarDevicesWindow.Width - targetDipW) > 0.5 || Math.Abs(taskbarDevicesWindow.Height - targetDipH) > 0.5)
            {
                taskbarDevicesWindow.Width = targetDipW;
                taskbarDevicesWindow.Height = targetDipH;
                taskbarDevicesWindow.UpdateLayout();
            }

            int overlayPhysW = Math.Max(28, (int)Math.Ceiling(targetDipW * scaleX));
            int overlayPhysH = Math.Max(24, trayRect.bottom - trayRect.top);

            int x;
            IntPtr notifyWnd = FindWindowEx(shellTray, IntPtr.Zero, "TrayNotifyWnd", null);
            MonitorDdcNative.RECT notifyRect;
            if (notifyWnd != IntPtr.Zero && GetWindowRect(notifyWnd, out notifyRect) &&
                notifyRect.right > notifyRect.left && notifyRect.left > trayRect.left + 80)
            {
                x = notifyRect.left - overlayPhysW - 4;
            }
            else
            {
                x = trayRect.right - overlayPhysW - (int)Math.Round(240 * scaleX);
            }
            if (x < trayRect.left + 8) x = trayRect.left + 8;
            if (x + overlayPhysW > trayRect.right - 8) x = Math.Max(trayRect.left + 8, trayRect.right - overlayPhysW - 8);
            int y = trayRect.top;

            bool needsReposition = taskbarOverlayHiddenByFullscreen || !IsWindowVisible(h) ||
                Math.Abs(overlayPhysW - lastTaskbarOverlayW) > 2 ||
                Math.Abs(x - lastTaskbarOverlayX) > 2 || Math.Abs(y - lastTaskbarOverlayY) > 2 ||
                IsWindowStrictlyAbove(shellTray, h);

            if (needsReposition)
            {
                taskbarOverlayHiddenByFullscreen = false;
                lastTaskbarOverlayX = x;
                lastTaskbarOverlayY = y;
                lastTaskbarOverlayW = overlayPhysW;
                SetWindowPos(h, HWND_TOPMOST, x, y, overlayPhysW, overlayPhysH, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }
        }

        // ==========================================
        // WEATHER FETCHER (Kütahya / Merkez)
        // ==========================================
        private void FetchWeatherAsync()
        {
            try
            {
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                string url = "https://api.open-meteo.com/v1/forecast?latitude=39.4242&longitude=29.9833&current=temperature_2m,relative_humidity_2m,apparent_temperature,precipitation,weather_code,wind_speed_10m&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=4";

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Timeout = 6000;
                req.UserAgent = "OpenWidgetDesktop/2.5";

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader reader = new StreamReader(resp.GetResponseStream()))
                {
                    string json = reader.ReadToEnd();

                    int currentIdx = json.IndexOf("\"current\":");
                    string currentSection = currentIdx >= 0 ? json.Substring(currentIdx) : json;

                    double temp = ExtractJsonDouble(currentSection, "temperature_2m", 14);
                    double feels = ExtractJsonDouble(currentSection, "apparent_temperature", 13);
                    double hum = ExtractJsonDouble(currentSection, "relative_humidity_2m", 75);
                    double wind = ExtractJsonDouble(currentSection, "wind_speed_10m", 12);
                    double precip = ExtractJsonDouble(currentSection, "precipitation", 0);
                    int wCode = (int)ExtractJsonDouble(currentSection, "weather_code", 1);

                    double[] minTemps = ExtractJsonArrayDoubles(json, "temperature_2m_min");
                    double[] maxTemps = ExtractJsonArrayDoubles(json, "temperature_2m_max");
                    double[] dayCodes = ExtractJsonArrayDoubles(json, "weather_code");

                    Dispatcher.Invoke(() =>
                    {
                        txtWeatherTemp.Text = Math.Round(temp) + "°";
                        txtWeatherFeels.Text = string.Format("Hissedilen {0:0}°C", feels);
                        txtWeatherDesc.Text = WeatherCodeToTurkish(wCode);
                        txtWeatherMainIcon.Text = WeatherCodeToIcon(wCode);
                        txtWeatherHumidity.Text = "%" + Math.Round(hum);
                        txtWeatherWind.Text = Math.Round(wind) + " km/s";
                        txtWeatherRain.Text = precip.ToString("0.#") + " mm";

                        string[] gunIsimleri = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
                        for (int i = 0; i < 3; i++)
                        {
                            txtDayNames[i].Text = i == 0 ? "Bugün" : (i == 1 ? "Yarın" : gunIsimleri[(int)DateTime.Now.AddDays(i).DayOfWeek]);
                            if (minTemps.Length > i && maxTemps.Length > i)
                            {
                                txtDayTemps[i].Text = string.Format("{0:0}° / {1:0}°", minTemps[i], maxTemps[i]);
                            }
                            if (dayCodes.Length > i)
                            {
                                txtDayIcons[i].Text = WeatherCodeToIcon((int)dayCodes[i]);
                            }
                        }
                    });
                }
            }
            catch { }
        }

        private double ExtractJsonDouble(string json, string key, double fallback)
        {
            Match m = Regex.Match(json, "\"" + key + "\"\\s*:\\s*(-?\\d+(\\.\\d+)?)");
            if (m.Success)
            {
                double v;
                if (double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out v))
                    return v;
            }
            return fallback;
        }

        private double[] ExtractJsonArrayDoubles(string json, string key)
        {
            List<double> list = new List<double>();
            int dailyIdx = json.IndexOf("\"daily\":");
            string section = dailyIdx >= 0 ? json.Substring(dailyIdx) : json;
            Match m = Regex.Match(section, "\"" + key + "\"\\s*:\\s*\\[([^\\]]+)\\]");
            if (m.Success)
            {
                string[] parts = m.Groups[1].Value.Split(',');
                foreach (string p in parts)
                {
                    double v;
                    if (double.TryParse(p.Trim(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out v))
                        list.Add(v);
                }
            }
            return list.ToArray();
        }

        private string WeatherCodeToTurkish(int code)
        {
            if (code == 0) return "Açık";
            if (code == 1 || code == 2) return "Parçalı Bulutlu";
            if (code == 3) return "Çok Bulutlu";
            if (code == 45 || code == 48) return "Sisli";
            if (code >= 51 && code <= 67) return "Yağmurlu";
            if (code >= 71 && code <= 77) return "Kar Yağışlı";
            if (code >= 80 && code <= 82) return "Sağanak Yağışlı";
            if (code >= 95) return "Fırtınalı";
            return "Parçalı Bulutlu";
        }

        private string WeatherCodeToIcon(int code)
        {
            if (code == 0) return "☀";
            if (code == 1 || code == 2) return "⛅";
            if (code == 3) return "☁";
            if (code == 45 || code == 48) return "🌫";
            if (code >= 51 && code <= 67) return "🌧";
            if (code >= 71 && code <= 77) return "❄";
            if (code >= 80 && code <= 82) return "💧";
            if (code >= 95) return "⚡";
            return "☀";
        }

        // ==========================================
        // EVENT-DRIVEN CLIPBOARD HISTORY MANAGER
        // ==========================================
        private void CheckClipboardChanges()
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText().Trim();
                    if (!string.IsNullOrEmpty(text) && text != lastClipboardText)
                    {
                        lastClipboardText = text;
                        clipboardHistory.RemoveAll(x => x.Text == text);
                        clipboardHistory.Insert(0, new ClipboardEntry
                        {
                            Text = text,
                            Time = DateTime.Now.ToString("HH:mm")
                        });
                        if (clipboardHistory.Count > 8)
                            clipboardHistory.RemoveAt(clipboardHistory.Count - 1);

                        RefreshClipboardUi();
                    }
                }
            }
            catch { }
        }

        private void RefreshClipboardUi()
        {
            panelClipItems.Children.Clear();
            txtClipCount.Text = clipboardHistory.Count + " öğe";

            if (clipboardHistory.Count == 0)
            {
                Border emptyCard = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = SoftThemeBrush(26, 26, 31, 0.12, 130),
                    BorderBrush = SoftThemeBrush(56, 56, 65, 0.28, 175),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(10, 8, 10, 8)
                };
                emptyCard.Child = BindRes(new TextBlock
                {
                    Text = "Henüz kopyalanan metin yok...",
                    FontSize = 11.5,
                    HorizontalAlignment = HorizontalAlignment.Center
                }, TextBlock.ForegroundProperty, "AppTextMuted");
                panelClipItems.Children.Add(emptyCard);
                return;
            }

            byte clipAlpha = (byte)Math.Round((Math.Min(100, Math.Max(40, bgOpacityPercent * 0.62)) / 100.0) * 255.0);
            Brush clipBg = SoftThemeBrush(28, 28, 34, 0.13, clipAlpha);
            Brush clipHoverBg = SoftThemeBrush(38, 38, 46, 0.22, (byte)Math.Min(235, clipAlpha + 45));
            Brush clipBd = SoftThemeBrush(58, 58, 68, 0.28, 185);

            foreach (var item in clipboardHistory)
            {
                string copyText = item.Text;
                string singleLine = copyText.Replace("\r", " ").Replace("\n", " ");

                Border itemBorder = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = clipBg,
                    BorderBrush = clipBd,
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 5),
                    Cursor = Cursors.Hand,
                    Tag = "Interactive",
                    ToolTip = "Tekrar kopyalamak için tıklayın:\n" + (copyText.Length > 200 ? copyText.Substring(0, 200) + "..." : copyText)
                };

                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                row.Children.Add(BindRes(new TextBlock { Text = "📄", FontSize = 11, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));

                TextBlock txtContent = BindRes(new TextBlock
                {
                    Text = singleLine,
                    FontSize = 11.5,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0)
                }, TextBlock.ForegroundProperty, "AppTextPrimary");
                Grid.SetColumn(txtContent, 1);
                row.Children.Add(txtContent);

                TextBlock txtTime = BindRes(new TextBlock
                {
                    Text = item.Time,
                    FontSize = 10.5,
                    VerticalAlignment = VerticalAlignment.Center
                }, TextBlock.ForegroundProperty, "AppTextMuted");
                Grid.SetColumn(txtTime, 2);
                row.Children.Add(txtTime);

                itemBorder.Child = row;
                itemBorder.MouseEnter += (s, e) => itemBorder.Background = clipHoverBg;
                itemBorder.MouseLeave += (s, e) => itemBorder.Background = clipBg;
                itemBorder.MouseLeftButtonDown += (s, e) =>
                {
                    try
                    {
                        lastClipboardText = copyText;
                        Clipboard.SetText(copyText);
                        ShowToast("Panoya kopyalandı!");
                    }
                    catch { }
                };

                panelClipItems.Children.Add(itemBorder);
            }
        }

        private void ShowToast(string msg)
        {
            Dispatcher.Invoke(() =>
            {
                txtToastMessage.Text = msg;
                toastPopup.IsOpen = true;
                toastTimer.Stop();
                toastTimer.Start();
            });
        }

        // =========================================================================
        // STANDALONE APPLE-STYLE GOOGLE CALENDAR DESKTOP WIDGET (SEPARATE WINDOW)
        // =========================================================================
        public void SetCalendarWidgetVisible(bool visible)
        {
            showCalendarWidget = visible;
            SaveSettings();
            if (trayCalendarItem != null)
            {
                trayCalendarItem.Text = showCalendarWidget ? "📅 Google Takvim Widget'ını Gizle" : "📅 Google Takvim Widget'ını Göster";
            }
            if (calendarWindow == null && showCalendarWidget)
            {
                InitializeCalendarWidget();
                return;
            }
            if (calendarWindow != null)
            {
                if (showCalendarWidget)
                {
                    calendarWindow.Show();
                    IntPtr calHwnd = new WindowInteropHelper(calendarWindow).Handle;
                    if (calHwnd != IntPtr.Zero) SendWidgetToDesktopBottom(calHwnd);
                    RefreshCalendarWidgetUi();
                }
                else
                {
                    calendarWindow.Hide();
                }
            }
        }

        private void InitializeCalendarWidget()
        {
            if (calendarWindow != null) return;

            calendarWindow = new Window
            {
                Title = "OpenWidget • Google Takvim",
                MinWidth = 390,
                MinHeight = 215,
                Width = savedCalWidth,
                Height = savedCalHeight,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = isDraggable ? ResizeMode.CanResize : ResizeMode.NoResize,
                ShowInTaskbar = false,
                Topmost = false,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TryApplyWindowIcon(calendarWindow);
            TextOptions.SetTextFormattingMode(calendarWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(calendarWindow, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(calendarWindow, ClearTypeHint.Enabled);

            if (IsPositionWithinVirtualDesktop(savedCalLeft, savedCalTop, savedCalWidth, savedCalHeight))
            {
                calendarWindow.Left = savedCalLeft;
                calendarWindow.Top = savedCalTop;
            }
            else
            {
                Rect workArea = GetWindowMonitorWorkArea(this);
                double defaultLeft = this.Left - savedCalWidth - 10;
                if (defaultLeft < workArea.Left + 10) defaultLeft = workArea.Left + 14;
                calendarWindow.Left = defaultLeft;
                calendarWindow.Top = this.Top;
                savedCalLeft = calendarWindow.Left;
                savedCalTop = calendarWindow.Top;
            }

            calWindowChrome = new WindowChrome
            {
                CaptionHeight = 0,
                CornerRadius = new CornerRadius(0),
                GlassFrameThickness = new Thickness(0),
                NonClientFrameEdges = NonClientFrameEdges.None,
                ResizeBorderThickness = isDraggable ? new Thickness(8) : new Thickness(0)
            };
            WindowChrome.SetWindowChrome(calendarWindow, calWindowChrome);

            calendarWindow.SizeChanged += (s, e) =>
            {
                if (e.HeightChanged && calendarWindow.ActualHeight >= 210)
                {
                    RebuildCalendarLeftColumn(calendarWindow.ActualHeight);
                }
                if (calendarWindow.ActualWidth >= 380 && calendarWindow.ActualHeight >= 210)
                {
                    savedCalWidth = calendarWindow.ActualWidth;
                    savedCalHeight = calendarWindow.ActualHeight;
                    SaveSettingsDebounced();
                }
            };

            calendarWindow.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!isDraggable) return;
                DependencyObject dep = e.OriginalSource as DependencyObject;
                while (dep != null && dep != calendarWindow)
                {
                    if (dep is ButtonBase || dep is Slider || dep is Thumb || dep is TextBox || dep is ScrollBar)
                        return;
                    if (dep is FrameworkElement)
                    {
                        FrameworkElement fe = (FrameworkElement)dep;
                        if (fe.Tag != null && fe.Tag.ToString() == "Interactive") return;
                    }
                    dep = VisualTreeHelper.GetParent(dep);
                }
                try
                {
                    IntPtr calHwnd = cachedCalHwnd != IntPtr.Zero ? cachedCalHwnd : new WindowInteropHelper(calendarWindow).Handle;
                    ReleaseCapture();
                    SendMessage(calHwnd, WM_NCLBUTTONDOWN, (IntPtr)HT_CAPTION, IntPtr.Zero);
                    savedCalLeft = calendarWindow.Left;
                    savedCalTop = calendarWindow.Top;
                    SaveSettingsDebounced();
                    e.Handled = true;
                }
                catch { }
            };

            calendarWindow.LocationChanged += (s, e) =>
            {
                if (isCalWindowInitialized && !double.IsNaN(calendarWindow.Left) && !double.IsNaN(calendarWindow.Top) && calendarWindow.Left > -10000 && calendarWindow.Top > -10000)
                {
                    savedCalLeft = calendarWindow.Left;
                    savedCalTop = calendarWindow.Top;
                    SaveSettingsDebounced();
                }
            };

            calendarWindow.Loaded += (s, e) =>
            {
                IntPtr calHwnd = new WindowInteropHelper(calendarWindow).Handle;
                cachedCalHwnd = calHwnd;
                int exStyle = GetWindowLong(calHwnd, GWL_EXSTYLE);
                SetWindowLong(calHwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
                AttachToDesktopShell(calHwnd);
                HwndSource src = HwndSource.FromHwnd(calHwnd);
                if (src != null) src.AddHook(WndProc);
                isCalWindowInitialized = true;
            };

            calendarWindow.StateChanged += (s, e) =>
            {
                if (calendarWindow.WindowState == WindowState.Minimized)
                    calendarWindow.WindowState = WindowState.Normal;
            };

            BuildCalendarWidgetUi();
            ApplyCalendarWidgetTheme();

            if (showCalendarWidget)
            {
                calendarWindow.Show();
            }

            Task.Run(() => LoadAndSyncCalendarEventsAsync(false));

            // Refresh calendar every 5 minutes and at minute boundaries for live countdowns
            DispatcherTimer calUiTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
            int calTick = 0;
            calUiTimer.Tick += (s, e) =>
            {
                calTick++;
                if (showCalendarWidget) RefreshCalendarWidgetUi(false);
                if (calTick % 7 == 0)
                {
                    Task.Run(() => LoadAndSyncCalendarEventsAsync(false));
                }
            };
            calUiTimer.Start();
        }

        private void BuildCalendarWidgetUi()
        {
            calOuterBorder = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(2),
                Padding = new Thickness(14, 12, 14, 12)
            };

            Grid rootGrid = new Grid();

            // Apple iOS Medium/Large Calendar Two-Pane Layout:
            // Left Pane (182px): Big Day Name + Huge Date Number + Mini Monthly Calendar Grid with Event Dots
            // Divider (1px)
            // Right Pane (*): Selected Day / Today Schedule + "Sıradaki (Yarın)" Apple-style Pill Cards
            Grid twoPaneGrid = new Grid();
            twoPaneGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(182) });
            twoPaneGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            twoPaneGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // ==========================================
            // LEFT PANE: APPLE CALENDAR DATE & MINI MONTH
            // ==========================================
            Grid leftPane = new Grid();
            leftPane.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftPane.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            leftPane.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top Date Header: Day of Week (Accent) + Big Day Number + Month Navigation
            Grid dateTopRow = new Grid { Margin = new Thickness(2, 0, 2, 6) };
            dateTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dateTopRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel dateLeftStack = new StackPanel();
            txtCalDayOfWeekHeader = BindRes(new TextBlock
            {
                Text = "ÇARŞAMBA",
                FontSize = 10.5,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, "AppAccentFg");
            dateLeftStack.Children.Add(txtCalDayOfWeekHeader);

            StackPanel bigNumRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom };
            txtCalBigDayNum = BindRes(new TextBlock
            {
                Text = DateTime.Now.Day.ToString(),
                FontSize = 27,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, -3, 7, -2)
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtCalMonthYearLabel = BindRes(new TextBlock
            {
                Text = "Kasım 2026",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 3)
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            bigNumRow.Children.Add(txtCalBigDayNum);
            bigNumRow.Children.Add(txtCalMonthYearLabel);
            dateLeftStack.Children.Add(bigNumRow);
            Grid.SetColumn(dateLeftStack, 0);
            dateTopRow.Children.Add(dateLeftStack);

            // Month Prev / Today / Next mini buttons
            StackPanel monthNavBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            Button btnPrevMonth = CreateStyledIconButton("Transparent", "Transparent", "Önceki Ay");
            btnPrevMonth.Width = 20; btnPrevMonth.Height = 20;
            themedSubButtons.Add(btnPrevMonth);
            btnPrevMonth.Content = BindRes(new TextBlock { Text = "‹", FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, -2, 0, 0) }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnPrevMonth.Click += (s, e) =>
            {
                calDisplayedMonth = calDisplayedMonth.AddMonths(-1);
                RefreshCalendarWidgetUi();
            };

            Button btnGoToday = CreateStyledIconButton("Transparent", "Transparent", "Bugüne Dön");
            btnGoToday.Width = 20; btnGoToday.Height = 20;
            btnGoToday.Margin = new Thickness(2, 0, 2, 0);
            themedSubButtons.Add(btnGoToday);
            btnGoToday.Content = BindRes(new TextBlock { Text = "•", FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, -2, 0, 0) }, TextBlock.ForegroundProperty, "AppAccentFg");
            btnGoToday.Click += (s, e) =>
            {
                calSelectedDate = DateTime.Today;
                calDisplayedMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                RefreshCalendarWidgetUi();
            };

            Button btnNextMonth = CreateStyledIconButton("Transparent", "Transparent", "Sonraki Ay");
            btnNextMonth.Width = 20; btnNextMonth.Height = 20;
            themedSubButtons.Add(btnNextMonth);
            btnNextMonth.Content = BindRes(new TextBlock { Text = "›", FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, -2, 0, 0) }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnNextMonth.Click += (s, e) =>
            {
                calDisplayedMonth = calDisplayedMonth.AddMonths(1);
                RefreshCalendarWidgetUi();
            };

            monthNavBtns.Children.Add(btnPrevMonth);
            monthNavBtns.Children.Add(btnGoToday);
            monthNavBtns.Children.Add(btnNextMonth);
            Grid.SetColumn(monthNavBtns, 1);
            dateTopRow.Children.Add(monthNavBtns);
            Grid.SetRow(dateTopRow, 0);
            leftPane.Children.Add(dateTopRow);

            // Weekday Headers: Pzt Sal Çar Per Cum Cmt Paz
            UniformGrid weekDayHdr = new UniformGrid { Columns = 7, Margin = new Thickness(0, 0, 0, 3) };
            string[] shortDays = { "P", "S", "Ç", "P", "C", "C", "P" };
            for (int i = 0; i < 7; i++)
            {
                weekDayHdr.Children.Add(BindRes(new TextBlock
                {
                    Text = shortDays[i],
                    FontSize = 9.5,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center
                }, TextBlock.ForegroundProperty, i >= 5 ? "AppTextDim" : "AppTextMuted"));
            }
            Grid.SetRow(weekDayHdr, 1);
            leftPane.Children.Add(weekDayHdr);

            // Dynamic Multi-Month / Progressive Week Host (never stretches row gaps; adds subsequent weeks/months to fill height)
            calMiniMonthGrid = new StackPanel
            {
                Orientation = Orientation.Vertical,
                VerticalAlignment = VerticalAlignment.Top,
                ClipToBounds = true
            };
            Grid.SetRow(calMiniMonthGrid, 2);
            leftPane.Children.Add(calMiniMonthGrid);

            Grid.SetColumn(leftPane, 0);
            twoPaneGrid.Children.Add(leftPane);

            // Vertical Hairline Divider
            Border vDivider = new Border
            {
                Width = 1,
                Background = SoftThemeBrush(56, 56, 66, 0.28, 195),
                Margin = new Thickness(6, 2, 6, 2)
            };
            calVerticalDivider = vDivider;
            Grid.SetColumn(vDivider, 1);
            twoPaneGrid.Children.Add(vDivider);

            // ==========================================
            // RIGHT PANE: SCHEDULE & APPLE PILL CARDS
            // ==========================================
            Grid rightPane = new Grid();
            rightPane.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightPane.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightPane.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Right Header: Selected Date Schedule Label + Quick Action Buttons (+, Refresh, Open Web, Lock)
            Grid rightHeader = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            rightHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            rightHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            txtCalRightScheduleTitle = BindRes(new TextBlock
            {
                Text = "BUGÜN • DERS & ETKİNLİKLER",
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            }, TextBlock.ForegroundProperty, "AppTextSecondary");
            Grid.SetColumn(txtCalRightScheduleTitle, 0);
            rightHeader.Children.Add(txtCalRightScheduleTitle);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            Button btnQuickAdd = CreateStyledIconButton("Transparent", "Transparent", "Hızlı Etkinlik / Hatırlatıcı Ekle");
            btnQuickAdd.Width = 22; btnQuickAdd.Height = 22;
            btnQuickAdd.Margin = new Thickness(0, 0, 3, 0);
            themedSubButtons.Add(btnQuickAdd);
            btnQuickAdd.Content = BindRes(new TextBlock { Text = "+", FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, -2, 0, 0) }, TextBlock.ForegroundProperty, "AppAccentFg");
            btnQuickAdd.Click += (s, e) =>
            {
                calQuickAddPanel.Visibility = (calQuickAddPanel.Visibility == Visibility.Visible) ? Visibility.Collapsed : Visibility.Visible;
                FitCalendarHeightToContent();
            };
            rightBtns.Children.Add(btnQuickAdd);

            Button btnCalTodoAdd = CreateStyledIconButton("Transparent", "Transparent", "Yapılacak Görev Ekle / To-Do List");
            btnCalTodoAdd.Width = 22; btnCalTodoAdd.Height = 22;
            btnCalTodoAdd.Margin = new Thickness(0, 0, 3, 0);
            themedSubButtons.Add(btnCalTodoAdd);
            btnCalTodoAdd.Content = BindRes(new TextBlock { Text = "✓", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, -1, 0, 0) }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnCalTodoAdd.Click += (s, e) => OpenTodoEditorWindow(null, 0);
            rightBtns.Children.Add(btnCalTodoAdd);

            Button btnSyncCal = CreateStyledIconButton("Transparent", "Transparent", "Google Takvim'i Şimdi Senkronize Et");
            btnSyncCal.Width = 22; btnSyncCal.Height = 22;
            btnSyncCal.Margin = new Thickness(0, 0, 3, 0);
            themedSubButtons.Add(btnSyncCal);
            btnSyncCal.Content = BindRes(new TextBlock { Text = "↻", FontSize = 11.5, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnSyncCal.Click += (s, e) =>
            {
                Task.Run(() => LoadAndSyncCalendarEventsAsync(true));
            };
            rightBtns.Children.Add(btnSyncCal);

            Button btnOpenGCalWeb = CreateStyledIconButton("Transparent", "Transparent", "Google Takvim'i Tarayıcıda Aç (safaacikgoz43@gmail.com)");
            btnOpenGCalWeb.Width = 22; btnOpenGCalWeb.Height = 22;
            btnOpenGCalWeb.Margin = new Thickness(0, 0, 3, 0);
            themedSubButtons.Add(btnOpenGCalWeb);
            btnOpenGCalWeb.Content = BindRes(new TextBlock { Text = "📅", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnOpenGCalWeb.Click += (s, e) =>
            {
                try { Process.Start("https://calendar.google.com/calendar/u/0/r"); } catch { }
            };
            rightBtns.Children.Add(btnOpenGCalWeb);

            btnCalLockDrag = CreateStyledIconButton("Transparent", "Transparent", "Taşıma ve Boyutlandırma Kilidi");
            btnCalLockDrag.Width = 22; btnCalLockDrag.Height = 22;
            btnCalLockDrag.Click += (s, e) => ToggleDraggableMode();
            rightBtns.Children.Add(btnCalLockDrag);

            Grid.SetColumn(rightBtns, 1);
            rightHeader.Children.Add(rightBtns);
            Grid.SetRow(rightHeader, 0);
            rightPane.Children.Add(rightHeader);

            // Collapsible Quick-Add Event Row
            calQuickAddPanel = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(8),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(7, 5, 7, 5),
                Margin = new Thickness(0, 0, 0, 6),
                Tag = "Interactive"
            };
            Grid qaGrid = new Grid();
            qaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });
            qaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            qaGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            txtCalQuickTime = new TextBox
            {
                Text = "14:00",
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4, 2, 4, 2),
                FontSize = 10.5,
                Margin = new Thickness(0, 0, 4, 0),
                ToolTip = "Saat (Örn: 14:00 veya 09:30-11:00)"
            };
            txtCalQuickTime.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtCalQuickTime.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            Grid.SetColumn(txtCalQuickTime, 0);
            qaGrid.Children.Add(txtCalQuickTime);

            txtCalQuickTitle = new TextBox
            {
                Text = "",
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5, 2, 5, 2),
                FontSize = 10.5,
                Margin = new Thickness(0, 0, 4, 0),
                ToolTip = "Etkinlik başlığı yazın (Örn: Sınav, Toplantı, Ödev)"
            };
            txtCalQuickTitle.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtCalQuickTitle.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            txtCalQuickLoc = new TextBox { Text = "" };
            Grid.SetColumn(txtCalQuickTitle, 1);
            qaGrid.Children.Add(txtCalQuickTitle);

            Button btnSaveQuickEvent = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Seçili güne etkinlik ekle"), Button.BackgroundProperty, "SetActiveBtnBg"), Button.BorderBrushProperty, "SetAccentBorder");
            btnSaveQuickEvent.Padding = new Thickness(8, 2, 8, 2);
            btnSaveQuickEvent.Content = BindRes(new TextBlock { Text = "Ekle", FontSize = 10, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnSaveQuickEvent.Click += (s, e) => AddCustomCalendarEventFromUi();
            Grid.SetColumn(btnSaveQuickEvent, 2);
            qaGrid.Children.Add(btnSaveQuickEvent);

            calQuickAddPanel.Child = qaGrid;
            Grid.SetRow(calQuickAddPanel, 1);
            rightPane.Children.Add(calQuickAddPanel);

            // Scrollable Events Stack with Sleek Ultra-Thin Accent ScrollBar
            calEventsScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly
            };
            ApplyThinDarkScrollBarStyle(calEventsScroll);
            calEventsListPanel = new StackPanel { Margin = new Thickness(0, 0, 3, 0) };
            calEventsScroll.Content = calEventsListPanel;
            Grid.SetRow(calEventsScroll, 2);
            rightPane.Children.Add(calEventsScroll);

            Grid.SetColumn(rightPane, 2);
            twoPaneGrid.Children.Add(rightPane);

            rootGrid.Children.Add(twoPaneGrid);

            calResizeGrip = new Border
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -8, -6),
                Visibility = isDraggable ? Visibility.Visible : Visibility.Collapsed,
                Child = BindRes(new TextBlock { Text = "◢", FontSize = 9 }, TextBlock.ForegroundProperty, "AppAccentFg")
            };
            rootGrid.Children.Add(calResizeGrip);

            calOuterBorder.Child = rootGrid;
            calendarWindow.Content = calOuterBorder;
            UpdateDraggableButtonUi();
        }

        private void ApplyThinDarkScrollBarStyle(ScrollViewer sv)
        {
            if (sv == null) return;
            try
            {
                string thumbHex = string.IsNullOrEmpty(accentColorHex) ? "#E2925C" : accentColorHex;
                string xaml = string.Format(@"
<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
       xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
       TargetType='{{x:Type ScrollBar}}'>
    <Setter Property='Width' Value='5'/>
    <Setter Property='MinWidth' Value='5'/>
    <Setter Property='Margin' Value='2,2,0,2'/>
    <Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'>
        <Setter.Value>
            <ControlTemplate TargetType='{{x:Type ScrollBar}}'>
                <Border Background='#26000000' CornerRadius='2.5' Width='5'>
                    <Track x:Name='PART_Track' IsDirectionReversed='True'>
                        <Track.DecreaseRepeatButton>
                            <RepeatButton Command='ScrollBar.PageUpCommand' Opacity='0' Focusable='False'/>
                        </Track.DecreaseRepeatButton>
                        <Track.IncreaseRepeatButton>
                            <RepeatButton Command='ScrollBar.PageDownCommand' Opacity='0' Focusable='False'/>
                        </Track.IncreaseRepeatButton>
                        <Track.Thumb>
                            <Thumb Cursor='Hand'>
                                <Thumb.Template>
                                    <ControlTemplate TargetType='{{x:Type Thumb}}'>
                                        <Border CornerRadius='2.5' Background='{0}' Opacity='0.85'/>
                                    </ControlTemplate>
                                </Thumb.Template>
                            </Thumb>
                        </Track.Thumb>
                    </Track>
                </Border>
            </ControlTemplate>
        </Setter.Value>
    </Setter>
</Style>", thumbHex);
                Style sbStyle = (Style)System.Windows.Markup.XamlReader.Parse(xaml);
                sv.Resources[typeof(ScrollBar)] = sbStyle;
            }
            catch { }
        }

        private void ApplyCalendarWidgetTheme()
        {
            if (calOuterBorder == null) return;
            try
            {
                Color accent = ParseColor(accentColorHex);
                Color surf = GetSurfaceTintColor();
                byte mainAlpha = (byte)Math.Round((bgOpacityPercent / 100.0) * 255.0);
                Color darkTop = BlendColors(Color.FromRgb(18, 18, 21), surf, 0.11, mainAlpha);
                Color darkBottom = BlendColors(Color.FromRgb(23, 23, 27), surf, 0.16, mainAlpha);
                Color outerBorderCol = BlendColors(Color.FromRgb(54, 54, 62), accent, 0.42, 220);

                LinearGradientBrush grad = new LinearGradientBrush(darkTop, darkBottom, new Point(0, 0), new Point(0, 1));
                grad.Freeze();
                calOuterBorder.Background = grad;

                SolidColorBrush ob = new SolidColorBrush(outerBorderCol);
                ob.Freeze();
                calOuterBorder.BorderBrush = ob;

                if (calVerticalDivider != null)
                    calVerticalDivider.Background = SoftThemeBrush(56, 56, 66, 0.28, 195);
                if (calQuickAddPanel != null)
                {
                    calQuickAddPanel.Background = SoftThemeBrush(26, 26, 32, 0.14, 235);
                    calQuickAddPanel.BorderBrush = SoftThemeBrush(58, 58, 68, 0.30, 200);
                }
                if (txtCalQuickTime != null)
                {
                    txtCalQuickTime.Background = SoftThemeBrush(20, 20, 24, 0.10, 240);
                    txtCalQuickTime.BorderBrush = SoftThemeBrush(56, 56, 66, 0.28, 200);
                }
                if (txtCalQuickTitle != null)
                {
                    txtCalQuickTitle.Background = SoftThemeBrush(20, 20, 24, 0.10, 240);
                    txtCalQuickTitle.BorderBrush = SoftThemeBrush(56, 56, 66, 0.28, 200);
                }

                if (calEventsScroll != null)
                    ApplyThinDarkScrollBarStyle(calEventsScroll);

                RefreshCalendarWidgetUi();
            }
            catch { }
        }

        private void RefreshCalendarWidgetUi(bool autoShrinkHeight = true)
        {
            if (calendarWindow == null || calMiniMonthGrid == null || calEventsListPanel == null) return;
            try
            {
                string[] trDayNamesUpper = { "PAZAR", "PAZARTESİ", "SALI", "ÇARŞAMBA", "PERŞEMBE", "CUMA", "CUMARTESİ" };
                string[] trDayNamesShortUpper = { "PAZ", "PZT", "SAL", "ÇAR", "PER", "CUM", "CMT" };
                string[] trMonthNames = { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
                string[] trMonthNamesUpper = { "", "OCAK", "ŞUBAT", "MART", "NİSAN", "MAYIS", "HAZİRAN", "TEMMUZ", "AĞUSTOS", "EYLÜL", "EKİM", "KASIM", "ARALIK" };

                DateTime today = DateTime.Today;
                DateTime headerDate = calSelectedDate.Date;

                txtCalDayOfWeekHeader.Text = trDayNamesUpper[(int)headerDate.DayOfWeek];
                txtCalBigDayNum.Text = headerDate.Day.ToString();
                txtCalMonthYearLabel.Text = trMonthNames[calDisplayedMonth.Month] + " " + calDisplayedMonth.Year;

                List<CalendarEventItem> snapshot;
                int evVer;
                lock (calEventsLock)
                {
                    snapshot = new List<CalendarEventItem>(allCalendarEvents);
                    evVer = calEventsVersion;
                }

                List<CalendarEventItem> dayEvents = GetEventsForDate(snapshot, calSelectedDate.Date);
                bool isViewingToday = (calSelectedDate.Date == today);
                DateTime now = DateTime.Now;

                // Compute status signature for right pane so 45s timer skips rebuilding UI when nothing changed
                int activeStateMask = 0;
                if (isViewingToday)
                {
                    for (int i = 0; i < dayEvents.Count; i++)
                    {
                        CalendarEventItem ev = dayEvents[i];
                        int st = (!ev.AllDay && now >= ev.Start && now <= ev.End) ? 2 : ((!ev.AllDay && now > ev.End) ? 1 : 0);
                        activeStateMask = (activeStateMask * 31) + st;
                    }
                }
                string rightSig = string.Format("{0:yyyyMMdd}|{1:yyyyMMdd}|{2}|{3}|{4}|{5}|{6}|{7}",
                    today, calSelectedDate.Date, evVer, accentColorHex, surfaceTintHex ?? "", textColorHex ?? "", dayEvents.Count, activeStateMask);

                if (autoShrinkHeight || rightSig != lastRightScheduleSignature)
                {
                    lastRightScheduleSignature = rightSig;

                    // 1. Rebuild Right Pane Event Pill Cards FIRST so we know the exact target window height
                    calEventsListPanel.Children.Clear();

                    if (isViewingToday)
                    {
                        txtCalRightScheduleTitle.Text = string.Format("BUGÜN • {0} {1} ({2})", today.Day, trMonthNamesUpper[today.Month], dayEvents.Count > 0 ? (dayEvents.Count + " ETKİNLİK") : "BOŞ");
                    }
                    else
                    {
                        txtCalRightScheduleTitle.Text = string.Format("{0} {1} {2} • {3} ETKİNLİK",
                            calSelectedDate.Day,
                            trMonthNamesUpper[calSelectedDate.Month],
                            trDayNamesShortUpper[(int)calSelectedDate.DayOfWeek],
                            dayEvents.Count);
                    }

                    if (dayEvents.Count == 0)
                    {
                        Border emptyBox = new Border
                        {
                            CornerRadius = new CornerRadius(8),
                            Background = SoftThemeBrush(26, 26, 31, 0.13, 120),
                            BorderBrush = SoftThemeBrush(56, 56, 65, 0.28, 175),
                            BorderThickness = new Thickness(1),
                            Padding = new Thickness(10, 7, 10, 7),
                            Margin = new Thickness(0, 0, 0, 6)
                        };
                        emptyBox.Child = BindRes(new TextBlock
                        {
                            Text = isViewingToday ? "Bugün için planlanmış ders veya etkinlik yok." : "Bu tarihte kayıtlı etkinlik bulunmuyor.",
                            FontSize = 11
                        }, TextBlock.ForegroundProperty, "AppTextMuted");
                        calEventsListPanel.Children.Add(emptyBox);
                    }
                    else
                    {
                        foreach (CalendarEventItem ev in dayEvents)
                        {
                            calEventsListPanel.Children.Add(CreateAppleCalendarEventPill(ev, now, isViewingToday));
                        }
                    }

                    // Just like iPhone Apple Calendar widget: if viewing Today, also show "SIRADAKİ (YARIN / YAKLAŞAN)" below!
                    if (isViewingToday)
                    {
                        for (int ahead = 1; ahead <= 7; ahead++)
                        {
                            DateTime nextDate = today.AddDays(ahead);
                            List<CalendarEventItem> nextEvents = GetEventsForDate(snapshot, nextDate);
                            if (nextEvents.Count > 0)
                            {
                                string nextHdr = ahead == 1
                                    ? string.Format("SIRADAKİ • YARIN ({0} {1})", nextDate.Day, trMonthNamesUpper[nextDate.Month])
                                    : string.Format("SIRADAKİ • {0} {1} {2}", nextDate.Day, trMonthNamesUpper[nextDate.Month], trDayNamesUpper[(int)nextDate.DayOfWeek]);

                                calEventsListPanel.Children.Add(BindRes(new TextBlock
                                {
                                    Text = nextHdr,
                                    FontSize = 9.5,
                                    FontWeight = FontWeights.Bold,
                                    Margin = new Thickness(2, 5, 0, 4)
                                }, TextBlock.ForegroundProperty, "AppTextMuted"));

                                int shownNext = 0;
                                foreach (CalendarEventItem nev in nextEvents)
                                {
                                    calEventsListPanel.Children.Add(CreateAppleCalendarEventPill(nev, now, false));
                                    shownNext++;
                                    if (shownNext >= 3) break;
                                }
                                break;
                            }
                        }
                    }

                    // Auto-fit window height to the events on the right so no scrollbar is needed
                    FitCalendarHeightToContent(autoShrinkHeight);
                }

                // 2. Rebuild Left Pane Mini Month Stack to fill vertical height with fixed-row-height weeks/months (no ugly row stretching)
                double effectiveH = (!double.IsNaN(calendarWindow.Height) && calendarWindow.Height > 200)
                    ? calendarWindow.Height
                    : (calendarWindow.ActualHeight > 200 ? calendarWindow.ActualHeight : savedCalHeight);
                RebuildCalendarLeftColumn(effectiveH);
            }
            catch { }
        }

        private void RebuildCalendarLeftColumn(double windowHeight)
        {
            if (calMiniMonthGrid == null) return;
            try
            {
                DateTime today = DateTime.Today;
                double availLeftH = Math.Max(138.0, windowHeight - 90.0);
                const double rowH = 22.0;
                const double subHdrH = 22.0;

                // Quantize available height into discrete 22px week steps so dragging/resizing doesn't rebuild the visual tree on every pixel
                int quantizedSteps = (int)(availLeftH / 11.0);
                Dictionary<DateTime, byte> dotsLookup;
                int evVer;
                lock (calEventsLock)
                {
                    dotsLookup = calEventDotsByDate;
                    evVer = calEventsVersion;
                }

                string leftSig = string.Format("{0:yyyyMM}|{1:yyyyMMdd}|{2:yyyyMMdd}|{3}|{4}|{5}|{6}|{7}",
                    calDisplayedMonth, calSelectedDate.Date, today, evVer, accentColorHex, surfaceTintHex ?? "", textColorHex ?? "", quantizedSteps);
                if (leftSig == lastLeftColumnSignature && calMiniMonthGrid.Children.Count > 0)
                    return;
                lastLeftColumnSignature = leftSig;

                string[] trMonthNamesUpper = { "", "OCAK", "ŞUBAT", "MART", "NİSAN", "MAYIS", "HAZİRAN", "TEMMUZ", "AĞUSTOS", "EYLÜL", "EKİM", "KASIM", "ARALIK" };

                calMiniMonthGrid.Children.Clear();
                double usedH = 0.0;

                for (int m = 0; m < 12; m++)
                {
                    DateTime monthDate = new DateTime(calDisplayedMonth.Year, calDisplayedMonth.Month, 1).AddMonths(m);
                    int firstDayOffset = ((int)monthDate.DayOfWeek + 6) % 7; // Monday = 0, Sunday = 6
                    int daysInMonth = DateTime.DaysInMonth(monthDate.Year, monthDate.Month);
                    int weekRows = (int)Math.Ceiling((firstDayOffset + daysInMonth) / 7.0);
                    DateTime gridStart = monthDate.AddDays(-firstDayOffset);

                    if (m > 0)
                    {
                        // Need room for at least the month header + 1 week row
                        if (usedH + subHdrH + rowH > availLeftH)
                            break;

                        Border subMonthHdr = new Border
                        {
                            Height = subHdrH,
                            BorderBrush = SoftThemeBrush(54, 54, 62, 0.26, 185),
                            BorderThickness = new Thickness(0, 1, 0, 0),
                            Margin = new Thickness(0, 3, 0, 1),
                            Padding = new Thickness(2, 3, 2, 1)
                        };
                        subMonthHdr.Child = BindRes(new TextBlock
                        {
                            Text = trMonthNamesUpper[monthDate.Month] + " " + monthDate.Year,
                            FontSize = 9.5,
                            FontWeight = FontWeights.Bold,
                            VerticalAlignment = VerticalAlignment.Center
                        }, TextBlock.ForegroundProperty, "AppAccentFg");
                        calMiniMonthGrid.Children.Add(subMonthHdr);
                        usedH += subHdrH + 4.0;
                    }

                    bool willFitNextMonth = (usedH + (weekRows * rowH) + subHdrH + rowH) <= availLeftH;

                    for (int w = 0; w < weekRows; w++)
                    {
                        if (m > 0 && usedH + rowH > availLeftH)
                            break;

                        UniformGrid weekRowGrid = new UniformGrid
                        {
                            Columns = 7,
                            Rows = 1,
                            Height = rowH,
                            VerticalAlignment = VerticalAlignment.Top
                        };

                        for (int d = 0; d < 7; d++)
                        {
                            int cell = w * 7 + d;
                            DateTime cellDate = gridStart.AddDays(cell).Date;
                            bool isCurrentMonth = (cellDate.Month == monthDate.Month);

                            // Avoid duplicating boundary days when subsequent months are stacked below
                            if (!isCurrentMonth && (m > 0 || (willFitNextMonth && cellDate > monthDate)))
                            {
                                weekRowGrid.Children.Add(new Border { Width = 21, Height = 21 });
                                continue;
                            }

                            bool isToday = (cellDate == today);
                            bool isSelected = (cellDate == calSelectedDate.Date);

                            // O(1) pre-indexed dictionary lookup instead of O(N) loop over all events per cell
                            byte dotMask = 0;
                            if (dotsLookup != null) dotsLookup.TryGetValue(cellDate, out dotMask);
                            bool hasPrimaryEvent = (dotMask & 1) != 0;
                            bool hasHolidayEvent = (dotMask & 2) != 0;
                            bool hasExamEvent = (dotMask & 4) != 0;

                            Border dayCell = new Border
                            {
                                Width = 21,
                                Height = 21,
                                CornerRadius = new CornerRadius(10.5),
                                Background = isToday
                                    ? HexBrush(accentColorHex)
                                    : (isSelected ? SoftAccentBrush(34, 34, 42, 0.32, 230) : Brushes.Transparent),
                                BorderBrush = (!isToday && isSelected) ? HexBrush(accentColorHex) : Brushes.Transparent,
                                BorderThickness = new Thickness(!isToday && isSelected ? 1.2 : 0),
                                Cursor = Cursors.Hand,
                                Tag = "Interactive",
                                HorizontalAlignment = HorizontalAlignment.Center,
                                VerticalAlignment = VerticalAlignment.Center
                            };

                            TextBlock txtNum = new TextBlock
                            {
                                Text = cellDate.Day.ToString(),
                                FontSize = 9.5,
                                FontWeight = (isToday || isSelected) ? FontWeights.Bold : FontWeights.Medium,
                                HorizontalAlignment = HorizontalAlignment.Center,
                                VerticalAlignment = VerticalAlignment.Center,
                                Margin = new Thickness(0, -1, 0, 0)
                            };
                            if (isToday)
                                txtNum.Foreground = Brushes.White;
                            else
                                txtNum.SetResourceReference(TextBlock.ForegroundProperty, isCurrentMonth ? "AppTextPrimary" : "AppTextDim");

                            if (hasPrimaryEvent || hasHolidayEvent || hasExamEvent)
                            {
                                StackPanel cellStack = new StackPanel
                                {
                                    VerticalAlignment = VerticalAlignment.Center,
                                    HorizontalAlignment = HorizontalAlignment.Center
                                };
                                cellStack.Children.Add(txtNum);

                                string dotHex = hasExamEvent ? "#C084FC" : (hasPrimaryEvent ? accentColorHex : "#9A9CFF");
                                Border dot = new Border
                                {
                                    Width = 3.5,
                                    Height = 3.5,
                                    CornerRadius = new CornerRadius(2),
                                    Background = isToday ? Brushes.White : HexBrush(dotHex),
                                    HorizontalAlignment = HorizontalAlignment.Center,
                                    Margin = new Thickness(0, 0.5, 0, 0)
                                };
                                cellStack.Children.Add(dot);
                                dayCell.Child = cellStack;
                            }
                            else
                            {
                                dayCell.Child = txtNum;
                            }
                            DateTime capturedDate = cellDate;
                            dayCell.MouseLeftButtonDown += (s, e) =>
                            {
                                calSelectedDate = capturedDate;
                                if (capturedDate.Month != calDisplayedMonth.Month || capturedDate.Year != calDisplayedMonth.Year)
                                {
                                    calDisplayedMonth = new DateTime(capturedDate.Year, capturedDate.Month, 1);
                                }
                                RefreshCalendarWidgetUi();
                                e.Handled = true;
                            };

                            weekRowGrid.Children.Add(dayCell);
                        }

                        calMiniMonthGrid.Children.Add(weekRowGrid);
                        usedH += rowH;
                    }

                    if (usedH + subHdrH + rowH > availLeftH)
                        break;
                }
            }
            catch { }
        }

        private void FitCalendarHeightToContent(bool allowShrink = true)
        {
            if (calendarWindow == null || calEventsListPanel == null) return;
            try
            {
                double winW = calendarWindow.ActualWidth > 300 ? calendarWindow.ActualWidth : savedCalWidth;
                double rightWidth = Math.Max(210, winW - 234);
                calEventsListPanel.Measure(new Size(rightWidth, double.PositiveInfinity));
                double eventsH = calEventsListPanel.DesiredSize.Height;
                double quickAddH = (calQuickAddPanel != null && calQuickAddPanel.Visibility == Visibility.Visible) ? 38 : 0;
                double neededRightH = eventsH + quickAddH + 68;
                double minLeftH = 246;
                Rect workArea = GetWindowMonitorWorkArea(calendarWindow);
                double targetH = Math.Min(workArea.Height - 40, Math.Max(minLeftH, Math.Ceiling(neededRightH)));
                if ((allowShrink && Math.Abs(calendarWindow.Height - targetH) > 1.0) || (!allowShrink && calendarWindow.Height < targetH - 1.0))
                {
                    calendarWindow.Height = targetH;
                    savedCalHeight = targetH;
                }
            }
            catch { }
        }

        private UIElement CreateAppleCalendarEventPill(CalendarEventItem ev, DateTime now, bool isTodayCard)
        {
            bool isOngoing = !ev.AllDay && isTodayCard && now >= ev.Start && now <= ev.End;
            bool isPastToday = !ev.AllDay && isTodayCard && now > ev.End;

            string customCol = !string.IsNullOrEmpty(ev.ColorHex) ? ev.ColorHex : "#10B981";
            string barHex = ev.Source == "holiday" ? "#9A9CFF" : (isOngoing ? accentColorHex : customCol);
            if (ev.Source == "custom") barHex = accentColorHex;

            Brush pillBg = isOngoing ? SoftAccentBrush(34, 34, 42, 0.24, 185) : SoftThemeBrush(28, 28, 34, 0.14, 155);
            Brush pillHoverBg = SoftThemeBrush(38, 38, 46, 0.22, 200);
            Brush pillBd = isOngoing ? HexBrush(accentColorHex) : SoftThemeBrush(58, 58, 68, 0.28, 185);
            Border card = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = pillBg,
                BorderBrush = pillBd,
                BorderThickness = new Thickness(isOngoing ? 1.2 : 1),
                Padding = new Thickness(7, 5, 8, 5),
                Margin = new Thickness(0, 0, 0, 5),
                Opacity = isPastToday ? 0.62 : 1.0,
                Cursor = Cursors.Hand,
                Tag = "Interactive",
                ToolTip = ev.Title + (string.IsNullOrEmpty(ev.Location) ? "" : ("\n📍 " + ev.Location)) + (string.IsNullOrEmpty(ev.Description) ? "" : ("\n👤 " + ev.Description))
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Left Vertical Color Pill Bar (Signature Apple Calendar Widget look)
            Border colorBar = new Border
            {
                Width = 3.5,
                CornerRadius = new CornerRadius(2),
                Background = HexBrush(barHex),
                Margin = new Thickness(0, 1, 8, 1)
            };
            Grid.SetColumn(colorBar, 0);
            g.Children.Add(colorBar);

            StackPanel infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            // Row 1: Event Title + Status/Time Badge
            Grid titleRow = new Grid();
            titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            titleRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock txtTitle = BindRes(new TextBlock
            {
                Text = ev.Title,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 6, 0)
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(txtTitle, 0);
            titleRow.Children.Add(txtTitle);

            string timeBadgeText = ev.AllDay
                ? "Tüm Gün"
                : (ev.Start.ToString("HH:mm") + " – " + ev.End.ToString("HH:mm"));
            if (isOngoing) timeBadgeText = "● ŞİMDİ (" + ev.End.ToString("HH:mm") + "'e kadar)";

            TextBlock txtTime = BindRes(new TextBlock
            {
                Text = timeBadgeText,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            }, TextBlock.ForegroundProperty, isOngoing ? "AppAccentFg" : "AppTextSecondary");
            Grid.SetColumn(txtTime, 1);
            titleRow.Children.Add(txtTime);
            infoStack.Children.Add(titleRow);

            // Row 2: Location & Instructor / Subtitle
            string subLine = "";
            if (!string.IsNullOrEmpty(ev.Location)) subLine += "📍 " + ev.Location;
            if (!string.IsNullOrEmpty(ev.Description) && !ev.Description.StartsWith("Bunun gibi otomatik"))
            {
                if (subLine.Length > 0) subLine += "  •  ";
                subLine += ev.Description;
            }
            if (!string.IsNullOrEmpty(subLine))
            {
                infoStack.Children.Add(BindRes(new TextBlock
                {
                    Text = subLine,
                    FontSize = 10,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Margin = new Thickness(0, 1.5, 0, 0)
                }, TextBlock.ForegroundProperty, "AppTextMuted"));
            }

            Grid.SetColumn(infoStack, 1);
            g.Children.Add(infoStack);

            if (ev.Source == "custom" && !string.IsNullOrEmpty(ev.RawCustomLine))
            {
                string rawToRemove = ev.RawCustomLine;
                Button btnDel = CreateStyledIconButton("Transparent", "Transparent", "Bu özel etkinliği sil");
                btnDel.Padding = new Thickness(4, 0, 2, 0);
                btnDel.Content = BindRes(new TextBlock { Text = "✕", FontSize = 9.5 }, TextBlock.ForegroundProperty, "AppTextDim");
                btnDel.Click += (s, e) =>
                {
                    RemoveCustomCalendarEvent(rawToRemove);
                    e.Handled = true;
                };
                Grid.SetColumn(btnDel, 2);
                g.Children.Add(btnDel);
            }

            card.Child = g;
            card.MouseEnter += (s, e) => card.Background = pillHoverBg;
            card.MouseLeave += (s, e) => card.Background = pillBg;
            card.MouseLeftButtonDown += (s, e) =>
            {
                if (!string.IsNullOrEmpty(ev.HtmlLink))
                {
                    try { Process.Start(ev.HtmlLink); } catch { }
                }
                else
                {
                    ShowToast(ev.Title + (string.IsNullOrEmpty(ev.Location) ? "" : (" • " + ev.Location)));
                }
            };

            return card;
        }

        private bool DoesEventOccurOnDate(CalendarEventItem ev, DateTime date)
        {
            DateTime d = date.Date;
            if (ev.AllDay)
            {
                DateTime s = ev.Start.Date;
                DateTime e = ev.End.Date;
                if (e <= s) e = s.AddDays(1);
                return d >= s && d < e;
            }
            return ev.Start.Date == d;
        }

        private List<CalendarEventItem> GetEventsForDate(List<CalendarEventItem> all, DateTime date)
        {
            List<CalendarEventItem> list = new List<CalendarEventItem>();
            foreach (var ev in all)
            {
                if (DoesEventOccurOnDate(ev, date))
                    list.Add(ev);
            }
            list.Sort((a, b) =>
            {
                if (a.AllDay != b.AllDay) return a.AllDay ? -1 : 1;
                return a.Start.CompareTo(b.Start);
            });
            return list;
        }

        private void AddCustomCalendarEventFromUi()
        {
            try
            {
                string title = txtCalQuickTitle.Text.Trim();
                if (string.IsNullOrEmpty(title))
                {
                    ShowToast("Lütfen etkinlik başlığı girin");
                    return;
                }
                string timePart = txtCalQuickTime.Text.Trim();
                DateTime startDt = calSelectedDate.Date.AddHours(12);
                DateTime endDt = startDt.AddHours(1);
                bool allDay = false;

                if (string.IsNullOrEmpty(timePart) || timePart.Equals("tüm gün", StringComparison.OrdinalIgnoreCase))
                {
                    allDay = true;
                    startDt = calSelectedDate.Date;
                    endDt = startDt.AddDays(1);
                }
                else
                {
                    string[] rangeParts = timePart.Split(new char[] { '-', '–' }, StringSplitOptions.RemoveEmptyEntries);
                    TimeSpan ts1;
                    if (rangeParts.Length >= 1 && TimeSpan.TryParse(rangeParts[0].Trim(), out ts1))
                    {
                        startDt = calSelectedDate.Date.Add(ts1);
                        endDt = startDt.AddHours(1);
                    }
                    TimeSpan ts2;
                    if (rangeParts.Length >= 2 && TimeSpan.TryParse(rangeParts[1].Trim(), out ts2))
                    {
                        endDt = calSelectedDate.Date.Add(ts2);
                    }
                }

                string customFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_events.dat");
                string cleanTitle = title.Replace("|", "/");
                string line = string.Format("{0}|{1}|{2}|custom|{3}|{4}|||https://calendar.google.com",
                    allDay ? startDt.ToString("yyyy-MM-dd") : startDt.ToString("yyyy-MM-ddTHH:mm:ss"),
                    allDay ? endDt.ToString("yyyy-MM-dd") : endDt.ToString("yyyy-MM-ddTHH:mm:ss"),
                    allDay ? "True" : "False",
                    accentColorHex,
                    cleanTitle);

                List<string> existingCustom = new List<string>();
                string[] prevCustom = ReadAllLinesCrashSafe(customFile, Encoding.UTF8);
                if (prevCustom != null) existingCustom.AddRange(prevCustom);
                existingCustom.Add(line);
                WriteAllTextAtomic(customFile, string.Join(Environment.NewLine, existingCustom.ToArray()) + Environment.NewLine, new UTF8Encoding(false));
                txtCalQuickTitle.Text = "";
                calQuickAddPanel.Visibility = Visibility.Collapsed;
                Task.Run(() => LoadAndSyncCalendarEventsAsync(false));
                ShowToast("Etkinlik takvime eklendi: " + cleanTitle);
            }
            catch { }
        }

        private void RemoveCustomCalendarEvent(string rawLine)
        {
            try
            {
                string customFile = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_events.dat");
                string[] existingCustom = ReadAllLinesCrashSafe(customFile, Encoding.UTF8);
                if (existingCustom != null)
                {
                    List<string> kept = new List<string>();
                    foreach (string l in existingCustom)
                    {
                        if (l.Trim() != rawLine.Trim()) kept.Add(l);
                    }
                    WriteAllTextAtomic(customFile, kept.Count > 0 ? (string.Join(Environment.NewLine, kept.ToArray()) + Environment.NewLine) : "", new UTF8Encoding(false));
                }
                Task.Run(() => LoadAndSyncCalendarEventsAsync(false));
                ShowToast("Etkinlik silindi");
            }
            catch { }
        }

        private void LoadAndSyncCalendarEventsAsync(bool showToastOnDone)
        {
            try
            {
                string datPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "calendar_events.dat");
                string customPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_events.dat");

                DateTime datWrite = File.Exists(datPath) ? File.GetLastWriteTimeUtc(datPath) : DateTime.MinValue;
                DateTime customWrite = File.Exists(customPath) ? File.GetLastWriteTimeUtc(customPath) : DateTime.MinValue;
                bool hasLiveIcal = !string.IsNullOrEmpty(calendarSecretIcalUrl) && calendarSecretIcalUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase);

                // Fast path: if background poll triggered and neither local .dat file changed nor live iCal URL is set, skip disk I/O & parsing
                if (!showToastOnDone && !hasLiveIcal && datWrite == lastCalDatWriteUtc && customWrite == lastCustomDatWriteUtc && allCalendarEvents.Count > 0)
                {
                    return;
                }

                List<CalendarEventItem> loaded = new List<CalendarEventItem>(256);

                // 1. Load pre-synced Google Calendar events (safaacikgoz43@gmail.com + Holidays) from calendar_events.dat
                if (File.Exists(datPath))
                {
                    foreach (string line in File.ReadAllLines(datPath, Encoding.UTF8))
                    {
                        CalendarEventItem item = ParsePipeEventLine(line, false);
                        if (item != null) loaded.Add(item);
                    }
                }

                // 2. Load user's custom quick-added desktop events from custom_events.dat
                string[] customLines = ReadAllLinesCrashSafe(customPath, Encoding.UTF8);
                if (customLines != null)
                {
                    foreach (string line in customLines)
                    {
                        CalendarEventItem item = ParsePipeEventLine(line, true);
                        if (item != null) loaded.Add(item);
                    }
                }

                // 3. If user configured a live Google Calendar Secret iCal (.ics) URL, fetch & merge live!
                if (hasLiveIcal)
                {
                    try
                    {
                        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                        HttpWebRequest req = (HttpWebRequest)WebRequest.Create(calendarSecretIcalUrl);
                        req.Timeout = 7000;
                        req.UserAgent = "OpenWidgetCalendar/2.1";
                        using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                        using (StreamReader reader = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        {
                            string icsContent = reader.ReadToEnd();
                            List<CalendarEventItem> icsItems = ParseIcsContent(icsContent, "primary", "#10B981");
                            if (icsItems.Count > 0)
                            {
                                loaded.RemoveAll(x => x.Source == "primary");
                                loaded.AddRange(icsItems);
                            }
                        }
                    }
                    catch { }
                }

                // Pre-index O(1) event dot flags by date (bit 1 = primary/custom, bit 2 = holiday, bit 4 = exam/purple)
                Dictionary<DateTime, byte> dotsMap = new Dictionary<DateTime, byte>(loaded.Count + 16);
                for (int i = 0; i < loaded.Count; i++)
                {
                    CalendarEventItem ev = loaded[i];
                    bool isExam = (ev.ColorHex == "#C084FC") || (ev.Title != null && ev.Title.IndexOf("Sınav", StringComparison.OrdinalIgnoreCase) >= 0);
                    byte bit = (ev.Source == "holiday") ? (byte)2 : (isExam ? (byte)4 : (byte)1);
                    if (ev.AllDay)
                    {
                        DateTime s = ev.Start.Date;
                        DateTime e = ev.End.Date;
                        if (e <= s) e = s.AddDays(1);
                        for (DateTime d = s; d < e; d = d.AddDays(1))
                        {
                            byte cur;
                            dotsMap.TryGetValue(d, out cur);
                            dotsMap[d] = (byte)(cur | bit);
                        }
                    }
                    else
                    {
                        DateTime d = ev.Start.Date;
                        byte cur;
                        dotsMap.TryGetValue(d, out cur);
                        dotsMap[d] = (byte)(cur | bit);
                    }
                }

                lock (calEventsLock)
                {
                    allCalendarEvents.Clear();
                    allCalendarEvents.AddRange(loaded);
                    calEventDotsByDate = dotsMap;
                    calEventsVersion++;
                    lastCalDatWriteUtc = datWrite;
                    lastCustomDatWriteUtc = customWrite;
                }

                Dispatcher.Invoke(() =>
                {
                    RefreshCalendarWidgetUi();
                    if (showToastOnDone)
                        ShowToast("Google Takvim senkronize edildi (" + loaded.Count + " etkinlik)");
                });

                // Trim startup/reload working set allocations in the background
                TrimProcessMemory();
            }
            catch { }
        }

        private CalendarEventItem ParsePipeEventLine(string line, bool isCustom)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;
            string[] p = line.Split('|');
            if (p.Length < 6) return null;

            DateTime startDt, endDt;
            if (!DateTime.TryParse(p[0], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out startDt))
                return null;
            if (!DateTime.TryParse(p[1], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out endDt))
                endDt = startDt.AddHours(1);

            bool allDay = p[2].Equals("True", StringComparison.OrdinalIgnoreCase);
            return new CalendarEventItem
            {
                Start = startDt.ToLocalTime(),
                End = endDt.ToLocalTime(),
                AllDay = allDay,
                Source = isCustom ? "custom" : p[3],
                ColorHex = string.IsNullOrEmpty(p[4]) ? "#10B981" : p[4],
                Title = p[5],
                Location = p.Length > 6 ? p[6] : "",
                Description = p.Length > 7 ? p[7] : "",
                HtmlLink = p.Length > 8 ? p[8] : "",
                RawCustomLine = isCustom ? line : null
            };
        }

        private List<CalendarEventItem> ParseIcsContent(string ics, string sourceTag, string defaultColor)
        {
            List<CalendarEventItem> results = new List<CalendarEventItem>();
            if (string.IsNullOrEmpty(ics)) return results;

            // Unfold RFC 5545 multi-line fields
            string unfolded = ics.Replace("\r\n ", "").Replace("\r\n\t", "").Replace("\n ", "").Replace("\n\t", "");
            string[] lines = unfolded.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            bool inEvent = false;
            string summary = "", location = "", desc = "", dtStartRaw = "", dtEndRaw = "", uid = "", rrule = "", recurIdRaw = "", status = "";
            List<string> exdates = new List<string>();

            // Weekly classes are stored as ONE recurring VEVENT (RRULE) plus optional overrides (RECURRENCE-ID) and EXDATEs.
            // We must expand them, otherwise only the very first occurrence (September) is shown.
            List<CalendarEventItem> singles = new List<CalendarEventItem>();
            Dictionary<string, HashSet<DateTime>> overriddenStarts = new Dictionary<string, HashSet<DateTime>>();
            List<object[]> masters = new List<object[]>(); // [item, rrule, uid, exdateSet]

            DateTime windowStart = DateTime.Today.AddMonths(-3);
            DateTime windowEnd = DateTime.Today.AddMonths(9);

            foreach (string rawLine in lines)
            {
                if (rawLine == "BEGIN:VEVENT")
                {
                    inEvent = true;
                    summary = ""; location = ""; desc = ""; dtStartRaw = ""; dtEndRaw = ""; uid = ""; rrule = ""; recurIdRaw = ""; status = "";
                    exdates = new List<string>();
                }
                else if (rawLine == "END:VEVENT" && inEvent)
                {
                    inEvent = false;
                    DateTime sDt, eDt;
                    bool isAllDay;
                    if (!TryParseIcsDate(dtStartRaw, out sDt, out isAllDay)) continue;
                    bool dummy;
                    if (!TryParseIcsDate(dtEndRaw, out eDt, out dummy))
                        eDt = isAllDay ? sDt.AddDays(1) : sDt.AddHours(1);

                    string ttl = UnescapeIcsText(summary);
                    bool isExam = ttl.IndexOf("Sınav", StringComparison.OrdinalIgnoreCase) >= 0 || ttl.IndexOf("Vize", StringComparison.OrdinalIgnoreCase) >= 0 || ttl.IndexOf("Final", StringComparison.OrdinalIgnoreCase) >= 0;
                    CalendarEventItem item = new CalendarEventItem
                    {
                        Start = sDt,
                        End = eDt,
                        AllDay = isAllDay,
                        Source = sourceTag,
                        ColorHex = isExam ? "#C084FC" : defaultColor,
                        Title = ttl,
                        Location = UnescapeIcsText(location),
                        Description = UnescapeIcsText(desc),
                        HtmlLink = "https://calendar.google.com"
                    };
                    bool cancelled = status.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase);

                    if (!string.IsNullOrEmpty(recurIdRaw))
                    {
                        // Override of a single occurrence of a recurring series
                        DateTime rid; bool ridAllDay;
                        if (TryParseIcsDate(recurIdRaw, out rid, out ridAllDay))
                        {
                            HashSet<DateTime> set;
                            if (!overriddenStarts.TryGetValue(uid, out set)) { set = new HashSet<DateTime>(); overriddenStarts[uid] = set; }
                            set.Add(rid);
                        }
                        if (!cancelled) singles.Add(item);
                    }
                    else if (!string.IsNullOrEmpty(rrule))
                    {
                        HashSet<DateTime> exSet = new HashSet<DateTime>();
                        foreach (string exLine in exdates)
                        {
                            foreach (string part in exLine.Split(','))
                            {
                                DateTime ex; bool exAd;
                                if (TryParseIcsDate(part, out ex, out exAd)) exSet.Add(ex);
                            }
                        }
                        if (!cancelled) masters.Add(new object[] { item, rrule, uid, exSet });
                    }
                    else if (!cancelled)
                    {
                        singles.Add(item);
                    }
                }
                else if (inEvent)
                {
                    int colon = rawLine.IndexOf(':');
                    if (colon > 0)
                    {
                        string keyPart = rawLine.Substring(0, colon).ToUpperInvariant();
                        string valPart = rawLine.Substring(colon + 1);
                        if (keyPart.StartsWith("DTSTART")) dtStartRaw = valPart;
                        else if (keyPart.StartsWith("DTEND")) dtEndRaw = valPart;
                        else if (keyPart.StartsWith("SUMMARY")) summary = valPart;
                        else if (keyPart.StartsWith("LOCATION")) location = valPart;
                        else if (keyPart.StartsWith("DESCRIPTION")) desc = valPart;
                        else if (keyPart == "UID") uid = valPart.Trim();
                        else if (keyPart == "RRULE") rrule = valPart.Trim();
                        else if (keyPart.StartsWith("EXDATE")) exdates.Add(valPart.Trim());
                        else if (keyPart.StartsWith("RECURRENCE-ID")) recurIdRaw = valPart.Trim();
                        else if (keyPart == "STATUS") status = valPart.Trim();
                    }
                }
            }

            // Expand recurring masters into concrete occurrences
            foreach (object[] mInfo in masters)
            {
                CalendarEventItem master = (CalendarEventItem)mInfo[0];
                string rule = (string)mInfo[1];
                string mUid = (string)mInfo[2];
                HashSet<DateTime> exSet = (HashSet<DateTime>)mInfo[3];
                HashSet<DateTime> ovSet;
                overriddenStarts.TryGetValue(mUid, out ovSet);

                foreach (DateTime occ in ExpandRRule(master.Start, rule, windowStart, windowEnd))
                {
                    if (exSet.Contains(occ)) continue;
                    if (ovSet != null && ovSet.Contains(occ)) continue;
                    TimeSpan dur = master.End - master.Start;
                    results.Add(new CalendarEventItem
                    {
                        Start = occ,
                        End = occ + dur,
                        AllDay = master.AllDay,
                        Source = master.Source,
                        ColorHex = master.ColorHex,
                        Title = master.Title,
                        Location = master.Location,
                        Description = master.Description,
                        HtmlLink = master.HtmlLink
                    });
                }
            }
            results.AddRange(singles);
            return results;
        }

        // Minimal RFC 5545 RRULE expander: FREQ=DAILY/WEEKLY/MONTHLY/YEARLY, INTERVAL, COUNT, UNTIL, BYDAY (weekly)
        private IEnumerable<DateTime> ExpandRRule(DateTime dtStart, string rule, DateTime windowStart, DateTime windowEnd)
        {
            string freq = "WEEKLY";
            int interval = 1;
            int count = -1;
            DateTime until = DateTime.MaxValue;
            List<DayOfWeek> byDays = new List<DayOfWeek>();

            foreach (string kv in rule.Split(';'))
            {
                int eq = kv.IndexOf('=');
                if (eq <= 0) continue;
                string k = kv.Substring(0, eq).ToUpperInvariant();
                string v = kv.Substring(eq + 1);
                if (k == "FREQ") freq = v.ToUpperInvariant();
                else if (k == "INTERVAL") { int iv; if (int.TryParse(v, out iv) && iv > 0) interval = iv; }
                else if (k == "COUNT") { int c; if (int.TryParse(v, out c)) count = c; }
                else if (k == "UNTIL") { DateTime u; bool uad; if (TryParseIcsDate(v, out u, out uad)) until = uad ? u.AddDays(1).AddSeconds(-1) : u; }
                else if (k == "BYDAY")
                {
                    foreach (string d in v.Split(','))
                    {
                        string dd = d.Trim().ToUpperInvariant();
                        if (dd.Length > 2) dd = dd.Substring(dd.Length - 2);
                        switch (dd)
                        {
                            case "MO": byDays.Add(DayOfWeek.Monday); break;
                            case "TU": byDays.Add(DayOfWeek.Tuesday); break;
                            case "WE": byDays.Add(DayOfWeek.Wednesday); break;
                            case "TH": byDays.Add(DayOfWeek.Thursday); break;
                            case "FR": byDays.Add(DayOfWeek.Friday); break;
                            case "SA": byDays.Add(DayOfWeek.Saturday); break;
                            case "SU": byDays.Add(DayOfWeek.Sunday); break;
                        }
                    }
                }
            }

            int produced = 0;
            int safety = 0;
            if (freq == "WEEKLY")
            {
                if (byDays.Count == 0) byDays.Add(dtStart.DayOfWeek);
                int startOffset = ((int)dtStart.DayOfWeek + 6) % 7;
                DateTime weekStart = dtStart.Date.AddDays(-startOffset); // Monday of first week
                while (safety++ < 2000)
                {
                    for (int i = 0; i < 7; i++)
                    {
                        DateTime day = weekStart.AddDays(i);
                        if (!byDays.Contains(day.DayOfWeek)) continue;
                        DateTime occ = day + dtStart.TimeOfDay;
                        if (occ < dtStart) continue;
                        if (occ > until || (count >= 0 && produced >= count)) yield break;
                        produced++;
                        if (occ > windowEnd) yield break;
                        if (occ >= windowStart) yield return occ;
                    }
                    weekStart = weekStart.AddDays(7 * interval);
                }
            }
            else
            {
                DateTime occ = dtStart;
                while (safety++ < 5000)
                {
                    if (occ > until || (count >= 0 && produced >= count) || occ > windowEnd) yield break;
                    produced++;
                    if (occ >= windowStart) yield return occ;
                    if (freq == "DAILY") occ = occ.AddDays(interval);
                    else if (freq == "MONTHLY") occ = occ.AddMonths(interval);
                    else if (freq == "YEARLY") occ = occ.AddYears(interval);
                    else yield break;
                }
            }
        }

        private bool TryParseIcsDate(string raw, out DateTime dt, out bool allDay)
        {
            dt = DateTime.MinValue;
            allDay = false;
            if (string.IsNullOrEmpty(raw)) return false;
            raw = raw.Trim();
            if (raw.Length == 8 && DateTime.TryParseExact(raw, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
            {
                allDay = true;
                return true;
            }
            if (raw.EndsWith("Z") && DateTime.TryParseExact(raw, "yyyyMMdd'T'HHmmss'Z'", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out dt))
            {
                dt = dt.ToLocalTime();
                return true;
            }
            if (DateTime.TryParseExact(raw, "yyyyMMdd'T'HHmmss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
            {
                return true;
            }
            return false;
        }

        private string UnescapeIcsText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\n", " ").Replace("\\N", " ").Replace("\\,", ",").Replace("\\;", ";").Trim();
        }

        // =========================================================================
        // STANDALONE TIMER WIDGETİ (MODES, POMODORO, DAILY STATS & YEARLY HEATMAP)
        // =========================================================================
        public void SetTimerWidgetVisible(bool visible)
        {
            showTimerWidget = visible;
            SaveSettings();
            if (trayTimerItem != null)
            {
                trayTimerItem.Text = showTimerWidget ? "⏱ Aktivite Widgeti'ni Gizle" : "⏱ Aktivite Widgeti'ni Göster";
            }
            if (timerWindow == null && showTimerWidget)
            {
                InitializeTimerWidget();
                return;
            }
            if (timerWindow != null)
            {
                if (showTimerWidget)
                {
                    timerWindow.Show();
                    IntPtr thwnd = cachedTimerHwnd != IntPtr.Zero ? cachedTimerHwnd : new WindowInteropHelper(timerWindow).Handle;
                    if (thwnd != IntPtr.Zero) SendWidgetToDesktopBottom(thwnd);
                    UpdateTimerWidgetUi();
                }
                else
                {
                    SaveTimerActivityData();
                    timerWindow.Hide();
                }
            }
        }

        private static string SanitizeGameKey(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "Manuel Eğlence";
            return raw.Replace('|', ' ').Replace(';', ' ').Replace('=', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }

        private static Dictionary<DateTime, DailyActivityRecord> TryParseTimerActivityFile(string path)
        {
            Dictionary<DateTime, DailyActivityRecord> map = new Dictionary<DateTime, DailyActivityRecord>();
            if (!IsValidTextFile(path)) return map;
            try
            {
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] p = line.Split('|');
                    DateTime dt;
                    int st, gm, pc;
                    if (p.Length >= 4 &&
                        DateTime.TryParseExact(p[0].Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt) &&
                        int.TryParse(p[1], out st) &&
                        int.TryParse(p[2], out gm) &&
                        int.TryParse(p[3], out pc))
                    {
                        int wk = 0;
                        if (p.Length >= 6 && !string.IsNullOrWhiteSpace(p[5]))
                        {
                            int parsedWk;
                            if (int.TryParse(p[5], out parsedWk)) wk = Math.Max(0, parsedWk);
                        }
                        string note = "";
                        if (p.Length >= 7 && !string.IsNullOrWhiteSpace(p[6]))
                        {
                            string rawNote = p[6].Trim();
                            if (rawNote.StartsWith("b64:", StringComparison.Ordinal))
                            {
                                try
                                {
                                    byte[] rawBytes = Convert.FromBase64String(rawNote.Substring(4));
                                    note = Encoding.UTF8.GetString(rawBytes);
                                }
                                catch { }
                            }
                            else
                            {
                                note = rawNote;
                            }
                        }
                        DailyActivityRecord rec = new DailyActivityRecord
                        {
                            Date = dt.Date,
                            StudySeconds = Math.Max(0, st),
                            WorkSeconds = wk,
                            GameSeconds = Math.Max(0, gm),
                            PcSeconds = Math.Max(0, pc),
                            JournalNote = note
                        };
                        if (p.Length >= 5 && !string.IsNullOrWhiteSpace(p[4]))
                        {
                            string[] entries = p[4].Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                            for (int ei = 0; ei < entries.Length; ei++)
                            {
                                int eq = entries[ei].LastIndexOf('=');
                                if (eq > 0 && eq < entries[ei].Length - 1)
                                {
                                    string gName = entries[ei].Substring(0, eq).Trim();
                                    int gSec;
                                    if (!string.IsNullOrEmpty(gName) && int.TryParse(entries[ei].Substring(eq + 1), out gSec) && gSec > 0)
                                    {
                                        int prevSec;
                                        rec.GameBreakdown.TryGetValue(gName, out prevSec);
                                        rec.GameBreakdown[gName] = prevSec + gSec;
                                    }
                                }
                            }
                        }
                        map[dt.Date] = rec;
                    }
                }
            }
            catch { }
            return map;
        }

        private void LoadTimerActivityData()
        {
            try
            {
                activityDataFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "timer_activity.dat");
                activityByDate.Clear();
                lastSavedActivityPayload = null;

                Dictionary<DateTime, DailyActivityRecord> primary = TryParseTimerActivityFile(activityDataFilePath);
                Dictionary<DateTime, DailyActivityRecord> backup = TryParseTimerActivityFile(activityDataFilePath + ".bak");
                Dictionary<DateTime, DailyActivityRecord> temp = TryParseTimerActivityFile(activityDataFilePath + ".tmp");

                bool needsRepairSave = false;
                DateTime cutoff = DateTime.Today.AddDays(-400);

                // Start from primary if valid; otherwise pick the richer recovery source (.bak or .tmp)
                if (primary.Count > 0)
                {
                    foreach (var kv in primary) activityByDate[kv.Key] = kv.Value;
                }
                else if (backup.Count >= temp.Count && backup.Count > 0)
                {
                    foreach (var kv in backup) activityByDate[kv.Key] = kv.Value;
                    needsRepairSave = true;
                }
                else if (temp.Count > 0)
                {
                    foreach (var kv in temp) activityByDate[kv.Key] = kv.Value;
                    needsRepairSave = true;
                }

                // Merge any missing historical days from .bak / .tmp so a power-loss reset can never wipe history
                Dictionary<DateTime, DailyActivityRecord>[] fallbacks = new Dictionary<DateTime, DailyActivityRecord>[] { backup, temp };
                for (int fi = 0; fi < fallbacks.Length; fi++)
                {
                    foreach (var kv in fallbacks[fi])
                    {
                        if (kv.Key < cutoff) continue;
                        if (!activityByDate.ContainsKey(kv.Key))
                        {
                            activityByDate[kv.Key] = kv.Value;
                            needsRepairSave = true;
                        }
                    }
                }

                DailyActivityRecord todayRec = GetOrCreateActivityRecord(DateTime.Today);
                if (todayRec.PcSeconds == 0)
                {
                    double bootSec = GetTickCount64() / 1000.0;
                    if (DateTime.Now.AddSeconds(-bootSec).Date == DateTime.Today)
                    {
                        todayRec.PcSeconds = (int)Math.Max(0, Math.Min(86400, bootSec));
                    }
                }

                if (needsRepairSave && activityByDate.Count > 0)
                {
                    SaveTimerActivityData();
                }
            }
            catch { }
        }

        private DailyActivityRecord GetOrCreateActivityRecord(DateTime date)
        {
            DateTime d = date.Date;
            DailyActivityRecord rec;
            if (!activityByDate.TryGetValue(d, out rec))
            {
                rec = new DailyActivityRecord { Date = d };
                activityByDate[d] = rec;
            }
            return rec;
        }

        private void SaveTimerActivityData()
        {
            try
            {
                if (string.IsNullOrEmpty(activityDataFilePath))
                    activityDataFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "timer_activity.dat");

                List<DailyActivityRecord> rows = new List<DailyActivityRecord>(activityByDate.Values);
                rows.Sort((a, b) => a.Date.CompareTo(b.Date));

                StringBuilder sb = new StringBuilder(rows.Count * 40);
                DateTime cutoff = DateTime.Today.AddDays(-400);
                for (int i = 0; i < rows.Count; i++)
                {
                    DailyActivityRecord r = rows[i];
                    if (r.Date < cutoff) continue;
                    string trimmedNote = string.IsNullOrWhiteSpace(r.JournalNote) ? "" : r.JournalNote.Trim();
                    bool hasNote = trimmedNote.Length > 0;
                    if (r.StudySeconds == 0 && r.WorkSeconds == 0 && r.GameSeconds == 0 && r.PcSeconds == 0 && !hasNote) continue;
                    sb.Append(r.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
                      .Append('|').Append(r.StudySeconds)
                      .Append('|').Append(r.GameSeconds)
                      .Append('|').Append(r.PcSeconds);

                    StringBuilder gamesSb = new StringBuilder();
                    if (r.GameBreakdown != null && r.GameBreakdown.Count > 0)
                    {
                        bool first = true;
                        foreach (var kv in r.GameBreakdown)
                        {
                            if (kv.Value <= 0) continue;
                            if (!first) gamesSb.Append(';');
                            gamesSb.Append(SanitizeGameKey(kv.Key)).Append('=').Append(kv.Value);
                            first = false;
                        }
                    }

                    if (gamesSb.Length > 0 || r.WorkSeconds > 0 || hasNote)
                    {
                        sb.Append('|').Append(gamesSb.ToString());
                    }
                    if (r.WorkSeconds > 0 || hasNote)
                    {
                        sb.Append('|').Append(r.WorkSeconds);
                    }
                    if (hasNote)
                    {
                        sb.Append("|b64:").Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(trimmedNote)));
                    }
                    sb.AppendLine();
                }

                string payload = sb.ToString();
                // Never overwrite a valid history file with an empty payload
                if (string.IsNullOrWhiteSpace(payload)) return;
                // Skip redundant disk flush when nothing changed since last save
                if (string.Equals(payload, lastSavedActivityPayload, StringComparison.Ordinal)) return;

                WriteAllTextAtomic(activityDataFilePath, payload, new UTF8Encoding(false));
                lastSavedActivityPayload = payload;
            }
            catch { }
        }

        private static string JsonEscape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                if (ch == '\\') sb.Append("\\\\");
                else if (ch == '"') sb.Append("\\\"");
                else if (ch == '\r') sb.Append("\\r");
                else if (ch == '\n') sb.Append("\\n");
                else if (ch == '\t') sb.Append("\\t");
                else if (ch < 32) sb.AppendFormat("\\u{0:x4}", (int)ch);
                else sb.Append(ch);
            }
            return sb.ToString();
        }

        private string ReadGithubSyncToken(bool forceRefresh)
        {
            if (!forceRefresh && !string.IsNullOrEmpty(cachedGithubSyncToken)) return cachedGithubSyncToken;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "credential fill",
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };
                using (Process proc = Process.Start(psi))
                {
                    if (proc == null) return null;
                    proc.StandardInput.Write("protocol=https\nhost=github.com\n\n");
                    proc.StandardInput.Close();
                    string output = proc.StandardOutput.ReadToEnd();
                    proc.WaitForExit(3000);
                    foreach (string line in output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (line.StartsWith("password=", StringComparison.Ordinal))
                        {
                            string tok = line.Substring(9).Trim();
                            if (!string.IsNullOrEmpty(tok))
                            {
                                cachedGithubSyncToken = tok;
                                return tok;
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private string BuildActivityCloudJson(out string dataSignature)
        {
            List<DailyActivityRecord> snapshot = new List<DailyActivityRecord>();
            string accentSnap = accentColorHex, studySnap = timerStudyColorHex, workSnap = timerWorkColorHex, gameSnap = timerGameColorHex;
            try
            {
                Dispatcher.Invoke(() =>
                {
                    accentSnap = accentColorHex;
                    studySnap = timerStudyColorHex;
                    workSnap = timerWorkColorHex;
                    gameSnap = timerGameColorHex;
                    foreach (DailyActivityRecord r in activityByDate.Values)
                    {
                        DailyActivityRecord copy = new DailyActivityRecord
                        {
                            Date = r.Date,
                            StudySeconds = r.StudySeconds,
                            WorkSeconds = r.WorkSeconds,
                            GameSeconds = r.GameSeconds,
                            PcSeconds = r.PcSeconds,
                            JournalNote = r.JournalNote ?? ""
                        };
                        if (r.GameBreakdown != null)
                        {
                            foreach (var kv in r.GameBreakdown) copy.GameBreakdown[kv.Key] = kv.Value;
                        }
                        snapshot.Add(copy);
                    }
                });
            }
            catch
            {
                dataSignature = null;
                return null;
            }

            snapshot.Sort((a, b) => a.Date.CompareTo(b.Date));
            DateTime cutoff = DateTime.Today.AddDays(-370);

            StringBuilder bodySb = new StringBuilder(snapshot.Count * 80 + 128);
            bodySb.Append("\"colors\":{");
            bodySb.Append("\"accent\":\"").Append(JsonEscape(accentSnap)).Append("\",");
            bodySb.Append("\"study\":\"").Append(JsonEscape(studySnap)).Append("\",");
            bodySb.Append("\"work\":\"").Append(JsonEscape(workSnap)).Append("\",");
            bodySb.Append("\"game\":\"").Append(JsonEscape(gameSnap)).Append("\"},");
            bodySb.Append("\"days\":{");

            bool firstDay = true;
            for (int i = 0; i < snapshot.Count; i++)
            {
                DailyActivityRecord r = snapshot[i];
                if (r.Date < cutoff) continue;
                string noteTrimmed = string.IsNullOrWhiteSpace(r.JournalNote) ? "" : r.JournalNote.Trim();
                bool hasNote = noteTrimmed.Length > 0;
                if (r.StudySeconds == 0 && r.WorkSeconds == 0 && r.GameSeconds == 0 && r.PcSeconds == 0 && !hasNote) continue;
                if (!firstDay) bodySb.Append(',');
                firstDay = false;
                bodySb.Append('"').Append(r.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)).Append("\":{");
                bodySb.Append("\"study\":").Append(r.StudySeconds)
                      .Append(",\"work\":").Append(r.WorkSeconds)
                      .Append(",\"game\":").Append(r.GameSeconds)
                      .Append(",\"pc\":").Append(r.PcSeconds);
                if (r.GameBreakdown != null && r.GameBreakdown.Count > 0)
                {
                    List<KeyValuePair<string, int>> games = new List<KeyValuePair<string, int>>(r.GameBreakdown);
                    games.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
                    StringBuilder gSb = new StringBuilder();
                    bool firstG = true;
                    for (int gi = 0; gi < games.Count; gi++)
                    {
                        if (games[gi].Value <= 0) continue;
                        if (!firstG) gSb.Append(',');
                        firstG = false;
                        gSb.Append('"').Append(JsonEscape(games[gi].Key)).Append("\":").Append(games[gi].Value);
                    }
                    if (!firstG)
                    {
                        bodySb.Append(",\"games\":{").Append(gSb.ToString()).Append('}');
                    }
                }
                if (hasNote)
                {
                    bodySb.Append(",\"note\":\"").Append(JsonEscape(noteTrimmed)).Append('"');
                }
                bodySb.Append('}');
            }
            bodySb.Append('}');

            dataSignature = bodySb.ToString();
            if (firstDay) return null; // never publish empty history

            string updatedIso = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", System.Globalization.CultureInfo.InvariantCulture);
            return "{\"version\":1,\"updatedAt\":\"" + updatedIso + "\"," + dataSignature + "}\n";
        }

        private void SyncTimerActivityToSiteAsync(bool force, bool showToastResult)
        {
            if (!force && !syncActivityToSite) return;
            if (Interlocked.CompareExchange(ref cloudActivitySyncBusy, 1, 0) != 0) return;
            try
            {
                string dataSig;
                string json = BuildActivityCloudJson(out dataSig);
                if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(dataSig)) return;
                if (!force && string.Equals(dataSig, lastCloudSyncedSignature, StringComparison.Ordinal)) return;

                string token = ReadGithubSyncToken(false);
                if (string.IsNullOrEmpty(token))
                {
                    if (showToastResult) Dispatcher.BeginInvoke(new Action(() => ShowToast("⚠ GitHub kimliği bulunamadı")));
                    return;
                }

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                const string contentsApi = "https://api.github.com/repos/safeapricot/safeapricot.github.io/contents/activity.json";

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        string existingSha = null;
                        HttpWebRequest getReq = (HttpWebRequest)WebRequest.Create(contentsApi + "?ref=activity-data");
                        getReq.Method = "GET";
                        getReq.Timeout = 8000;
                        getReq.UserAgent = "OpenWidget-Sync";
                        getReq.Accept = "application/vnd.github+json";
                        getReq.Headers["Authorization"] = "token " + token;
                        try
                        {
                            using (HttpWebResponse getResp = (HttpWebResponse)getReq.GetResponse())
                            using (StreamReader sr = new StreamReader(getResp.GetResponseStream(), Encoding.UTF8))
                            {
                                string body = sr.ReadToEnd();
                                Match m = Regex.Match(body, "\"sha\"\\s*:\\s*\"([0-9a-fA-F]{40})\"");
                                if (m.Success) existingSha = m.Groups[1].Value;
                            }
                        }
                        catch (WebException wex)
                        {
                            HttpWebResponse er = wex.Response as HttpWebResponse;
                            if (er != null && (int)er.StatusCode == 401 && attempt == 0)
                            {
                                token = ReadGithubSyncToken(true);
                                if (!string.IsNullOrEmpty(token)) continue;
                            }
                            if (er == null || (int)er.StatusCode != 404) throw;
                        }

                        string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
                        StringBuilder putSb = new StringBuilder(b64.Length + 256);
                        putSb.Append("{\"message\":\"sync: update OpenWidget activity data\",\"branch\":\"activity-data\",\"content\":\"")
                             .Append(b64).Append('"');
                        if (!string.IsNullOrEmpty(existingSha))
                            putSb.Append(",\"sha\":\"").Append(existingSha).Append('"');
                        putSb.Append('}');

                        byte[] putBytes = Encoding.UTF8.GetBytes(putSb.ToString());
                        HttpWebRequest putReq = (HttpWebRequest)WebRequest.Create(contentsApi);
                        putReq.Method = "PUT";
                        putReq.Timeout = 10000;
                        putReq.UserAgent = "OpenWidget-Sync";
                        putReq.Accept = "application/vnd.github+json";
                        putReq.ContentType = "application/json; charset=utf-8";
                        putReq.Headers["Authorization"] = "token " + token;
                        putReq.ContentLength = putBytes.Length;
                        using (Stream reqStream = putReq.GetRequestStream())
                        {
                            reqStream.Write(putBytes, 0, putBytes.Length);
                        }
                        using (HttpWebResponse putResp = (HttpWebResponse)putReq.GetResponse())
                        {
                            if ((int)putResp.StatusCode >= 200 && (int)putResp.StatusCode < 300)
                            {
                                lastCloudSyncedSignature = dataSig;
                                if (showToastResult)
                                    Dispatcher.BeginInvoke(new Action(() => ShowToast("✓ Aktivite safeapricot.com'a senkronize edildi")));
                                return;
                            }
                        }
                    }
                    catch (WebException wex)
                    {
                        HttpWebResponse er = wex.Response as HttpWebResponse;
                        if (er != null && (int)er.StatusCode == 401 && attempt == 0)
                        {
                            token = ReadGithubSyncToken(true);
                            if (!string.IsNullOrEmpty(token)) continue;
                        }
                        if (showToastResult)
                            Dispatcher.BeginInvoke(new Action(() => ShowToast("⚠ Senkronizasyon başarısız")));
                        return;
                    }
                }
            }
            catch
            {
                if (showToastResult)
                    Dispatcher.BeginInvoke(new Action(() => ShowToast("⚠ Senkronizasyon başarısız")));
            }
            finally
            {
                Interlocked.Exchange(ref cloudActivitySyncBusy, 0);
            }
        }

        private void InitializeTimerWidget()
        {
            if (timerWindow != null) return;

            activeTrackingDate = DateTime.Today;
            pomoRemainingSeconds = pomoFocusMinutes * 60;
            LoadTimerActivityData();

            timerWindow = new Window
            {
                Title = "OpenWidget • Aktivite Widgeti",
                MinWidth = 460,
                MinHeight = 275,
                Width = savedTimerWidth,
                Height = savedTimerHeight,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = isDraggable ? ResizeMode.CanResize : ResizeMode.NoResize,
                ShowInTaskbar = false,
                Topmost = false,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TryApplyWindowIcon(timerWindow);
            TextOptions.SetTextFormattingMode(timerWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(timerWindow, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(timerWindow, ClearTypeHint.Enabled);

            if (IsPositionWithinVirtualDesktop(savedTimerLeft, savedTimerTop, savedTimerWidth, savedTimerHeight))
            {
                timerWindow.Left = savedTimerLeft;
                timerWindow.Top = savedTimerTop;
            }
            else
            {
                Rect workArea = GetWindowMonitorWorkArea(this);
                double baseLeft = !double.IsNaN(savedCalLeft) ? savedCalLeft : (this.Left - savedTimerWidth - 10);
                if (baseLeft < workArea.Left + 10) baseLeft = workArea.Left + 14;
                double baseTop = (!double.IsNaN(savedCalTop) ? savedCalTop : this.Top) + savedCalHeight + 10;
                if (baseTop + savedTimerHeight > workArea.Bottom - 10)
                    baseTop = Math.Max(workArea.Top + 14, workArea.Bottom - savedTimerHeight - 14);
                timerWindow.Left = baseLeft;
                timerWindow.Top = baseTop;
                savedTimerLeft = timerWindow.Left;
                savedTimerTop = timerWindow.Top;
            }

            timerWindowChrome = new WindowChrome
            {
                CaptionHeight = 0,
                CornerRadius = new CornerRadius(0),
                GlassFrameThickness = new Thickness(0),
                NonClientFrameEdges = NonClientFrameEdges.None,
                ResizeBorderThickness = isDraggable ? new Thickness(8) : new Thickness(0)
            };
            WindowChrome.SetWindowChrome(timerWindow, timerWindowChrome);

            timerWindow.SizeChanged += (s, e) =>
            {
                if (timerWindow.ActualWidth >= 460 && timerWindow.ActualHeight >= 275)
                {
                    savedTimerWidth = timerWindow.ActualWidth;
                    savedTimerHeight = timerWindow.ActualHeight;
                    SaveSettingsDebounced();
                }
            };

            timerWindow.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!isDraggable) return;
                DependencyObject dep = e.OriginalSource as DependencyObject;
                while (dep != null && dep != timerWindow)
                {
                    if (dep is ButtonBase || dep is Slider || dep is Thumb || dep is TextBox || dep is ScrollBar)
                        return;
                    if (dep is FrameworkElement)
                    {
                        FrameworkElement fe = (FrameworkElement)dep;
                        if (fe.Tag != null && fe.Tag.ToString() == "Interactive") return;
                    }
                    dep = VisualTreeHelper.GetParent(dep);
                }
                try
                {
                    IntPtr thwnd = cachedTimerHwnd != IntPtr.Zero ? cachedTimerHwnd : new WindowInteropHelper(timerWindow).Handle;
                    ReleaseCapture();
                    SendMessage(thwnd, WM_NCLBUTTONDOWN, (IntPtr)HT_CAPTION, IntPtr.Zero);
                    savedTimerLeft = timerWindow.Left;
                    savedTimerTop = timerWindow.Top;
                    SaveSettingsDebounced();
                    e.Handled = true;
                }
                catch { }
            };

            timerWindow.LocationChanged += (s, e) =>
            {
                if (isTimerWindowInitialized && !double.IsNaN(timerWindow.Left) && !double.IsNaN(timerWindow.Top) && timerWindow.Left > -10000 && timerWindow.Top > -10000)
                {
                    savedTimerLeft = timerWindow.Left;
                    savedTimerTop = timerWindow.Top;
                    SaveSettingsDebounced();
                }
            };

            timerWindow.Loaded += (s, e) =>
            {
                IntPtr thwnd = new WindowInteropHelper(timerWindow).Handle;
                cachedTimerHwnd = thwnd;
                int exStyle = GetWindowLong(thwnd, GWL_EXSTYLE);
                SetWindowLong(thwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
                AttachToDesktopShell(thwnd);
                HwndSource src = HwndSource.FromHwnd(thwnd);
                if (src != null) src.AddHook(WndProc);
                isTimerWindowInitialized = true;
            };

            timerWindow.StateChanged += (s, e) =>
            {
                if (timerWindow.WindowState == WindowState.Minimized)
                    timerWindow.WindowState = WindowState.Normal;
            };

            BuildTimerWidgetUi();
            ApplyTimerWidgetTheme();

            if (showTimerWidget)
            {
                timerWindow.Show();
            }

            // 1-second precision tracker for PC uptime, Study/Game modes & Pomodoro
            timerWidgetTickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timerWidgetTickTimer.Tick += (s, e) => OnTimerWidgetSecondTick();
            timerWidgetTickTimer.Start();
        }

        private void BuildTimerWidgetUi()
        {
            timerOuterBorder = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(2),
                Padding = new Thickness(14, 10, 14, 10)
            };

            Grid rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header + Mode Switcher
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.50, GridUnitType.Star) }); // Middle Dial + Stats
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.92, GridUnitType.Star) }); // Heatmap

            // ==========================================
            // 1. TOP HEADER BAR & 3-MODE SWITCHER
            // ==========================================
            Grid topBar = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(BindRes(new TextBlock
            {
                Text = "⏱ Aktivite Widgeti",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0)
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            btnTimerJournalAdd = CreateStyledIconButton("Transparent", "Transparent", "Görev (To-Do) veya günlük notu ekle");
            btnTimerJournalAdd.Width = 20;
            btnTimerJournalAdd.Height = 19;
            btnTimerJournalAdd.Padding = new Thickness(0);
            btnTimerJournalAdd.Margin = new Thickness(0, 0, 8, 0);
            btnTimerJournalAdd.Tag = "Interactive";
            btnTimerJournalAdd.Content = BindRes(new TextBlock
            {
                Text = "+",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, -1.5, 0, 0)
            }, TextBlock.ForegroundProperty, "AppAccentFg");
            btnTimerJournalAdd.Click += (s, e) => ShowTimerQuickAddMenu(btnTimerJournalAdd);
            titleStack.Children.Add(btnTimerJournalAdd);
            Grid.SetColumn(titleStack, 0);
            topBar.Children.Add(titleStack);

            // 3 Mode Pills: Default | Eğlence | Ders / İş Modu
            StackPanel modeSwitcherPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = "Interactive"
            };
            string[] modeLabels = { "🖥 Default", "🎮 Eğlence", "📚 Ders Modu" };
            string[] modeTips = {
                "Default Mod (Sadece bilgisayar süresi takip edilir)",
                "Eğlence / Oyun Modu (Oyun oynarken geçen süre günlük kaydedilir)",
                "Ders / İş Modu (1. tık: Ders Modu, 2. tık: İş Modu)"
            };
            for (int i = 0; i < 3; i++)
            {
                int mIdx = i;
                Button mb = CreateStyledIconButton("Transparent", "Transparent", modeTips[i]);
                mb.Padding = new Thickness(8, 3, 8, 3);
                mb.Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0);
                mb.Content = BindRes(new TextBlock
                {
                    Text = modeLabels[i],
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold
                }, TextBlock.ForegroundProperty, "AppTextMuted");
                mb.Click += (s, e) => SwitchTimerMode(mIdx);
                btnTimerModes[i] = mb;
                modeSwitcherPanel.Children.Add(mb);
            }
            Grid.SetColumn(modeSwitcherPanel, 1);
            topBar.Children.Add(modeSwitcherPanel);

            // Right utility buttons: Pomodoro Settings + Lock/Drag
            StackPanel rightUtilBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Tag = "Interactive"
            };
            Button btnPomoSettings = CreateStyledIconButton("Transparent", "Transparent", "Aktivite ayarları, renkler ve günlere detaylı bakış");
            btnPomoSettings.Padding = new Thickness(7, 3, 7, 3);
            btnPomoSettings.Margin = new Thickness(6, 0, 4, 0);
            themedSubButtons.Add(btnPomoSettings);
            btnPomoSettings.Content = BindRes(new TextBlock { Text = "⚙ Ayarlar", FontSize = 10, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnPomoSettings.Click += (s, e) => OpenTimerSettingsWindow();
            rightUtilBtns.Children.Add(btnPomoSettings);

            btnTimerLockDrag = CreateStyledIconButton("Transparent", "Transparent", "Sabit / Taşınabilir Modu Değiştir");
            btnTimerLockDrag.Width = 24;
            btnTimerLockDrag.Height = 22;
            btnTimerLockDrag.Content = BindRes(new TextBlock { Text = isDraggable ? "🔓" : "📌", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnTimerLockDrag.Click += (s, e) => ToggleDraggableMode();
            rightUtilBtns.Children.Add(btnTimerLockDrag);

            Grid.SetColumn(rightUtilBtns, 2);
            topBar.Children.Add(rightUtilBtns);

            Grid.SetRow(topBar, 0);
            rootGrid.Children.Add(topBar);

            // ==========================================
            // 2. MIDDLE: CIRCULAR DIAL + DAILY STATS
            // ==========================================
            Grid middleGrid = new Grid { Margin = new Thickness(0, 0, 0, 9) };
            middleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.42, GridUnitType.Star), MinWidth = 196 });
            middleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            middleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.58, GridUnitType.Star) });

            // Left: Circular Focus/Mode Dial + Play/Pause & Reset Controls
            Border dialCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                Background = SoftThemeBrush(26, 26, 31, 0.13, 145),
                BorderBrush = SoftThemeBrush(56, 56, 65, 0.30, 190),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8)
            };
            timerDialCard = dialCard;

            Grid dialLayout = new Grid();
            dialLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            dialLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            txtTimerDialPhase = BindRes(new TextBlock
            {
                Text = "Default Mod",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 4)
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetRow(txtTimerDialPhase, 0);
            dialLayout.Children.Add(txtTimerDialPhase);

            Grid dialBody = new Grid();
            dialBody.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(116) });
            dialBody.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // 114x114 Tick Dial
            Grid dialFace = new Grid { Width = 114, Height = 114 };
            timerDialInnerCircle = new Border
            {
                Width = 108,
                Height = 108,
                CornerRadius = new CornerRadius(54),
                Background = SoftThemeBrush(26, 26, 32, 0.16, 145),
                BorderBrush = SoftThemeBrush(64, 64, 74, 0.28, 215),
                BorderThickness = new Thickness(1.2)
            };
            dialFace.Children.Add(timerDialInnerCircle);

            Canvas tickCanvas = new Canvas { Width = 114, Height = 114, IsHitTestVisible = false };
            double cx = 57.0, cy = 57.0;
            for (int t = 0; t < 24; t++)
            {
                double rad = ((t * 15.0) - 90.0) * (Math.PI / 180.0);
                double r1 = 39.0;
                double r2 = 47.0;
                Line tick = new Line
                {
                    X1 = cx + r1 * Math.Cos(rad),
                    Y1 = cy + r1 * Math.Sin(rad),
                    X2 = cx + r2 * Math.Cos(rad),
                    Y2 = cy + r2 * Math.Sin(rad),
                    Stroke = SoftThemeBrush(64, 64, 74, 0.28, 215),
                    StrokeThickness = 2.0,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round
                };
                timerDialTicks[t] = tick;
                tickCanvas.Children.Add(tick);
            }
            dialFace.Children.Add(tickCanvas);

            StackPanel dialCenterText = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            txtTimerDialCenter = BindRes(new TextBlock
            {
                Text = "25 dk",
                FontSize = 18.5,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtTimerDialSub = BindRes(new TextBlock
            {
                Text = "Hazır",
                FontSize = 9.5,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, -1, 0, 0)
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            dialCenterText.Children.Add(txtTimerDialCenter);
            dialCenterText.Children.Add(txtTimerDialSub);
            dialFace.Children.Add(dialCenterText);

            Grid.SetColumn(dialFace, 0);
            dialBody.Children.Add(dialFace);

            // Right of circle: Green Pause/Resume Button + Dark Reset Button (matching mockup)
            StackPanel dialSideBtns = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0),
                Tag = "Interactive"
            };

            btnPomoPlayPause = new Button
            {
                Width = 34,
                Height = 34,
                Cursor = Cursors.Hand,
                Background = HexBrush("#2EA043"),
                BorderBrush = HexBrush("#56D364"),
                BorderThickness = new Thickness(1.2),
                ToolTip = "Pomodoro'yu Başlat / Duraklat",
                Tag = "Interactive"
            };
            ControlTemplate circleTpl = new ControlTemplate(typeof(Button));
            FrameworkElementFactory bdFactory = new FrameworkElementFactory(typeof(Border));
            bdFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(17));
            bdFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            bdFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
            bdFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
            FrameworkElementFactory cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            bdFactory.AppendChild(cpFactory);
            circleTpl.VisualTree = bdFactory;
            btnPomoPlayPause.Template = circleTpl;

            txtPomoPlayPauseIcon = new TextBlock
            {
                Text = "▶",
                Foreground = Brushes.White,
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(1, 0, 0, 0)
            };
            btnPomoPlayPause.Content = txtPomoPlayPauseIcon;
            btnPomoPlayPause.Click += (s, e) =>
            {
                if (timerCurrentMode == 0)
                {
                    defaultTimerIsRunning = !defaultTimerIsRunning;
                    ShowToast(defaultTimerIsRunning ? "▶ Zamanlayıcı başlatıldı" : "⏸ Zamanlayıcı duraklatıldı");
                }
                else if (timerCurrentMode == 1)
                {
                    gameTimerIsRunning = !gameTimerIsRunning;
                    ShowToast(gameTimerIsRunning ? "▶ Eğlence sayacı başlatıldı" : "⏸ Eğlence sayacı duraklatıldı");
                }
                else
                {
                    if (pomoRemainingSeconds <= 0)
                        pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                    pomoIsRunning = !pomoIsRunning;
                    ShowToast(pomoIsRunning ? "▶ Pomodoro başlatıldı" : "⏸ Pomodoro duraklatıldı");
                }
                UpdateTimerWidgetUi();
            };
            dialSideBtns.Children.Add(btnPomoPlayPause);

            btnPomoReset = new Button
            {
                Width = 28,
                Height = 28,
                Margin = new Thickness(0, 8, 0, 0),
                Cursor = Cursors.Hand,
                Background = SoftThemeBrush(30, 30, 36, 0.16, 230),
                BorderBrush = SoftThemeBrush(62, 62, 72, 0.28, 200),
                BorderThickness = new Thickness(1),
                ToolTip = "Süreyi sıfırla (Ders modunda Odak/Mola geçişi için 2 kez tıkla)",
                Tag = "Interactive",
                Template = circleTpl
            };
            btnPomoReset.Content = BindRes(new TextBlock
            {
                Text = "↺",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, -1, 0, 0)
            }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnPomoReset.Click += (s, e) =>
            {
                if (timerCurrentMode == 0)
                {
                    defaultTimerIsRunning = false;
                    defaultTimerSeconds = 0;
                    ShowToast("↺ Zamanlayıcı sıfırlandı");
                }
                else if (timerCurrentMode == 1)
                {
                    gameTimerIsRunning = false;
                    timerGameSessionSeconds = 0;
                    ShowToast("↺ Oyun oturum sayacı sıfırlandı (günlük toplam korundu)");
                }
                else
                {
                    int fullSec = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                    if (!pomoIsRunning && Math.Abs(pomoRemainingSeconds - fullSec) < 2)
                    {
                        pomoIsBreakPhase = !pomoIsBreakPhase;
                    }
                    pomoIsRunning = false;
                    pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                    ShowToast(pomoIsBreakPhase ? "☕ Mola süresine geçildi (" + pomoBreakMinutes + " dk)" : "📚 Odak süresine geçildi (" + pomoFocusMinutes + " dk)");
                }
                UpdateTimerWidgetUi();
            };
            dialSideBtns.Children.Add(btnPomoReset);

            Grid.SetColumn(dialSideBtns, 1);
            dialBody.Children.Add(dialSideBtns);

            Viewbox dialViewbox = new Viewbox
            {
                Stretch = Stretch.Uniform,
                MaxHeight = 190,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = dialBody
            };
            Grid.SetRow(dialViewbox, 1);
            dialLayout.Children.Add(dialViewbox);
            dialCard.Child = dialLayout;
            Grid.SetColumn(dialCard, 0);
            middleGrid.Children.Add(dialCard);

            // Right: 3 Daily Stat Cards + Overlay Collapsible Pomodoro Settings
            Grid rightStatsGrid = new Grid();
            rightStatsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rightStatsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            rightStatsGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Collapsible Pomodoro Settings Bar (Overlay in Column 2 so toggling it doesn't shrink heatmap)
            timerPomoSettingsPopup = new Border
            {
                Visibility = Visibility.Collapsed,
                CornerRadius = new CornerRadius(9),
                Background = SoftThemeBrush(22, 22, 27, 0.16, 244),
                BorderBrush = HexBrush(accentColorHex),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Top,
                Tag = "Interactive"
            };
            Panel.SetZIndex(timerPomoSettingsPopup, 10);
            StackPanel psStack = new StackPanel();
            Grid psRow = new Grid();
            psRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            psRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Focus adjuster
            StackPanel fAdj = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            fAdj.Children.Add(BindRes(new TextBlock { Text = "Odak:", FontSize = 10.5, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Button bfMinus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Odak süresini azalt"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bfMinus.Padding = new Thickness(5, 1, 5, 1);
            bfMinus.Content = BindRes(new TextBlock { Text = "−", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtPomoFocusSettingVal = BindRes(new TextBlock { Text = pomoFocusMinutes + " dk", FontSize = 10.5, FontWeight = FontWeights.Bold, Margin = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Button bfPlus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Odak süresini artır"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bfPlus.Padding = new Thickness(5, 1, 5, 1);
            bfPlus.Content = BindRes(new TextBlock { Text = "+", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            bfMinus.Click += (s, e) => AdjustPomodoroSettings(-5, 0);
            bfPlus.Click += (s, e) => AdjustPomodoroSettings(5, 0);
            fAdj.Children.Add(bfMinus); fAdj.Children.Add(txtPomoFocusSettingVal); fAdj.Children.Add(bfPlus);
            Grid.SetColumn(fAdj, 0);
            psRow.Children.Add(fAdj);

            // Break adjuster
            StackPanel bAdj = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            bAdj.Children.Add(BindRes(new TextBlock { Text = "Mola:", FontSize = 10.5, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Button bbMinus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Mola süresini azalt"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bbMinus.Padding = new Thickness(5, 1, 5, 1);
            bbMinus.Content = BindRes(new TextBlock { Text = "−", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtPomoBreakSettingVal = BindRes(new TextBlock { Text = pomoBreakMinutes + " dk", FontSize = 10.5, FontWeight = FontWeights.Bold, Margin = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Button bbPlus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Mola süresini artır"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bbPlus.Padding = new Thickness(5, 1, 5, 1);
            bbPlus.Content = BindRes(new TextBlock { Text = "+", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            bbMinus.Click += (s, e) => AdjustPomodoroSettings(0, -1);
            bbPlus.Click += (s, e) => AdjustPomodoroSettings(0, 1);
            bAdj.Children.Add(bbMinus); bAdj.Children.Add(txtPomoBreakSettingVal); bAdj.Children.Add(bbPlus);
            Grid.SetColumn(bAdj, 1);
            psRow.Children.Add(bAdj);
            psStack.Children.Add(psRow);

            // Quick Presets Row
            StackPanel presetsRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 0) };
            int[,] pPresets = { { 25, 5 }, { 45, 10 }, { 50, 10 }, { 60, 15 } };
            for (int pi = 0; pi < 4; pi++)
            {
                int pf = pPresets[pi, 0];
                int pb = pPresets[pi, 1];
                Button bp = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", pf + " dk odak / " + pb + " dk mola"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
                bp.Padding = new Thickness(6, 2, 6, 2);
                bp.Margin = new Thickness(0, 0, 4, 0);
                bp.Content = BindRes(new TextBlock { Text = pf + "/" + pb, FontSize = 9.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
                bp.Click += (s, e) =>
                {
                    pomoFocusMinutes = pf;
                    pomoBreakMinutes = pb;
                    if (!pomoIsRunning) pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                    txtPomoFocusSettingVal.Text = pomoFocusMinutes + " dk";
                    txtPomoBreakSettingVal.Text = pomoBreakMinutes + " dk";
                    SaveSettings();
                    UpdateTimerWidgetUi();
                };
                presetsRow.Children.Add(bp);
            }
            psStack.Children.Add(presetsRow);
            timerPomoSettingsPopup.Child = psStack;

            // 3 Daily Summary Stat Cards (exact Turkish metrics requested)
            timerStatCards.Clear();
            Border statStudyCard = CreateTimerStatCard(timerStudyColorHex, "📚 Bugün Çalışılan", out txtTodayStudyVal, out timerStudyStatBar);
            timerStudyStatBar.Background = BuildSplitBrush(timerStudyColorHex, timerWorkColorHex, true);
            Border statGameCard = CreateTimerStatCard(timerGameColorHex, "🎮 Bugün Oyun Oynanan", out txtTodayGameVal, out timerGameStatBar);
            Border statPcCard = CreateTimerStatCard(accentColorHex, "🖥 Bilgisayar Açık Kalma", out txtTodayPcVal, out timerPcStatBar, true);
            timerStatCards.Add(statStudyCard);
            timerStatCards.Add(statGameCard);
            timerStatCards.Add(statPcCard);
            Grid.SetRow(statStudyCard, 0);
            Grid.SetRow(statGameCard, 1);
            Grid.SetRow(statPcCard, 2);
            rightStatsGrid.Children.Add(statStudyCard);
            rightStatsGrid.Children.Add(statGameCard);
            rightStatsGrid.Children.Add(statPcCard);

            Grid.SetColumn(rightStatsGrid, 2);
            middleGrid.Children.Add(rightStatsGrid);
            Grid.SetColumn(timerPomoSettingsPopup, 2);
            middleGrid.Children.Add(timerPomoSettingsPopup);

            Grid.SetRow(middleGrid, 1);
            rootGrid.Children.Add(middleGrid);

            // ==========================================
            // 3. BOTTOM: RESPONSIVE PIXEL-EXACT HEATMAP
            // ==========================================
            Border heatmapBorder = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = SoftThemeBrush(24, 24, 29, 0.12, 130),
                BorderBrush = SoftThemeBrush(54, 54, 62, 0.28, 185),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 6, 8, 6)
            };
            timerHeatmapBorder = heatmapBorder;

            timerHeatmapHost = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                ClipToBounds = true,
                Tag = "Interactive"
            };
            timerHeatmapCanvas = new Canvas
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            timerHeatmapHost.Children.Add(timerHeatmapCanvas);
            timerHeatmapHost.SizeChanged += (s, e) =>
            {
                int w = (int)Math.Round(timerHeatmapHost.ActualWidth);
                int h = (int)Math.Round(timerHeatmapHost.ActualHeight);
                if (Math.Abs(w - lastHeatmapLayoutWidth) >= 2 || Math.Abs(h - lastHeatmapLayoutHeight) >= 2)
                {
                    BuildTimerHeatmapGrid();
                }
            };

            heatmapBorder.Child = timerHeatmapHost;
            Grid.SetRow(heatmapBorder, 2);
            rootGrid.Children.Add(heatmapBorder);

            timerResizeGrip = new Border
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -8, -4),
                Visibility = isDraggable ? Visibility.Visible : Visibility.Collapsed,
                Child = BindRes(new TextBlock { Text = "◢", FontSize = 9 }, TextBlock.ForegroundProperty, "AppAccentFg")
            };
            Grid.SetRow(timerResizeGrip, 2);
            rootGrid.Children.Add(timerResizeGrip);

            timerOuterBorder.Child = rootGrid;
            timerWindow.Content = timerOuterBorder;
            UpdateDraggableButtonUi();
        }

        private Border CreateTimerStatCard(string pillHex, string label, out TextBlock valueTextBlock, out Border accentBar, bool isLast = false)
        {
            Border card = new Border
            {
                CornerRadius = new CornerRadius(9),
                Background = SoftThemeBrush(28, 28, 34, 0.14, 155),
                BorderBrush = SoftThemeBrush(58, 58, 68, 0.28, 185),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, isLast ? 0 : 6)
            };

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            accentBar = new Border
            {
                Width = 3.5,
                Height = 16,
                CornerRadius = new CornerRadius(2),
                Background = HexBrush(pillHex),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(accentBar, 0);
            g.Children.Add(accentBar);

            TextBlock lbl = BindRes(new TextBlock
            {
                Text = label,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            }, TextBlock.ForegroundProperty, "AppTextSecondary");
            Grid.SetColumn(lbl, 1);
            g.Children.Add(lbl);

            valueTextBlock = BindRes(new TextBlock
            {
                Text = "0 dk",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(valueTextBlock, 2);
            g.Children.Add(valueTextBlock);

            card.Child = g;
            return card;
        }

        private void OnHeatmapCellToolTipOpening(object sender, ToolTipEventArgs e)
        {
            Border cell = sender as Border;
            if (cell != null && cell.Tag is DateTime)
            {
                cell.ToolTip = FormatActivityTooltip((DateTime)cell.Tag);
            }
        }

        private void OnHeatmapCellClicked(object sender, MouseButtonEventArgs e)
        {
            Border cell = sender as Border;
            if (cell != null && cell.Tag is DateTime)
            {
                OpenTimerDetailedViewWindow((DateTime)cell.Tag);
                e.Handled = true;
            }
        }

        private void BuildTimerHeatmapGrid()
        {
            if (timerHeatmapCanvas == null) return;
            try
            {
                double availW = (timerHeatmapHost != null && timerHeatmapHost.ActualWidth > 40)
                    ? timerHeatmapHost.ActualWidth
                    : Math.Max(260.0, savedTimerWidth - 48.0);
                double availH = (timerHeatmapHost != null && timerHeatmapHost.ActualHeight > 25)
                    ? timerHeatmapHost.ActualHeight
                    : Math.Max(68.0, (savedTimerHeight - 54.0) * (0.92 / 2.42) - 14.0);

                lastHeatmapLayoutWidth = (int)Math.Round(availW);
                lastHeatmapLayoutHeight = (int)Math.Round(availH);
                todayHeatmapCell = null;

                string[] trShortMonths = { "", "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
                DateTime today = DateTime.Today;
                int todayDowOffset = ((int)today.DayOfWeek + 6) % 7; // Monday = 0 .. Sunday = 6
                DateTime currentWeekMonday = today.AddDays(-todayDowOffset);

                const double headerH = 15.0;
                double gridH = Math.Max(35.0, availH - headerH);
                double rowPitch = gridH / 7.0;
                int weeksCount = Math.Max(14, Math.Min(78, (int)Math.Round(availW / rowPitch)));
                double colPitch = availW / weeksCount;
                double cellStep = Math.Min(colPitch, rowPitch);
                double gap = Math.Max(1.5, Math.Round(cellStep * 0.18));
                double squareSize = Math.Max(4.0, Math.Floor(cellStep - gap));
                double cornerRad = Math.Max(1.4, Math.Round(squareSize * 0.22, 1));
                CornerRadius cellCorner = new CornerRadius(cornerRad);
                Brush todayBorderBrush = GetAppBrush("AppTextPrimary", Brushes.White);
                Brush monthLabelBrush = GetAppBrush("AppTextMuted", Brushes.LightGray);

                DateTime gridStartMonday = currentWeekMonday.AddDays(-(weeksCount - 1) * 7);
                double[] rowY = new double[7];
                for (int r = 0; r < 7; r++)
                {
                    rowY[r] = headerH + Math.Round(r * (gridH - squareSize) / 6.0);
                }

                int lastLabeledMonth = -1;
                double lastLabelX = -100.0;
                int usedMonthCount = 0;
                int usedCellCount = 0;

                for (int w = 0; w < weeksCount; w++)
                {
                    DateTime colMonday = gridStartMonday.AddDays(w * 7);
                    double x = (weeksCount > 1) ? Math.Round(w * (availW - squareSize) / (weeksCount - 1)) : 0;

                    int mToLabel = -1;
                    for (int d = 0; d < 7; d++)
                    {
                        DateTime dt = colMonday.AddDays(d);
                        if (dt > today) break;
                        if (dt.Day <= 7 && dt.Month != lastLabeledMonth)
                        {
                            mToLabel = dt.Month;
                            break;
                        }
                    }
                    if (w == 0 && mToLabel < 0) mToLabel = colMonday.Month;

                    if (mToLabel > 0 && (x - lastLabelX) >= 28.0 && x <= availW - 22.0)
                    {
                        lastLabeledMonth = mToLabel;
                        lastLabelX = x;

                        TextBlock mLbl;
                        if (usedMonthCount < heatmapMonthPool.Count)
                        {
                            mLbl = heatmapMonthPool[usedMonthCount];
                        }
                        else
                        {
                            mLbl = new TextBlock
                            {
                                FontSize = 9.0,
                                FontWeight = FontWeights.SemiBold
                            };
                            heatmapMonthPool.Add(mLbl);
                            timerHeatmapCanvas.Children.Add(mLbl);
                        }
                        usedMonthCount++;

                        mLbl.Text = trShortMonths[mToLabel];
                        mLbl.Foreground = monthLabelBrush;
                        mLbl.Visibility = Visibility.Visible;
                        Canvas.SetLeft(mLbl, x);
                        Canvas.SetTop(mLbl, 0);
                    }

                    for (int r = 0; r < 7; r++)
                    {
                        DateTime cellDate = colMonday.AddDays(r).Date;
                        if (cellDate > today) continue;

                        bool isToday = (cellDate == today);

                        Border cell;
                        if (usedCellCount < heatmapCellPool.Count)
                        {
                            cell = heatmapCellPool[usedCellCount];
                        }
                        else
                        {
                            cell = new Border
                            {
                                Cursor = Cursors.Hand,
                                ToolTip = ""
                            };
                            cell.ToolTipOpening += OnHeatmapCellToolTipOpening;
                            cell.MouseLeftButtonDown += OnHeatmapCellClicked;
                            heatmapCellPool.Add(cell);
                            timerHeatmapCanvas.Children.Add(cell);
                        }
                        usedCellCount++;

                        cell.Width = squareSize;
                        cell.Height = squareSize;
                        cell.CornerRadius = cellCorner;
                        cell.Background = GetHeatmapCellBrush(cellDate);
                        cell.BorderBrush = isToday ? todayBorderBrush : Brushes.Transparent;
                        cell.BorderThickness = new Thickness(isToday ? 1.0 : 0);
                        cell.Tag = cellDate;
                        cell.Visibility = Visibility.Visible;

                        Canvas.SetLeft(cell, x);
                        Canvas.SetTop(cell, rowY[r]);
                        if (isToday) todayHeatmapCell = cell;
                    }
                }

                for (int i = usedMonthCount; i < heatmapMonthPool.Count; i++)
                    heatmapMonthPool[i].Visibility = Visibility.Collapsed;
                for (int i = usedCellCount; i < heatmapCellPool.Count; i++)
                    heatmapCellPool[i].Visibility = Visibility.Collapsed;
            }
            catch { }
        }

        private Brush BuildSplitBrush(string hex1, string hex2, bool vertical)
        {
            Color c1 = ParseColor(hex1);
            Color c2 = ParseColor(hex2);
            LinearGradientBrush lg = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = vertical ? new Point(0, 1) : new Point(1, 1)
            };
            lg.GradientStops.Add(new GradientStop(c1, 0.0));
            lg.GradientStops.Add(new GradientStop(c1, 0.5));
            lg.GradientStops.Add(new GradientStop(c2, 0.5));
            lg.GradientStops.Add(new GradientStop(c2, 1.0));
            lg.Freeze();
            return lg;
        }

        private Brush BuildStackedHourBrush(int studySec, int workSec, int gameSec, int pcSec)
        {
            Color surf = GetSurfaceTintColor();
            Color emptyDark = BlendColors(Color.FromRgb(28, 28, 34), surf, 0.13, 255);
            Color accent = ParseColor(accentColorHex);
            cachedHeatmapAccentHex = accentColorHex + "|" + (surfaceTintHex ?? "") + "|" + (textColorHex ?? "");

            double uptimeRatio = Math.Max(0.0, Math.Min(1.0, (Math.Max(0, pcSec) / 3600.0) / 8.0));
            Color defaultCol = BlendColors(emptyDark, accent, uptimeRatio, 255);

            double studyHours = Math.Max(0, studySec) / 3600.0;
            double workHours = Math.Max(0, workSec) / 3600.0;
            double gameHours = Math.Max(0, gameSec) / 3600.0;
            double totalHours = studyHours + workHours + gameHours;

            if (totalHours <= 0.0)
            {
                SolidColorBrush sb = new SolidColorBrush(defaultCol);
                sb.Freeze();
                return sb;
            }

            double denom = totalHours >= 10.0 ? totalHours : 10.0;
            double studyFrac = studyHours / denom;
            double workFrac = workHours / denom;
            double gameFrac = gameHours / denom;

            Color studyCol = ParseColor(timerStudyColorHex);
            Color workCol = ParseColor(timerWorkColorHex);
            Color gameCol = ParseColor(timerGameColorHex);

            LinearGradientBrush lg = new LinearGradientBrush { StartPoint = new Point(0, 1), EndPoint = new Point(0, 0) };
            double cur = 0.0;
            if (studyFrac > 0.0005)
            {
                double next = Math.Min(1.0, cur + studyFrac);
                lg.GradientStops.Add(new GradientStop(studyCol, cur));
                lg.GradientStops.Add(new GradientStop(studyCol, next));
                cur = next;
            }
            if (workFrac > 0.0005 && cur < 0.9999)
            {
                double next = Math.Min(1.0, cur + workFrac);
                lg.GradientStops.Add(new GradientStop(workCol, cur));
                lg.GradientStops.Add(new GradientStop(workCol, next));
                cur = next;
            }
            if (gameFrac > 0.0005 && cur < 0.9999)
            {
                double next = Math.Min(1.0, cur + gameFrac);
                lg.GradientStops.Add(new GradientStop(gameCol, cur));
                lg.GradientStops.Add(new GradientStop(gameCol, next));
                cur = next;
            }
            if (cur < 0.9999)
            {
                lg.GradientStops.Add(new GradientStop(defaultCol, cur));
                lg.GradientStops.Add(new GradientStop(defaultCol, 1.0));
            }
            lg.Freeze();
            return lg;
        }

        private Brush GetHeatmapCellBrush(DateTime date)
        {
            DailyActivityRecord rec;
            if (!activityByDate.TryGetValue(date.Date, out rec))
                return BuildStackedHourBrush(0, 0, 0, 0);
            return BuildStackedHourBrush(rec.StudySeconds, rec.WorkSeconds, rec.GameSeconds, rec.PcSeconds);
        }

        private string FormatDurationTurkish(int totalSeconds)
        {
            if (totalSeconds <= 0) return "0 dk";
            if (totalSeconds < 60) return totalSeconds + " sn";
            int totalMin = totalSeconds / 60;
            int hours = totalMin / 60;
            int mins = totalMin % 60;
            if (hours == 0) return totalMin + " dk";
            return string.Format("{0}s {1:00}dk", hours, mins);
        }

        private string FormatActivityTooltip(DateTime date)
        {
            string[] trMonths = { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
            string[] trDays = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
            DailyActivityRecord rec;
            activityByDate.TryGetValue(date.Date, out rec);
            int st = rec != null ? rec.StudySeconds : 0;
            int wk = rec != null ? rec.WorkSeconds : 0;
            int gm = rec != null ? rec.GameSeconds : 0;
            int pc = rec != null ? rec.PcSeconds : 0;

            StringBuilder sb = new StringBuilder();
            string workDetail = "";
            if (st > 0 && wk > 0)
                workDetail = string.Format(" (Ders: {0}, İş: {1})", FormatDurationTurkish(st), FormatDurationTurkish(wk));
            else if (wk > 0)
                workDetail = " (İş)";

            sb.AppendFormat("{0} {1} {2} {3}\n📚 Çalışma: {4}{5}\n🎮 Oyun Oynanan: {6}",
                date.Day, trMonths[date.Month], date.Year, trDays[(int)date.DayOfWeek],
                FormatDurationTurkish(st + wk), workDetail,
                FormatDurationTurkish(gm));
            if (rec != null && rec.GameBreakdown != null && rec.GameBreakdown.Count > 0)
            {
                List<KeyValuePair<string, int>> topGames = new List<KeyValuePair<string, int>>(rec.GameBreakdown);
                topGames.Sort((a, b) => b.Value.CompareTo(a.Value));
                int take = Math.Min(3, topGames.Count);
                for (int gi = 0; gi < take; gi++)
                {
                    if (topGames[gi].Value <= 0) continue;
                    sb.AppendFormat("\n   • {0}: {1}", topGames[gi].Key, FormatDurationTurkish(topGames[gi].Value));
                }
            }
            sb.AppendFormat("\n🖥 Bilgisayar Açık: {0}", FormatDurationTurkish(pc));
            if (rec != null && !string.IsNullOrWhiteSpace(rec.JournalNote))
            {
                string oneLine = rec.JournalNote.Trim().Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
                if (oneLine.Length > 70) oneLine = oneLine.Substring(0, 67) + "...";
                sb.AppendFormat("\n📝 Günlük: {0}", oneLine);
            }
            List<TodoItem> dayCompletedTodos;
            if (completedTodosByDate.TryGetValue(date.Date, out dayCompletedTodos) && dayCompletedTodos.Count > 0)
            {
                StringBuilder todoTipSb = new StringBuilder();
                int takeTodos = Math.Min(2, dayCompletedTodos.Count);
                for (int ti = 0; ti < takeTodos; ti++)
                {
                    if (ti > 0) todoTipSb.Append(", ");
                    string tTitle = (dayCompletedTodos[ti].Text ?? "").Trim().Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
                    if (tTitle.Length > 32) tTitle = tTitle.Substring(0, 29) + "...";
                    todoTipSb.Append(tTitle);
                }
                if (dayCompletedTodos.Count > 2)
                {
                    todoTipSb.AppendFormat(" +{0}", dayCompletedTodos.Count - 2);
                }
                sb.AppendFormat("\n✅ Tamamlanan ({0}): {1}", dayCompletedTodos.Count, todoTipSb.ToString());
            }
            sb.Append("\n(Detay için tıklayın)");
            return sb.ToString();
        }

        private void SwitchTimerMode(int newMode)
        {
            if (newMode < 0 || newMode > 3) newMode = 0;

            int targetMode = newMode;
            if (newMode == 2)
            {
                targetMode = (timerCurrentMode == 2) ? 3 : 2;
            }
            else if (timerCurrentMode == targetMode)
            {
                return;
            }

            if (targetMode != 1 && activeGamePid == 0)
            {
                activeGameName = "";
            }

            defaultTimerIsRunning = false;
            gameTimerIsRunning = false;
            pomoIsRunning = false;
            timerCurrentMode = targetMode;

            if (timerCurrentMode == 1)
            {
                ShowToast("🎮 Eğlence Modu (Başlatmak için ▶ tuşuna basın)");
            }
            else if (timerCurrentMode == 2)
            {
                if (pomoRemainingSeconds <= 0)
                    pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                ShowToast("📚 Ders Modu (İş Modu için tekrar tıklayın)");
            }
            else if (timerCurrentMode == 3)
            {
                if (pomoRemainingSeconds <= 0)
                    pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                ShowToast("💼 İş Modu (Başlatmak için ▶ tuşuna basın)");
            }
            else
            {
                ShowToast("🖥 Default Mod (Zamanlayıcı hazır)");
            }

            SaveTimerActivityData();
            UpdateTimerWidgetUi();
        }

        private bool IsProcessStillAlive(uint pid)
        {
            if (pid == 0) return false;
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero)
                {
                    if (Marshal.GetLastWin32Error() == 5)
                    {
                        IntPtr fg = GetForegroundWindow();
                        if (fg != IntPtr.Zero)
                        {
                            uint fgPid;
                            GetWindowThreadProcessId(fg, out fgPid);
                            if (fgPid == pid) return true;
                        }
                    }
                    return false;
                }
                uint exitCode;
                return GetExitCodeProcess(hProc, out exitCode) && exitCode == STILL_ACTIVE;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (hProc != IntPtr.Zero) CloseHandle(hProc);
            }
        }

        private string TryGetProcessImagePath(uint pid)
        {
            if (pid == 0) return null;
            IntPtr hProc = IntPtr.Zero;
            try
            {
                hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (hProc == IntPtr.Zero) return null;
                procPathSb.Length = 0;
                int size = procPathSb.Capacity;
                if (QueryFullProcessImageName(hProc, 0, procPathSb, ref size) && size > 0)
                    return procPathSb.ToString();
                return null;
            }
            catch
            {
                return null;
            }
            finally
            {
                if (hProc != IntPtr.Zero) CloseHandle(hProc);
            }
        }

        private static bool ExtractSubfolderAfterMarker(string fullPath, string lowerPath, string marker, out string folderName)
        {
            folderName = "";
            int idx = lowerPath.IndexOf(marker, StringComparison.Ordinal);
            if (idx < 0) return false;
            int start = idx + marker.Length;
            if (start >= fullPath.Length) return false;
            int slash = fullPath.IndexOf('\\', start);
            if (slash <= start) return false;
            folderName = fullPath.Substring(start, slash - start).Trim();
            return folderName.Length > 0;
        }

        private bool IsGameExecutable(string fullPath, IntPtr hwnd, out string friendlyName, out bool isJavaProcess)
        {
            friendlyName = "";
            isJavaProcess = false;
            if (string.IsNullOrEmpty(fullPath)) return false;

            string exeStem = System.IO.Path.GetFileNameWithoutExtension(fullPath);
            if (string.IsNullOrEmpty(exeStem)) return false;
            string lowerStem = exeStem.ToLowerInvariant();
            string lowerPath = fullPath.ToLowerInvariant();

            if (ExcludedNonGameExes.Contains(lowerStem)) return false;

            if ((lowerStem.Contains("launcher") && !lowerStem.Contains("minecraft")) ||
                lowerStem.EndsWith("helper") ||
                lowerStem.Contains("crashreporter") ||
                lowerStem.Contains("prereq") ||
                lowerStem.Contains("setup") ||
                lowerStem.Contains("unins") ||
                lowerStem.Contains("redist") ||
                lowerStem.Contains("updater") ||
                lowerStem.Contains("installer"))
            {
                return false;
            }

            // Special case: Minecraft / Java edition runs inside javaw.exe / java.exe
            if (lowerStem == "javaw" || lowerStem == "java")
            {
                isJavaProcess = true;
                windowTitleSb.Length = 0;
                int tLen = GetWindowText(hwnd, windowTitleSb, windowTitleSb.Capacity);
                if (tLen > 0)
                {
                    string wt = windowTitleSb.ToString().ToLowerInvariant();
                    if (wt.Contains("minecraft") || wt.Contains("lunar client") ||
                        wt.Contains("feather") || wt.Contains("badlion") ||
                        wt.Contains("modrinth") || wt.Contains("curseforge"))
                    {
                        friendlyName = "Minecraft";
                        return true;
                    }
                }
                return false;
            }

            string knownTitle;
            bool hasKnownTitle = KnownGameFriendlyNames.TryGetValue(lowerStem, out knownTitle);

            // Check well-known game library directories
            string folder;
            if (ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\steamapps\\common\\", out folder))
            {
                string lf = folder.ToLowerInvariant();
                if (lf.Contains("steamworks") || lf == "wallpaper_engine" || lf.Contains("steamvr") ||
                    lf.StartsWith("proton") || lf == "soundpad" || lf.Contains("controller"))
                    return false;
                friendlyName = hasKnownTitle ? knownTitle : folder;
                return true;
            }
            if (ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\epic games\\", out folder))
            {
                string lf = folder.ToLowerInvariant();
                if (lf == "launcher" || lf == "epic online services" || lf == "directxredist")
                    return false;
                friendlyName = hasKnownTitle ? knownTitle : folder;
                return true;
            }
            if (ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\riot games\\", out folder))
            {
                string lf = folder.ToLowerInvariant();
                if (lf == "riot client" || lf == "riot vanguard")
                    return false;
                friendlyName = hasKnownTitle ? knownTitle : folder;
                return true;
            }
            if (ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\xboxgames\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\gog galaxy\\games\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\gog games\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\ubisoft game launcher\\games\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\ea games\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\origin games\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\battle.net\\games\\", out folder))
            {
                if (folder.Equals("GamingServices", StringComparison.OrdinalIgnoreCase))
                    return false;
                friendlyName = hasKnownTitle ? knownTitle : folder;
                return true;
            }
            if (ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\games\\", out folder) ||
                ExtractSubfolderAfterMarker(fullPath, lowerPath, "\\oyunlar\\", out folder))
            {
                string lf = folder.ToLowerInvariant();
                if (lf == "launcher" || lf == "riot client")
                    return false;
                friendlyName = hasKnownTitle ? knownTitle : folder;
                return true;
            }

            if (hasKnownTitle)
            {
                friendlyName = knownTitle;
                return true;
            }

            return false;
        }

        private void CheckAutoGameDetection()
        {
            if (activeGamePid != 0)
            {
                if (!IsProcessStillAlive(activeGamePid))
                {
                    string closedGame = string.IsNullOrEmpty(activeGameName) ? "Oyun" : activeGameName;
                    activeGamePid = 0;
                    activeGameName = "";
                    lastCheckedNonGamePid = 0;
                    lastCheckedWasJava = false;

                    // When the detected game closes, ALWAYS return to Default Mode
                    timerCurrentMode = 0;
                    defaultTimerIsRunning = false;
                    gameTimerIsRunning = false;
                    pomoIsRunning = false;
                    SaveTimerActivityData();
                    UpdateTimerWidgetUi();

                    try
                    {
                        if (trayIcon != null)
                        {
                            trayIcon.ShowBalloonTip(4000, "🖥 Oyun Kapatıldı",
                                closedGame + " kapatıldı. Otomatik olarak Default Moda geçildi.",
                                System.Windows.Forms.ToolTipIcon.Info);
                        }
                    }
                    catch { }
                    ShowToast("🖥 Oyun kapatıldı (" + closedGame + ") • Default Moda geçildi");
                }
                return;
            }

            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == cachedMainHwnd || fg == cachedCalHwnd || fg == cachedTimerHwnd || fg == cachedTaskbarOverlayHwnd)
                return;

            uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == 0 || (pid == lastCheckedNonGamePid && !lastCheckedWasJava))
                return;

            string fullPath = TryGetProcessImagePath(pid);
            if (string.IsNullOrEmpty(fullPath))
                return;

            string detectedName;
            bool isJava;
            if (!IsGameExecutable(fullPath, fg, out detectedName, out isJava))
            {
                lastCheckedNonGamePid = pid;
                lastCheckedWasJava = isJava;
                return;
            }

            activeGamePid = pid;
            activeGameName = detectedName;
            lastCheckedNonGamePid = 0;
            lastCheckedWasJava = false;

            int prevMode = timerCurrentMode;
            timerCurrentMode = 1;
            defaultTimerIsRunning = false;
            pomoIsRunning = false;
            gameTimerIsRunning = true;
            if (prevMode != 1)
            {
                timerGameSessionSeconds = 0;
            }

            SaveTimerActivityData();
            UpdateTimerWidgetUi();

            if (prevMode == 2 || prevMode == 3)
            {
                string prevLabel = prevMode == 3 ? "İş" : "Ders";
                try { System.Media.SystemSounds.Hand.Play(); } catch { }
                try
                {
                    if (trayIcon != null)
                    {
                        trayIcon.ShowBalloonTip(6000, "⚠️ " + prevLabel + " Modunda Oyun Algılandı!",
                            detectedName + " açıldığı için Pomodoro duraklatıldı ve otomatik olarak Eğlence Moduna geçildi!",
                            System.Windows.Forms.ToolTipIcon.Warning);
                    }
                }
                catch { }
                ShowToast("⚠️ " + prevLabel + " modundayken oyun açıldı (" + detectedName + ")! Eğlence moduna geçildi.");
            }
            else if (prevMode == 0)
            {
                try
                {
                    if (trayIcon != null)
                    {
                        trayIcon.ShowBalloonTip(4000, "🎮 Oyun Algılandı",
                            detectedName + " algılandı. Otomatik olarak Eğlence Moduna geçildi.",
                            System.Windows.Forms.ToolTipIcon.Info);
                    }
                }
                catch { }
                ShowToast("🎮 Oyun algılandı (" + detectedName + ") • Eğlence Modu aktif");
            }
        }

        private void AdjustPomodoroSettings(int deltaFocus, int deltaBreak)
        {
            pomoFocusMinutes = Math.Max(1, Math.Min(180, pomoFocusMinutes + deltaFocus));
            pomoBreakMinutes = Math.Max(1, Math.Min(60, pomoBreakMinutes + deltaBreak));
            if (!pomoIsRunning)
            {
                pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
            }
            if (txtPomoFocusSettingVal != null) txtPomoFocusSettingVal.Text = pomoFocusMinutes + " dk";
            if (txtPomoBreakSettingVal != null) txtPomoBreakSettingVal.Text = pomoBreakMinutes + " dk";
            SaveSettings();
            UpdateTimerWidgetUi();
        }

        private void OnTimerWidgetSecondTick()
        {
            DateTime today = DateTime.Today;
            if (today != activeTrackingDate)
            {
                activeTrackingDate = today;
                SaveTimerActivityData();
                BuildTimerHeatmapGrid();
            }

            autoGameCheckTick++;
            if (autoGameCheckTick >= 2)
            {
                autoGameCheckTick = 0;
                CheckAutoGameDetection();
            }

            DailyActivityRecord todayRec = GetOrCreateActivityRecord(today);
            todayRec.PcSeconds++;

            if (timerCurrentMode == 0 && defaultTimerIsRunning)
            {
                defaultTimerSeconds++;
            }
            else if (timerCurrentMode == 1 && gameTimerIsRunning)
            {
                todayRec.GameSeconds++;
                timerGameSessionSeconds++;
                string gKey = SanitizeGameKey(activeGameName);
                int prevGSec;
                todayRec.GameBreakdown.TryGetValue(gKey, out prevGSec);
                todayRec.GameBreakdown[gKey] = prevGSec + 1;
            }
            else if ((timerCurrentMode == 2 || timerCurrentMode == 3) && pomoIsRunning)
            {
                if (!pomoIsBreakPhase)
                {
                    if (timerCurrentMode == 3) todayRec.WorkSeconds++;
                    else todayRec.StudySeconds++;
                }
                pomoRemainingSeconds--;

                if (pomoRemainingSeconds <= 0)
                {
                    bool finishedFocus = !pomoIsBreakPhase;
                    pomoIsBreakPhase = !pomoIsBreakPhase;
                    pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;

                    string title = finishedFocus ? "Odaklanma Oturumu Tamamlandı!" : "Mola Süresi Bitti!";
                    string msg = finishedFocus
                        ? string.Format("{0} dk odaklanma bitti! {1} dk mola başlıyor.", pomoFocusMinutes, pomoBreakMinutes)
                        : string.Format("{0} dk mola bitti! Yeni {1} dk odaklanma oturumu başlıyor.", pomoBreakMinutes, pomoFocusMinutes);

                    try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
                    try { if (trayIcon != null) trayIcon.ShowBalloonTip(5000, title, msg, System.Windows.Forms.ToolTipIcon.Info); } catch { }
                    ShowToast("⏱ " + msg);
                }
            }

            timerSaveTickCounter++;
            if (timerSaveTickCounter >= 30)
            {
                timerSaveTickCounter = 0;
                SaveTimerActivityData();
            }

            if (syncActivityToSite)
            {
                timerCloudSyncTickCounter++;
                if (timerCloudSyncTickCounter >= 900)
                {
                    timerCloudSyncTickCounter = 0;
                    Task.Run(() => SyncTimerActivityToSiteAsync(false, false));
                }
            }

            bool anyTimerRunning = (timerCurrentMode == 0 && defaultTimerIsRunning) ||
                (timerCurrentMode == 1 && gameTimerIsRunning) ||
                ((timerCurrentMode == 2 || timerCurrentMode == 3) && pomoIsRunning);

            if (anyTimerRunning)
            {
                int totalActive = todayRec.StudySeconds + todayRec.WorkSeconds + todayRec.GameSeconds;
                if (todayHeatmapCell != null && (totalActive <= 2 || (totalActive % 30) == 0))
                {
                    todayHeatmapCell.Background = GetHeatmapCellBrush(today);
                }

                if (showTimerWidget)
                {
                    UpdateTimerWidgetUi();
                }
                if (timerDetailedWindow != null && refreshTimerDetailedViewAction != null && (todayRec.PcSeconds % 5) == 0)
                {
                    refreshTimerDetailedViewAction();
                }
            }
            else
            {
                if (todayHeatmapCell != null && (todayRec.PcSeconds <= 5 || (todayRec.PcSeconds % 60) == 0))
                {
                    todayHeatmapCell.Background = GetHeatmapCellBrush(today);
                }
                if (showTimerWidget && txtTodayPcVal != null && (todayRec.PcSeconds < 60 || (todayRec.PcSeconds % 60) == 0))
                {
                    txtTodayPcVal.Text = FormatDurationTurkish(todayRec.PcSeconds);
                }
                if (timerDetailedWindow != null && refreshTimerDetailedViewAction != null && (todayRec.PcSeconds % 10) == 0)
                {
                    refreshTimerDetailedViewAction();
                }
            }
        }

        private string FormatClockMMSS(int totalSeconds)
        {
            int sec = Math.Max(0, totalSeconds);
            if (sec >= 3600)
                return string.Format("{0}:{1:00}:{2:00}", sec / 3600, (sec % 3600) / 60, sec % 60);
            return string.Format("{0:00}:{1:00}", sec / 60, sec % 60);
        }

        private void UpdateTimerWidgetUi()
        {
            if (timerWindow == null) return;
            try
            {
                // 1. Update 3 Mode Pill Buttons
                string thirdHighlight = timerCurrentMode == 3 ? timerWorkColorHex : timerStudyColorHex;
                string[] modeHighlightHex = { accentColorHex, timerGameColorHex, thirdHighlight };
                Brush idleModeBg = SoftThemeBrush(26, 26, 32, 0.14, 215);
                Brush idleModeBd = SoftThemeBrush(56, 56, 66, 0.28, 185);
                Brush activeTextBr = GetAppBrush("AppTextPrimary", Brushes.White);
                Brush mutedTextBr = GetAppBrush("AppTextMuted", Brushes.LightGray);
                for (int i = 0; i < 3; i++)
                {
                    Button mb = btnTimerModes[i];
                    if (mb == null) continue;
                    bool isActive = (i == 2) ? (timerCurrentMode == 2 || timerCurrentMode == 3) : (timerCurrentMode == i);
                    if (isActive)
                    {
                        SolidColorBrush activeModeBg = new SolidColorBrush(BlendColors(Color.FromRgb(30, 30, 38), ParseColor(modeHighlightHex[i]), 0.26, 235));
                        activeModeBg.Freeze();
                        mb.Background = activeModeBg;
                        mb.BorderBrush = HexBrush(modeHighlightHex[i]);
                    }
                    else
                    {
                        mb.Background = idleModeBg;
                        mb.BorderBrush = idleModeBd;
                    }
                    TextBlock tb = mb.Content as TextBlock;
                    if (tb != null)
                    {
                        if (i == 2) tb.Text = timerCurrentMode == 3 ? "💼 İş Modu" : "📚 Ders Modu";
                        tb.Foreground = isActive ? activeTextBr : mutedTextBr;
                    }
                }

                // 2. Update Dial Center Text & 24 Radial Ticks
                string activeTickHex = timerStudyColorHex;
                string dialCenterStr = "00:00";
                int litTicks = 0;
                bool activeRunning = false;

                if (timerCurrentMode == 0)
                {
                    activeRunning = defaultTimerIsRunning;
                    txtTimerDialPhase.Text = "Zamanlayıcı";
                    dialCenterStr = FormatClockMMSS(defaultTimerSeconds);
                    txtTimerDialSub.Text = defaultTimerIsRunning ? "⏱ Sayılıyor" : (defaultTimerSeconds > 0 ? "⏸ Duraklatıldı" : "⏱ Hazır");
                    activeTickHex = accentColorHex;
                    if (defaultTimerSeconds == 0 && !defaultTimerIsRunning)
                        litTicks = 0;
                    else
                    {
                        int secInMin = defaultTimerSeconds % 60;
                        litTicks = (secInMin == 0 && defaultTimerSeconds > 0) ? 24 : Math.Max(1, (secInMin * 24) / 60);
                    }
                }
                else if (timerCurrentMode == 1)
                {
                    activeRunning = gameTimerIsRunning;
                    txtTimerDialPhase.Text = "Eğlence / Oyun Modu";
                    dialCenterStr = FormatClockMMSS(timerGameSessionSeconds);
                    if (gameTimerIsRunning)
                    {
                        string subText = "🎮 Kaydediliyor";
                        if (!string.IsNullOrEmpty(activeGameName))
                        {
                            string dispName = activeGameName.Length > 18 ? activeGameName.Substring(0, 16) + ".." : activeGameName;
                            subText = "🎮 " + dispName;
                        }
                        txtTimerDialSub.Text = subText;
                    }
                    else
                    {
                        txtTimerDialSub.Text = timerGameSessionSeconds > 0 ? "⏸ Duraklatıldı" : "🎮 Hazır";
                    }
                    activeTickHex = timerGameColorHex;
                    litTicks = (timerGameSessionSeconds == 0 && !gameTimerIsRunning) ? 0 : Math.Max(1, ((timerGameSessionSeconds % 3600) * 24) / 3600);
                }
                else
                {
                    bool isWork = (timerCurrentMode == 3);
                    activeRunning = pomoIsRunning;
                    txtTimerDialPhase.Text = pomoIsBreakPhase ? "Mola Oturumu" : (isWork ? "İş Oturumu" : "Odaklanma oturumu");
                    int totalPhaseSec = Math.Max(1, (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60);
                    if (pomoRemainingSeconds == totalPhaseSec && !pomoIsRunning)
                    {
                        dialCenterStr = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) + " dk";
                        txtTimerDialSub.Text = pomoIsBreakPhase ? "☕ Hazır" : (isWork ? "💼 Hazır" : "📚 Hazır");
                    }
                    else
                    {
                        dialCenterStr = FormatClockMMSS(pomoRemainingSeconds);
                        txtTimerDialSub.Text = pomoIsRunning
                            ? (pomoIsBreakPhase ? "☕ Dinlen" : (isWork ? "💼 Çalışılıyor" : "📚 Çalışılıyor"))
                            : "⏸ Duraklatıldı";
                    }

                    activeTickHex = pomoIsBreakPhase ? accentColorHex : (isWork ? timerWorkColorHex : timerStudyColorHex);
                    double frac = Math.Max(0.0, Math.Min(1.0, (double)pomoRemainingSeconds / totalPhaseSec));
                    litTicks = (int)Math.Ceiling(frac * 24.0);
                }

                txtTimerDialCenter.Text = dialCenterStr;
                txtTimerDialCenter.FontSize = dialCenterStr.Length >= 7 ? 15.0 : 18.5;

                if (litTicks != lastRenderedLitTicks || !string.Equals(activeTickHex, lastRenderedTickHex, StringComparison.Ordinal))
                {
                    Brush litBrush = HexBrush(activeTickHex);
                    Brush dimBrush = SoftThemeBrush(64, 64, 74, 0.28, 215);
                    for (int t = 0; t < 24; t++)
                    {
                        if (timerDialTicks[t] != null)
                            timerDialTicks[t].Stroke = (t < litTicks) ? litBrush : dimBrush;
                    }
                    lastRenderedLitTicks = litTicks;
                    lastRenderedTickHex = activeTickHex;
                }
                if (timerDialInnerCircle != null)
                {
                    timerDialInnerCircle.BorderBrush = activeRunning ? HexBrush(activeTickHex) : SoftThemeBrush(64, 64, 74, 0.28, 215);
                }

                // 3. Play/Pause icon & color matching active mode (cached to avoid per-tick Brush allocations)
                if (txtPomoPlayPauseIcon != null && btnPomoPlayPause != null)
                {
                    txtPomoPlayPauseIcon.Text = activeRunning ? "⏸" : "▶";
                    txtPomoPlayPauseIcon.Margin = new Thickness(activeRunning ? 0 : 1.5, 0, 0, 0);

                    string playBtnKey = timerCurrentMode + "|" + (activeRunning ? "1" : "0") + "|" + accentColorHex + "|" + timerStudyColorHex + "|" + timerWorkColorHex + "|" + timerGameColorHex;
                    if (!string.Equals(playBtnKey, lastPlayBtnBrushKey, StringComparison.Ordinal))
                    {
                        Color modeBase = timerCurrentMode == 0
                            ? ParseColor(accentColorHex)
                            : (timerCurrentMode == 1
                                ? ParseColor(timerGameColorHex)
                                : (timerCurrentMode == 3 ? ParseColor(timerWorkColorHex) : ParseColor(timerStudyColorHex)));
                        Color btnBgCol = activeRunning
                            ? modeBase
                            : BlendColors(Color.FromRgb(22, 22, 26), modeBase, 0.72, 255);
                        Color btnBdCol = BlendColors(modeBase, Colors.White, activeRunning ? 0.38 : 0.25, 255);

                        SolidColorBrush bgBr = new SolidColorBrush(btnBgCol);
                        bgBr.Freeze();
                        SolidColorBrush bdBr = new SolidColorBrush(btnBdCol);
                        bdBr.Freeze();
                        cachedPlayBtnBg = bgBr;
                        cachedPlayBtnBd = bdBr;
                        lastPlayBtnBrushKey = playBtnKey;

                        btnPomoPlayPause.ToolTip = timerCurrentMode == 0
                            ? "Zamanlayıcıyı Başlat / Duraklat"
                            : (timerCurrentMode == 1 ? "Eğlence Sayacını Başlat / Duraklat" : "Pomodoro'yu Başlat / Duraklat");
                    }
                    btnPomoPlayPause.Background = cachedPlayBtnBg;
                    btnPomoPlayPause.BorderBrush = cachedPlayBtnBd;
                }

                // 4. Today Stats Labels
                DailyActivityRecord rec = GetOrCreateActivityRecord(DateTime.Today);
                if (txtTodayStudyVal != null) txtTodayStudyVal.Text = FormatDurationTurkish(rec.StudySeconds + rec.WorkSeconds);
                if (txtTodayGameVal != null) txtTodayGameVal.Text = FormatDurationTurkish(rec.GameSeconds);
                if (txtTodayPcVal != null) txtTodayPcVal.Text = FormatDurationTurkish(rec.PcSeconds);
                if (btnTimerJournalAdd != null)
                {
                    bool hasTodayNote = !string.IsNullOrWhiteSpace(rec.JournalNote);
                    btnTimerJournalAdd.BorderBrush = hasTodayNote ? HexBrush(accentColorHex) : SoftThemeBrush(60, 60, 70, 0.30, 200);
                    btnTimerJournalAdd.Background = hasTodayNote ? SoftAccentBrush(34, 34, 42, 0.32, 240) : SoftThemeBrush(28, 28, 34, 0.15, 225);
                }
            }
            catch { }
        }

        private void ApplyTimerWidgetTheme()
        {
            if (timerOuterBorder == null) return;
            try
            {
                Color accent = ParseColor(accentColorHex);
                Color surf = GetSurfaceTintColor();
                byte mainAlpha = (byte)Math.Round((bgOpacityPercent / 100.0) * 255.0);
                byte cardAlpha = (byte)Math.Round((Math.Min(100, bgOpacityPercent * 0.65) / 100.0) * 255.0);
                byte subAlpha = (byte)Math.Round((Math.Min(100, bgOpacityPercent * 0.55) / 100.0) * 255.0);

                Color darkTop = BlendColors(Color.FromRgb(18, 18, 21), surf, 0.11, mainAlpha);
                Color darkBottom = BlendColors(Color.FromRgb(23, 23, 27), surf, 0.16, mainAlpha);
                Color outerBorderCol = BlendColors(Color.FromRgb(54, 54, 62), accent, 0.42, 220);

                LinearGradientBrush grad = new LinearGradientBrush(darkTop, darkBottom, new Point(0, 0), new Point(0, 1));
                grad.Freeze();
                timerOuterBorder.Background = grad;

                SolidColorBrush ob = new SolidColorBrush(outerBorderCol);
                ob.Freeze();
                timerOuterBorder.BorderBrush = ob;

                Brush cardBg = SoftThemeBrush(26, 26, 31, 0.13, cardAlpha);
                Brush cardBd = SoftThemeBrush(56, 56, 65, 0.30, 190);
                Brush subBg = SoftThemeBrush(30, 30, 36, 0.14, subAlpha);
                Brush subBd = SoftThemeBrush(60, 60, 70, 0.28, 185);

                if (timerDialCard != null)
                {
                    timerDialCard.Background = cardBg;
                    timerDialCard.BorderBrush = cardBd;
                }
                if (timerHeatmapBorder != null)
                {
                    timerHeatmapBorder.Background = SoftThemeBrush(22, 22, 27, 0.12, cardAlpha);
                    timerHeatmapBorder.BorderBrush = cardBd;
                }
                for (int si = 0; si < timerStatCards.Count; si++)
                {
                    if (timerStatCards[si] != null)
                    {
                        timerStatCards[si].Background = subBg;
                        timerStatCards[si].BorderBrush = subBd;
                    }
                }
                if (timerDialInnerCircle != null)
                    timerDialInnerCircle.Background = SoftThemeBrush(26, 26, 32, 0.16, 145);
                if (btnPomoReset != null)
                {
                    btnPomoReset.Background = SoftThemeBrush(30, 30, 36, 0.16, 230);
                    btnPomoReset.BorderBrush = SoftThemeBrush(62, 62, 72, 0.28, 200);
                }
                if (timerPomoSettingsPopup != null)
                {
                    timerPomoSettingsPopup.Background = SoftThemeBrush(22, 22, 27, 0.16, 244);
                    timerPomoSettingsPopup.BorderBrush = HexBrush(accentColorHex);
                }
                if (timerStudyStatBar != null) timerStudyStatBar.Background = BuildSplitBrush(timerStudyColorHex, timerWorkColorHex, true);
                if (timerGameStatBar != null) timerGameStatBar.Background = HexBrush(timerGameColorHex);
                if (timerPcStatBar != null) timerPcStatBar.Background = HexBrush(accentColorHex);

                lastRenderedTickHex = "";
                string curHeatmapKey = accentColorHex + "|" + (surfaceTintHex ?? "") + "|" + (textColorHex ?? "");
                if (timerHeatmapCanvas != null && (heatmapCellPool.Count == 0 ||
                    !string.Equals(cachedHeatmapAccentHex, curHeatmapKey, StringComparison.OrdinalIgnoreCase)))
                {
                    BuildTimerHeatmapGrid();
                }
                if (timerSettingsWindow != null) PopulateSettingsThemeResources(timerSettingsWindow);
                if (timerDetailedWindow != null) PopulateSettingsThemeResources(timerDetailedWindow);
                if (refreshTimerSettingsPreviewAction != null) refreshTimerSettingsPreviewAction();
                if (refreshTimerDetailedViewAction != null) refreshTimerDetailedViewAction();
                UpdateTimerWidgetUi();
            }
            catch { }
        }

        private void OpenDailyJournalWindow(DateTime targetDate)
        {
            DateTime dateKey = targetDate.Date;
            if (dateKey > DateTime.Today) dateKey = DateTime.Today;

            if (dailyJournalWindow != null)
            {
                try { dailyJournalWindow.Close(); } catch { }
                dailyJournalWindow = null;
            }

            dailyJournalWindow = new Window
            {
                Title = "Günlük Kaydı",
                Width = 440,
                Height = 320,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TextOptions.SetTextFormattingMode(dailyJournalWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(dailyJournalWindow, TextRenderingMode.ClearType);
            TryApplyWindowIcon(dailyJournalWindow);
            PopulateSettingsThemeResources(dailyJournalWindow);

            Border card = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };
            card.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            card.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, Opacity = 0.72 };

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { dailyJournalWindow.DragMove(); } catch { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string[] trMonthsFull = { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
            string[] trDaysFull = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
            string formattedDate = string.Format("{0} {1} {2} {3}", dateKey.Day, trMonthsFull[dateKey.Month], dateKey.Year, trDaysFull[(int)dateKey.DayOfWeek]);

            StackPanel hdrLeft = new StackPanel();
            hdrLeft.Children.Add(BindRes(new TextBlock { Text = "📝 Günlük Kaydı", FontSize = 14.5, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            hdrLeft.Children.Add(BindRes(new TextBlock { Text = formattedDate, FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 1, 0, 0) }, TextBlock.ForegroundProperty, "AppAccentFg"));
            Grid.SetColumn(hdrLeft, 0);
            hdr.Children.Add(hdrLeft);

            Button btnClose = CreateStyledIconButton("Transparent", "Transparent", "Kapat");
            btnClose.Padding = new Thickness(9, 4, 9, 4);
            btnClose.VerticalAlignment = VerticalAlignment.Top;
            btnClose.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnClose.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnClose.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnClose.Click += (s, e) => dailyJournalWindow.Close();
            Grid.SetColumn(btnClose, 1);
            hdr.Children.Add(btnClose);
            Grid.SetRow(hdr, 0);
            root.Children.Add(hdr);

            DailyActivityRecord existingRec;
            activityByDate.TryGetValue(dateKey, out existingRec);
            string existingNote = existingRec != null && !string.IsNullOrWhiteSpace(existingRec.JournalNote) ? existingRec.JournalNote.Trim() : "";

            Grid editorHost = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            TextBox txtNote = new TextBox
            {
                Text = existingNote,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Top
            };
            txtNote.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtNote.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            txtNote.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtNote.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            TextBlock txtPlaceholder = BindRes(new TextBlock
            {
                Text = "Bugün neler yaptın? Kısaca not alabilirsin... (Ctrl+Enter ile kaydet)",
                FontSize = 11.5,
                Margin = new Thickness(12, 9, 12, 9),
                IsHitTestVisible = false,
                TextWrapping = TextWrapping.Wrap,
                Visibility = string.IsNullOrEmpty(existingNote) ? Visibility.Visible : Visibility.Collapsed
            }, TextBlock.ForegroundProperty, "AppTextDim");
            txtNote.TextChanged += (s, e) =>
            {
                txtPlaceholder.Visibility = string.IsNullOrEmpty(txtNote.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            editorHost.Children.Add(txtNote);
            editorHost.Children.Add(txtPlaceholder);
            Grid.SetRow(editorHost, 1);
            root.Children.Add(editorHost);

            Action<string> commitJournal = (newText) =>
            {
                string trimmed = string.IsNullOrWhiteSpace(newText) ? "" : newText.Trim();
                DailyActivityRecord targetRec = GetOrCreateActivityRecord(dateKey);
                targetRec.JournalNote = trimmed;
                SaveTimerActivityData();
                if (syncActivityToSite) Task.Run(() => SyncTimerActivityToSiteAsync(true, false));
                BuildTimerHeatmapGrid();
                UpdateTimerWidgetUi();
                if (refreshTimerDetailedViewAction != null) refreshTimerDetailedViewAction();
                try { dailyJournalWindow.Close(); } catch { }
                ShowToast(string.IsNullOrEmpty(trimmed) ? "🗑 Günlük temizlendi" : "📝 Günlük kaydedildi");
            };

            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button btnDelete = CreateStyledIconButton("#2A181B", "#7F1D1D", "Bu günün notunu sil");
            btnDelete.Padding = new Thickness(10, 6, 10, 6);
            btnDelete.Visibility = string.IsNullOrEmpty(existingNote) ? Visibility.Collapsed : Visibility.Visible;
            btnDelete.Content = new TextBlock { Text = "🗑 Sil", Foreground = HexBrush("#FCA5A5"), FontSize = 11, FontWeight = FontWeights.SemiBold };
            btnDelete.Click += (s, e) => commitJournal("");
            Grid.SetColumn(btnDelete, 0);
            footer.Children.Add(btnDelete);

            Button btnCancel = CreateStyledIconButton("Transparent", "Transparent", "İptal");
            btnCancel.Padding = new Thickness(12, 6, 12, 6);
            btnCancel.Margin = new Thickness(0, 0, 8, 0);
            btnCancel.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnCancel.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnCancel.Content = BindRes(new TextBlock { Text = "İptal", FontSize = 11.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnCancel.Click += (s, e) => dailyJournalWindow.Close();
            Grid.SetColumn(btnCancel, 2);
            footer.Children.Add(btnCancel);

            Button btnSave = CreateStyledIconButton("Transparent", "Transparent", "Günlüğü kaydet (Ctrl+Enter)");
            btnSave.Padding = new Thickness(14, 6, 14, 6);
            btnSave.SetResourceReference(Button.BackgroundProperty, "SetActiveBtnBg");
            btnSave.SetResourceReference(Button.BorderBrushProperty, "SetAccentBorder");
            btnSave.Content = BindRes(new TextBlock { Text = "✓ Kaydet", FontSize = 11.5, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnSave.Click += (s, e) => commitJournal(txtNote.Text);
            Grid.SetColumn(btnSave, 3);
            footer.Children.Add(btnSave);

            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            dailyJournalWindow.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    dailyJournalWindow.Close();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
                {
                    commitJournal(txtNote.Text);
                    e.Handled = true;
                }
            };

            card.Child = root;
            dailyJournalWindow.Content = card;
            dailyJournalWindow.Closed += (s, e) => { dailyJournalWindow = null; };
            dailyJournalWindow.Show();
            dailyJournalWindow.Activate();
            txtNote.Focus();
            txtNote.CaretIndex = txtNote.Text.Length;
        }

        private void OpenTimerSettingsWindow()
        {
            if (timerSettingsWindow != null && timerSettingsWindow.IsVisible)
            {
                timerSettingsWindow.Activate();
                return;
            }

            timerSettingsWindow = new Window
            {
                Title = "Aktivite Widgeti Ayarları",
                Width = 425,
                Height = Math.Max(420, Math.Min(600, SystemParameters.WorkArea.Height - 60)),
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TextOptions.SetTextFormattingMode(timerSettingsWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(timerSettingsWindow, TextRenderingMode.ClearType);
            TryApplyWindowIcon(timerSettingsWindow);
            PopulateSettingsThemeResources(timerSettingsWindow);

            Border card = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };
            card.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            card.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, Opacity = 0.68 };

            Grid rootLayout = new Grid();
            rootLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Sticky Draggable Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { timerSettingsWindow.DragMove(); } catch { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel hdrTitles = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            hdrTitles.Children.Add(BindRes(new TextBlock { Text = "⏱ Aktivite Widgeti Ayarları", FontSize = 14.5, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            hdrTitles.Children.Add(BindRes(new TextBlock { Text = "Günlere detaylı bakış, Pomodoro süreleri ve ders/iş/oyun renkleri", FontSize = 10.5, Margin = new Thickness(0, 1, 0, 0) }, TextBlock.ForegroundProperty, "AppTextMuted"));
            Grid.SetColumn(hdrTitles, 0);
            hdr.Children.Add(hdrTitles);

            Button btnClose = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Kapat"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnClose.Padding = new Thickness(9, 4, 9, 4);
            btnClose.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnClose.Click += (s, e) => timerSettingsWindow.Close();
            Grid.SetColumn(btnClose, 1);
            hdr.Children.Add(btnClose);
            Grid.SetRow(hdr, 0);
            rootLayout.Children.Add(hdr);

            ScrollViewer tsScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(0, 0, 4, 0)
            };
            ApplyThinDarkScrollBarStyle(tsScroll);
            Grid.SetRow(tsScroll, 1);
            rootLayout.Children.Add(tsScroll);

            StackPanel body = new StackPanel { Margin = new Thickness(0, 0, 2, 4) };
            tsScroll.Content = body;

            // Card 1: Detailed Day View Entry
            Border detailCard = CreateSettingsSectionCard("📊 Günlere Detaylı Bakış", "Takvim karesine basarak o gün oynadığın oyunları, çalışma ve PC süreni detaylı incele");
            StackPanel detailStack = (StackPanel)detailCard.Child;
            Button btnOpenDetail = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", "Seçili günlerin detaylı aktivite ve oyun dökümünü aç"), Button.BackgroundProperty, "SetActiveBtnBg"), Button.BorderBrushProperty, "SetAccentBorder");
            btnOpenDetail.Padding = new Thickness(12, 9, 12, 9);
            Grid openDetGrid = new Grid();
            openDetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            openDetGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            openDetGrid.Children.Add(BindRes(new TextBlock { Text = "🔍 Günlere Detaylı Bak (Oyun Geçmişi)", FontSize = 12, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock arrowTb = BindRes(new TextBlock { Text = "Aç →", FontSize = 11.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppAccentFg");
            Grid.SetColumn(arrowTb, 1);
            openDetGrid.Children.Add(arrowTb);
            btnOpenDetail.Content = openDetGrid;
            btnOpenDetail.Click += (s, e) => OpenTimerDetailedViewWindow(DateTime.Today);
            detailStack.Children.Add(btnOpenDetail);
            body.Children.Add(detailCard);

            // Card 2: Pomodoro Durations
            Border pomoCard = CreateSettingsSectionCard("📚 Pomodoro Süreleri", "Ders modundaki odaklanma ve mola dakikalarını özelleştirin");
            StackPanel pomoStack = (StackPanel)pomoCard.Child;
            Grid pomoRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            pomoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pomoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel fAdj = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            fAdj.Children.Add(BindRes(new TextBlock { Text = "Odak:", FontSize = 11.5, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Button bfMinus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Odak süresini azalt (-5 dk)"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bfMinus.Padding = new Thickness(7, 2, 7, 2);
            bfMinus.Content = BindRes(new TextBlock { Text = "−", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtPomoFocusSettingVal = BindRes(new TextBlock { Text = pomoFocusMinutes + " dk", FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(7, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Button bfPlus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Odak süresini artır (+5 dk)"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bfPlus.Padding = new Thickness(7, 2, 7, 2);
            bfPlus.Content = BindRes(new TextBlock { Text = "+", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            bfMinus.Click += (s, e) => AdjustPomodoroSettings(-5, 0);
            bfPlus.Click += (s, e) => AdjustPomodoroSettings(5, 0);
            fAdj.Children.Add(bfMinus); fAdj.Children.Add(txtPomoFocusSettingVal); fAdj.Children.Add(bfPlus);
            Grid.SetColumn(fAdj, 0);
            pomoRow.Children.Add(fAdj);

            StackPanel bAdj = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            bAdj.Children.Add(BindRes(new TextBlock { Text = "Mola:", FontSize = 11.5, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary"));
            Button bbMinus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Mola süresini azalt (-1 dk)"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bbMinus.Padding = new Thickness(7, 2, 7, 2);
            bbMinus.Content = BindRes(new TextBlock { Text = "−", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            txtPomoBreakSettingVal = BindRes(new TextBlock { Text = pomoBreakMinutes + " dk", FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(7, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Button bbPlus = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Mola süresini artır (+1 dk)"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            bbPlus.Padding = new Thickness(7, 2, 7, 2);
            bbPlus.Content = BindRes(new TextBlock { Text = "+", FontSize = 12 }, TextBlock.ForegroundProperty, "AppTextPrimary");
            bbMinus.Click += (s, e) => AdjustPomodoroSettings(0, -1);
            bbPlus.Click += (s, e) => AdjustPomodoroSettings(0, 1);
            bAdj.Children.Add(bbMinus); bAdj.Children.Add(txtPomoBreakSettingVal); bAdj.Children.Add(bbPlus);
            Grid.SetColumn(bAdj, 1);
            pomoRow.Children.Add(bAdj);
            pomoStack.Children.Add(pomoRow);

            UniformGrid presetsGrid = new UniformGrid { Columns = 4 };
            int[,] pPresets = { { 25, 5 }, { 45, 10 }, { 50, 10 }, { 60, 15 } };
            for (int pi = 0; pi < 4; pi++)
            {
                int pf = pPresets[pi, 0];
                int pb = pPresets[pi, 1];
                Button bp = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", pf + " dk odak / " + pb + " dk mola"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
                bp.Padding = new Thickness(6, 4, 6, 4);
                bp.Margin = new Thickness(pi == 0 ? 0 : 3, 0, pi == 3 ? 0 : 3, 0);
                bp.Content = BindRes(new TextBlock { Text = pf + "/" + pb, FontSize = 10.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                bp.Click += (s, e) =>
                {
                    pomoFocusMinutes = pf;
                    pomoBreakMinutes = pb;
                    if (!pomoIsRunning) pomoRemainingSeconds = (pomoIsBreakPhase ? pomoBreakMinutes : pomoFocusMinutes) * 60;
                    if (txtPomoFocusSettingVal != null) txtPomoFocusSettingVal.Text = pomoFocusMinutes + " dk";
                    if (txtPomoBreakSettingVal != null) txtPomoBreakSettingVal.Text = pomoBreakMinutes + " dk";
                    SaveSettings();
                    UpdateTimerWidgetUi();
                };
                presetsGrid.Children.Add(bp);
            }
            pomoStack.Children.Add(presetsGrid);
            body.Children.Add(pomoCard);

            // Card 3: Study, Work & Game Mode Colors + Live Stacked Square Preview
            Border colorCard = CreateSettingsSectionCard("🎨 Ders, İş & Oyun Modu Renkleri", "Her saat karenin 1/10'unu doldurur (10 saati aşarsa oranlanır)");
            StackPanel colorStack = (StackPanel)colorCard.Child;

            Grid previewRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            previewRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            previewRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border stackedPreviewBox = BindRes(new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Background = BuildStackedHourBrush(7200, 7200, 7200, 28800),
                Margin = new Thickness(0, 0, 10, 0),
                ToolTip = "Örnek: 2s Ders (%20) + 2s İş (%20) + 2s Oyun (%20) + %40 Default (8s PC %100 doygunluk)"
            }, Border.BorderBrushProperty, "SetBtnBorder");
            Grid.SetColumn(stackedPreviewBox, 0);
            previewRow.Children.Add(stackedPreviewBox);

            TextBlock txtPreviewHint = BindRes(new TextBlock
            {
                Text = "Önizleme (2s Ders + 2s İş + 2s Oyun + %40 Default; 8s PC = %100 doygunluk)",
                FontSize = 10.5,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(txtPreviewHint, 1);
            previewRow.Children.Add(txtPreviewHint);
            colorStack.Children.Add(previewRow);

            Action applyTimerCustomColors = () =>
            {
                SaveSettings();
                stackedPreviewBox.Background = BuildStackedHourBrush(7200, 7200, 7200, 28800);
                if (timerStudyStatBar != null) timerStudyStatBar.Background = BuildSplitBrush(timerStudyColorHex, timerWorkColorHex, true);
                if (timerGameStatBar != null) timerGameStatBar.Background = HexBrush(timerGameColorHex);
                lastPlayBtnBrushKey = "";
                BuildTimerHeatmapGrid();
                UpdateTimerWidgetUi();
                if (refreshTimerDetailedViewAction != null) refreshTimerDetailedViewAction();
                if (syncActivityToSite) Task.Run(() => SyncTimerActivityToSiteAsync(true, false));
            };

            string[] studyPresets = { "#2EA043", "#10B981", "#38BDF8", "#3B82F6", "#E2925C", "#F59E0B", "#EC4899" };
            string[] workPresets = { "#1D4ED8", "#2563EB", "#1E40AF", "#0EA5E9", "#6366F1", "#0D9488", "#D97706" };
            string[] gamePresets = { "#A78BFA", "#8B5CF6", "#F43F5E", "#FB7185", "#F97316", "#14B8A6", "#38BDF8" };
            List<Border> studySwatches = new List<Border>();
            List<Border> workSwatches = new List<Border>();
            List<Border> gameSwatches = new List<Border>();

            Action<string, string[], List<Border>, Func<string>, Action<string>> buildColorPickerGroup = (label, presets, list, getHex, setHex) =>
            {
                colorStack.Children.Add(BindRes(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 4, 0, 5) }, TextBlock.ForegroundProperty, "AppTextPrimary"));
                Grid row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                UniformGrid ug = new UniformGrid { Columns = 7, VerticalAlignment = VerticalAlignment.Center };
                for (int si = 0; si < presets.Length; si++)
                {
                    string hex = presets[si];
                    Border sw = new Border
                    {
                        Width = 22,
                        Height = 22,
                        CornerRadius = new CornerRadius(11),
                        Background = HexBrush(hex),
                        BorderBrush = Brushes.White,
                        BorderThickness = new Thickness(hex.Equals(getHex(), StringComparison.OrdinalIgnoreCase) ? 2 : 0.6),
                        Cursor = Cursors.Hand,
                        ToolTip = hex
                    };
                    list.Add(sw);
                    sw.MouseLeftButtonDown += (s, e) =>
                    {
                        setHex(hex);
                        foreach (Border b in list) b.BorderThickness = new Thickness(0.6);
                        sw.BorderThickness = new Thickness(2);
                        applyTimerCustomColors();
                    };
                    ug.Children.Add(sw);
                }
                Grid.SetColumn(ug, 0);
                row.Children.Add(ug);

                Button btnPick = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Özel renk seç"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
                btnPick.Margin = new Thickness(8, 0, 0, 0);
                btnPick.Padding = new Thickness(8, 4, 8, 4);
                btnPick.Content = BindRes(new TextBlock { Text = "🎨 Seç...", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextPrimary");
                btnPick.Click += (s, e) =>
                {
                    string origHex = getHex();
                    Action<string> updateTimerSwatchesAndApply = (hex) =>
                    {
                        setHex(hex);
                        foreach (Border b in list)
                        {
                            string t = b.ToolTip as string;
                            b.BorderThickness = new Thickness(t != null && t.Equals(hex, StringComparison.OrdinalIgnoreCase) ? 2 : 0.6);
                        }
                        applyTimerCustomColors();
                    };
                    ShowOpenWidgetColorPicker(
                        timerSettingsWindow,
                        "⏱ " + label + " Seç",
                        origHex,
                        (hex) => updateTimerSwatchesAndApply(hex),
                        (hex) => updateTimerSwatchesAndApply(hex),
                        () => updateTimerSwatchesAndApply(origHex));
                };
                Grid.SetColumn(btnPick, 1);
                row.Children.Add(btnPick);
                colorStack.Children.Add(row);
            };

            buildColorPickerGroup("📚 Ders Modu Rengi", studyPresets, studySwatches, () => timerStudyColorHex, (h) => timerStudyColorHex = h);
            buildColorPickerGroup("💼 İş Modu Rengi", workPresets, workSwatches, () => timerWorkColorHex, (h) => timerWorkColorHex = h);
            buildColorPickerGroup("🎮 Oyun / Eğlence Modu Rengi", gamePresets, gameSwatches, () => timerGameColorHex, (h) => timerGameColorHex = h);
            body.Children.Add(colorCard);

            refreshTimerSettingsPreviewAction = () =>
            {
                PopulateSettingsThemeResources(timerSettingsWindow);
                ApplyThinDarkScrollBarStyle(tsScroll);
                stackedPreviewBox.Background = BuildStackedHourBrush(7200, 7200, 7200, 28800);
            };

            card.Child = rootLayout;
            timerSettingsWindow.Content = card;
            timerSettingsWindow.Closed += (s, e) =>
            {
                txtPomoFocusSettingVal = null;
                txtPomoBreakSettingVal = null;
                refreshTimerSettingsPreviewAction = null;
                timerSettingsWindow = null;
            };
            timerSettingsWindow.Show();
        }

        private string FormatActivityPeriodSummary(DateTime startDate, DateTime endDate)
        {
            int studyWorkSec = 0;
            int gameSec = 0;
            int doneTodos = 0;
            DateTime start = startDate.Date;
            DateTime end = endDate.Date;

            for (DateTime d = start; d <= end; d = d.AddDays(1))
            {
                DailyActivityRecord r;
                if (activityByDate.TryGetValue(d, out r) && r != null)
                {
                    studyWorkSec += r.StudySeconds + r.WorkSeconds;
                    gameSec += r.GameSeconds;
                }
                List<TodoItem> todos;
                if (completedTodosByDate.TryGetValue(d, out todos) && todos != null)
                {
                    doneTodos += todos.Count;
                }
            }

            return string.Format("{0} Ders/İş · {1} Oyun · {2} Biten Görev",
                FormatDurationTurkish(studyWorkSec),
                FormatDurationTurkish(gameSec),
                doneTodos);
        }

        private void OpenTimerDetailedViewWindow(DateTime initialDate)
        {
            if (timerDetailedWindow != null && timerDetailedWindow.IsVisible)
            {
                timerDetailedWindow.Close();
            }

            DateTime selectedDate = initialDate.Date;
            if (selectedDate > DateTime.Today) selectedDate = DateTime.Today;

            timerDetailedWindow = new Window
            {
                Title = "Günlere Detaylı Bakış",
                Width = 690,
                Height = 524,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TextOptions.SetTextFormattingMode(timerDetailedWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(timerDetailedWindow, TextRenderingMode.ClearType);
            TryApplyWindowIcon(timerDetailedWindow);
            PopulateSettingsThemeResources(timerDetailedWindow);

            Border outerCard = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16, 13, 16, 14),
                Margin = new Thickness(8)
            };
            outerCard.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            outerCard.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            outerCard.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, Opacity = 0.70 };

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { timerDetailedWindow.DragMove(); } catch { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel hdrLeft = new StackPanel();
            hdrLeft.Children.Add(BindRes(new TextBlock { Text = "📊 Günlere Detaylı Bakış", FontSize = 15, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            hdrLeft.Children.Add(BindRes(new TextBlock { Text = "İstediğin günün karesine tıklayarak o günkü çalışma ve oyun detaylarını görüntüle", FontSize = 10.5, Margin = new Thickness(0, 1, 0, 0) }, TextBlock.ForegroundProperty, "AppTextMuted"));
            Grid.SetColumn(hdrLeft, 0);
            hdr.Children.Add(hdrLeft);

            Button btnClose = CreateStyledIconButton("Transparent", "Transparent", "Kapat");
            btnClose.Padding = new Thickness(9, 4, 9, 4);
            btnClose.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnClose.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnClose.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnClose.Click += (s, e) => timerDetailedWindow.Close();
            Grid.SetColumn(btnClose, 1);
            hdr.Children.Add(btnClose);
            Grid.SetRow(hdr, 0);
            root.Children.Add(hdr);

            // Row 1: Weekly & Monthly Activity Summary Strip
            Grid summaryStripGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            summaryStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            summaryStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            summaryStripGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border weekBadge = new Border
            {
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 10, 6)
            };
            weekBadge.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
            weekBadge.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
            StackPanel weekStack = new StackPanel();
            TextBlock txtWeekTitle = BindRes(new TextBlock
            {
                Text = "Bu Hafta",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 1)
            }, TextBlock.ForegroundProperty, "AppAccentFg");
            TextBlock txtWeekSummary = BindRes(new TextBlock
            {
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            weekStack.Children.Add(txtWeekTitle);
            weekStack.Children.Add(txtWeekSummary);
            weekBadge.Child = weekStack;
            Grid.SetColumn(weekBadge, 0);
            summaryStripGrid.Children.Add(weekBadge);

            Border monthBadge = new Border
            {
                CornerRadius = new CornerRadius(9),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 10, 6)
            };
            monthBadge.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
            monthBadge.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
            StackPanel monthStack = new StackPanel();
            TextBlock txtMonthTitle = BindRes(new TextBlock
            {
                Text = "Bu Ay",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 1)
            }, TextBlock.ForegroundProperty, "AppAccentFg");
            TextBlock txtMonthSummary = BindRes(new TextBlock
            {
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis
            }, TextBlock.ForegroundProperty, "AppTextPrimary");
            monthStack.Children.Add(txtMonthTitle);
            monthStack.Children.Add(txtMonthSummary);
            monthBadge.Child = monthStack;
            Grid.SetColumn(monthBadge, 2);
            summaryStripGrid.Children.Add(monthBadge);

            Grid.SetRow(summaryStripGrid, 1);
            root.Children.Add(summaryStripGrid);

            // Row 2: Full Clickable 52-Week Heatmap Strip
            Border hmContainer = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 0, 0, 10)
            };
            hmContainer.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
            hmContainer.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
            Canvas detailCanvas = new Canvas { Width = 626, Height = 102, ClipToBounds = true };
            hmContainer.Child = detailCanvas;
            Grid.SetRow(hmContainer, 2);
            root.Children.Add(hmContainer);

            // Row 2: Selected Day Summary (Left) + Played Games Breakdown (Right)
            Grid bottomGrid = new Grid();
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.45, GridUnitType.Star) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.55, GridUnitType.Star) });

            Border leftDetailCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10)
            };
            leftDetailCard.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
            leftDetailCard.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
            StackPanel leftDetailStack = new StackPanel();

            Grid dateHdrGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            dateHdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dateHdrGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel dateTextStack = new StackPanel();
            StackPanel dowRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            TextBlock txtSelDow = BindRes(new TextBlock { FontSize = 10.5, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppAccentFg");
            Button btnManualAdd = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Bu güne manuel süre ekle"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetAccentBorder");
            btnManualAdd.Width = 20;
            btnManualAdd.Height = 18;
            btnManualAdd.Margin = new Thickness(6, 0, 0, 0);
            btnManualAdd.Padding = new Thickness(0);
            btnManualAdd.Content = BindRes(new TextBlock { Text = "+", FontSize = 11.5, FontWeight = FontWeights.Bold, Margin = new Thickness(0, -1.5, 0, 0) }, TextBlock.ForegroundProperty, "AppAccentFg");
            dowRow.Children.Add(txtSelDow);
            dowRow.Children.Add(btnManualAdd);

            StackPanel dayMonthRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, -1, 0, 0) };
            TextBlock txtSelDayNum = BindRes(new TextBlock { FontSize = 23, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 7, 0) }, TextBlock.ForegroundProperty, "AppTextPrimary");
            TextBlock txtSelMonthYear = BindRes(new TextBlock { FontSize = 11.5, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4) }, TextBlock.ForegroundProperty, "AppTextMuted");
            dayMonthRow.Children.Add(txtSelDayNum);
            dayMonthRow.Children.Add(txtSelMonthYear);
            dateTextStack.Children.Add(dowRow);
            dateTextStack.Children.Add(dayMonthRow);
            Grid.SetColumn(dateTextStack, 0);
            dateHdrGrid.Children.Add(dateTextStack);

            Border detailPreviewSwatch = BindRes(new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1.2),
                VerticalAlignment = VerticalAlignment.Center
            }, Border.BorderBrushProperty, "SetBtnBorder");
            Grid.SetColumn(detailPreviewSwatch, 1);
            dateHdrGrid.Children.Add(detailPreviewSwatch);
            leftDetailStack.Children.Add(dateHdrGrid);

            TextBlock txtDetStudyVal, txtDetGameVal, txtDetPcVal;
            Border detStudyBar, detGameBar, detPcBar;
            leftDetailStack.Children.Add(CreateTimerStatCard(timerStudyColorHex, "📚 Çalışılan", out txtDetStudyVal, out detStudyBar));
            leftDetailStack.Children.Add(CreateTimerStatCard(timerGameColorHex, "🎮 Oyun Oynanan", out txtDetGameVal, out detGameBar));
            leftDetailStack.Children.Add(CreateTimerStatCard(accentColorHex, "🖥 Bilgisayar Açık Kalma", out txtDetPcVal, out detPcBar, true));

            leftDetailCard.Child = leftDetailStack;
            Grid.SetColumn(leftDetailCard, 0);
            bottomGrid.Children.Add(leftDetailCard);

            // Right: Games Played & Daily Journal Breakdown Card
            Border rightGamesCard = new Border
            {
                CornerRadius = new CornerRadius(11),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 10, 12, 10)
            };
            rightGamesCard.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
            rightGamesCard.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
            Grid rightGamesLayout = new Grid();
            rightGamesLayout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rightGamesLayout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid gamesHdr = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            gamesHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gamesHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            gamesHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            gamesHdr.Children.Add(BindRes(new TextBlock { Text = "🎮 Oyunlar, Günlük & Görevler", FontSize = 12, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock txtGamesBadge = BindRes(new TextBlock { FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, TextBlock.ForegroundProperty, "AppTextMuted");
            Grid.SetColumn(txtGamesBadge, 1);
            gamesHdr.Children.Add(txtGamesBadge);
            Button btnDayNoteEdit = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Seçili gün için günlük notu ekle / düzenle"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnDayNoteEdit.Padding = new Thickness(6, 2, 6, 2);
            btnDayNoteEdit.Content = BindRes(new TextBlock { Text = "📝+", FontSize = 10, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnDayNoteEdit.Click += (s, e) => OpenDailyJournalWindow(selectedDate);
            Grid.SetColumn(btnDayNoteEdit, 2);
            gamesHdr.Children.Add(btnDayNoteEdit);
            Grid.SetRow(gamesHdr, 0);
            rightGamesLayout.Children.Add(gamesHdr);

            ScrollViewer gamesScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(0, 0, 4, 0)
            };
            ApplyThinDarkScrollBarStyle(gamesScroll);
            StackPanel gamesListPanel = new StackPanel();
            gamesScroll.Content = gamesListPanel;
            Grid.SetRow(gamesScroll, 1);
            rightGamesLayout.Children.Add(gamesScroll);

            rightGamesCard.Child = rightGamesLayout;
            Grid.SetColumn(rightGamesCard, 2);
            bottomGrid.Children.Add(rightGamesCard);

            Grid.SetRow(bottomGrid, 3);
            root.Children.Add(bottomGrid);

            List<Border> detailCells = new List<Border>(375);

            Action renderSelectedDay = () =>
            {
                DateTime nowToday = DateTime.Today;
                int nowDowOffset = ((int)nowToday.DayOfWeek + 6) % 7;
                DateTime weekStart = nowToday.AddDays(-nowDowOffset);
                DateTime monthStart = new DateTime(nowToday.Year, nowToday.Month, 1);
                txtWeekSummary.Text = FormatActivityPeriodSummary(weekStart, nowToday);
                txtMonthSummary.Text = FormatActivityPeriodSummary(monthStart, nowToday);

                string[] trDaysUpper = { "PAZAR", "PAZARTESİ", "SALI", "ÇARŞAMBA", "PERŞEMBE", "CUMA", "CUMARTESİ" };
                string[] trMonths = { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };

                txtSelDow.Text = trDaysUpper[(int)selectedDate.DayOfWeek];
                txtSelDayNum.Text = selectedDate.Day.ToString();
                txtSelMonthYear.Text = trMonths[selectedDate.Month] + " " + selectedDate.Year;

                detStudyBar.Background = BuildSplitBrush(timerStudyColorHex, timerWorkColorHex, true);
                detGameBar.Background = HexBrush(timerGameColorHex);
                detPcBar.Background = HexBrush(accentColorHex);

                DailyActivityRecord rec;
                activityByDate.TryGetValue(selectedDate, out rec);
                int st = rec != null ? rec.StudySeconds : 0;
                int wk = rec != null ? rec.WorkSeconds : 0;
                int gm = rec != null ? rec.GameSeconds : 0;
                int pc = rec != null ? rec.PcSeconds : 0;
                string dayNote = rec != null && !string.IsNullOrWhiteSpace(rec.JournalNote) ? rec.JournalNote.Trim() : "";

                txtDetStudyVal.Text = FormatDurationTurkish(st + wk);
                txtDetGameVal.Text = FormatDurationTurkish(gm);
                txtDetPcVal.Text = FormatDurationTurkish(pc);
                detailPreviewSwatch.Background = GetHeatmapCellBrush(selectedDate);
                detailPreviewSwatch.ToolTip = string.Format("Ders: {0} • İş: {1} • Oyun: {2}\n(Saat başına karenin 1/10'u boyanır)",
                    FormatDurationTurkish(st), FormatDurationTurkish(wk), FormatDurationTurkish(gm));

                btnDayNoteEdit.SetResourceReference(Button.BorderBrushProperty, string.IsNullOrEmpty(dayNote) ? "SetBtnBorder" : "SetAccentBorder");
                TextBlock noteBtnTb = btnDayNoteEdit.Content as TextBlock;
                if (noteBtnTb != null) noteBtnTb.Text = string.IsNullOrEmpty(dayNote) ? "📝+" : "📝";

                Brush selCellBd = GetAppBrush("AppTextPrimary", Brushes.White);
                Brush todayCellBd = GetAppBrush("AppTextMuted", Brushes.LightGray);
                for (int ci = 0; ci < detailCells.Count; ci++)
                {
                    Border c = detailCells[ci];
                    if (c.Tag is DateTime)
                    {
                        DateTime dt = (DateTime)c.Tag;
                        c.Background = GetHeatmapCellBrush(dt);
                        if (dt == selectedDate)
                        {
                            c.BorderBrush = selCellBd;
                            c.BorderThickness = new Thickness(1.6);
                        }
                        else if (dt == DateTime.Today)
                        {
                            c.BorderBrush = todayCellBd;
                            c.BorderThickness = new Thickness(1.0);
                        }
                        else
                        {
                            c.BorderBrush = Brushes.Transparent;
                            c.BorderThickness = new Thickness(0);
                        }
                    }
                }

                gamesListPanel.Children.Clear();
                if (!string.IsNullOrEmpty(dayNote))
                {
                    Border noteCard = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Background = SoftThemeBrush(30, 30, 36, 0.22, 240),
                        BorderBrush = HexBrush(accentColorHex),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(10, 7, 10, 8),
                        Margin = new Thickness(0, 0, 0, 7)
                    };
                    StackPanel ns = new StackPanel();
                    Grid nh = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                    nh.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    nh.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    nh.Children.Add(BindRes(new TextBlock
                    {
                        Text = "📝 Günlük",
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        VerticalAlignment = VerticalAlignment.Center
                    }, TextBlock.ForegroundProperty, "AppAccentFg"));
                    Button btnEditInline = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Günlüğü düzenle"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
                    btnEditInline.Padding = new Thickness(6, 1, 6, 1);
                    btnEditInline.Content = BindRes(new TextBlock { Text = "Düzenle", FontSize = 9.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
                    btnEditInline.Click += (s, e) => OpenDailyJournalWindow(selectedDate);
                    Grid.SetColumn(btnEditInline, 1);
                    nh.Children.Add(btnEditInline);
                    ns.Children.Add(nh);
                    ns.Children.Add(BindRes(new TextBlock
                    {
                        Text = dayNote,
                        FontSize = 11,
                        TextWrapping = TextWrapping.Wrap,
                        LineHeight = 16
                    }, TextBlock.ForegroundProperty, "AppTextPrimary"));
                    noteCard.Child = ns;
                    gamesListPanel.Children.Add(noteCard);
                }

                List<TodoItem> dayCompletedTodos;
                completedTodosByDate.TryGetValue(selectedDate.Date, out dayCompletedTodos);
                bool hasCompletedTodos = (dayCompletedTodos != null && dayCompletedTodos.Count > 0);
                if (hasCompletedTodos)
                {
                    Border todoDayCard = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Background = HexBrush("#1F2620"),
                        BorderBrush = HexBrush("#2D5A3E"),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(10, 7, 10, 8),
                        Margin = new Thickness(0, 0, 0, 7)
                    };
                    StackPanel tds = new StackPanel();
                    tds.Children.Add(new TextBlock
                    {
                        Text = string.Format("✅ Tamamlanan Görevler ({0})", dayCompletedTodos.Count),
                        Foreground = HexBrush("#6EE7B7"),
                        FontSize = 11,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, 0, 0, 5)
                    });
                    for (int ti = 0; ti < dayCompletedTodos.Count; ti++)
                    {
                        TodoItem tItem = dayCompletedTodos[ti];
                        string pCol = GetTodoPriorityColorHex(tItem.Priority);
                        string timeStr = tItem.CompletedTicks > 0
                            ? new DateTime(tItem.CompletedTicks, DateTimeKind.Utc).ToLocalTime().ToString("HH:mm")
                            : "";
                        Grid tRow = new Grid { Margin = new Thickness(0, ti == 0 ? 0 : 4, 0, 0) };
                        tRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        tRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        tRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                        Border dot = new Border
                        {
                            Width = 8,
                            Height = 8,
                            CornerRadius = new CornerRadius(4),
                            Background = HexBrush(pCol),
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(0, 1, 7, 0),
                            ToolTip = GetTodoPriorityLabel(tItem.Priority)
                        };
                        Grid.SetColumn(dot, 0);
                        tRow.Children.Add(dot);

                        TextBlock tbText = BindRes(new TextBlock
                        {
                            Text = tItem.Text ?? "",
                            FontSize = 11,
                            TextWrapping = TextWrapping.Wrap,
                            VerticalAlignment = VerticalAlignment.Center
                        }, TextBlock.ForegroundProperty, "AppTextPrimary");
                        Grid.SetColumn(tbText, 1);
                        tRow.Children.Add(tbText);

                        TextBlock tbTime = BindRes(new TextBlock
                        {
                            Text = timeStr,
                            FontSize = 9.5,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(8, 0, 0, 0)
                        }, TextBlock.ForegroundProperty, "AppTextMuted");
                        Grid.SetColumn(tbTime, 2);
                        tRow.Children.Add(tbTime);

                        tds.Children.Add(tRow);
                    }
                    todoDayCard.Child = tds;
                    gamesListPanel.Children.Add(todoDayCard);
                }

                List<KeyValuePair<string, int>> entries = new List<KeyValuePair<string, int>>();
                int trackedSum = 0;
                if (rec != null && rec.GameBreakdown != null)
                {
                    foreach (var kv in rec.GameBreakdown)
                    {
                        if (kv.Value > 0)
                        {
                            entries.Add(kv);
                            trackedSum += kv.Value;
                        }
                    }
                }
                if (gm - trackedSum >= 10 || (gm > 0 && entries.Count == 0))
                {
                    int rem = Math.Max(gm - trackedSum, entries.Count == 0 ? gm : 0);
                    if (rem > 0)
                    {
                        entries.Add(new KeyValuePair<string, int>(entries.Count == 0 ? "Kaydedilmiş Oyun Süresi" : "Diğer / Önceki Kayıtlar", rem));
                    }
                }

                if (entries.Count == 0)
                {
                    List<string> badgeParts = new List<string>();
                    if (!string.IsNullOrEmpty(dayNote)) badgeParts.Add("Günlük");
                    if (hasCompletedTodos) badgeParts.Add(dayCompletedTodos.Count + " görev");
                    txtGamesBadge.Text = badgeParts.Count > 0 ? string.Join(" • ", badgeParts.ToArray()) : "Kayıt yok";

                    if (string.IsNullOrEmpty(dayNote) && !hasCompletedTodos)
                    {
                        Border emptyBox = BindRes(BindRes(new Border
                        {
                            CornerRadius = new CornerRadius(9),
                            BorderThickness = new Thickness(1),
                            Padding = new Thickness(12, 18, 12, 18),
                            Margin = new Thickness(0, 6, 0, 0)
                        }, Border.BackgroundProperty, "SetInputBg"), Border.BorderBrushProperty, "SetCardBorder");
                        emptyBox.Child = BindRes(new TextBlock
                        {
                            Text = "Bu tarihte kaydedilmiş oyun, günlük notu veya tamamlanan görev bulunmuyor.",
                            FontSize = 11.5,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            TextWrapping = TextWrapping.Wrap
                        }, TextBlock.ForegroundProperty, "AppTextMuted");
                        gamesListPanel.Children.Add(emptyBox);
                    }
                    else
                    {
                        gamesListPanel.Children.Add(BindRes(new TextBlock
                        {
                            Text = "Bu tarihte kaydedilmiş bir oyun bulunmuyor.",
                            FontSize = 10.5,
                            Margin = new Thickness(2, 2, 2, 0)
                        }, TextBlock.ForegroundProperty, "AppTextMuted"));
                    }
                }
                else
                {
                    entries.Sort((a, b) => b.Value.CompareTo(a.Value));
                    int maxSec = Math.Max(1, entries[0].Value);
                    int denomTotal = Math.Max(1, Math.Max(gm, trackedSum));
                    txtGamesBadge.Text = hasCompletedTodos
                        ? string.Format("{0} oyun • {1} görev", entries.Count, dayCompletedTodos.Count)
                        : (entries.Count + " oyun");

                    for (int gi = 0; gi < entries.Count; gi++)
                    {
                        var gItem = entries[gi];
                        int pct = (int)Math.Round((gItem.Value * 100.0) / denomTotal);
                        Border rowCard = BindRes(BindRes(new Border
                        {
                            CornerRadius = new CornerRadius(8),
                            BorderThickness = new Thickness(1),
                            Padding = new Thickness(10, 7, 10, 7),
                            Margin = new Thickness(0, 0, 0, 6)
                        }, Border.BackgroundProperty, "SetCardBg"), Border.BorderBrushProperty, "SetCardBorder");
                        StackPanel rs = new StackPanel();
                        Grid topLine = new Grid();
                        topLine.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        topLine.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        topLine.Children.Add(BindRes(new TextBlock
                        {
                            Text = "🎮 " + gItem.Key,
                            FontSize = 11.5,
                            FontWeight = FontWeights.SemiBold,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        }, TextBlock.ForegroundProperty, "AppTextPrimary"));
                        TextBlock durTb = BindRes(new TextBlock
                        {
                            Text = string.Format("{0}  (%{1})", FormatDurationTurkish(gItem.Value), pct),
                            FontSize = 11,
                            FontWeight = FontWeights.Bold,
                            Margin = new Thickness(8, 0, 0, 0)
                        }, TextBlock.ForegroundProperty, "AppTextSecondary");
                        Grid.SetColumn(durTb, 1);
                        topLine.Children.Add(durTb);
                        rs.Children.Add(topLine);

                        Border track = BindRes(new Border
                        {
                            Height = 4,
                            CornerRadius = new CornerRadius(2),
                            Margin = new Thickness(0, 5, 0, 0),
                            HorizontalAlignment = HorizontalAlignment.Stretch
                        }, Border.BackgroundProperty, "AppTrackBg");
                        Border fill = new Border
                        {
                            Height = 4,
                            CornerRadius = new CornerRadius(2),
                            Background = HexBrush(timerGameColorHex),
                            HorizontalAlignment = HorizontalAlignment.Left,
                            Width = Math.Max(6.0, 290.0 * (gItem.Value / (double)maxSec))
                        };
                        track.Child = fill;
                        rs.Children.Add(track);
                        rowCard.Child = rs;
                        gamesListPanel.Children.Add(rowCard);
                    }
                }
            };

            // Build 52-week interactive heatmap strip inside detailCanvas
            string[] shortMonths = { "", "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
            DateTime today = DateTime.Today;
            int todayDow = ((int)today.DayOfWeek + 6) % 7;
            DateTime curMonday = today.AddDays(-todayDow);
            const int weeks = 52;
            double cellSz = 10.0;
            double pitchX = 616.0 / (weeks - 1);
            DateTime startMonday = curMonday.AddDays(-(weeks - 1) * 7);
            int lastMonthLbl = -1;
            double lastLblX = -100;

            for (int w = 0; w < weeks; w++)
            {
                DateTime colMonday = startMonday.AddDays(w * 7);
                double x = Math.Round(w * pitchX);
                int mLblIdx = -1;
                for (int d = 0; d < 7; d++)
                {
                    DateTime dt = colMonday.AddDays(d);
                    if (dt > today) break;
                    if (dt.Day <= 7 && dt.Month != lastMonthLbl)
                    {
                        mLblIdx = dt.Month;
                        break;
                    }
                }
                if (w == 0 && mLblIdx < 0) mLblIdx = colMonday.Month;
                if (mLblIdx > 0 && (x - lastLblX) >= 32 && x <= 600)
                {
                    lastMonthLbl = mLblIdx;
                    lastLblX = x;
                    TextBlock mLbl = BindRes(new TextBlock { Text = shortMonths[mLblIdx], FontSize = 9.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextMuted");
                    Canvas.SetLeft(mLbl, x);
                    Canvas.SetTop(mLbl, 0);
                    detailCanvas.Children.Add(mLbl);
                }

                for (int r = 0; r < 7; r++)
                {
                    DateTime cDate = colMonday.AddDays(r).Date;
                    if (cDate > today) continue;
                    Border c = new Border
                    {
                        Width = cellSz,
                        Height = cellSz,
                        CornerRadius = new CornerRadius(2.2),
                        Cursor = Cursors.Hand,
                        Tag = cDate,
                        ToolTip = ""
                    };
                    c.ToolTipOpening += OnHeatmapCellToolTipOpening;
                    c.MouseLeftButtonDown += (s, e) =>
                    {
                        selectedDate = cDate;
                        renderSelectedDay();
                        e.Handled = true;
                    };
                    detailCells.Add(c);
                    Canvas.SetLeft(c, x);
                    Canvas.SetTop(c, 16.0 + r * 12.2);
                    detailCanvas.Children.Add(c);
                }
            }

            refreshTimerDetailedViewAction = renderSelectedDay;
            renderSelectedDay();

            // Manual Time Entry Modal Overlay
            int manualAddCategory = 0; // 0 = Ders, 1 = İş, 2 = Oyun, 3 = PC Açık (Default)
            Border manualAddOverlay = new Border
            {
                Visibility = Visibility.Collapsed,
                Background = HexBrush("#B80B0B0E"),
                CornerRadius = new CornerRadius(11)
            };
            Panel.SetZIndex(manualAddOverlay, 25);

            Border manualModalCard = new Border
            {
                Width = 415,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                CornerRadius = new CornerRadius(13),
                BorderThickness = new Thickness(1.4),
                Padding = new Thickness(16, 14, 16, 14)
            };
            manualModalCard.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            manualModalCard.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            manualModalCard.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 20, Opacity = 0.8 };

            StackPanel mStack = new StackPanel();
            Grid mHdr = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            mHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            mHdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel mTitles = new StackPanel();
            mTitles.Children.Add(BindRes(new TextBlock { Text = "➕ Manuel Süre Ekle", FontSize = 13.5, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            TextBlock txtManualDateSub = BindRes(new TextBlock { Text = "", FontSize = 10.5, Margin = new Thickness(0, 1, 0, 0) }, TextBlock.ForegroundProperty, "AppTextMuted");
            mTitles.Children.Add(txtManualDateSub);
            Grid.SetColumn(mTitles, 0);
            mHdr.Children.Add(mTitles);

            Button btnCloseManual = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Kapat"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnCloseManual.Padding = new Thickness(7, 2, 7, 2);
            btnCloseManual.VerticalAlignment = VerticalAlignment.Top;
            btnCloseManual.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnCloseManual.Click += (s, e) => manualAddOverlay.Visibility = Visibility.Collapsed;
            Grid.SetColumn(btnCloseManual, 1);
            mHdr.Children.Add(btnCloseManual);
            mStack.Children.Add(mHdr);

            UniformGrid catSwitch = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 10) };
            Button btnCatStudy = CreateStretchSettingsButton("Transparent", "Transparent", "Ders kategorisine ekle");
            btnCatStudy.Margin = new Thickness(0, 0, 2, 0);
            btnCatStudy.Padding = new Thickness(4, 6, 4, 6);
            TextBlock lblCatStudy = new TextBlock { Text = "📚 Ders", FontSize = 10.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            btnCatStudy.Content = lblCatStudy;

            Button btnCatWork = CreateStretchSettingsButton("Transparent", "Transparent", "İş kategorisine ekle");
            btnCatWork.Margin = new Thickness(2, 0, 2, 0);
            btnCatWork.Padding = new Thickness(4, 6, 4, 6);
            TextBlock lblCatWork = new TextBlock { Text = "💼 İş", FontSize = 10.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            btnCatWork.Content = lblCatWork;

            Button btnCatGame = CreateStretchSettingsButton("Transparent", "Transparent", "Oyun kategorisine ekle");
            btnCatGame.Margin = new Thickness(2, 0, 2, 0);
            btnCatGame.Padding = new Thickness(4, 6, 4, 6);
            TextBlock lblCatGame = new TextBlock { Text = "🎮 Oyun", FontSize = 10.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            btnCatGame.Content = lblCatGame;

            Button btnCatPc = CreateStretchSettingsButton("Transparent", "Transparent", "Default PC açık kalma süresine ekle");
            btnCatPc.Margin = new Thickness(2, 0, 0, 0);
            btnCatPc.Padding = new Thickness(4, 6, 4, 6);
            TextBlock lblCatPc = new TextBlock { Text = "🖥 PC Açık", FontSize = 10.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            btnCatPc.Content = lblCatPc;

            catSwitch.Children.Add(btnCatStudy);
            catSwitch.Children.Add(btnCatWork);
            catSwitch.Children.Add(btnCatGame);
            catSwitch.Children.Add(btnCatPc);
            mStack.Children.Add(catSwitch);

            StackPanel gameNamePanel = new StackPanel { Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 10) };
            gameNamePanel.Children.Add(BindRes(new TextBlock { Text = "Oyun Adı (isteğe bağlı)", FontSize = 10.5, Margin = new Thickness(0, 0, 0, 4) }, TextBlock.ForegroundProperty, "AppTextMuted"));
            TextBox txtManualGameName = new TextBox
            {
                Text = "",
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 11.5,
                ToolTip = "Örn: VALORANT, Fortnite, Xero (boş bırakılırsa Manuel Oyun sayılır)"
            };
            txtManualGameName.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtManualGameName.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtManualGameName.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            txtManualGameName.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            gameNamePanel.Children.Add(txtManualGameName);
            mStack.Children.Add(gameNamePanel);

            Action syncCatUi = () =>
            {
                Brush activeCatBg = SoftThemeBrush(34, 34, 42, 0.24, 245);
                btnCatStudy.Background = manualAddCategory == 0 ? activeCatBg : GetAppBrush("SetInputBg", Brushes.Transparent);
                if (manualAddCategory == 0) btnCatStudy.BorderBrush = HexBrush(timerStudyColorHex); else btnCatStudy.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
                lblCatStudy.SetResourceReference(TextBlock.ForegroundProperty, manualAddCategory == 0 ? "AppTextPrimary" : "AppTextMuted");

                btnCatWork.Background = manualAddCategory == 1 ? activeCatBg : GetAppBrush("SetInputBg", Brushes.Transparent);
                if (manualAddCategory == 1) btnCatWork.BorderBrush = HexBrush(timerWorkColorHex); else btnCatWork.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
                lblCatWork.SetResourceReference(TextBlock.ForegroundProperty, manualAddCategory == 1 ? "AppTextPrimary" : "AppTextMuted");

                btnCatGame.Background = manualAddCategory == 2 ? activeCatBg : GetAppBrush("SetInputBg", Brushes.Transparent);
                if (manualAddCategory == 2) btnCatGame.BorderBrush = HexBrush(timerGameColorHex); else btnCatGame.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
                lblCatGame.SetResourceReference(TextBlock.ForegroundProperty, manualAddCategory == 2 ? "AppTextPrimary" : "AppTextMuted");

                btnCatPc.Background = manualAddCategory == 3 ? activeCatBg : GetAppBrush("SetInputBg", Brushes.Transparent);
                if (manualAddCategory == 3) btnCatPc.SetResourceReference(Button.BorderBrushProperty, "SetAccentBorder"); else btnCatPc.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
                lblCatPc.SetResourceReference(TextBlock.ForegroundProperty, manualAddCategory == 3 ? "AppTextPrimary" : "AppTextMuted");

                gameNamePanel.Visibility = manualAddCategory == 2 ? Visibility.Visible : Visibility.Collapsed;
            };
            btnCatStudy.Click += (s, e) => { manualAddCategory = 0; syncCatUi(); };
            btnCatWork.Click += (s, e) => { manualAddCategory = 1; syncCatUi(); };
            btnCatGame.Click += (s, e) => { manualAddCategory = 2; syncCatUi(); };
            btnCatPc.Click += (s, e) => { manualAddCategory = 3; syncCatUi(); };

            Grid hmInputs = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hmInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hmInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            hmInputs.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel hCol = new StackPanel();
            hCol.Children.Add(BindRes(new TextBlock { Text = "Saat", FontSize = 10.5, Margin = new Thickness(0, 0, 0, 4) }, TextBlock.ForegroundProperty, "AppTextMuted"));
            TextBox txtManualHours = new TextBox
            {
                Text = "0",
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };
            txtManualHours.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtManualHours.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtManualHours.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            txtManualHours.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            hCol.Children.Add(txtManualHours);
            Grid.SetColumn(hCol, 0);
            hmInputs.Children.Add(hCol);

            StackPanel mCol = new StackPanel();
            mCol.Children.Add(BindRes(new TextBlock { Text = "Dakika", FontSize = 10.5, Margin = new Thickness(0, 0, 0, 4) }, TextBlock.ForegroundProperty, "AppTextMuted"));
            TextBox txtManualMins = new TextBox
            {
                Text = "30",
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };
            txtManualMins.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtManualMins.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtManualMins.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            txtManualMins.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            mCol.Children.Add(txtManualMins);
            Grid.SetColumn(mCol, 2);
            hmInputs.Children.Add(mCol);
            mStack.Children.Add(hmInputs);

            UniformGrid quickChips = new UniformGrid { Columns = 4, Margin = new Thickness(0, 0, 0, 12) };
            int[,] chipVals = { { 0, 15 }, { 0, 30 }, { 1, 0 }, { 2, 0 } };
            string[] chipLbls = { "+15 dk", "+30 dk", "+1s", "+2s" };
            for (int qi = 0; qi < 4; qi++)
            {
                int ch = chipVals[qi, 0];
                int cm = chipVals[qi, 1];
                Button qBtn = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", chipLbls[qi]), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
                qBtn.Padding = new Thickness(4, 4, 4, 4);
                qBtn.Margin = new Thickness(qi == 0 ? 0 : 2, 0, qi == 3 ? 0 : 2, 0);
                qBtn.Content = BindRes(new TextBlock { Text = chipLbls[qi], FontSize = 10, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
                qBtn.Click += (s, e) =>
                {
                    txtManualHours.Text = ch.ToString();
                    txtManualMins.Text = cm.ToString();
                };
                quickChips.Children.Add(qBtn);
            }
            mStack.Children.Add(quickChips);

            Grid footerBtns = new Grid();
            footerBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            footerBtns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });

            Button btnCancelManual = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", "Vazgeç"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
            btnCancelManual.Padding = new Thickness(8, 7, 8, 7);
            btnCancelManual.Content = BindRes(new TextBlock { Text = "İptal", FontSize = 11.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnCancelManual.Click += (s, e) => manualAddOverlay.Visibility = Visibility.Collapsed;
            Grid.SetColumn(btnCancelManual, 0);
            footerBtns.Children.Add(btnCancelManual);

            Button btnConfirmManual = BindRes(BindRes(CreateStretchSettingsButton("Transparent", "Transparent", "Seçili güne süreyi ekle"), Button.BackgroundProperty, "SetActiveBtnBg"), Button.BorderBrushProperty, "SetAccentBorder");
            btnConfirmManual.Padding = new Thickness(8, 7, 8, 7);
            btnConfirmManual.Content = BindRes(new TextBlock { Text = "✓ Ekle", FontSize = 11.5, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnConfirmManual.Click += (s, e) =>
            {
                int hrs = 0, mins = 0;
                if (!int.TryParse(txtManualHours.Text.Trim(), out hrs) || !int.TryParse(txtManualMins.Text.Trim(), out mins) || hrs < 0 || mins < 0)
                {
                    ShowToast("Geçerli bir saat/dakika değeri girin");
                    return;
                }
                int addSec = (hrs * 3600) + (mins * 60);
                if (addSec <= 0 || addSec > 86400)
                {
                    ShowToast("Eklenecek süre 1 dk ile 24 saat arasında olmalıdır");
                    return;
                }
                DailyActivityRecord rec = GetOrCreateActivityRecord(selectedDate);
                if (manualAddCategory == 1)
                {
                    rec.WorkSeconds += addSec;
                }
                else if (manualAddCategory == 2)
                {
                    rec.GameSeconds += addSec;
                    string rawName = txtManualGameName.Text.Trim();
                    string gKey = SanitizeGameKey(string.IsNullOrEmpty(rawName) ? "Manuel Oyun" : rawName);
                    int prevSec;
                    rec.GameBreakdown.TryGetValue(gKey, out prevSec);
                    rec.GameBreakdown[gKey] = prevSec + addSec;
                }
                else if (manualAddCategory == 3)
                {
                    rec.PcSeconds = Math.Min(86400, rec.PcSeconds + addSec);
                }
                else
                {
                    rec.StudySeconds += addSec;
                }
                SaveTimerActivityData();
                if (syncActivityToSite) Task.Run(() => SyncTimerActivityToSiteAsync(true, false));
                renderSelectedDay();
                BuildTimerHeatmapGrid();
                UpdateTimerWidgetUi();
                manualAddOverlay.Visibility = Visibility.Collapsed;
                string catLabel = manualAddCategory == 1 ? "İş" : (manualAddCategory == 2 ? "Oyun" : (manualAddCategory == 3 ? "PC Açık" : "Ders"));
                ShowToast(string.Format("✓ {0} ({1}) eklendi", FormatDurationTurkish(addSec), catLabel));
            };
            Grid.SetColumn(btnConfirmManual, 2);
            footerBtns.Children.Add(btnConfirmManual);
            mStack.Children.Add(footerBtns);

            manualModalCard.Child = mStack;
            manualAddOverlay.Child = manualModalCard;
            manualAddOverlay.MouseLeftButtonDown += (s, e) =>
            {
                if (e.OriginalSource == manualAddOverlay)
                {
                    manualAddOverlay.Visibility = Visibility.Collapsed;
                    e.Handled = true;
                }
            };

            btnManualAdd.Click += (s, e) =>
            {
                string[] trMonthsFull = { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
                string[] trDaysFull = { "Pazar", "Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi" };
                txtManualDateSub.Text = string.Format("{0} {1} {2} {3}", selectedDate.Day, trMonthsFull[selectedDate.Month], selectedDate.Year, trDaysFull[(int)selectedDate.DayOfWeek]);
                syncCatUi();
                manualAddOverlay.Visibility = Visibility.Visible;
                txtManualMins.Focus();
                txtManualMins.SelectAll();
            };

            Grid cardHost = new Grid();
            cardHost.Children.Add(root);
            cardHost.Children.Add(manualAddOverlay);
            outerCard.Child = cardHost;
            timerDetailedWindow.Content = outerCard;
            timerDetailedWindow.Closed += (s, e) =>
            {
                refreshTimerDetailedViewAction = null;
                timerDetailedWindow = null;
            };
            timerDetailedWindow.Show();
        }

        #region To-Do List Widget & Persistence

        private bool todoIsInternalHeightUpdate = false;

        private string GetTodoPriorityColorHex(int priority)
        {
            if (priority == 0) return string.IsNullOrEmpty(todoColorUrgentHex) ? "#EF4444" : todoColorUrgentHex;
            if (priority == 2) return string.IsNullOrEmpty(todoColorSomedayHex) ? "#38BDF8" : todoColorSomedayHex;
            return string.IsNullOrEmpty(todoColorNormalHex) ? "#22C55E" : todoColorNormalHex;
        }

        private string GetTodoPriorityLabel(int priority)
        {
            if (priority == 0) return "Acil";
            if (priority == 2) return "Bi ara yapılacaklar";
            return "Yapılacaklar";
        }

        private static int CompareActiveTodos(TodoItem a, TodoItem b)
        {
            if (a == null && b == null) return 0;
            if (a == null) return -1;
            if (b == null) return 1;
            int p = a.Priority.CompareTo(b.Priority);
            if (p != 0) return p;
            int t = a.CreatedTicks.CompareTo(b.CreatedTicks);
            if (t != 0) return t;
            return string.CompareOrdinal(a.Id ?? "", b.Id ?? "");
        }

        private int GetActiveTodoCount()
        {
            int c = 0;
            for (int i = 0; i < todoItems.Count; i++)
            {
                if (!todoItems[i].IsCompleted) c++;
            }
            return c;
        }

        private void RebuildCompletedTodosIndex()
        {
            completedTodosByDate.Clear();
            for (int i = 0; i < todoItems.Count; i++)
            {
                TodoItem it = todoItems[i];
                if (!it.IsCompleted || it.CompletedTicks <= 0) continue;
                DateTime localDate = new DateTime(it.CompletedTicks, DateTimeKind.Utc).ToLocalTime().Date;
                List<TodoItem> list;
                if (!completedTodosByDate.TryGetValue(localDate, out list))
                {
                    list = new List<TodoItem>();
                    completedTodosByDate[localDate] = list;
                }
                list.Add(it);
            }
            foreach (var kv in completedTodosByDate)
            {
                kv.Value.Sort((a, b) => a.CompletedTicks.CompareTo(b.CompletedTicks));
            }
        }

        private static List<TodoItem> TryParseTodoFile(string path, out bool hasValidHeader)
        {
            hasValidHeader = false;
            List<TodoItem> list = new List<TodoItem>();
            try
            {
                if (!File.Exists(path)) return list;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string trimmed = line.Trim();
                    if (trimmed.StartsWith("#openwidget-todo", StringComparison.OrdinalIgnoreCase))
                    {
                        hasValidHeader = true;
                        continue;
                    }
                    if (trimmed.StartsWith("#")) continue;

                    string[] parts = trimmed.Split('|');
                    if (parts.Length < 6) continue;

                    int priority;
                    long createdTicks;
                    long completedTicks;
                    if (!int.TryParse(parts[1], out priority)) continue;
                    if (!long.TryParse(parts[2], out createdTicks)) continue;
                    bool isCompleted = (parts[3] == "1" || parts[3].Equals("true", StringComparison.OrdinalIgnoreCase));
                    if (!long.TryParse(parts[4], out completedTicks)) completedTicks = 0;

                    string textPayload = parts[5];
                    string decodedText = "";
                    if (textPayload.StartsWith("b64:", StringComparison.Ordinal))
                    {
                        try
                        {
                            byte[] rawBytes = Convert.FromBase64String(textPayload.Substring(4));
                            decodedText = Encoding.UTF8.GetString(rawBytes);
                        }
                        catch { continue; }
                    }
                    else
                    {
                        decodedText = textPayload;
                    }
                    if (string.IsNullOrWhiteSpace(decodedText)) continue;

                    TodoItem item = new TodoItem
                    {
                        Id = string.IsNullOrEmpty(parts[0]) ? Guid.NewGuid().ToString("N") : parts[0],
                        Priority = Math.Max(0, Math.Min(2, priority)),
                        CreatedTicks = createdTicks,
                        IsCompleted = isCompleted,
                        CompletedTicks = isCompleted ? completedTicks : 0,
                        Text = decodedText.Trim()
                    };
                    list.Add(item);
                    hasValidHeader = true;
                }
            }
            catch { }
            return list;
        }

        private void LoadTodoItems()
        {
            try
            {
                todoDataFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "todo_items.dat");
                todoItems.Clear();
                completedTodosByDate.Clear();
                lastSavedTodoPayload = null;

                bool pValid, bValid, tValid;
                List<TodoItem> primary = TryParseTodoFile(todoDataFilePath, out pValid);
                List<TodoItem> backup = TryParseTodoFile(todoDataFilePath + ".bak", out bValid);
                List<TodoItem> temp = TryParseTodoFile(todoDataFilePath + ".tmp", out tValid);

                bool needsRepairSave = false;
                if (pValid)
                {
                    todoItems.AddRange(primary);
                }
                else if (bValid)
                {
                    todoItems.AddRange(backup);
                    needsRepairSave = true;
                }
                else if (tValid)
                {
                    todoItems.AddRange(temp);
                    needsRepairSave = true;
                }

                RebuildCompletedTodosIndex();
                if (needsRepairSave)
                {
                    SaveTodoItems();
                }
            }
            catch { }
        }

        private void SaveTodoItems()
        {
            try
            {
                if (string.IsNullOrEmpty(todoDataFilePath))
                    todoDataFilePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "todo_items.dat");

                StringBuilder sb = new StringBuilder(256 + todoItems.Count * 96);
                sb.AppendLine("#openwidget-todo-v1");
                for (int i = 0; i < todoItems.Count; i++)
                {
                    TodoItem it = todoItems[i];
                    if (it == null || string.IsNullOrWhiteSpace(it.Text)) continue;
                    string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(it.Text.Trim()));
                    sb.Append(string.IsNullOrEmpty(it.Id) ? Guid.NewGuid().ToString("N") : it.Id)
                      .Append('|').Append(Math.Max(0, Math.Min(2, it.Priority)))
                      .Append('|').Append(it.CreatedTicks)
                      .Append('|').Append(it.IsCompleted ? '1' : '0')
                      .Append('|').Append(it.IsCompleted ? it.CompletedTicks : 0L)
                      .Append("|b64:").Append(b64)
                      .AppendLine();
                }

                string payload = sb.ToString();
                if (string.Equals(payload, lastSavedTodoPayload, StringComparison.Ordinal)) return;
                WriteAllTextAtomic(todoDataFilePath, payload, new UTF8Encoding(false));
                lastSavedTodoPayload = payload;
            }
            catch { }
        }

        private void NotifyTodoDataChanged(bool checkVisibility)
        {
            RebuildCompletedTodosIndex();
            SaveTodoItems();
            RebuildTodoWidgetList();
            if (checkVisibility) UpdateTodoWidgetVisibility();
            if (refreshTodoEditorAction != null) refreshTodoEditorAction();
            if (refreshTimerDetailedViewAction != null) refreshTimerDetailedViewAction();
        }

        private void AddTodoItem(string text, int priority)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            TodoItem item = new TodoItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Text = text.Trim(),
                Priority = Math.Max(0, Math.Min(2, priority)),
                CreatedTicks = DateTime.UtcNow.Ticks,
                IsCompleted = false,
                CompletedTicks = 0
            };
            todoItems.Add(item);
            NotifyTodoDataChanged(true);
            ShowToast(string.Format("✓ Eklendi ({0}): {1}", GetTodoPriorityLabel(item.Priority), TruncateTodoToastText(item.Text)));
        }

        private void UpdateTodoItem(TodoItem item, string newText, int newPriority)
        {
            if (item == null || string.IsNullOrWhiteSpace(newText)) return;
            item.Text = newText.Trim();
            item.Priority = Math.Max(0, Math.Min(2, newPriority));
            NotifyTodoDataChanged(true);
            ShowToast("✎ Görev güncellendi");
        }

        private void CompleteTodoItem(TodoItem item)
        {
            if (item == null || item.IsCompleted) return;
            item.IsCompleted = true;
            item.CompletedTicks = DateTime.UtcNow.Ticks;
            NotifyTodoDataChanged(true);
            ShowToast("✓ Tamamlandı: " + TruncateTodoToastText(item.Text));
        }

        private void UncompleteTodoItem(TodoItem item)
        {
            if (item == null || !item.IsCompleted) return;
            item.IsCompleted = false;
            item.CompletedTicks = 0;
            NotifyTodoDataChanged(true);
            ShowToast("↩ Geri alındı: " + TruncateTodoToastText(item.Text));
        }

        private void DeleteTodoItem(TodoItem item)
        {
            if (item == null) return;
            todoItems.Remove(item);
            NotifyTodoDataChanged(true);
            ShowToast("🗑 Görev silindi");
        }

        private static string TruncateTodoToastText(string text)
        {
            string s = (text ?? "").Trim().Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
            if (s.Length > 34) return s.Substring(0, 31) + "...";
            return s;
        }

        private void ShowTimerQuickAddMenu(UIElement target)
        {
            if (target == null) return;
            if (timerQuickAddPopup == null)
            {
                timerQuickAddPopup = new Popup
                {
                    AllowsTransparency = true,
                    StaysOpen = false,
                    Placement = PlacementMode.Bottom,
                    VerticalOffset = 4
                };
            }

            Border menuCard = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = SoftThemeBrush(20, 20, 25, 0.15, 246),
                BorderBrush = HexBrush(accentColorHex),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6),
                Margin = new Thickness(4)
            };
            menuCard.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 12, Opacity = 0.65 };

            StackPanel stack = new StackPanel { MinWidth = 175 };

            Button btnAddTodo = CreateStretchSettingsButton("Transparent", "Transparent", "Öncelikli yeni yapılacak görev ekle");
            btnAddTodo.SetResourceReference(Button.BackgroundProperty, "SetActiveBtnBg");
            btnAddTodo.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnAddTodo.Padding = new Thickness(9, 6, 9, 6);
            btnAddTodo.Margin = new Thickness(0, 0, 0, 4);
            btnAddTodo.HorizontalContentAlignment = HorizontalAlignment.Left;
            btnAddTodo.Content = BindRes(new TextBlock { Text = "✓ Yeni Görev Ekle (To-Do)", FontSize = 11, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            btnAddTodo.Click += (s, e) =>
            {
                timerQuickAddPopup.IsOpen = false;
                OpenTodoEditorWindow(null, 0);
            };
            stack.Children.Add(btnAddTodo);

            Button btnAddJournal = CreateStretchSettingsButton("Transparent", "Transparent", "Bugün için günlük notu ekle / düzenle");
            btnAddJournal.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnAddJournal.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnAddJournal.Padding = new Thickness(9, 6, 9, 6);
            btnAddJournal.HorizontalContentAlignment = HorizontalAlignment.Left;
            btnAddJournal.Content = BindRes(new TextBlock { Text = "📝 Bugüne Günlük Notu", FontSize = 11, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnAddJournal.Click += (s, e) =>
            {
                timerQuickAddPopup.IsOpen = false;
                OpenDailyJournalWindow(DateTime.Today);
            };
            stack.Children.Add(btnAddJournal);

            menuCard.Child = stack;
            timerQuickAddPopup.PlacementTarget = target;
            timerQuickAddPopup.Child = menuCard;
            timerQuickAddPopup.IsOpen = true;
        }

        private void InitializeTodoWidget()
        {
            if (todoWindow != null) return;

            LoadTodoItems();

            todoWindow = new Window
            {
                Title = "OpenWidget • Yapılacaklar",
                MinWidth = 240,
                MinHeight = 114,
                Width = savedTodoWidth,
                Height = savedTodoHeight,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = isDraggable ? ResizeMode.CanResize : ResizeMode.NoResize,
                ShowInTaskbar = false,
                Topmost = false,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TryApplyWindowIcon(todoWindow);
            TextOptions.SetTextFormattingMode(todoWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(todoWindow, TextRenderingMode.ClearType);
            RenderOptions.SetClearTypeHint(todoWindow, ClearTypeHint.Enabled);

            if (IsPositionWithinVirtualDesktop(savedTodoLeft, savedTodoTop, savedTodoWidth, savedTodoHeight))
            {
                todoWindow.Left = savedTodoLeft;
                todoWindow.Top = savedTodoTop;
            }
            else
            {
                Rect workArea = GetWindowMonitorWorkArea(this);
                double baseLeft = !double.IsNaN(savedCalLeft) ? (savedCalLeft - savedTodoWidth - 10) : (this.Left - savedTodoWidth - 10);
                if (baseLeft < workArea.Left + 10) baseLeft = workArea.Left + 14;
                double baseTop = !double.IsNaN(savedCalTop) ? savedCalTop : this.Top;
                if (baseTop + savedTodoHeight > workArea.Bottom - 10)
                    baseTop = Math.Max(workArea.Top + 14, workArea.Bottom - savedTodoHeight - 14);
                todoWindow.Left = baseLeft;
                todoWindow.Top = baseTop;
                savedTodoLeft = todoWindow.Left;
                savedTodoTop = todoWindow.Top;
            }

            todoWindowChrome = new WindowChrome
            {
                CaptionHeight = 0,
                CornerRadius = new CornerRadius(0),
                GlassFrameThickness = new Thickness(0),
                NonClientFrameEdges = NonClientFrameEdges.None,
                ResizeBorderThickness = isDraggable ? new Thickness(8) : new Thickness(0)
            };
            WindowChrome.SetWindowChrome(todoWindow, todoWindowChrome);

            todoWindow.SizeChanged += (s, e) =>
            {
                if (todoWindow.ActualWidth >= 240 && todoWindow.ActualHeight >= 114)
                {
                    if (e.HeightChanged && isDraggable && !todoIsInternalHeightUpdate && isTodoWindowInitialized)
                    {
                        todoUserResizedHeight = true;
                    }
                    savedTodoWidth = todoWindow.ActualWidth;
                    savedTodoHeight = todoWindow.ActualHeight;
                    SaveSettingsDebounced();
                }
            };

            todoWindow.PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (!isDraggable) return;
                DependencyObject dep = e.OriginalSource as DependencyObject;
                while (dep != null && dep != todoWindow)
                {
                    if (dep is ButtonBase || dep is Slider || dep is Thumb || dep is TextBox || dep is ScrollBar)
                        return;
                    if (dep is FrameworkElement)
                    {
                        FrameworkElement fe = (FrameworkElement)dep;
                        if (fe.Tag != null && fe.Tag.ToString() == "Interactive") return;
                    }
                    dep = VisualTreeHelper.GetParent(dep);
                }
                try
                {
                    IntPtr thwnd = cachedTodoHwnd != IntPtr.Zero ? cachedTodoHwnd : new WindowInteropHelper(todoWindow).Handle;
                    ReleaseCapture();
                    SendMessage(thwnd, WM_NCLBUTTONDOWN, (IntPtr)HT_CAPTION, IntPtr.Zero);
                    savedTodoLeft = todoWindow.Left;
                    savedTodoTop = todoWindow.Top;
                    SaveSettingsDebounced();
                    e.Handled = true;
                }
                catch { }
            };

            todoWindow.LocationChanged += (s, e) =>
            {
                if (isTodoWindowInitialized && !double.IsNaN(todoWindow.Left) && !double.IsNaN(todoWindow.Top) && todoWindow.Left > -10000 && todoWindow.Top > -10000)
                {
                    savedTodoLeft = todoWindow.Left;
                    savedTodoTop = todoWindow.Top;
                    SaveSettingsDebounced();
                }
            };

            todoWindow.Loaded += (s, e) =>
            {
                IntPtr thwnd = new WindowInteropHelper(todoWindow).Handle;
                cachedTodoHwnd = thwnd;
                int exStyle = GetWindowLong(thwnd, GWL_EXSTYLE);
                SetWindowLong(thwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
                AttachToDesktopShell(thwnd);
                HwndSource src = HwndSource.FromHwnd(thwnd);
                if (src != null) src.AddHook(WndProc);
                isTodoWindowInitialized = true;
                FitTodoHeightToContent();
            };

            todoWindow.StateChanged += (s, e) =>
            {
                if (todoWindow.WindowState == WindowState.Minimized)
                    todoWindow.WindowState = WindowState.Normal;
            };

            BuildTodoWidgetUi();
            ApplyTodoWidgetTheme();
            RebuildTodoWidgetList();
            UpdateTodoWidgetVisibility();
        }

        private void BuildTodoWidgetUi()
        {
            todoOuterBorder = new Border
            {
                CornerRadius = new CornerRadius(16),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(2),
                Padding = new Thickness(13, 10, 13, 10)
            };

            Grid rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(BindRes(new TextBlock
            {
                Text = "✓ Yapılacaklar",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));

            Border badgeBg = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = SoftThemeBrush(30, 30, 36, 0.16, 230),
                BorderBrush = SoftThemeBrush(60, 60, 70, 0.28, 200),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 1, 6, 1),
                VerticalAlignment = VerticalAlignment.Center
            };
            todoBadgeBg = badgeBg;
            txtTodoCountBadge = BindRes(new TextBlock
            {
                Text = "0",
                FontSize = 9.5,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, "AppAccentFg");
            badgeBg.Child = txtTodoCountBadge;
            titleStack.Children.Add(badgeBg);
            Grid.SetColumn(titleStack, 0);
            hdr.Children.Add(titleStack);

            StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Tag = "Interactive" };

            Button btnTodoQuickAdd = CreateStyledIconButton("Transparent", "Transparent", "Yeni Görev Ekle");
            btnTodoQuickAdd.Width = 22;
            btnTodoQuickAdd.Height = 22;
            btnTodoQuickAdd.Margin = new Thickness(0, 0, 3, 0);
            themedSubButtons.Add(btnTodoQuickAdd);
            btnTodoQuickAdd.Content = BindRes(new TextBlock { Text = "+", FontSize = 13, FontWeight = FontWeights.Bold, Margin = new Thickness(0, -2, 0, 0) }, TextBlock.ForegroundProperty, "AppAccentFg");
            btnTodoQuickAdd.Click += (s, e) => OpenTodoEditorWindow(null, 0);
            rightBtns.Children.Add(btnTodoQuickAdd);

            Button btnTodoHistory = CreateStyledIconButton("Transparent", "Transparent", "Tamamlanan Görev Geçmişi");
            btnTodoHistory.Width = 22;
            btnTodoHistory.Height = 22;
            btnTodoHistory.Margin = new Thickness(0, 0, 3, 0);
            themedSubButtons.Add(btnTodoHistory);
            btnTodoHistory.Content = BindRes(new TextBlock { Text = "🕒", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnTodoHistory.Click += (s, e) => OpenTodoEditorWindow(null, 1);
            rightBtns.Children.Add(btnTodoHistory);

            btnTodoLockDrag = CreateStyledIconButton("Transparent", "Transparent", "Sabit / Taşınabilir Modu Değiştir");
            btnTodoLockDrag.Width = 22;
            btnTodoLockDrag.Height = 22;
            btnTodoLockDrag.Click += (s, e) => ToggleDraggableMode();
            rightBtns.Children.Add(btnTodoLockDrag);

            Grid.SetColumn(rightBtns, 1);
            hdr.Children.Add(rightBtns);
            Grid.SetRow(hdr, 0);
            rootGrid.Children.Add(hdr);

            // Scrollable List Host
            todoListScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                Tag = "Interactive"
            };
            ApplyThinDarkScrollBarStyle(todoListScroll);
            todoListPanel = new StackPanel { Orientation = Orientation.Vertical };
            todoListScroll.Content = todoListPanel;
            Grid.SetRow(todoListScroll, 1);
            rootGrid.Children.Add(todoListScroll);

            todoResizeGrip = new Border
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, -8, -4),
                Visibility = isDraggable ? Visibility.Visible : Visibility.Collapsed,
                Child = BindRes(new TextBlock { Text = "◢", FontSize = 9 }, TextBlock.ForegroundProperty, "AppAccentFg")
            };
            Grid.SetRow(todoResizeGrip, 1);
            rootGrid.Children.Add(todoResizeGrip);

            todoOuterBorder.Child = rootGrid;
            todoWindow.Content = todoOuterBorder;
            UpdateDraggableButtonUi();
        }

        private void ApplyTodoWidgetTheme()
        {
            if (todoOuterBorder == null) return;
            try
            {
                Color accent = ParseColor(accentColorHex);
                Color surf = GetSurfaceTintColor();
                byte mainAlpha = (byte)Math.Round((bgOpacityPercent / 100.0) * 255.0);
                Color darkTop = BlendColors(Color.FromRgb(18, 18, 21), surf, 0.11, mainAlpha);
                Color darkBottom = BlendColors(Color.FromRgb(23, 23, 27), surf, 0.16, mainAlpha);
                Color outerBorderCol = BlendColors(Color.FromRgb(54, 54, 62), accent, 0.42, 220);

                LinearGradientBrush grad = new LinearGradientBrush(darkTop, darkBottom, new Point(0, 0), new Point(0, 1));
                grad.Freeze();
                todoOuterBorder.Background = grad;

                SolidColorBrush ob = new SolidColorBrush(outerBorderCol);
                ob.Freeze();
                todoOuterBorder.BorderBrush = ob;

                if (todoBadgeBg != null)
                {
                    todoBadgeBg.Background = SoftThemeBrush(30, 30, 36, 0.16, 230);
                    todoBadgeBg.BorderBrush = SoftThemeBrush(60, 60, 70, 0.28, 200);
                }
                if (todoListScroll != null) ApplyThinDarkScrollBarStyle(todoListScroll);
                RebuildTodoWidgetList();
            }
            catch { }
        }

        private void UpdateTodoWidgetVisibility()
        {
            if (todoWindow == null) return;
            int activeCount = GetActiveTodoCount();
            bool shouldShow = (todoWidgetMode == 1) || (todoWidgetMode == 0 && activeCount > 0);
            if (shouldShow)
            {
                if (todoWindow.Visibility != Visibility.Visible)
                {
                    todoWindow.Show();
                    if (cachedTodoHwnd != IntPtr.Zero)
                        SendWidgetToDesktopBottom(cachedTodoHwnd);
                }
                FitTodoHeightToContent();
            }
            else
            {
                if (todoWindow.Visibility == Visibility.Visible)
                {
                    todoWindow.Hide();
                }
            }
        }

        private void FitTodoHeightToContent()
        {
            if (todoWindow == null || todoListPanel == null || todoWindow.Visibility != Visibility.Visible) return;
            if (todoUserResizedHeight) return;

            todoWindow.Dispatcher.BeginInvoke(new Action(() =>
            {
                try
                {
                    if (todoWindow == null || todoListPanel == null || todoWindow.Visibility != Visibility.Visible) return;
                    double innerW = Math.Max(180.0, todoWindow.Width - 32.0);
                    todoListPanel.Measure(new Size(innerW, double.PositiveInfinity));
                    double desired = 60.0 + todoListPanel.DesiredSize.Height;
                    double clamped = Math.Max(114.0, Math.Min(420.0, Math.Ceiling(desired)));
                    if (Math.Abs(todoWindow.Height - clamped) >= 2.0)
                    {
                        todoIsInternalHeightUpdate = true;
                        todoWindow.Height = clamped;
                        todoIsInternalHeightUpdate = false;
                        savedTodoHeight = clamped;
                    }
                }
                catch { todoIsInternalHeightUpdate = false; }
            }), DispatcherPriority.Loaded);
        }

        private void RebuildTodoWidgetList()
        {
            if (todoListPanel == null) return;
            try
            {
                todoListPanel.Children.Clear();

                List<TodoItem> active = new List<TodoItem>();
                for (int i = 0; i < todoItems.Count; i++)
                {
                    if (!todoItems[i].IsCompleted) active.Add(todoItems[i]);
                }
                active.Sort(CompareActiveTodos);

                if (txtTodoCountBadge != null)
                {
                    txtTodoCountBadge.Text = active.Count.ToString();
                }

                if (active.Count == 0)
                {
                    Border emptyCard = new Border
                    {
                        CornerRadius = new CornerRadius(9),
                        Background = SoftThemeBrush(26, 26, 31, 0.12, 130),
                        BorderBrush = SoftThemeBrush(56, 56, 65, 0.28, 175),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(10, 12, 10, 12),
                        Tag = "Interactive"
                    };
                    todoEmptyCard = emptyCard;
                    Grid eg = new Grid();
                    eg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    eg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    eg.Children.Add(BindRes(new TextBlock
                    {
                        Text = "Her şey tamam ✓",
                        FontSize = 11.5,
                        VerticalAlignment = VerticalAlignment.Center
                    }, TextBlock.ForegroundProperty, "AppTextMuted"));
                    Button btnEmptyAdd = CreateStyledIconButton("Transparent", "Transparent", "Yeni görev ekle");
                    btnEmptyAdd.Background = SoftAccentBrush(34, 34, 42, 0.30, 235);
                    btnEmptyAdd.SetResourceReference(Button.BorderBrushProperty, "SetAccentBorder");
                    btnEmptyAdd.Padding = new Thickness(9, 4, 9, 4);
                    btnEmptyAdd.Content = BindRes(new TextBlock { Text = "+ Görev", FontSize = 10.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextPrimary");
                    btnEmptyAdd.Click += (s, e) => OpenTodoEditorWindow(null, 0);
                    Grid.SetColumn(btnEmptyAdd, 1);
                    eg.Children.Add(btnEmptyAdd);
                    emptyCard.Child = eg;
                    todoListPanel.Children.Add(emptyCard);
                    FitTodoHeightToContent();
                    return;
                }

                byte cardAlpha = (byte)Math.Round((Math.Min(100, Math.Max(40, bgOpacityPercent * 0.78)) / 100.0) * 255.0);
                for (int i = 0; i < active.Count; i++)
                {
                    TodoItem item = active[i];
                    string priHex = GetTodoPriorityColorHex(item.Priority);
                    Color priCol = ParseColor(priHex);
                    string priLabel = GetTodoPriorityLabel(item.Priority);
                    string createdStr = item.CreatedTicks > 0
                        ? new DateTime(item.CreatedTicks, DateTimeKind.Utc).ToLocalTime().ToString("dd MMM HH:mm")
                        : "";

                    Border rowCard = new Border
                    {
                        CornerRadius = new CornerRadius(9),
                        Background = new SolidColorBrush(BlendColors(Color.FromRgb(26, 26, 32), priCol, 0.14, cardAlpha)),
                        BorderBrush = new SolidColorBrush(BlendColors(Color.FromRgb(56, 56, 65), priCol, 0.42, 185)),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(8, 7, 7, 7),
                        Margin = new Thickness(0, 0, 0, i == active.Count - 1 ? 0 : 6),
                        ToolTip = string.Format("{0} • Eklendi: {1}", priLabel, createdStr)
                    };

                    Grid rowGrid = new Grid();
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Priority bar
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Check circle
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Text
                    rowGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Edit/Delete

                    SolidColorBrush priBrush = new SolidColorBrush(priCol);
                    priBrush.Freeze();

                    Border priStripe = new Border
                    {
                        Width = 3.5,
                        MinHeight = 18,
                        CornerRadius = new CornerRadius(2),
                        Background = priBrush,
                        Margin = new Thickness(0, 1, 7, 1)
                    };
                    Grid.SetColumn(priStripe, 0);
                    rowGrid.Children.Add(priStripe);

                    // Circular Check Button
                    Brush chkIdleBg = SoftThemeBrush(20, 20, 25, 0.10, 240);
                    Button btnDone = new Button
                    {
                        Width = 18,
                        Height = 18,
                        Margin = new Thickness(0, 1, 8, 0),
                        VerticalAlignment = VerticalAlignment.Top,
                        Cursor = Cursors.Hand,
                        Background = chkIdleBg,
                        BorderBrush = priBrush,
                        BorderThickness = new Thickness(1.5),
                        ToolTip = "Tamamlandı olarak işaretle",
                        Tag = "Interactive"
                    };
                    ControlTemplate chkTpl = new ControlTemplate(typeof(Button));
                    FrameworkElementFactory bdFact = new FrameworkElementFactory(typeof(Border));
                    bdFact.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
                    bdFact.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                    bdFact.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
                    bdFact.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
                    FrameworkElementFactory cpFact = new FrameworkElementFactory(typeof(ContentPresenter));
                    cpFact.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                    cpFact.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
                    bdFact.AppendChild(cpFact);
                    chkTpl.VisualTree = bdFact;
                    btnDone.Template = chkTpl;

                    TextBlock chkGlyph = new TextBlock
                    {
                        Text = "",
                        Foreground = Brushes.White,
                        FontSize = 10,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(0, -1, 0, 0)
                    };
                    btnDone.Content = chkGlyph;
                    btnDone.MouseEnter += (s, e) =>
                    {
                        btnDone.Background = priBrush;
                        chkGlyph.Text = "✓";
                    };
                    btnDone.MouseLeave += (s, e) =>
                    {
                        btnDone.Background = chkIdleBg;
                        chkGlyph.Text = "";
                    };
                    btnDone.Click += (s, e) => CompleteTodoItem(item);
                    Grid.SetColumn(btnDone, 1);
                    rowGrid.Children.Add(btnDone);

                    // Task Text (double click opens edit)
                    TextBlock txtTask = BindRes(new TextBlock
                    {
                        Text = item.Text ?? "",
                        FontSize = 11.5,
                        FontWeight = FontWeights.Medium,
                        TextWrapping = TextWrapping.Wrap,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 4, 0)
                    }, TextBlock.ForegroundProperty, "AppTextPrimary");
                    Grid.SetColumn(txtTask, 2);
                    rowGrid.Children.Add(txtTask);

                    // Action Buttons (Edit & Delete)
                    StackPanel actBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top, Tag = "Interactive" };
                    Button btnEdit = CreateStyledIconButton("Transparent", "Transparent", "Görevi düzenle");
                    btnEdit.Width = 19;
                    btnEdit.Height = 19;
                    btnEdit.Padding = new Thickness(0);
                    btnEdit.Content = BindRes(new TextBlock { Text = "✎", FontSize = 10.5 }, TextBlock.ForegroundProperty, "AppTextMuted");
                    btnEdit.Click += (s, e) => OpenTodoEditorWindow(item, 0);
                    actBtns.Children.Add(btnEdit);

                    Button btnDel = CreateStyledIconButton("Transparent", "Transparent", "Görevi sil");
                    btnDel.Width = 19;
                    btnDel.Height = 19;
                    btnDel.Padding = new Thickness(0);
                    btnDel.Content = BindRes(new TextBlock { Text = "✕", FontSize = 10 }, TextBlock.ForegroundProperty, "AppTextMuted");
                    btnDel.Click += (s, e) => DeleteTodoItem(item);
                    actBtns.Children.Add(btnDel);

                    Grid.SetColumn(actBtns, 3);
                    rowGrid.Children.Add(actBtns);

                    rowCard.Child = rowGrid;
                    todoListPanel.Children.Add(rowCard);
                }

                FitTodoHeightToContent();
            }
            catch { }
        }

        private void OpenTodoEditorWindow(TodoItem editItem, int initialTab)
        {
            if (todoEditorWindow != null)
            {
                try { todoEditorWindow.Close(); } catch { }
                todoEditorWindow = null;
            }

            bool isEditMode = (editItem != null);
            int activeTab = (isEditMode ? 0 : Math.Max(0, Math.Min(1, initialTab)));
            int selectedPriority = isEditMode ? editItem.Priority : 1; // Default: Yapılacaklar (Yeşil)

            todoEditorWindow = new Window
            {
                Title = isEditMode ? "Görevi Düzenle" : "Yapılacaklar (To-Do List)",
                Width = 455,
                Height = 395,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                WindowStyle = WindowStyle.None,
                AllowsTransparency = true,
                Background = Brushes.Transparent,
                ResizeMode = ResizeMode.NoResize,
                Topmost = true,
                UseLayoutRounding = true,
                SnapsToDevicePixels = true,
                FontFamily = new FontFamily("Segoe UI")
            };
            TextOptions.SetTextFormattingMode(todoEditorWindow, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(todoEditorWindow, TextRenderingMode.ClearType);
            TryApplyWindowIcon(todoEditorWindow);
            PopulateSettingsThemeResources(todoEditorWindow);

            Border card = new Border
            {
                CornerRadius = new CornerRadius(15),
                BorderThickness = new Thickness(1.5),
                Padding = new Thickness(16, 14, 16, 14),
                Margin = new Thickness(8)
            };
            card.SetResourceReference(Border.BackgroundProperty, "SetWindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "SetAccentBorder");
            card.Effect = new DropShadowEffect { Color = Colors.Black, BlurRadius = 16, Opacity = 0.72 };

            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Header
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Tab bar
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body

            // Draggable Header
            Grid hdr = new Grid { Margin = new Thickness(0, 0, 0, 10), Background = Brushes.Transparent, Cursor = Cursors.SizeAll };
            hdr.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { todoEditorWindow.DragMove(); } catch { }
                }
            };
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hdr.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel hdrLeft = new StackPanel();
            hdrLeft.Children.Add(BindRes(new TextBlock
            {
                Text = isEditMode ? "✎ Görevi Düzenle" : "✓ Yapılacaklar (To-Do)",
                FontSize = 14.5,
                FontWeight = FontWeights.Bold
            }, TextBlock.ForegroundProperty, "AppTextPrimary"));
            hdrLeft.Children.Add(BindRes(new TextBlock
            {
                Text = "Öncelik sırasına göre düzenli listele ve tamamlananları arşivle",
                FontSize = 10.5,
                Margin = new Thickness(0, 1, 0, 0)
            }, TextBlock.ForegroundProperty, "AppTextMuted"));
            Grid.SetColumn(hdrLeft, 0);
            hdr.Children.Add(hdrLeft);

            Button btnClose = CreateStyledIconButton("Transparent", "Transparent", "Kapat (Esc)");
            btnClose.Padding = new Thickness(9, 4, 9, 4);
            btnClose.VerticalAlignment = VerticalAlignment.Top;
            btnClose.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnClose.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnClose.Content = BindRes(new TextBlock { Text = "✕", FontSize = 11.5 }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnClose.Click += (s, e) => todoEditorWindow.Close();
            Grid.SetColumn(btnClose, 1);
            hdr.Children.Add(btnClose);
            Grid.SetRow(hdr, 0);
            root.Children.Add(hdr);

            // Top Tab Switcher
            UniformGrid tabBar = new UniformGrid { Columns = isEditMode ? 1 : 2, Margin = new Thickness(0, 0, 0, 10) };
            Button btnTabEdit = CreateStretchSettingsButton("Transparent", "Transparent", "Yeni görev ekle");
            btnTabEdit.Padding = new Thickness(8, 6, 8, 6);
            btnTabEdit.Margin = new Thickness(0, 0, isEditMode ? 0 : 4, 0);
            TextBlock tbTabEdit = new TextBlock { Text = isEditMode ? "✎ Görevi Düzenle" : "➕ Görev Ekle", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            btnTabEdit.Content = tbTabEdit;
            tabBar.Children.Add(btnTabEdit);

            Button btnTabHistory = CreateStretchSettingsButton("Transparent", "Transparent", "Tamamlanan görev geçmişi ve geri alma");
            btnTabHistory.Padding = new Thickness(8, 6, 8, 6);
            btnTabHistory.Margin = new Thickness(4, 0, 0, 0);
            TextBlock tbTabHistory = new TextBlock { Text = "✅ Tamamlananlar", FontSize = 11, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center };
            btnTabHistory.Content = tbTabHistory;
            if (!isEditMode) tabBar.Children.Add(btnTabHistory);
            Grid.SetRow(tabBar, 1);
            root.Children.Add(tabBar);

            Grid bodyHost = new Grid();
            Grid.SetRow(bodyHost, 2);
            root.Children.Add(bodyHost);

            // ==========================================
            // TAB 0: ADD / EDIT FORM
            // ==========================================
            Grid formPanel = new Grid();
            formPanel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            formPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            StackPanel formFields = new StackPanel();
            formFields.Children.Add(BindRes(new TextBlock
            {
                Text = "Yapılacak Görev",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 5)
            }, TextBlock.ForegroundProperty, "AppTextSecondary"));

            Grid txtHost = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            TextBox txtTaskInput = new TextBox
            {
                Text = isEditMode ? (editItem.Text ?? "") : "",
                Height = 68,
                AcceptsReturn = false,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Top
            };
            txtTaskInput.SetResourceReference(TextBox.ForegroundProperty, "AppTextPrimary");
            txtTaskInput.SetResourceReference(TextBox.CaretBrushProperty, "AppAccentFg");
            txtTaskInput.SetResourceReference(TextBox.BackgroundProperty, "SetInputBg");
            txtTaskInput.SetResourceReference(TextBox.BorderBrushProperty, "SetBtnBorder");
            TextBlock txtPlaceholder = BindRes(new TextBlock
            {
                Text = "Ne yapman gerekiyor? (Enter ile kaydet, Esc ile kapat)",
                FontSize = 11.5,
                Margin = new Thickness(12, 9, 12, 9),
                IsHitTestVisible = false,
                TextWrapping = TextWrapping.Wrap,
                Visibility = string.IsNullOrEmpty(txtTaskInput.Text) ? Visibility.Visible : Visibility.Collapsed
            }, TextBlock.ForegroundProperty, "AppTextDim");
            txtTaskInput.TextChanged += (s, e) =>
            {
                txtPlaceholder.Visibility = string.IsNullOrEmpty(txtTaskInput.Text) ? Visibility.Visible : Visibility.Collapsed;
            };
            txtHost.Children.Add(txtTaskInput);
            txtHost.Children.Add(txtPlaceholder);
            formFields.Children.Add(txtHost);

            formFields.Children.Add(BindRes(new TextBlock
            {
                Text = "Önemlilik Derecesi",
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            }, TextBlock.ForegroundProperty, "AppTextSecondary"));

            UniformGrid priGrid = new UniformGrid { Columns = 3, Margin = new Thickness(0, 0, 0, 8) };
            Button[] priBtns = new Button[3];
            Border[] priDots = new Border[3];
            TextBlock[] priTitles = new TextBlock[3];
            string[] priSubs = { "En üstte", "Standart", "Alt sırada" };
            for (int pi = 0; pi < 3; pi++)
            {
                int idx = pi;
                Button pb = new Button
                {
                    Cursor = Cursors.Hand,
                    Margin = new Thickness(pi == 0 ? 0 : 4, 0, pi == 2 ? 0 : 4, 0),
                    Padding = new Thickness(8, 8, 8, 8),
                    BorderThickness = new Thickness(1.3)
                };
                ControlTemplate ptpl = new ControlTemplate(typeof(Button));
                FrameworkElementFactory pbd = new FrameworkElementFactory(typeof(Border));
                pbd.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
                pbd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
                pbd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Button.BorderBrushProperty));
                pbd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Button.BorderThicknessProperty));
                pbd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Button.PaddingProperty));
                FrameworkElementFactory pcp = new FrameworkElementFactory(typeof(ContentPresenter));
                pbd.AppendChild(pcp);
                ptpl.VisualTree = pbd;
                pb.Template = ptpl;

                StackPanel ps = new StackPanel();
                StackPanel topLine = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Border dot = new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(4.5), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
                TextBlock pTitle = new TextBlock { Text = GetTodoPriorityLabel(idx), FontSize = 11, FontWeight = FontWeights.Bold, TextTrimming = TextTrimming.CharacterEllipsis };
                topLine.Children.Add(dot);
                topLine.Children.Add(pTitle);
                ps.Children.Add(topLine);
                ps.Children.Add(BindRes(new TextBlock { Text = priSubs[idx], FontSize = 9.5, Margin = new Thickness(15, 2, 0, 0) }, TextBlock.ForegroundProperty, "AppTextMuted"));

                pb.Content = ps;
                priDots[pi] = dot;
                priTitles[pi] = pTitle;
                priBtns[pi] = pb;
                priGrid.Children.Add(pb);
            }
            formFields.Children.Add(priGrid);
            Grid.SetRow(formFields, 0);
            formPanel.Children.Add(formFields);

            Action syncPrioritySelectorUi = () =>
            {
                for (int pi = 0; pi < 3; pi++)
                {
                    string hex = GetTodoPriorityColorHex(pi);
                    Color pc = ParseColor(hex);
                    bool sel = (selectedPriority == pi);
                    SolidColorBrush dotBr = new SolidColorBrush(pc);
                    dotBr.Freeze();
                    priDots[pi].Background = dotBr;
                    priBtns[pi].Background = new SolidColorBrush(BlendColors(Color.FromRgb(24, 24, 30), pc, sel ? 0.25 : 0.06, 240));
                    priBtns[pi].BorderBrush = sel ? dotBr : SoftThemeBrush(58, 58, 68, 0.28, 200);
                    priTitles[pi].SetResourceReference(TextBlock.ForegroundProperty, sel ? "AppTextPrimary" : "AppTextSecondary");
                }
            };
            for (int pi = 0; pi < 3; pi++)
            {
                int idx = pi;
                priBtns[pi].Click += (s, e) =>
                {
                    selectedPriority = idx;
                    syncPrioritySelectorUi();
                    txtTaskInput.Focus();
                };
            }
            syncPrioritySelectorUi();

            // Footer buttons
            Grid formFooter = new Grid();
            formFooter.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            formFooter.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            formFooter.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            formFooter.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Button btnDel = CreateStyledIconButton("#2A181B", "#7F1D1D", "Görevi sil");
            btnDel.Padding = new Thickness(10, 6, 10, 6);
            btnDel.Visibility = isEditMode ? Visibility.Visible : Visibility.Collapsed;
            btnDel.Content = new TextBlock { Text = "🗑 Sil", Foreground = HexBrush("#FCA5A5"), FontSize = 11, FontWeight = FontWeights.SemiBold };
            btnDel.Click += (s, e) =>
            {
                if (editItem != null) DeleteTodoItem(editItem);
                try { todoEditorWindow.Close(); } catch { }
            };
            Grid.SetColumn(btnDel, 0);
            formFooter.Children.Add(btnDel);

            Button btnCancel = CreateStyledIconButton("Transparent", "Transparent", "İptal");
            btnCancel.Padding = new Thickness(12, 6, 12, 6);
            btnCancel.Margin = new Thickness(0, 0, 8, 0);
            btnCancel.SetResourceReference(Button.BackgroundProperty, "SetBtnBg");
            btnCancel.SetResourceReference(Button.BorderBrushProperty, "SetBtnBorder");
            btnCancel.Content = BindRes(new TextBlock { Text = "İptal", FontSize = 11.5, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextSecondary");
            btnCancel.Click += (s, e) => todoEditorWindow.Close();
            Grid.SetColumn(btnCancel, 2);
            formFooter.Children.Add(btnCancel);

            Button btnSave = CreateStyledIconButton("Transparent", "Transparent", "Görevi kaydet (Enter)");
            btnSave.Padding = new Thickness(14, 6, 14, 6);
            btnSave.SetResourceReference(Button.BackgroundProperty, "SetActiveBtnBg");
            btnSave.SetResourceReference(Button.BorderBrushProperty, "SetAccentBorder");
            btnSave.Content = BindRes(new TextBlock { Text = isEditMode ? "✓ Güncelle" : "✓ Ekle", FontSize = 11.5, FontWeight = FontWeights.Bold }, TextBlock.ForegroundProperty, "AppTextPrimary");
            Grid.SetColumn(btnSave, 3);
            formFooter.Children.Add(btnSave);

            Action commitTodo = () =>
            {
                string val = txtTaskInput.Text == null ? "" : txtTaskInput.Text.Trim();
                if (string.IsNullOrEmpty(val))
                {
                    ShowToast("Lütfen bir görev açıklaması yazın");
                    txtTaskInput.Focus();
                    return;
                }
                if (isEditMode)
                {
                    UpdateTodoItem(editItem, val, selectedPriority);
                }
                else
                {
                    AddTodoItem(val, selectedPriority);
                }
                try { todoEditorWindow.Close(); } catch { }
            };
            btnSave.Click += (s, e) => commitTodo();

            Grid.SetRow(formFooter, 1);
            formPanel.Children.Add(formFooter);

            // ==========================================
            // TAB 1: COMPLETED HISTORY + UNDO
            // ==========================================
            ScrollViewer histScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                PanningMode = PanningMode.VerticalOnly,
                Padding = new Thickness(0, 0, 4, 0)
            };
            ApplyThinDarkScrollBarStyle(histScroll);
            StackPanel histListPanel = new StackPanel();
            histScroll.Content = histListPanel;

            Action rebuildHistoryList = () =>
            {
                List<TodoItem> completed = new List<TodoItem>();
                for (int i = 0; i < todoItems.Count; i++)
                {
                    if (todoItems[i].IsCompleted) completed.Add(todoItems[i]);
                }
                completed.Sort((a, b) => b.CompletedTicks.CompareTo(a.CompletedTicks));

                tbTabHistory.Text = string.Format("✅ Tamamlananlar ({0})", completed.Count);
                histListPanel.Children.Clear();

                if (completed.Count == 0)
                {
                    Border emptyBox = BindRes(BindRes(new Border
                    {
                        CornerRadius = new CornerRadius(9),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(14, 24, 14, 24),
                        Margin = new Thickness(0, 8, 0, 0)
                    }, Border.BackgroundProperty, "SetInputBg"), Border.BorderBrushProperty, "SetCardBorder");
                    emptyBox.Child = BindRes(new TextBlock
                    {
                        Text = "Henüz tamamlanmış görev bulunmuyor.",
                        FontSize = 11.5,
                        HorizontalAlignment = HorizontalAlignment.Center
                    }, TextBlock.ForegroundProperty, "AppTextMuted");
                    histListPanel.Children.Add(emptyBox);
                    return;
                }

                string[] trMonthsShort = { "", "Oca", "Şub", "Mar", "Nis", "May", "Haz", "Tem", "Ağu", "Eyl", "Eki", "Kas", "Ara" };
                for (int i = 0; i < completed.Count; i++)
                {
                    TodoItem cItem = completed[i];
                    string priHex = GetTodoPriorityColorHex(cItem.Priority);
                    Color priCol = ParseColor(priHex);
                    DateTime compLocal = cItem.CompletedTicks > 0
                        ? new DateTime(cItem.CompletedTicks, DateTimeKind.Utc).ToLocalTime()
                        : DateTime.Now;
                    string compStr = string.Format("{0} {1} {2} • {3:HH:mm}", compLocal.Day, trMonthsShort[compLocal.Month], compLocal.Year, compLocal);

                    Border row = new Border
                    {
                        CornerRadius = new CornerRadius(9),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(10, 7, 8, 7),
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    row.SetResourceReference(Border.BackgroundProperty, "SetCardBg");
                    row.SetResourceReference(Border.BorderBrushProperty, "SetCardBorder");
                    Grid rg = new Grid();
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    Border dot = new Border
                    {
                        Width = 8,
                        Height = 8,
                        CornerRadius = new CornerRadius(4),
                        Background = new SolidColorBrush(priCol),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 8, 0),
                        ToolTip = GetTodoPriorityLabel(cItem.Priority)
                    };
                    Grid.SetColumn(dot, 0);
                    rg.Children.Add(dot);

                    StackPanel textCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                    textCol.Children.Add(BindRes(new TextBlock
                    {
                        Text = cItem.Text ?? "",
                        FontSize = 11.5,
                        TextWrapping = TextWrapping.Wrap
                    }, TextBlock.ForegroundProperty, "AppTextPrimary"));
                    textCol.Children.Add(BindRes(new TextBlock
                    {
                        Text = string.Format("{0} • {1}", GetTodoPriorityLabel(cItem.Priority), compStr),
                        FontSize = 9.5,
                        Margin = new Thickness(0, 2, 0, 0)
                    }, TextBlock.ForegroundProperty, "AppTextMuted"));
                    Grid.SetColumn(textCol, 1);
                    rg.Children.Add(textCol);

                    StackPanel hBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                    Button btnUndo = BindRes(BindRes(CreateStyledIconButton("Transparent", "Transparent", "Görevi tekrar aktif listeye al"), Button.BackgroundProperty, "SetBtnBg"), Button.BorderBrushProperty, "SetBtnBorder");
                    btnUndo.Padding = new Thickness(7, 3, 7, 3);
                    btnUndo.Margin = new Thickness(0, 0, 4, 0);
                    btnUndo.Content = BindRes(new TextBlock { Text = "↩ Geri Al", FontSize = 10, FontWeight = FontWeights.SemiBold }, TextBlock.ForegroundProperty, "AppTextPrimary");
                    btnUndo.Click += (s, e) => UncompleteTodoItem(cItem);
                    hBtns.Children.Add(btnUndo);

                    Button btnDelHist = CreateStyledIconButton("#2A181B", "#52252A", "Geçmişten kalıcı sil");
                    btnDelHist.Width = 22;
                    btnDelHist.Height = 22;
                    btnDelHist.Content = new TextBlock { Text = "✕", Foreground = HexBrush("#FCA5A5"), FontSize = 10 };
                    btnDelHist.Click += (s, e) => DeleteTodoItem(cItem);
                    hBtns.Children.Add(btnDelHist);

                    Grid.SetColumn(hBtns, 2);
                    rg.Children.Add(hBtns);

                    row.Child = rg;
                    histListPanel.Children.Add(row);
                }
            };

            bodyHost.Children.Add(formPanel);
            bodyHost.Children.Add(histScroll);

            Action syncTabUi = () =>
            {
                bool onForm = (activeTab == 0);
                formPanel.Visibility = onForm ? Visibility.Visible : Visibility.Collapsed;
                histScroll.Visibility = onForm ? Visibility.Collapsed : Visibility.Visible;

                btnTabEdit.SetResourceReference(Button.BackgroundProperty, onForm ? "SetActiveBtnBg" : "SetInputBg");
                btnTabEdit.SetResourceReference(Button.BorderBrushProperty, onForm ? "SetAccentBorder" : "SetBtnBorder");
                tbTabEdit.SetResourceReference(TextBlock.ForegroundProperty, onForm ? "AppTextPrimary" : "AppTextMuted");

                btnTabHistory.SetResourceReference(Button.BackgroundProperty, !onForm ? "SetActiveBtnBg" : "SetInputBg");
                btnTabHistory.SetResourceReference(Button.BorderBrushProperty, !onForm ? "SetAccentBorder" : "SetBtnBorder");
                tbTabHistory.SetResourceReference(TextBlock.ForegroundProperty, !onForm ? "AppTextPrimary" : "AppTextMuted");

                if (onForm)
                {
                    txtTaskInput.Focus();
                    txtTaskInput.CaretIndex = txtTaskInput.Text.Length;
                }
            };

            btnTabEdit.Click += (s, e) => { activeTab = 0; syncTabUi(); };
            btnTabHistory.Click += (s, e) => { activeTab = 1; rebuildHistoryList(); syncTabUi(); };

            refreshTodoEditorAction = () =>
            {
                syncPrioritySelectorUi();
                rebuildHistoryList();
            };

            todoEditorWindow.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    todoEditorWindow.Close();
                    e.Handled = true;
                }
                else if (e.Key == Key.Enter && activeTab == 0)
                {
                    commitTodo();
                    e.Handled = true;
                }
            };

            card.Child = root;
            todoEditorWindow.Content = card;
            todoEditorWindow.Closed += (s, e) =>
            {
                refreshTodoEditorAction = null;
                todoEditorWindow = null;
            };

            rebuildHistoryList();
            syncTabUi();
            todoEditorWindow.Show();
            todoEditorWindow.Activate();
            if (activeTab == 0)
            {
                txtTaskInput.Focus();
                txtTaskInput.CaretIndex = txtTaskInput.Text.Length;
            }
        }

        #endregion
    }
}
