using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace DynamicIslandMedia.Services
{
    public sealed class SystemVolumeService : IDisposable
    {
        private const uint CLSCTX_ALL = 0x17;
        private static readonly Guid IID_IAudioEndpointVolume = new("5CDF2C82-841E-4546-9722-0CF74078229A");

        private readonly object _lock = new();
        private readonly Guid _ownEventContext = Guid.NewGuid();
        private IMMDeviceEnumerator? _enumerator;
        private DeviceNotificationClient? _deviceNotificationClient;
        private IMMDevice? _device;
        private string? _cachedDeviceId;
        private IAudioEndpointVolume? _endpointVolume;
        private AudioEndpointVolumeCallback? _volumeCallback;
        private bool _disposed;

        /// <summary>
        /// Fired when system master volume or mute changes externally (Windows Quick Settings,
        /// headset buttons, volume mixer, etc.).
        /// </summary>
        public event Action<int, bool>? ExternalVolumeChanged;

        /// <summary>
        /// Fired silently when the default audio output device switches (e.g. speakers -> headphones)
        /// so the ViewModel stays in sync without popping the HUD unexpectedly.
        /// </summary>
        public event Action<int, bool>? DefaultDeviceVolumeSynced;

        public (int VolumePercent, bool IsMuted, int BoundaryNudge) AdjustMasterVolumeWithFeedback(float delta)
        {
            lock (_lock)
            {
                if (_disposed) return (0, false, 0);

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        IAudioEndpointVolume? volume = EnsureEndpointVolume(verifyActiveDefault: true);
                        if (volume == null) return (0, false, 0);

                        int hr = volume.GetMasterVolumeLevelScalar(out float current);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        int currentPct = Math.Clamp((int)Math.Round(current * 100.0f), 0, 100);
                        int stepPct = (int)Math.Round(delta * 100.0f);
                        if (stepPct == 0 && delta != 0.0f)
                        {
                            stepPct = delta > 0 ? 1 : -1;
                        }

                        int boundaryNudge = 0;
                        if (stepPct < 0 && currentPct <= 0) boundaryNudge = -1;
                        else if (stepPct > 0 && currentPct >= 100) boundaryNudge = 1;

                        int targetPct = Math.Clamp(currentPct + stepPct, 0, 100);
                        float target = targetPct / 100.0f;
                        Guid eventContext = _ownEventContext;

                        if (stepPct != 0)
                        {
                            hr = volume.SetMasterVolumeLevelScalar(target, ref eventContext);
                            if (hr < 0)
                            {
                                ReleaseCachedEndpoint();
                                continue;
                            }
                        }

                        hr = volume.GetMute(out bool isMuted);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        // Match Windows behavior: pressing Volume Up or Volume Down unmutes automatically
                        if (stepPct != 0 && isMuted && targetPct > 0)
                        {
                            hr = volume.SetMute(false, ref eventContext);
                            if (hr >= 0)
                            {
                                isMuted = false;
                            }
                        }

                        return (targetPct, isMuted, boundaryNudge);
                    }
                    catch (COMException ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] COM error on AdjustMasterVolume (attempt {attempt + 1}): 0x{ex.HResult:X8}");
                        ResetAllComObjects();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] AdjustMasterVolume failed: {ex.Message}");
                        ResetAllComObjects();
                        break;
                    }
                }

                return (0, false, 0);
            }
        }

        public (int VolumePercent, bool IsMuted) AdjustMasterVolume(float delta)
        {
            var (percent, isMuted, _) = AdjustMasterVolumeWithFeedback(delta);
            return (percent, isMuted);
        }

        public (int VolumePercent, bool IsMuted) SetMasterVolumeRatio(double ratio)
        {
            lock (_lock)
            {
                if (_disposed) return (0, false);

                int targetPct = Math.Clamp((int)Math.Round(ratio * 100.0), 0, 100);
                float target = targetPct / 100.0f;

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        IAudioEndpointVolume? volume = EnsureEndpointVolume(verifyActiveDefault: true);
                        if (volume == null) return (0, false);

                        Guid eventContext = _ownEventContext;
                        int hr = volume.SetMasterVolumeLevelScalar(target, ref eventContext);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        hr = volume.GetMute(out bool isMuted);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        if (targetPct > 0 && isMuted)
                        {
                            hr = volume.SetMute(false, ref eventContext);
                            if (hr >= 0)
                            {
                                isMuted = false;
                            }
                        }

                        return (targetPct, isMuted);
                    }
                    catch (COMException ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] COM error on SetMasterVolumeRatio (attempt {attempt + 1}): 0x{ex.HResult:X8}");
                        ResetAllComObjects();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] SetMasterVolumeRatio failed: {ex.Message}");
                        ResetAllComObjects();
                        break;
                    }
                }

                return (0, false);
            }
        }

        public (int VolumePercent, bool IsMuted) ToggleMute()
        {
            lock (_lock)
            {
                if (_disposed) return (0, false);

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        IAudioEndpointVolume? volume = EnsureEndpointVolume(verifyActiveDefault: true);
                        if (volume == null) return (0, false);

                        int hr = volume.GetMute(out bool currentMute);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        bool newMute = !currentMute;
                        Guid eventContext = _ownEventContext;
                        hr = volume.SetMute(newMute, ref eventContext);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        hr = volume.GetMasterVolumeLevelScalar(out float level);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        int percent = Math.Clamp((int)Math.Round(level * 100.0f), 0, 100);
                        return (percent, newMute);
                    }
                    catch (COMException ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] COM error on ToggleMute (attempt {attempt + 1}): 0x{ex.HResult:X8}");
                        ResetAllComObjects();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] ToggleMute failed: {ex.Message}");
                        ResetAllComObjects();
                        break;
                    }
                }

                return (0, false);
            }
        }

        public (int VolumePercent, bool IsMuted) GetMasterVolume()
        {
            lock (_lock)
            {
                if (_disposed) return (0, false);

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        IAudioEndpointVolume? volume = EnsureEndpointVolume(verifyActiveDefault: true);
                        if (volume == null) return (0, false);

                        int hr = volume.GetMasterVolumeLevelScalar(out float level);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        hr = volume.GetMute(out bool isMuted);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        int percent = Math.Clamp((int)Math.Round(level * 100.0f), 0, 100);
                        return (percent, isMuted);
                    }
                    catch (COMException ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] COM error on GetMasterVolume (attempt {attempt + 1}): 0x{ex.HResult:X8}");
                        ResetAllComObjects();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] GetMasterVolume failed: {ex.Message}");
                        ResetAllComObjects();
                        break;
                    }
                }

                return (0, false);
            }
        }

        private void EnsureEnumerator()
        {
            if (_enumerator != null) return;

            _enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            _deviceNotificationClient = new DeviceNotificationClient(this);
            try
            {
                _enumerator.RegisterEndpointNotificationCallback(_deviceNotificationClient);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SystemVolumeService] RegisterEndpointNotificationCallback failed: {ex.Message}");
                _deviceNotificationClient = null;
            }
        }

        private IAudioEndpointVolume? EnsureEndpointVolume(bool verifyActiveDefault)
        {
            EnsureEnumerator();
            if (_enumerator == null) return null;

            // Match Windows' master volume slider (eConsole first, eMultimedia fallback)
            IMMDevice? freshDevice = null;
            if (verifyActiveDefault || _endpointVolume == null)
            {
                int hrDev = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, out freshDevice);
                if (hrDev < 0 || freshDevice == null)
                {
                    hrDev = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out freshDevice);
                }

                if (hrDev < 0 || freshDevice == null)
                {
                    ReleaseCachedEndpoint();
                    return null;
                }

                string? freshId = null;
                try
                {
                    if (freshDevice.GetId(out string id) >= 0)
                    {
                        freshId = id;
                    }
                }
                catch { }

                if (_endpointVolume != null &&
                    !string.IsNullOrEmpty(freshId) &&
                    string.Equals(freshId, _cachedDeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    try { Marshal.ReleaseComObject(freshDevice); } catch { }
                    return _endpointVolume;
                }

                // Default audio device switched (or first init): release stale endpoint and bind to the live device
                ReleaseCachedEndpoint();
                _device = freshDevice;
                _cachedDeviceId = freshId;
            }

            if (_endpointVolume != null)
            {
                return _endpointVolume;
            }

            if (_device == null) return null;

            Guid iid = IID_IAudioEndpointVolume;
            int hr = _device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out object? activated);
            if (hr < 0 || activated is not IAudioEndpointVolume endpointVolume)
            {
                ReleaseCachedEndpoint();
                return null;
            }

            _endpointVolume = endpointVolume;
            _volumeCallback = new AudioEndpointVolumeCallback(this);
            try
            {
                _endpointVolume.RegisterControlChangeNotify(_volumeCallback);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SystemVolumeService] RegisterControlChangeNotify failed: {ex.Message}");
                _volumeCallback = null;
            }
            return _endpointVolume;
        }

        private void OnDefaultRenderDeviceChanged()
        {
            if (_disposed) return;

            // Rebind asynchronously off the Core Audio notification thread to prevent COM re-entrancy deadlocks
            ThreadPool.QueueUserWorkItem(_ =>
            {
                if (_disposed) return;
                (int pct, bool muted) synced;
                lock (_lock)
                {
                    if (_disposed) return;
                    ReleaseCachedEndpoint();
                    synced = ReadCurrentVolumeUnlocked();
                }
                DefaultDeviceVolumeSynced?.Invoke(synced.pct, synced.muted);
            });
        }

        private (int VolumePercent, bool IsMuted) ReadCurrentVolumeUnlocked()
        {
            try
            {
                IAudioEndpointVolume? volume = EnsureEndpointVolume(verifyActiveDefault: true);
                if (volume == null) return (0, false);

                if (volume.GetMasterVolumeLevelScalar(out float level) >= 0 &&
                    volume.GetMute(out bool isMuted) >= 0)
                {
                    return (Math.Clamp((int)Math.Round(level * 100.0f), 0, 100), isMuted);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SystemVolumeService] ReadCurrentVolumeUnlocked failed: {ex.Message}");
            }
            return (0, false);
        }

        private void OnEndpointNotify(Guid eventContext, bool muted, float masterVolume)
        {
            if (_disposed || eventContext == _ownEventContext) return;
            int percent = Math.Clamp((int)Math.Round(masterVolume * 100.0f), 0, 100);
            ExternalVolumeChanged?.Invoke(percent, muted);
        }

        private void ReleaseCachedEndpoint()
        {
            if (_endpointVolume != null)
            {
                if (_volumeCallback != null)
                {
                    try { _endpointVolume.UnregisterControlChangeNotify(_volumeCallback); } catch { }
                    _volumeCallback = null;
                }
                try { Marshal.ReleaseComObject(_endpointVolume); } catch { }
                _endpointVolume = null;
            }

            if (_device != null)
            {
                try { Marshal.ReleaseComObject(_device); } catch { }
                _device = null;
            }

            _cachedDeviceId = null;
        }

        private void ResetAllComObjects()
        {
            ReleaseCachedEndpoint();

            if (_enumerator != null)
            {
                if (_deviceNotificationClient != null)
                {
                    try { _enumerator.UnregisterEndpointNotificationCallback(_deviceNotificationClient); } catch { }
                    _deviceNotificationClient = null;
                }
                try { Marshal.ReleaseComObject(_enumerator); } catch { }
                _enumerator = null;
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                if (_disposed) return;
                _disposed = true;
                ResetAllComObjects();
            }
        }

        #region Core Audio COM Interop

        private enum EDataFlow
        {
            eRender = 0,
            eCapture = 1,
            eAll = 2
        }

        private enum ERole
        {
            eConsole = 0,
            eMultimedia = 1,
            eCommunications = 2
        }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject
        {
        }

        [ComImport]
        [Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMNotificationClient
        {
            [PreserveSig]
            int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, uint newState);

            [PreserveSig]
            int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId);

            [PreserveSig]
            int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

            [PreserveSig]
            int OnDefaultDeviceChanged(EDataFlow flow, ERole role, [MarshalAs(UnmanagedType.LPWStr)] string defaultDeviceId);

            [PreserveSig]
            int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId, IntPtr key);
        }

        private sealed class DeviceNotificationClient : IMMNotificationClient
        {
            private readonly SystemVolumeService _owner;

            public DeviceNotificationClient(SystemVolumeService owner)
            {
                _owner = owner;
            }

            public int OnDeviceStateChanged(string deviceId, uint newState) => 0;
            public int OnDeviceAdded(string pwstrDeviceId) => 0;
            public int OnDeviceRemoved(string deviceId) => 0;

            public int OnDefaultDeviceChanged(EDataFlow flow, ERole role, string defaultDeviceId)
            {
                if (flow == EDataFlow.eRender && (role == ERole.eConsole || role == ERole.eMultimedia))
                {
                    _owner.OnDefaultRenderDeviceChanged();
                }
                return 0;
            }

            public int OnPropertyValueChanged(string pwstrDeviceId, IntPtr key) => 0;
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(EDataFlow dataFlow, uint dwStateMask, out IntPtr ppDevices);

            [PreserveSig]
            int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice? ppEndpoint);

            [PreserveSig]
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice? ppDevice);

            [PreserveSig]
            int RegisterEndpointNotificationCallback(IMMNotificationClient pClient);

            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IMMNotificationClient pClient);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(
                ref Guid iid,
                uint dwClsCtx,
                IntPtr pActivationParams,
                [MarshalAs(UnmanagedType.IUnknown)] out object? ppInterface);

            [PreserveSig]
            int OpenPropertyStore(uint stgmAccess, out IntPtr ppProperties);

            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

            [PreserveSig]
            int GetState(out uint pdwState);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AudioVolumeNotificationData
        {
            public Guid guidEventContext;
            public int bMuted;
            public float fMasterVolume;
            public uint nChannels;
            public float afChannelVolumes;
        }

        [ComImport]
        [Guid("657804FA-D6AD-4496-8A60-352752AF4F89")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolumeCallback
        {
            [PreserveSig]
            int OnNotify(IntPtr pNotifyData);
        }

        private sealed class AudioEndpointVolumeCallback : IAudioEndpointVolumeCallback
        {
            private readonly SystemVolumeService _owner;

            public AudioEndpointVolumeCallback(SystemVolumeService owner)
            {
                _owner = owner;
            }

            public int OnNotify(IntPtr pNotifyData)
            {
                if (pNotifyData != IntPtr.Zero)
                {
                    try
                    {
                        var data = Marshal.PtrToStructure<AudioVolumeNotificationData>(pNotifyData);
                        _owner.OnEndpointNotify(data.guidEventContext, data.bMuted != 0, data.fMasterVolume);
                    }
                    catch
                    {
                        // Ignore malformed COM callback payloads
                    }
                }
                return 0;
            }
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig]
            int RegisterControlChangeNotify(IAudioEndpointVolumeCallback pNotify);

            [PreserveSig]
            int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback pNotify);

            [PreserveSig]
            int GetChannelCount(out uint pnChannelCount);

            [PreserveSig]
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);

            [PreserveSig]
            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);

            [PreserveSig]
            int GetMasterVolumeLevel(out float pfLevelDB);

            [PreserveSig]
            int GetMasterVolumeLevelScalar(out float pfLevel);

            [PreserveSig]
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);

            [PreserveSig]
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);

            [PreserveSig]
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);

            [PreserveSig]
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);

            [PreserveSig]
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);

            [PreserveSig]
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);

            [PreserveSig]
            int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);

            [PreserveSig]
            int VolumeStepUp(ref Guid pguidEventContext);

            [PreserveSig]
            int VolumeStepDown(ref Guid pguidEventContext);

            [PreserveSig]
            int QueryHardwareSupport(out uint pdwHardwareSupportMask);

            [PreserveSig]
            int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
        }

        #endregion
    }
}
