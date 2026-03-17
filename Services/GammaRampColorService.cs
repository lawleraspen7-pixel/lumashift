using System.ComponentModel;
using System.Runtime.InteropServices;
using NvidiaQuickSwapper.Models;

namespace NvidiaQuickSwapper.Services;

public sealed partial class GammaRampColorService : INvidiaSettingsService, IDisposable
{
    private const int RampEntryCount = 256;
    private const int ChannelCount = 3;
    private const int RampValueCount = RampEntryCount * ChannelCount;
    private static readonly float[] IdentityMatrix = CreateIdentityMatrix();
    private static readonly NvidiaPreset NeutralPreset = new()
    {
        Name = "Neutral",
        Brightness = 50,
        Contrast = 50,
        Gamma = 1.00,
        DigitalVibrance = 50,
        Exposure = 0,
        BlackPoint = 0,
        WhitePoint = 100,
        Hue = 0,
        Warmth = 0,
        Grayscale = 0,
        BlueReduction = 0
    };

    private readonly AppLogger _logger = AppLogger.Instance;
    private readonly ushort[]? _originalRamp;
    private bool _magnificationReady;
    private float[] _currentColorMatrix;
    private DisplayState? _lastAppliedState;
    private bool _disposed;

    public GammaRampColorService()
    {
        _originalRamp = TryCaptureCurrentRamp();
        _currentColorMatrix = CloneMatrix(IdentityMatrix);
        _magnificationReady = MagInitialize();
    }

    public Task<ApplyPresetResult> ApplyPresetAsync(NvidiaPreset preset, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var isNeutralPreset = IsNeutralPreset(preset);
            var ramp = isNeutralPreset
                ? _originalRamp is null ? BuildRamp(NeutralPreset) : (ushort[])_originalRamp.Clone()
                : BuildRamp(preset);
            var colorMatrix = isNeutralPreset ? IdentityMatrix : BuildColorMatrix(preset);
            var currentRamp = TryCaptureCurrentRamp();
            var previousRamp = currentRamp ?? _originalRamp;
            _lastAppliedState = new DisplayState(previousRamp is null ? null : (ushort[])previousRamp.Clone(), CloneMatrix(_currentColorMatrix));

            var gammaApplied = false;
            var matrixApplied = false;
            var warnings = new List<string>();

            try
            {
                ApplyRamp(ramp);
                gammaApplied = true;
            }
            catch (Exception ex)
            {
                _logger.Error("Applying the gamma ramp failed.", ex);
                warnings.Add("brightness, contrast, and gamma could not be updated on this display");
            }

            if (RequiresColorMatrix(preset))
            {
                if (EnsureMagnificationReady())
                {
                    try
                    {
                        ApplyColorEffect(colorMatrix);
                        _currentColorMatrix = CloneMatrix(colorMatrix);
                        matrixApplied = true;
                    }
                    catch (Exception ex)
                    {
                        _logger.Error("Applying the fullscreen color effect failed.", ex);
                        warnings.Add("vibrance and more options could not be applied system-wide");
                    }
                }
                else
                {
                    warnings.Add("vibrance and more options are not available through the current Windows fullscreen color effect path on this system");
                }
            }
            else if (_magnificationReady)
            {
                if (TryResetColorEffectToIdentity())
                {
                    _currentColorMatrix = CloneMatrix(IdentityMatrix);
                    matrixApplied = true;
                }
                else
                {
                    warnings.Add("more options could not be reset to neutral");
                }
            }

            if (!gammaApplied && !matrixApplied)
            {
                return Task.FromResult(new ApplyPresetResult
                {
                    Success = false,
                    Message = $"'{preset.Name}' could not be applied. Try a different mode, disable HDR, or switch out of exclusive fullscreen.",
                    IsPrototypeMode = true
                });
            }

            var activeSections = new List<string>();
            if (gammaApplied)
            {
                activeSections.Add("brightness, contrast, and gamma");
            }

            if (matrixApplied && RequiresColorMatrix(preset))
            {
                activeSections.Add("vibrance and more options");
            }

            var message = isNeutralPreset
                ? _originalRamp is null
                    ? $"Applied '{preset.Name}' with the app's neutral fallback."
                    : $"Applied '{preset.Name}' by restoring the captured startup baseline."
                : $"Applied '{preset.Name}'";

            if (activeSections.Count > 0 && !isNeutralPreset)
            {
                message += $" with {string.Join(" plus ", activeSections)}.";
            }
            else if (!isNeutralPreset)
            {
                message += ".";
            }

            if (warnings.Count > 0)
            {
                message += $" Some parts were skipped: {string.Join("; ", warnings)}.";
            }

            return Task.FromResult(new ApplyPresetResult
            {
                Success = gammaApplied || matrixApplied,
                Message = message,
                IsPrototypeMode = warnings.Count > 0
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ApplyPresetResult
            {
                Success = false,
                Message = $"Applying the desktop color ramp failed: {ex.Message}",
                IsPrototypeMode = false
            });
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        RestoreExitBaseline();

        if (_magnificationReady)
        {
            MagUninitialize();
        }
    }

    public Task<ApplyPresetResult> RestorePreviousAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_lastAppliedState?.GammaRamp is null && _lastAppliedState?.ColorMatrix is null)
        {
            return Task.FromResult(new ApplyPresetResult
            {
                Success = false,
                Message = "There is no previous display look captured yet.",
                IsPrototypeMode = false
            });
        }

        try
        {
            var gammaRestored = false;
            var matrixRestored = false;
            var warnings = new List<string>();

            if (_lastAppliedState?.GammaRamp is not null)
            {
                ApplyRamp(_lastAppliedState.GammaRamp);
                gammaRestored = true;
            }

            if (_lastAppliedState?.ColorMatrix is not null)
            {
                if (!EnsureMagnificationReady())
                {
                    warnings.Add("the color-effect layer was not available");
                }
                else
                {
                    ApplyColorEffect(_lastAppliedState.ColorMatrix);
                    _currentColorMatrix = CloneMatrix(_lastAppliedState.ColorMatrix);
                    matrixRestored = true;
                }
            }

            if (gammaRestored && (_lastAppliedState?.ColorMatrix is null || matrixRestored))
            {
                _lastAppliedState = null;
            }

            return Task.FromResult(new ApplyPresetResult
            {
                Success = gammaRestored || matrixRestored,
                Message = warnings.Count == 0
                    ? "Restored the previous display look."
                    : $"Restored the previous display look with limits: {string.Join("; ", warnings)}.",
                IsPrototypeMode = warnings.Count > 0
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ApplyPresetResult
            {
                Success = false,
                Message = $"Restoring the previous look failed: {ex.Message}",
                IsPrototypeMode = false
            });
        }
    }

    public Task<ApplyPresetResult> RestoreDefaultAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var warnings = new List<string>();
            var restoredStartupRamp = RestoreExitBaseline(warnings);

            return Task.FromResult(new ApplyPresetResult
            {
                Success = true,
                Message = warnings.Count == 0
                    ? restoredStartupRamp
                        ? "Restored the display look that was active when LumaShift launched."
                        : "Restored the neutral default display look."
                    : restoredStartupRamp
                        ? $"Restored the display look that was active when LumaShift launched with limits: {string.Join("; ", warnings)}."
                        : $"Restored the neutral default display look with limits: {string.Join("; ", warnings)}.",
                IsPrototypeMode = warnings.Count > 0
            });
        }
        catch (Exception ex)
        {
            return Task.FromResult(new ApplyPresetResult
            {
                Success = false,
                Message = $"Restoring the default look failed: {ex.Message}",
                IsPrototypeMode = false
            });
        }
    }

    private bool RestoreExitBaseline(List<string>? warnings = null)
    {
        var restoredStartupRamp = false;

        try
        {
            if (_originalRamp is not null)
            {
                ApplyRamp(_originalRamp);
                restoredStartupRamp = true;
            }
            else
            {
                ApplyRamp(BuildRamp(NeutralPreset));
            }
        }
        catch (Exception ex)
        {
            warnings?.Add("the gamma ramp could not be restored");
            _logger.Warning($"Restoring the exit gamma ramp failed. {ex.Message}");
        }

        if (EnsureMagnificationReady())
        {
            if (TryResetColorEffectToIdentity())
            {
                _currentColorMatrix = CloneMatrix(IdentityMatrix);
            }
            else
            {
                warnings?.Add("the color-effect layer could not be reset");
            }
        }
        else
        {
            warnings?.Add("the color-effect layer was not available for reset");
        }

        return restoredStartupRamp;
    }

    private static ushort[] BuildRamp(NvidiaPreset preset)
    {
        var ramp = new ushort[RampValueCount];

        var brightnessBias = (preset.Brightness - 50) / 50.0;
        var contrastBias = (preset.Contrast - 50) / 50.0;
        var contrastFactor = Math.Pow(2.0, contrastBias * 0.24);
        var gammaValue = Math.Clamp(preset.Gamma, 0.5, 2.5);
        var exposureBias = preset.Exposure / 100.0;
        var blackPoint = Math.Clamp(preset.BlackPoint / 100.0 * 0.22, 0.0, 0.28);
        var whitePoint = 1.0 - Math.Clamp((100 - preset.WhitePoint) / 100.0 * 0.20, 0.0, 0.22);
        if (whitePoint <= blackPoint + 0.05)
        {
            whitePoint = blackPoint + 0.05;
        }

        for (var i = 0; i < RampEntryCount; i++)
        {
            var normalized = i / 255.0;
            var gammaCorrected = Math.Pow(normalized, 1.0 / gammaValue);

            // Keep contrast centered in the midtones instead of aggressively pushing
            // the entire ramp, which feels more like a display control and less like
            // a blunt post-process.
            var contrasted = ((gammaCorrected - 0.5) * contrastFactor) + 0.5;
            contrasted = Clamp01(contrasted);

            // Make brightness favor shadows and lower mids while protecting highlights.
            // This feels closer to driver-style display controls than a flat offset.
            var shadowWeight = Math.Pow(1.0 - contrasted, 1.35);
            var midWeight = 1.0 - Math.Abs((contrasted - 0.42) / 0.42);
            midWeight = Clamp01(midWeight);
            var brightnessLift = brightnessBias * 0.12 * ((shadowWeight * 0.72) + (midWeight * 0.20) + 0.08);

            // Exposure remains broader and more image-wide, but with slight highlight
            // protection so bright areas do not haze out immediately.
            var highlightProtection = 1.0 - Math.Pow(contrasted, 1.65);
            var exposureLift = exposureBias * 0.16 * (0.55 + (highlightProtection * 0.45));

            var adjusted = contrasted + brightnessLift + exposureLift;
            var remapped = (adjusted - blackPoint) / (whitePoint - blackPoint);
            var clamped = Math.Clamp(remapped, 0.0, 1.0);
            var value = (ushort)Math.Round(clamped * ushort.MaxValue);

            ramp[i] = value;
            ramp[i + RampEntryCount] = value;
            ramp[i + (RampEntryCount * 2)] = value;
        }

        return ramp;
    }

    private static bool RequiresColorMatrix(NvidiaPreset preset)
    {
        return preset.DigitalVibrance != 50 ||
               preset.Hue != 0 ||
               preset.Warmth != 0 ||
               preset.Grayscale != 0 ||
               preset.BlueReduction != 0;
    }

    private static bool IsNeutralPreset(NvidiaPreset preset)
    {
        return preset.Brightness == NeutralPreset.Brightness &&
               preset.Contrast == NeutralPreset.Contrast &&
               Math.Abs(preset.Gamma - NeutralPreset.Gamma) < 0.001 &&
               preset.DigitalVibrance == NeutralPreset.DigitalVibrance &&
               preset.Exposure == NeutralPreset.Exposure &&
               preset.BlackPoint == NeutralPreset.BlackPoint &&
               preset.WhitePoint == NeutralPreset.WhitePoint &&
               preset.Hue == NeutralPreset.Hue &&
               preset.Warmth == NeutralPreset.Warmth &&
               preset.Grayscale == NeutralPreset.Grayscale &&
               preset.BlueReduction == NeutralPreset.BlueReduction;
    }

    private static float[] BuildColorMatrix(NvidiaPreset preset)
    {
        var vibranceBias = (preset.DigitalVibrance - 50f) / 50f;
        var saturation = Math.Clamp(1f + (vibranceBias * 1.6f), 0.15f, 2.6f);
        var matrix = CloneMatrix(IdentityMatrix);
        matrix = MultiplyMatrices(matrix, CreateSaturationMatrix(saturation));
        matrix = MultiplyMatrices(matrix, CreateHueMatrix(preset.Hue * 0.65f));
        matrix = MultiplyMatrices(matrix, CreateWarmthMatrix(preset.Warmth / 100f));
        matrix = MultiplyMatrices(matrix, CreateBlueReductionMatrix(preset.BlueReduction / 100f));
        matrix = MultiplyMatrices(matrix, CreateGrayscaleMatrix(preset.Grayscale / 100f));
        return matrix;
    }

    private static double Clamp01(double value)
    {
        return Math.Clamp(value, 0.0, 1.0);
    }

    private static float[] CreateIdentityMatrix()
    {
        return
        [
            1, 0, 0, 0, 0,
            0, 1, 0, 0, 0,
            0, 0, 1, 0, 0,
            0, 0, 0, 1, 0,
            0, 0, 0, 0, 1
        ];
    }

    private static float[] CloneMatrix(float[] source)
    {
        return (float[])source.Clone();
    }

    private static float[] MultiplyMatrices(float[] left, float[] right)
    {
        var result = new float[25];

        for (var row = 0; row < 5; row++)
        {
            for (var column = 0; column < 5; column++)
            {
                float sum = 0;
                for (var i = 0; i < 5; i++)
                {
                    sum += left[(row * 5) + i] * right[(i * 5) + column];
                }

                result[(row * 5) + column] = sum;
            }
        }

        return result;
    }

    private static float[] CreateSaturationMatrix(float saturation)
    {
        const float lumR = 0.3086f;
        const float lumG = 0.6094f;
        const float lumB = 0.0820f;

        var inverse = 1f - saturation;
        return
        [
            (inverse * lumR) + saturation, inverse * lumG, inverse * lumB, 0, 0,
            inverse * lumR, (inverse * lumG) + saturation, inverse * lumB, 0, 0,
            inverse * lumR, inverse * lumG, (inverse * lumB) + saturation, 0, 0,
            0, 0, 0, 1, 0,
            0, 0, 0, 0, 1
        ];
    }

    private static float[] CreateHueMatrix(float degrees)
    {
        var radians = MathF.PI * degrees / 180f;
        var cosA = MathF.Cos(radians);
        var sinA = MathF.Sin(radians);

        const float lumR = 0.213f;
        const float lumG = 0.715f;
        const float lumB = 0.072f;

        return
        [
            lumR + (cosA * (1 - lumR)) + (sinA * -lumR), lumG + (cosA * -lumG) + (sinA * -lumG), lumB + (cosA * -lumB) + (sinA * (1 - lumB)), 0, 0,
            lumR + (cosA * -lumR) + (sinA * 0.143f), lumG + (cosA * (1 - lumG)) + (sinA * 0.140f), lumB + (cosA * -lumB) + (sinA * -0.283f), 0, 0,
            lumR + (cosA * -lumR) + (sinA * -(1 - lumR)), lumG + (cosA * -lumG) + (sinA * lumG), lumB + (cosA * (1 - lumB)) + (sinA * lumB), 0, 0,
            0, 0, 0, 1, 0,
            0, 0, 0, 0, 1
        ];
    }

    private static float[] CreateWarmthMatrix(float warmth)
    {
        var redScale = 1f + (warmth * 0.12f);
        var greenScale = 1f - (MathF.Abs(warmth) * 0.025f);
        var blueScale = 1f - (warmth * 0.12f);

        return
        [
            redScale, 0, 0, 0, 0,
            0, greenScale, 0, 0, 0,
            0, 0, blueScale, 0, 0,
            0, 0, 0, 1, 0,
            0, 0, 0, 0, 1
        ];
    }

    private static float[] CreateBlueReductionMatrix(float amount)
    {
        var blueScale = 1f - (amount * 0.42f);
        return
        [
            1, 0, 0, 0, 0,
            0, 1, 0, 0, 0,
            0, 0, blueScale, 0, 0,
            0, 0, 0, 1, 0,
            0, 0, 0, 0, 1
        ];
    }

    private static float[] CreateGrayscaleMatrix(float amount)
    {
        var grayscale = CreateSaturationMatrix(0f);
        var identity = IdentityMatrix;
        var result = new float[25];

        for (var i = 0; i < 25; i++)
        {
            result[i] = identity[i] + ((grayscale[i] - identity[i]) * amount);
        }

        return result;
    }

    private static void ApplyColorEffect(float[] matrix)
    {
        var effect = MagColorEffect.FromMatrix(matrix);
        if (!MagSetFullscreenColorEffect(ref effect))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "MagSetFullscreenColorEffect returned false.");
        }
    }

    private bool TryResetColorEffectToIdentity()
    {
        if (!_magnificationReady)
        {
            return true;
        }

        try
        {
            ApplyColorEffect(IdentityMatrix);
            return true;
        }
        catch (Exception ex)
        {
            _logger.Warning($"Resetting the fullscreen color effect to identity failed. Falling back to uninitialize. {ex.Message}");
            MagUninitialize();
            _magnificationReady = false;
            return false;
        }
    }

    private bool EnsureMagnificationReady()
    {
        if (_magnificationReady)
        {
            return true;
        }

        _magnificationReady = MagInitialize();
        return _magnificationReady;
    }

    private static ushort[]? TryCaptureCurrentRamp()
    {
        IntPtr hdc = IntPtr.Zero;
        try
        {
            hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero)
            {
                return null;
            }

            var ramp = new ushort[RampValueCount];
            return GetDeviceGammaRamp(hdc, ramp) ? ramp : null;
        }
        finally
        {
            if (hdc != IntPtr.Zero)
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }
    }

    private static void ApplyRamp(ushort[] ramp)
    {
        if (ramp.Length != RampValueCount)
        {
            throw new ArgumentException("Gamma ramp must contain 768 values.", nameof(ramp));
        }

        IntPtr hdc = IntPtr.Zero;
        try
        {
            hdc = GetDC(IntPtr.Zero);
            if (hdc == IntPtr.Zero)
            {
                throw new InvalidOperationException("Could not get the desktop display context.");
            }

            if (!SetDeviceGammaRamp(hdc, ramp))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "SetDeviceGammaRamp returned false.");
            }
        }
        finally
        {
            if (hdc != IntPtr.Zero)
            {
                ReleaseDC(IntPtr.Zero, hdc);
            }
        }
    }

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDeviceGammaRamp(IntPtr hdc, ushort[] ramp);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetDeviceGammaRamp(IntPtr hdc, ushort[] ramp);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MagInitialize();

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MagUninitialize();

    [DllImport("Magnification.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MagSetFullscreenColorEffect(ref MagColorEffect effect);

    private sealed record DisplayState(ushort[]? GammaRamp, float[]? ColorMatrix);

    [StructLayout(LayoutKind.Sequential)]
    private struct MagColorEffect
    {
        public float M00;
        public float M01;
        public float M02;
        public float M03;
        public float M04;
        public float M10;
        public float M11;
        public float M12;
        public float M13;
        public float M14;
        public float M20;
        public float M21;
        public float M22;
        public float M23;
        public float M24;
        public float M30;
        public float M31;
        public float M32;
        public float M33;
        public float M34;
        public float M40;
        public float M41;
        public float M42;
        public float M43;
        public float M44;

        public static MagColorEffect FromMatrix(float[] matrix)
        {
            if (matrix.Length != 25)
            {
                throw new ArgumentException("Color matrix must contain 25 values.", nameof(matrix));
            }

            // MAGCOLOREFFECT is consumed in the transposed orientation compared to the
            // row-major matrix math used above. Without this transpose, saturation-style
            // transforms skew color channels and can show up as pink/magenta tinting.
            var transformed = new float[25];
            for (var row = 0; row < 5; row++)
            {
                for (var column = 0; column < 5; column++)
                {
                    transformed[(row * 5) + column] = matrix[(column * 5) + row];
                }
            }

            return new MagColorEffect
            {
                M00 = transformed[0], M01 = transformed[1], M02 = transformed[2], M03 = transformed[3], M04 = transformed[4],
                M10 = transformed[5], M11 = transformed[6], M12 = transformed[7], M13 = transformed[8], M14 = transformed[9],
                M20 = transformed[10], M21 = transformed[11], M22 = transformed[12], M23 = transformed[13], M24 = transformed[14],
                M30 = transformed[15], M31 = transformed[16], M32 = transformed[17], M33 = transformed[18], M34 = transformed[19],
                M40 = transformed[20], M41 = transformed[21], M42 = transformed[22], M43 = transformed[23], M44 = transformed[24]
            };
        }
    }
}
