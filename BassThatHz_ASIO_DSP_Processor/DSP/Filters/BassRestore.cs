#nullable enable

namespace BassThatHz_ASIO_DSP_Processor;

#region Usings
using NAudio.Dsp;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Threading;
#endregion

/// <summary>
///  BassThatHz ASIO DSP Processor Engine
///  Copyright (c) 2026 BassThatHz
/// 
/// Permission is hereby granted to use this software 
/// and associated documentation files (the "Software"), 
/// for educational purposess, scientific purposess or private purposess
/// or as part of an open-source community project, 
/// (and NOT for commerical use or resale in substaintial part or whole without prior authorization)
/// and all copies of the Software subject to the following conditions:
/// 
/// The copyright notice and this permission notice shall be included in all
/// copies or substantial portions of the Software.
// 
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
/// IMPLIED, INCLUDING BUT NOT LIMITED TO FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
/// IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
/// SOFTWARE. ENFORCEABLE PORTIONS SHALL REMAIN IF NOT FOUND CONTRARY UNDER LAW.
/// </summary>

[Serializable]
public class BassRestore : IFilter
{
    public enum HouseCurve
    {
        Flat,
        PinkNoiseSloped,
        BassBoost6dB,
        BassBoost12dB,
        BassBoost18dB,
        BassBoost24dB
    }

    [Serializable]
    private sealed class HistoryCapture
    {
        public long TimestampTicks;
        public readonly double[] AveragePower;
        public readonly double[] PeakDb;

        public HistoryCapture(double[] averagePower, double[] peakDb)
        {
            TimestampTicks = DateTime.UtcNow.Ticks;
            AveragePower = (double[])averagePower.Clone();
            PeakDb = (double[])peakDb.Clone();
        }
    }

    [Serializable]
    public readonly record struct CorrectionStatus(
        string Type,
        double FrequencyHz,
        double GainDb,
        double Q,
        double MaximumGainDb);

    private const int FftSize = 32768;
    private const int BandCount = 64;
    private const int LowShelfCount = 3;
    private const int PeqCount = 12;
    private const int CorrectionCount = LowShelfCount + PeqCount;
    private const double NarrowPeqMinimumQ = 2.5;
    private const double MinimumMemorySeconds = 60.0;
    private const double MaximumMemorySeconds = 8.0 * 60.0 * 60.0;
    private static readonly double[] PeqQValues =
    {
        0.6, 0.7, 0.8, 0.9, 1.0, 1.2, 1.4, 1.7, 2.0, 2.5, 3.0, 4.0
    };

    [IgnoreDataMember]
    private readonly double[] _captureBuffer = new double[FftSize];

    [IgnoreDataMember]
    private readonly Complex[] _fftBuffer = new Complex[FftSize];

    [IgnoreDataMember]
    private readonly double[] _captureDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[] _peakCaptureDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[] _rollingAverageDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[] _rollingPeakDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[] _targetAverageDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[] _targetPeakDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[] _correctionCurveDb = new double[BandCount];

    [IgnoreDataMember]
    private readonly double[,] _filterResponseBasis =
        new double[CorrectionCount, BandCount];

    [IgnoreDataMember]
    private readonly double[] _frequencyBandsHz = CreateFrequencyBands();

    [IgnoreDataMember]
    private readonly List<HistoryCapture> _history = new();

    [IgnoreDataMember]
    private readonly BiQuadFilter[] _lowShelves =
        new BiQuadFilter[LowShelfCount];

    [IgnoreDataMember]
    private readonly BiQuadFilter[] _peq = new BiQuadFilter[PeqCount];

    [IgnoreDataMember]
    private readonly CorrectionStatus[] _correctionStatus =
        new CorrectionStatus[CorrectionCount];

    [IgnoreDataMember]
    private double[] _correctionTargets = new double[CorrectionCount];

    [IgnoreDataMember]
    private double[] _appliedCorrections = new double[CorrectionCount];

    [IgnoreDataMember]
    private int _captureWriteIndex;

    [IgnoreDataMember]
    private int _captureCount;

    [IgnoreDataMember]
    private int _sampleRate = 48000;

    [IgnoreDataMember]
    private double _timePeak;

    [IgnoreDataMember]
    private double _peakAtLastCapture;

    [IgnoreDataMember]
    private DateTime _lastCaptureUtc = DateTime.MinValue;

    [IgnoreDataMember]
    private bool _correctionsInitialized;

    [IgnoreDataMember]
    private int _resetRequested;

    public BassRestore()
    {
        for (int i = 0; i < _peq.Length; i++)
            _peq[i] = new BiQuadFilter();
        for (int i = 0; i < _lowShelves.Length; i++)
            _lowShelves[i] = new BiQuadFilter();
        Array.Fill(_rollingPeakDb, -144.0);
        Array.Fill(_peakCaptureDb, -120.0);
        Array.Fill(_rollingAverageDb, -144.0);
        Array.Fill(_targetAverageDb, -144.0);
        Array.Fill(_targetPeakDb, -144.0);
        InitializeCorrections();
    }

    public HouseCurve SelectedHouseCurve { get; set; } = HouseCurve.Flat;

    public double AnalysisMemorySeconds { get; set; } = MaximumMemorySeconds;

    public double PollingIntervalSeconds { get; set; } = 1.0;

    public double LowerCorrectionFrequencyHz { get; set; } = 1.0;

    public double UpperCorrectionFrequencyHz { get; set; } = 30.0;

    public double MaximumCorrectionDb { get; set; } = 3.0;

    public bool AllowCutting { get; set; }

    [IgnoreDataMember]
    public IReadOnlyList<double> FrequencyBandsHz => _frequencyBandsHz;

    [IgnoreDataMember]
    public IReadOnlyList<double> RollingAverageResponseDb => _rollingAverageDb;

    [IgnoreDataMember]
    public IReadOnlyList<double> RollingPeakResponseDb => _rollingPeakDb;

    [IgnoreDataMember]
    public IReadOnlyList<double> TargetAverageResponseDb
    {
        get
        {
            BuildTargetCurves();
            return _targetAverageDb;
        }
    }

    [IgnoreDataMember]
    public IReadOnlyList<double> TargetPeakResponseDb
    {
        get
        {
            BuildTargetCurves();
            return _targetPeakDb;
        }
    }

    [IgnoreDataMember]
    public IReadOnlyList<double> CorrectionCurveDb => _correctionCurveDb;

    [IgnoreDataMember]
    public bool AnalysisResetPending => Volatile.Read(ref _resetRequested) != 0;

    [IgnoreDataMember]
    public IReadOnlyList<CorrectionStatus> ActiveCorrections
    {
        get
        {
            var result = new CorrectionStatus[_correctionStatus.Length];
            int destination = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < _correctionStatus.Length; i++)
                {
                    if ((_appliedCorrections[i] < 0.0) != (pass == 0))
                        continue;
                    result[destination++] = _correctionStatus[i];
                }
            }
            return result;
        }
    }

    [IgnoreDataMember]
    public double AnalysisProgress =>
        _captureCount == 0 ? 0.0 : Math.Min(1.0, (double)_captureCount / FftSize);

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public double[] Transform(double[] input, DSP_Stream currentStream)
    {
        if (input.Length == 0)
            return input;

        if (Interlocked.Exchange(ref _resetRequested, 0) != 0)
            ResetAnalysisState();

        double blockPeak = 0.0;
        for (int i = 0; i < input.Length; i++)
        {
            double sample = input[i];
            if (!double.IsFinite(sample))
                continue;

            double magnitude = Math.Abs(sample);
            if (magnitude > blockPeak)
                blockPeak = magnitude;
            if (magnitude > _timePeak)
                _timePeak = magnitude;

            _captureBuffer[_captureWriteIndex++] = sample;
            if (_captureWriteIndex >= FftSize)
                _captureWriteIndex = 0;
            if (_captureCount < FftSize)
                _captureCount++;
        }

        bool pollingDue = _lastCaptureUtc == DateTime.MinValue ||
            (DateTime.UtcNow - _lastCaptureUtc).TotalSeconds >=
            Math.Clamp(PollingIntervalSeconds, 0.1, 10.0);
        bool higherPeakDetected = _timePeak > _peakAtLastCapture;

        if (_captureCount == FftSize && (higherPeakDetected || pollingDue))
            CaptureAndUpdate();

        ApplyDynamicCorrections(input, blockPeak, currentStream);
        return input;
    }

    public void ResetSampleRate(int sampleRate)
    {
        if (sampleRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleRate));

        _sampleRate = sampleRate;
        ResetAnalysisState();
    }

    public void ApplySettings()
    {
        AnalysisMemorySeconds = Math.Clamp(
            AnalysisMemorySeconds,
            MinimumMemorySeconds,
            MaximumMemorySeconds);
        PollingIntervalSeconds = Math.Clamp(PollingIntervalSeconds, 0.1, 10.0);

        LowerCorrectionFrequencyHz = Math.Clamp(LowerCorrectionFrequencyHz, 1.0, 1000.0);
        UpperCorrectionFrequencyHz = Math.Clamp(
            UpperCorrectionFrequencyHz,
            LowerCorrectionFrequencyHz + 0.1,
            Math.Max(LowerCorrectionFrequencyHz + 0.1, _sampleRate * 0.49));
        MaximumCorrectionDb = Math.Clamp(
            Math.Round(MaximumCorrectionDb / 3.0, MidpointRounding.AwayFromZero) * 3.0,
            3.0,
            96.0);

        InitializeCorrections();
        BuildTargetCurves();
        PruneHistory();
        RecalculateCorrections();
    }

    public void ResetAnalysis()
    {
        Interlocked.Exchange(ref _resetRequested, 1);
    }

    public void CalculateCoeffs(double sampleRate)
    {
        ResetSampleRate((int)Math.Round(sampleRate));
    }

    private void InitializeCorrections()
    {
        if (_sampleRate <= 0)
            _sampleRate = 48000;

        double lower = Math.Clamp(LowerCorrectionFrequencyHz, 1.0, _sampleRate * 0.49);
        double upper = Math.Clamp(
            UpperCorrectionFrequencyHz,
            lower + 0.1,
            _sampleRate * 0.49);

        for (int i = 0; i < _lowShelves.Length; i++)
            _lowShelves[i].LowShelf(
                _sampleRate,
                GetLowShelfFrequency(i, upper),
                1.0,
                0.0);
        for (int i = 0; i < _peq.Length; i++)
        {
            _peq[i].PeakingEQ(
                _sampleRate,
                GetPeqFrequency(i, lower, upper),
                PeqQValues[i],
                0.0);
        }

        Array.Clear(_correctionTargets);
        Array.Clear(_appliedCorrections);
        Array.Clear(_correctionStatus);
        for (int i = 0; i < _lowShelves.Length; i++)
        {
            _correctionStatus[i] = new CorrectionStatus(
                "DEQ LS",
                GetLowShelfFrequency(i, upper),
                0.0,
                1.0,
                MaximumCorrectionDb);
        }
        for (int i = 0; i < _peq.Length; i++)
        {
            _correctionStatus[i + LowShelfCount] = new CorrectionStatus(
                "DEQ PEQ",
                GetPeqFrequency(i, lower, upper),
                0.0,
                PeqQValues[i],
                MaximumCorrectionDb);
        }
        _correctionsInitialized = true;
    }

    private void CaptureAndUpdate()
    {
        DateTime now = DateTime.UtcNow;
        Array.Clear(_captureDb);
        Array.Fill(_peakCaptureDb, -120.0);
        Array.Fill(_rollingPeakDb, -120.0);

        double windowSum = 0.0;
        for (int i = 0; i < FftSize; i++)
        {
            int sourceIndex = (_captureWriteIndex + i) % FftSize;
            double hann = 0.5 - 0.5 * Math.Cos(2.0 * Math.PI * i / (FftSize - 1));
            windowSum += hann;
            _fftBuffer[i] = new Complex(_captureBuffer[sourceIndex] * hann, 0.0);
        }

        PerformFft(_fftBuffer);
        double amplitudeScale = 2.0 / windowSum;

        for (int band = 0; band < BandCount; band++)
        {
            double lowerHz = _frequencyBandsHz[band] /
                (band == 0 ? 1.0 : Math.Sqrt(_frequencyBandsHz[band] /
                    _frequencyBandsHz[Math.Max(0, band - 1)]));
            double upperHz = band + 1 < BandCount
                ? _frequencyBandsHz[band] *
                  Math.Sqrt(_frequencyBandsHz[band + 1] / _frequencyBandsHz[band])
                : _sampleRate * 0.5;

            int binLow = Math.Max(1, (int)Math.Floor(lowerHz * FftSize / _sampleRate));
            int binHigh = Math.Min(FftSize / 2, (int)Math.Ceiling(upperHz * FftSize / _sampleRate));

            double peak = -120.0;
            double power = 0.0;
            for (int bin = binLow; bin <= binHigh; bin++)
            {
                double magnitude = _fftBuffer[bin].Magnitude * amplitudeScale;
                double magnitudeDb = magnitude > 1e-12
                    ? 20.0 * Math.Log10(magnitude)
                    : -120.0;
                if (magnitudeDb > peak)
                    peak = magnitudeDb;
                power += magnitude * magnitude;
            }

            double combined = power > 0.0
                ? 10.0 * Math.Log10(power / Math.Max(1, binHigh - binLow + 1))
                : -120.0;
            _captureDb[band] = combined;
            if (peak <= -120.0)
                peak = combined;
            _peakCaptureDb[band] = peak;

            if (peak > _rollingPeakDb[band])
                _rollingPeakDb[band] = peak;
        }

        _history.Add(new HistoryCapture(
            ConvertDbToPower(_captureDb),
            (double[])_peakCaptureDb.Clone()));
        PruneHistory();
        RecalculateRollingFromHistory();

        _peakAtLastCapture = _timePeak;
        _timePeak = 0.0;
        _lastCaptureUtc = now;
        RecalculateCorrections();
    }

    private void RecalculateRollingFromHistory()
    {
        if (_history.Count == 0)
        {
            Array.Fill(_rollingAverageDb, -144.0);
            Array.Fill(_rollingPeakDb, -144.0);
            Array.Clear(_peakCaptureDb);
            Array.Fill(_peakCaptureDb, -120.0);
            return;
        }

        Array.Fill(_rollingPeakDb, -144.0);
        double[] averagePower = new double[BandCount];
        for (int i = 0; i < _history.Count; i++)
        {
            var capture = _history[i];
            for (int band = 0; band < BandCount; band++)
            {
                averagePower[band] += capture.AveragePower[band];
                if (capture.PeakDb[band] > _rollingPeakDb[band])
                    _rollingPeakDb[band] = capture.PeakDb[band];
            }
        }

        for (int band = 0; band < BandCount; band++)
        {
            _rollingAverageDb[band] = averagePower[band] > 1e-18
                ? 10.0 * Math.Log10(averagePower[band] / _history.Count)
                : -120.0;
        }
    }

    private void PruneHistory()
    {
        long cutoff = DateTime.UtcNow.AddSeconds(-AnalysisMemorySeconds).Ticks;
        for (int i = _history.Count - 1; i >= 0; i--)
        {
            if (_history[i].TimestampTicks < cutoff)
                _history.RemoveAt(i);
        }
    }

    private void RecalculateCorrections()
    {
        if (!_correctionsInitialized)
            InitializeCorrections();

        double lower = Math.Clamp(LowerCorrectionFrequencyHz, 1.0, _sampleRate * 0.49);
        double upper = Math.Clamp(
            UpperCorrectionFrequencyHz,
            lower + 0.1,
            _sampleRate * 0.49);
        double maxGain = Math.Clamp(MaximumCorrectionDb, 3.0, 96.0);

        var basisFilters = new BiQuadFilter[CorrectionCount];
        for (int i = 0; i < _lowShelves.Length; i++)
        {
            basisFilters[i] = new BiQuadFilter();
            basisFilters[i].LowShelf(
                _sampleRate,
                GetLowShelfFrequency(i, upper),
                1.0,
                1.0);
        }
        for (int i = 0; i < _peq.Length; i++)
        {
            basisFilters[i + LowShelfCount] = new BiQuadFilter();
            basisFilters[i + LowShelfCount].PeakingEQ(
                _sampleRate,
                GetPeqFrequency(i, lower, upper),
                PeqQValues[i],
                1.0);
        }

        double referenceLevelDb = GetUpperBandReferenceLevel(lower, upper);

        var desiredCorrection = new double[BandCount];
        for (int band = 0; band < BandCount; band++)
        {
            double frequency = _frequencyBandsHz[band];
            if (frequency < lower || frequency > upper ||
                _rollingAverageDb[band] <= -144.0)
            {
                desiredCorrection[band] = 0.0;
                continue;
            }

            double target = referenceLevelDb + GetHouseCurveDb(frequency);
            double correction = target - _rollingAverageDb[band];
            double headroomDb = Math.Max(0.0, -_rollingPeakDb[band]);
            correction = AllowCutting
                ? Math.Clamp(correction, -maxGain, Math.Min(maxGain, headroomDb))
                : Math.Clamp(correction, 0.0, Math.Min(maxGain, headroomDb));
            desiredCorrection[band] = correction;
        }

        Array.Clear(_filterResponseBasis);
        for (int filter = 0; filter < basisFilters.Length; filter++)
        {
            if (filter < LowShelfCount &&
                IsLowShelfBelowLowerBound(filter, lower, upper))
                continue;

            for (int band = 0; band < BandCount; band++)
            {
                _filterResponseBasis[filter, band] =
                    GetFilterResponseDb(basisFilters[filter], _frequencyBandsHz[band]);
            }
        }

        Array.Clear(_correctionTargets);
        bool prioritizeBassBoostShelves = UsesBassBoostHouseCurve();
        for (int iteration = 0; iteration < 16; iteration++)
        {
            for (int filterPosition = 0;
                filterPosition < _correctionTargets.Length;
                filterPosition++)
            {
                int filter = prioritizeBassBoostShelves
                    ? filterPosition switch
                    {
                        0 => 1,
                        1 => 2,
                        2 => 0,
                        _ => filterPosition
                    }
                    : filterPosition;
                double numerator = 0.0;
                double denominator = 0.0;
                for (int band = 0; band < BandCount; band++)
                {
                    if (_frequencyBandsHz[band] < lower ||
                        _frequencyBandsHz[band] > upper)
                        continue;

                    double response = _filterResponseBasis[filter, band];
                    double residual = desiredCorrection[band];
                    for (int other = 0; other < _correctionTargets.Length; other++)
                    {
                        if (other != filter)
                            residual -= _filterResponseBasis[other, band] *
                                _correctionTargets[other];
                    }
                    numerator += response * residual;
                    denominator += response * response;
                }

                if (denominator <= 1e-12)
                    continue;

                double shelfPenaltyRatio =
                    prioritizeBassBoostShelves && filter < LowShelfCount
                        ? filter switch
                        {
                            0 => 0.5,
                            1 => 0.0,
                            _ => 0.15
                        }
                        : 0.0;
                double fittedGain =
                    numerator / (denominator * (1.0 + shelfPenaltyRatio));
                bool narrowPeq = filter >= LowShelfCount &&
                    PeqQValues[filter - LowShelfCount] >= NarrowPeqMinimumQ;
                double minimumGain = AllowCutting && !narrowPeq ? -maxGain : 0.0;
                _correctionTargets[filter] =
                    Math.Clamp(fittedGain, minimumGain, maxGain);
            }
        }

        double positiveScale = 1.0;
        for (int band = 0; band < BandCount; band++)
        {
            if (_frequencyBandsHz[band] < lower ||
                _frequencyBandsHz[band] > upper)
                continue;

            double positiveContribution = 0.0;
            double negativeContribution = 0.0;
            for (int filter = 0; filter < _correctionTargets.Length; filter++)
            {
                double contribution = _filterResponseBasis[filter, band] *
                    _correctionTargets[filter];
                if (contribution > 0.0)
                    positiveContribution += contribution;
                else
                    negativeContribution += contribution;
            }

            double headroomDb = Math.Max(0.0, -_rollingPeakDb[band]);
            if (positiveContribution > 1e-9 &&
                positiveContribution + negativeContribution > headroomDb)
            {
                positiveScale = Math.Min(
                    positiveScale,
                    Math.Clamp(
                        (headroomDb - negativeContribution) / positiveContribution,
                        0.0,
                        1.0));
            }
        }

        if (positiveScale < 1.0)
        {
            for (int filter = 0; filter < _correctionTargets.Length; filter++)
            {
                if (_correctionTargets[filter] > 0.0)
                    _correctionTargets[filter] *= positiveScale;
            }
        }

        BuildTargetCurves();
    }

    private void ResetAnalysisState()
    {
        Array.Clear(_captureBuffer);
        Array.Clear(_fftBuffer);
        Array.Clear(_captureDb);
        Array.Fill(_peakCaptureDb, -120.0);
        Array.Clear(_rollingAverageDb);
        Array.Fill(_rollingAverageDb, -144.0);
        Array.Clear(_rollingPeakDb);
        Array.Fill(_rollingPeakDb, -144.0);
        Array.Clear(_correctionCurveDb);
        _history.Clear();
        _captureWriteIndex = 0;
        _captureCount = 0;
        _timePeak = 0.0;
        _peakAtLastCapture = 0.0;
        _lastCaptureUtc = DateTime.MinValue;
        InitializeCorrections();
        BuildTargetCurves();
    }

    private void ApplyDynamicCorrections(
        Span<double> input,
        double blockPeak,
        DSP_Stream currentStream)
    {
        if (!_correctionsInitialized)
            InitializeCorrections();

        double blockHeadroomDb = blockPeak > 0.0
            ? Math.Max(0.0, -20.0 * Math.Log10(blockPeak))
            : 144.0;
        double blockBoostScale = 1.0;
        double maximumCorrection = 0.0;
        for (int i = 0; i < _correctionCurveDb.Length; i++)
            maximumCorrection = Math.Max(maximumCorrection, _correctionCurveDb[i]);
        if (maximumCorrection > blockHeadroomDb && maximumCorrection > 0.0)
            blockBoostScale = blockHeadroomDb / maximumCorrection;

        double lower = Math.Clamp(LowerCorrectionFrequencyHz, 1.0, _sampleRate * 0.49);
        double upper = Math.Clamp(
            UpperCorrectionFrequencyHz,
            lower + 0.1,
            _sampleRate * 0.49);
        for (int i = 0; i < _correctionTargets.Length; i++)
        {
            if (i < LowShelfCount &&
                IsLowShelfBelowLowerBound(i, lower, upper))
            {
                _correctionTargets[i] = 0.0;
                _appliedCorrections[i] = 0.0;
                continue;
            }

            double target = _correctionTargets[i];
            if (!AllowCutting)
                target = Math.Max(0.0, target);
            if (target > 0.0)
                target *= blockBoostScale;

            double current = _appliedCorrections[i];
            bool increasingGain = Math.Abs(target) > Math.Abs(current);
            double coefficient = increasingGain ? 0.995 : 0.97;
            double applied = current * coefficient + target * (1.0 - coefficient);

            if (Math.Abs(applied) < 0.01)
                applied = 0.0;
            _appliedCorrections[i] = applied;
        }

        ApplyCorrectionsWithHeadroom(blockHeadroomDb);

        for (int i = 0; i < _lowShelves.Length; i++)
        {
            _correctionStatus[i] = new CorrectionStatus(
                "DEQ LS",
                GetLowShelfFrequency(i, upper),
                _appliedCorrections[i],
                1.0,
                MaximumCorrectionDb);
        }
        for (int i = 0; i < _peq.Length; i++)
        {
            _correctionStatus[i + LowShelfCount] = new CorrectionStatus(
                "DEQ PEQ",
                GetPeqFrequency(i, lower, upper),
                _appliedCorrections[i + LowShelfCount],
                PeqQValues[i],
                MaximumCorrectionDb);
        }

        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < CorrectionCount; i++)
            {
                if ((_appliedCorrections[i] < 0.0) != (pass == 0))
                    continue;

                if (i < LowShelfCount)
                    _lowShelves[i].TransformInPlace(input, currentStream);
                else
                    _peq[i - LowShelfCount].TransformInPlace(input, currentStream);
            }
        }

        UpdateResponseCurves();
    }

    private void ApplyCorrectionsWithHeadroom(double blockHeadroomDb)
    {
        double lower = Math.Clamp(LowerCorrectionFrequencyHz, 1.0, _sampleRate * 0.49);
        double upper = Math.Clamp(
            UpperCorrectionFrequencyHz,
            lower + 0.1,
            _sampleRate * 0.49);

        for (int pass = 0; pass < 3; pass++)
        {
            for (int filter = 0; filter < _lowShelves.Length; filter++)
                _lowShelves[filter].UpdateGain_LowShelf(_appliedCorrections[filter]);
            for (int filter = 0; filter < _peq.Length; filter++)
                _peq[filter].UpdateGain(
                    _appliedCorrections[filter + LowShelfCount]);

            double positiveScale = 1.0;
            for (int band = 0; band < BandCount; band++)
            {
                double frequency = _frequencyBandsHz[band];
                if (frequency < lower || frequency > upper ||
                    _rollingAverageDb[band] <= -144.0)
                    continue;

                double positiveContribution = 0.0;
                double negativeContribution = 0.0;
                for (int filter = 0; filter < _lowShelves.Length; filter++)
                {
                    double response = GetFilterResponseDb(_lowShelves[filter], frequency);
                    if (response >= 0.0)
                        positiveContribution += response;
                    else
                        negativeContribution += response;
                }

                for (int filter = 0; filter < _peq.Length; filter++)
                {
                    double response = GetFilterResponseDb(_peq[filter], frequency);
                    if (response >= 0.0)
                        positiveContribution += response;
                    else
                        negativeContribution += response;
                }

                double availableHeadroom = Math.Min(
                    Math.Max(0.0, -_rollingPeakDb[band]),
                    blockHeadroomDb);
                if (positiveContribution > 1e-9 &&
                    positiveContribution + negativeContribution > availableHeadroom)
                {
                    positiveScale = Math.Min(
                        positiveScale,
                        Math.Clamp(
                            (availableHeadroom - negativeContribution) /
                                positiveContribution,
                            0.0,
                            1.0));
                }
            }

            if (positiveScale >= 0.999)
                break;

            for (int filter = 0; filter < _appliedCorrections.Length; filter++)
            {
                if (_appliedCorrections[filter] > 0.0)
                    _appliedCorrections[filter] *= positiveScale;
            }
        }

        for (int filter = 0; filter < _lowShelves.Length; filter++)
            _lowShelves[filter].UpdateGain_LowShelf(_appliedCorrections[filter]);
        for (int filter = 0; filter < _peq.Length; filter++)
            _peq[filter].UpdateGain(
                _appliedCorrections[filter + LowShelfCount]);
    }

    private void BuildTargetCurves()
    {
        for (int i = 0; i < BandCount; i++)
        {
            double frequency = _frequencyBandsHz[i];
            double correction = _correctionCurveDb[i];

            _targetAverageDb[i] = Math.Clamp(
                _rollingAverageDb[i] + correction,
                -144.0,
                0.0);
            _targetPeakDb[i] = Math.Clamp(
                _rollingPeakDb[i] + correction,
                -144.0,
                0.0);
        }
    }

    private void UpdateResponseCurves()
    {
        for (int band = 0; band < BandCount; band++)
        {
            double frequency = _frequencyBandsHz[band];
            double correction = 0.0;
            for (int i = 0; i < _lowShelves.Length; i++)
                correction += GetFilterResponseDb(_lowShelves[i], frequency);
            for (int i = 0; i < _peq.Length; i++)
                correction += GetFilterResponseDb(_peq[i], frequency);

            _correctionCurveDb[band] = correction;
        }
        BuildTargetCurves();
    }

    private double GetLowShelfFrequency(int index, double upper)
    {
        return index switch
        {
            0 => 10.0,
            1 => 20.0,
            _ => upper
        };
    }

    private bool IsLowShelfBelowLowerBound(int index, double lower, double upper)
    {
        return GetLowShelfFrequency(index, upper) <= lower;
    }

    private bool UsesBassBoostHouseCurve()
    {
        return SelectedHouseCurve is
            HouseCurve.PinkNoiseSloped or
            HouseCurve.BassBoost6dB or
            HouseCurve.BassBoost12dB or
            HouseCurve.BassBoost18dB or
            HouseCurve.BassBoost24dB;
    }

    private double GetPeqFrequency(int index, double lower, double upper)
    {
        double fraction = (index + 0.5) / _peq.Length;
        return lower * Math.Pow(upper / lower, fraction);
    }

    private double GetFilterResponseDb(BiQuadFilter filter, double frequency)
    {
        double omega = 2.0 * Math.PI * frequency / _sampleRate;
        Complex z1 = Complex.FromPolarCoordinates(1.0, -omega);
        Complex z2 = z1 * z1;
        Complex numerator = filter.a0 + filter.a1 * z1 + filter.a2 * z2;
        Complex denominator = Complex.One + filter.a3 * z1 + filter.a4 * z2;
        double magnitude = numerator.Magnitude / Math.Max(1e-15, denominator.Magnitude);
        return magnitude > 1e-12 ? 20.0 * Math.Log10(magnitude) : -120.0;
    }

    private double GetUpperBandReferenceLevel(double lower, double upper)
    {
        double referenceLevelDb = 0.0;
        int referenceBandCount = 0;
        for (int band = BandCount - 1; band >= 0 && referenceBandCount < 3; band--)
        {
            double frequency = _frequencyBandsHz[band];
            if (frequency < lower || frequency > upper ||
                _rollingAverageDb[band] <= -144.0)
                continue;

            referenceLevelDb += _rollingAverageDb[band];
            referenceBandCount++;
        }

        return referenceBandCount > 0
            ? referenceLevelDb / referenceBandCount
            : -144.0;
    }

    private double GetHouseCurveDb(double frequency)
    {
        switch (SelectedHouseCurve)
        {
            case HouseCurve.PinkNoiseSloped:
                return BassShelfDb(frequency, 12.0);
            case HouseCurve.BassBoost6dB:
                return BassShelfDb(frequency, 6.0);
            case HouseCurve.BassBoost12dB:
                return BassShelfDb(frequency, 12.0);
            case HouseCurve.BassBoost18dB:
                return BassShelfDb(frequency, 18.0);
            case HouseCurve.BassBoost24dB:
                return BassShelfDb(frequency, 24.0);
            default:
                return 0.0;
        }
    }

    private double BassShelfDb(double frequency, double gain)
    {
        double lower = Math.Max(1.0, LowerCorrectionFrequencyHz);
        double upper = Math.Max(UpperCorrectionFrequencyHz, lower + 0.1);
        if (frequency >= upper)
            return 0.0;
        if (frequency <= lower)
            return gain;

        double fraction =
            Math.Log(upper / frequency) / Math.Log(upper / lower);
        return Math.Clamp(fraction, 0.0, 1.0) * gain;
    }

    private int ClosestFrequencyIndex(double frequency)
    {
        int closest = 0;
        double distance = double.MaxValue;
        for (int i = 0; i < BandCount; i++)
        {
            double next = Math.Abs(Math.Log(_frequencyBandsHz[i]) -
                Math.Log(Math.Max(1.0, frequency)));
            if (next < distance)
            {
                distance = next;
                closest = i;
            }
        }
        return closest;
    }

    private static double[] ConvertDbToPower(double[] db)
    {
        var power = new double[db.Length];
        for (int i = 0; i < db.Length; i++)
            power[i] = Math.Pow(10.0, db[i] / 10.0);
        return power;
    }

    private static double[] CreateFrequencyBands()
    {
        var bands = new double[BandCount];
        for (int i = 0; i < BandCount; i++)
        {
            double fraction = i / (double)(BandCount - 1);
            bands[i] = 1.0 * Math.Pow(20000.0 / 1.0, fraction);
        }
        return bands;
    }

    private static void PerformFft(Complex[] buffer)
    {
        int length = buffer.Length;
        for (int i = 1, j = 0; i < length; i++)
        {
            int bit = length >> 1;
            for (; (j & bit) != 0; bit >>= 1)
                j ^= bit;
            j ^= bit;
            if (i < j)
            {
                (buffer[i], buffer[j]) = (buffer[j], buffer[i]);
            }
        }

        for (int size = 2; size <= length; size <<= 1)
        {
            double angle = -2.0 * Math.PI / size;
            var step = new Complex(Math.Cos(angle), Math.Sin(angle));
            for (int start = 0; start < length; start += size)
            {
                var phase = Complex.One;
                int half = size >> 1;
                for (int i = 0; i < half; i++)
                {
                    var even = buffer[start + i];
                    var odd = phase * buffer[start + i + half];
                    buffer[start + i] = even + odd;
                    buffer[start + i + half] = even - odd;
                    phase *= step;
                }
            }
        }
    }

    #region IFilter
    public bool FilterEnabled { get; set; }
    public IFilter GetFilter => this;
    public FilterTypes FilterType { get; } = FilterTypes.BassRestore;
    public FilterProcessingTypes FilterProcessingType { get; } =
        FilterProcessingTypes.WholeBlock;

    public IFilter DeepClone()
    {
        return CommonFunctions.DeepClone(this);
    }
    #endregion
}