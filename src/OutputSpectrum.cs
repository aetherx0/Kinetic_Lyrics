using System;
using System.Runtime.InteropServices;
using System.Threading;

// Capture the default speakers in shared WASAPI loopback mode. No microphone is opened.
internal sealed class OutputSpectrum
{
    volatile bool running;
    double[] latest;
    internal double[] TakeLatest() { return Interlocked.Exchange(ref latest, null); }
    internal void Start()
    {
        if (running) return;
        running = true;
        var thread = new Thread(Run) { IsBackground = true, Name = "Speaker spectrum" };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }
    internal void Stop() { running = false; }
    void Run()
    {
        while (running) {
            try { Capture(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
            if (running) Thread.Sleep(2000);
        }
    }
    static void Release(object item) { if (item != null) Marshal.ReleaseComObject(item); }
    void Capture()
    {
        IDevices devices = null;
        IDevice device = null;
        IClient client = null;
        ICapture capture = null;
        IntPtr format = IntPtr.Zero;
        try
        {
            devices = (IDevices)new DeviceEnumerator();
            devices.GetDefaultAudioEndpoint(0, 1, out device);
            Guid iid = typeof(IClient).GUID;
            object obj;
            device.Activate(ref iid, 23, IntPtr.Zero, out obj);
            client = (IClient)obj;
            client.GetMixFormat(out format);
            int type = (ushort)Marshal.ReadInt16(format, 0);
            int channels = Marshal.ReadInt16(format, 2), rate = Marshal.ReadInt32(format, 4);
            int stride = Marshal.ReadInt16(format, 12), bits = Marshal.ReadInt16(format, 14);
            if (type == 65534) type = Marshal.ReadInt32(format, 24);
            bool floats = type == 3 && bits == 32;
            if (!floats && !(type == 1 && (bits == 16 || bits == 24 || bits == 32)))
                throw new NotSupportedException("Unsupported speaker sample format.");
            client.Initialize(0, 0x20000, 1000000, 0, format, IntPtr.Zero);
            iid = typeof(ICapture).GUID;
            client.GetService(ref iid, out obj);
            capture = (ICapture)obj;
            var ring = new float[1024];
            var spectrum = new Analyzer(rate, ring.Length);
            byte[] buffer = new byte[0];
            int cursor = 0;
            client.Start();
            while (running)
            {
                Thread.Sleep(45);
                uint size;
                capture.GetNextPacketSize(out size);
                bool received = size != 0;
                while (size != 0 && running)
                {
                    IntPtr data;
                    uint frames, flags;
                    ulong deviceTime, qpc;
                    capture.GetBuffer(out data, out frames, out flags, out deviceTime, out qpc);
                    try {
                        int bytes = checked((int)frames * stride);
                        if (bytes > buffer.Length) buffer = new byte[bytes];
                        bool silent = (flags & 2) != 0;
                        if (!silent) Marshal.Copy(data, buffer, 0, bytes);
                        for (int p = 0; p < bytes; p += stride) {
                            double sum = 0;
                            if (!silent) for (int ch = 0; ch < channels; ch++) {
                                int at = p + ch * (bits / 8);
                                if (floats) sum += BitConverter.ToSingle(buffer, at);
                                else if (bits == 16) sum += BitConverter.ToInt16(buffer, at) / 32768.0;
                                else if (bits == 32) sum += BitConverter.ToInt32(buffer, at) / 2147483648.0;
                                else sum += ((buffer[at] << 8) | (buffer[at+1] << 16) | (buffer[at+2] << 24)) / 2147483648.0;
                            }
                            ring[cursor] = (float)(sum / channels);
                            cursor = (cursor + 1) % ring.Length;
                        }
                    } finally { capture.ReleaseBuffer(frames); }
                    capture.GetNextPacketSize(out size);
                }
                Interlocked.Exchange(ref latest, received ? spectrum.Measure(ring, cursor) : new double[64]);
            }
            client.Stop();
        }
        finally {
            if (format != IntPtr.Zero) Marshal.FreeCoTaskMem(format);
            Release(capture); Release(client); Release(device); Release(devices);
        }
    }
    // Goertzel filters on a Hann window, logarithmically spaced from bass to treble.
    internal sealed class Analyzer
    {
        readonly double[] weights, coefficients = new double[64], samples;
        internal Analyzer(int rate, int length)
        {
            weights = new double[length]; samples = new double[length];
            for (int n = 0; n < length; n++) weights[n] = .5 - .5 * Math.Cos(2 * Math.PI * n / (length - 1));
            for (int i = 0; i < coefficients.Length; i++) {
                var hz = 40 * Math.Pow(Math.Min(16000, rate * .45) / 40, i / 63.0);
                coefficients[i] = 2 * Math.Cos(2 * Math.PI * hz / rate);
            }
        }
        internal double[] Measure(float[] ring, int cursor)
        {
            var bins = new double[64];
            for (int n = 0; n < samples.Length; n++) samples[n] = ring[(cursor+n) % ring.Length] * weights[n];
            for (int k = 0; k < bins.Length; k++) {
                double a = 0, b = 0, c = coefficients[k];
                foreach (double value in samples) { var next = value + c*a - b; b = a; a = next; }
                bins[k] = Math.Min(1, 4 * Math.Sqrt(Math.Max(0, a*a + b*b - c*a*b)) / samples.Length);
            }
            return bins;
        }
    }
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class DeviceEnumerator {}
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void EnumAudioEndpoints(); void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice {
        void Activate(ref Guid iid, uint context, IntPtr args, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }
    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IClient {
        void Initialize(int mode, uint flags, long duration, long period, IntPtr format, IntPtr session);
        void GetBufferSize(); void GetStreamLatency(); void GetCurrentPadding(); void IsFormatSupported();
        void GetMixFormat(out IntPtr format); void GetDevicePeriod(); void Start(); void Stop();
        void Reset(); void SetEventHandle();
        void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }
    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICapture {
        void GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong position, out ulong time);
        void ReleaseBuffer(uint frames); void GetNextPacketSize(out uint frames);
    }
}
