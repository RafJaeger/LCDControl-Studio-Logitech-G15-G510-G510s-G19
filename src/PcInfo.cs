using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LCDControlStudio
{
    internal struct SensorReading
    {
        public string Name;
        public string Units;
        public float Value;
        public float Min;
        public float Max;
    }

    /// <summary>
    /// Informações do PC. Usa o Windows quando dá e o MSI Afterburner (memória compartilhada MAHM)
    /// para o que o Windows não informa: clocks, ventoinhas, energia, VRAM, frametime, temperaturas...
    /// Tudo é lido em segundo plano, 1x por segundo.
    /// </summary>
    internal static class PcInfo
    {
        private static readonly object sync = new object();
        private static Dictionary<string, SensorReading> sensors = new Dictionary<string, SensorReading>(StringComparer.OrdinalIgnoreCase);
        private static DateTime lastRead = DateTime.MinValue;
        private static int pending;

        private static string cpuName;
        private static string gpuName;
        private static float cpuBaseMhz;
        private static PerformanceCounter diskTime;
        private static PerformanceCounter diskRead;
        private static PerformanceCounter diskWrite;
        private static PerformanceCounter cpuFreqPercent;
        private static float diskPercent, diskReadMb, diskWriteMb, cpuMhz;
        private static int processCount;
        private static string localIp = "";
        private static int started;

        public static void Start()
        {
            if (Interlocked.Exchange(ref started, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    {
                        if (key != null)
                        {
                            cpuName = CleanName(Convert.ToString(key.GetValue("ProcessorNameString")));
                            object mhz = key.GetValue("~MHz");
                            if (mhz != null) cpuBaseMhz = Convert.ToSingle(mhz);
                        }
                    }
                }
                catch { }
                try
                {
                    using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))
                    {
                        foreach (ManagementObject item in searcher.Get())
                        {
                            string name = Convert.ToString(item["Name"]);
                            if (string.IsNullOrEmpty(name) || name.IndexOf("Basic", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                            gpuName = CleanName(name);
                            break;
                        }
                    }
                }
                catch { }
                try { diskTime = new PerformanceCounter("PhysicalDisk", "% Disk Time", "_Total"); diskTime.NextValue(); } catch { }
                try { diskRead = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total"); diskRead.NextValue(); } catch { }
                try { diskWrite = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total"); diskWrite.NextValue(); } catch { }
                try { cpuFreqPercent = new PerformanceCounter("Processor Information", "% Processor Performance", "_Total"); cpuFreqPercent.NextValue(); } catch { }
            });
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string n = name.Replace("(R)", "").Replace("(TM)", "").Replace("(tm)", "").Replace("CPU", "").Replace("NVIDIA ", "").Replace("GeForce ", "").Replace("AMD ", "").Replace("Radeon ", "Radeon ");
            int at = n.IndexOf(" @");
            if (at > 0) n = n.Substring(0, at);
            while (n.Contains("  ")) n = n.Replace("  ", " ");
            return n.Trim();
        }

        /// <summary>Atualiza tudo em segundo plano (chamado pelo timer da tela).</summary>
        public static void Poll()
        {
            Start();
            if ((DateTime.UtcNow - lastRead).TotalMilliseconds < 1000) return;
            if (Interlocked.CompareExchange(ref pending, 1, 0) != 0) return;
            lastRead = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Dictionary<string, SensorReading> read = ReadAfterburner();
                    lock (sync) sensors = read;
                    try { if (diskTime != null) diskPercent = Math.Min(100, diskTime.NextValue()); } catch { }
                    try { if (diskRead != null) diskReadMb = diskRead.NextValue() / 1048576f; } catch { }
                    try { if (diskWrite != null) diskWriteMb = diskWrite.NextValue() / 1048576f; } catch { }
                    try { if (cpuFreqPercent != null && cpuBaseMhz > 0) cpuMhz = cpuBaseMhz * cpuFreqPercent.NextValue() / 100f; } catch { }
                    try { processCount = Process.GetProcesses().Length; } catch { }
                    try { localIp = ReadLocalIp(); } catch { }
                }
                finally
                {
                    Interlocked.Exchange(ref pending, 0);
                }
            });
        }

        // ------------------------------------------------------------------
        // MSI Afterburner (MAHMSharedMemory)
        // ------------------------------------------------------------------
        private static Dictionary<string, SensorReading> ReadAfterburner()
        {
            Dictionary<string, SensorReading> result = new Dictionary<string, SensorReading>(StringComparer.OrdinalIgnoreCase);
            foreach (string mapName in new[] { "MAHMSharedMemory", @"Global\MAHMSharedMemory" })
            {
                try
                {
                    using (MemoryMappedFile memory = MemoryMappedFile.OpenExisting(mapName))
                    using (MemoryMappedViewAccessor view = memory.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
                    {
                        int signature = view.ReadInt32(0);
                        if (signature != 0x4D48414D && signature != 0x4D41484D) continue;
                        int headerSize = view.ReadInt32(8);
                        int entryCount = view.ReadInt32(12);
                        int entrySize = view.ReadInt32(16);
                        if (headerSize <= 0 || entryCount <= 0 || entryCount > 512 || entrySize < 1312) continue;
                        for (int i = 0; i < entryCount; i++)
                        {
                            long offset = headerSize + (long)i * entrySize;
                            if (offset + 1312 > view.Capacity) break;
                            string name = ReadAnsi(view, offset, 260);
                            if (string.IsNullOrWhiteSpace(name)) continue;
                            SensorReading s = new SensorReading
                            {
                                Name = name,
                                Units = ReadAnsi(view, offset + 260, 260),
                                Value = view.ReadSingle(offset + 1300),
                                Min = view.ReadSingle(offset + 1304),
                                Max = view.ReadSingle(offset + 1308)
                            };
                            if (float.IsNaN(s.Value) || float.IsInfinity(s.Value) || Math.Abs(s.Value) > 1e7f) continue;
                            string key = name;
                            int dup = 2;
                            while (result.ContainsKey(key)) key = name + " #" + dup++;
                            s.Name = key;
                            result[key] = s;
                        }
                        if (result.Count > 0) return result;
                    }
                }
                catch
                {
                }
            }
            return result;
        }

        private static string ReadAnsi(MemoryMappedViewAccessor view, long offset, int length)
        {
            byte[] bytes = new byte[length];
            view.ReadArray(offset, bytes, 0, length);
            int end = Array.IndexOf(bytes, (byte)0);
            if (end < 0) end = length;
            return Encoding.Default.GetString(bytes, 0, end).Trim();
        }

        public static bool AfterburnerRunning
        {
            get { lock (sync) return sensors.Count > 0; }
        }

        public static string[] SensorNames()
        {
            lock (sync) return sensors.Keys.OrderBy(k => k).ToArray();
        }

        public static bool TryGet(string name, out SensorReading reading)
        {
            lock (sync) return sensors.TryGetValue(name ?? "", out reading);
        }

        /// <summary>Procura o primeiro sensor cujo nome contém algum dos termos (ex.: "Core clock").</summary>
        public static bool Find(out SensorReading reading, params string[] terms)
        {
            lock (sync)
            {
                foreach (string term in terms)
                {
                    foreach (SensorReading s in sensors.Values)
                    {
                        if (s.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            reading = s;
                            return true;
                        }
                    }
                }
            }
            reading = new SensorReading();
            return false;
        }

        // ------------------------------------------------------------------
        // Windows
        // ------------------------------------------------------------------
        public static string CpuName { get { Start(); return string.IsNullOrEmpty(cpuName) ? "CPU" : cpuName; } }
        public static string GpuName { get { Start(); return string.IsNullOrEmpty(gpuName) ? "GPU" : gpuName; } }
        public static float DiskPercent { get { return diskPercent; } }
        public static float DiskReadMb { get { return diskReadMb; } }
        public static float DiskWriteMb { get { return diskWriteMb; } }
        public static int ProcessCount { get { return processCount; } }
        public static string LocalIp { get { return localIp; } }

        /// <summary>Clock da CPU: Afterburner se tiver, senão calculado pelo Windows.</summary>
        public static float CpuMhz
        {
            get
            {
                SensorReading s;
                if (Find(out s, "CPU clock") && s.Value > 100) return s.Value;
                return cpuMhz;
            }
        }

        public static void RamGb(out float usedGb, out float totalGb)
        {
            usedGb = 0;
            totalGb = 0;
            try
            {
                Microsoft.VisualBasic.Devices.ComputerInfo info = new Microsoft.VisualBasic.Devices.ComputerInfo();
                totalGb = info.TotalPhysicalMemory / 1073741824f;
                usedGb = (info.TotalPhysicalMemory - info.AvailablePhysicalMemory) / 1073741824f;
            }
            catch
            {
            }
        }

        public static float BatteryPercent(out bool charging, out bool hasBattery)
        {
            PowerStatus status = SystemInformation.PowerStatus;
            hasBattery = status.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery && status.BatteryChargeStatus != BatteryChargeStatus.Unknown;
            charging = status.PowerLineStatus == PowerLineStatus.Online;
            return status.BatteryLifePercent * 100f;
        }

        private static string ReadLocalIp()
        {
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (nic.Description.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 || nic.Description.IndexOf("Hyper-V", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                IPInterfaceProperties props = nic.GetIPProperties();
                if (props.GatewayAddresses.Count == 0) continue;
                foreach (UnicastIPAddressInformation address in props.UnicastAddresses)
                {
                    if (address.Address.AddressFamily == AddressFamily.InterNetwork) return address.Address.ToString();
                }
            }
            return "";
        }
    }
}
