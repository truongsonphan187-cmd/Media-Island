using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DynamicIslandMedia.Services
{
    public sealed class SystemVolumeService : IDisposable
    {
        private const uint CLSCTX_ALL = 0x17;
        private static readonly Guid IID_IAudioEndpointVolume = new("5CDF2C82-841E-4546-9722-0CF74078229A");

        private readonly object _lock = new();
        private IMMDeviceEnumerator? _enumerator;
        private IMMDevice? _device;
        private IAudioEndpointVolume? _endpointVolume;
        private bool _disposed;

        public (int VolumePercent, bool IsMuted) AdjustMasterVolume(float delta)
        {
            lock (_lock)
            {
                if (_disposed) return (0, false);

                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        IAudioEndpointVolume? volume = EnsureEndpointVolume();
                        if (volume == null) return (0, false);

                        int hr = volume.GetMasterVolumeLevelScalar(out float current);
                        if (hr < 0)
                        {
                            ReleaseCachedEndpoint();
                            continue;
                        }

                        float target = Math.Clamp(current + delta, 0.0f, 1.0f);
                        Guid eventContext = Guid.Empty;

                        if (delta != 0.0f)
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

                        if (delta > 0.0f && isMuted)
                        {
                            hr = volume.SetMute(false, ref eventContext);
                            if (hr >= 0)
                            {
                                isMuted = false;
                            }
                        }

                        int percent = Math.Clamp((int)Math.Round(target * 100.0f), 0, 100);
                        return (percent, isMuted);
                    }
                    catch (COMException ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] COM error on AdjustMasterVolume (attempt {attempt + 1}): 0x{ex.HResult:X8}");
                        ReleaseCachedEndpoint();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] AdjustMasterVolume failed: {ex.Message}");
                        ReleaseCachedEndpoint();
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
                        IAudioEndpointVolume? volume = EnsureEndpointVolume();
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
                        ReleaseCachedEndpoint();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"[SystemVolumeService] GetMasterVolume failed: {ex.Message}");
                        ReleaseCachedEndpoint();
                        break;
                    }
                }

                return (0, false);
            }
        }

        private IAudioEndpointVolume? EnsureEndpointVolume()
        {
            if (_endpointVolume != null)
            {
                return _endpointVolume;
            }

            _enumerator ??= (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();

            int hr = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out IMMDevice? device);
            if (hr < 0 || device == null)
            {
                hr = _enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eConsole, out device);
            }

            if (hr < 0 || device == null)
            {
                return null;
            }

            _device = device;
            Guid iid = IID_IAudioEndpointVolume;
            hr = _device.Activate(ref iid, CLSCTX_ALL, IntPtr.Zero, out object? activated);
            if (hr < 0 || activated is not IAudioEndpointVolume endpointVolume)
            {
                ReleaseCachedEndpoint();
                return null;
            }

            _endpointVolume = endpointVolume;
            return _endpointVolume;
        }

        private void ReleaseCachedEndpoint()
        {
            if (_endpointVolume != null)
            {
                try { Marshal.ReleaseComObject(_endpointVolume); } catch { }
                _endpointVolume = null;
            }

            if (_device != null)
            {
                try { Marshal.ReleaseComObject(_device); } catch { }
                _device = null;
            }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                if (_disposed) return;
                _disposed = true;

                ReleaseCachedEndpoint();

                if (_enumerator != null)
                {
                    try { Marshal.ReleaseComObject(_enumerator); } catch { }
                    _enumerator = null;
                }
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
            int RegisterEndpointNotificationCallback(IntPtr pClient);

            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IntPtr pClient);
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

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig]
            int RegisterControlChangeNotify(IntPtr pNotify);

            [PreserveSig]
            int UnregisterControlChangeNotify(IntPtr pNotify);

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
