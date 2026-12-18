namespace Test_Project_1;

using BassThatHz_ASIO_DSP_Processor;
using System.Numerics;
using System.Linq;
using NAudio.Dsp;

[TestClass]
public class Test_BassRestore
{
    [TestMethod]
    public void Settings_AreNormalizedAndTargetsHaveFourCurves()
    {
        var filter = new BassRestore
        {
            AnalysisMemorySeconds = 1.0,
            PollingIntervalSeconds = 20.0,
            LowerCorrectionFrequencyHz = 40.0,
            UpperCorrectionFrequencyHz = 10.0,
            MaximumCorrectionDb = 50.0
        };

        filter.ResetSampleRate(48000);
        filter.ApplySettings();

        Assert.AreEqual(60.0, filter.AnalysisMemorySeconds);
        Assert.AreEqual(10.0, filter.PollingIntervalSeconds);
        Assert.IsTrue(filter.UpperCorrectionFrequencyHz >=
            filter.LowerCorrectionFrequencyHz);
        Assert.AreEqual(51.0, filter.MaximumCorrectionDb);
        Assert.AreEqual(64, filter.FrequencyBandsHz.Count);
        Assert.AreEqual(64, filter.RollingAverageResponseDb.Count);
        Assert.AreEqual(64, filter.RollingPeakResponseDb.Count);
        Assert.AreEqual(64, filter.TargetAverageResponseDb.Count);
        Assert.AreEqual(64, filter.TargetPeakResponseDb.Count);
    }

    [TestMethod]
    public void Defaults_UseEightHourMemoryAndThreeDbMaximumCorrection()
    {
        var filter = new BassRestore();

        Assert.AreEqual(480.0 * 60.0, filter.AnalysisMemorySeconds);
        Assert.AreEqual(3.0, filter.MaximumCorrectionDb);

        filter.MaximumCorrectionDb = 100.0;
        filter.ApplySettings();

        Assert.AreEqual(96.0, filter.MaximumCorrectionDb);
    }

    [TestMethod]
    public void Transform_FillsAnalysisAndReturnsInput()
    {
        var filter = new BassRestore
        {
            FilterEnabled = true,
            PollingIntervalSeconds = 0.1
        };
        filter.ResetSampleRate(48000);

        var input = new double[32768];
        for (int i = 0; i < input.Length; i++)
            input[i] = 0.1 * Math.Sin(2.0 * Math.PI * 20.0 * i / 48000.0);

        var stream = new DSP_Stream();
        var result = filter.Transform(input, stream);

        Assert.AreSame(input, result);
        Assert.IsTrue(filter.AnalysisProgress <= 1.0);
        Assert.AreEqual(5, filter.ActiveCorrections.Count);
        Assert.IsTrue(filter.RollingPeakResponseDb[0] >=
            filter.RollingAverageResponseDb[0]);
        Assert.IsTrue(filter.TargetPeakResponseDb.All(value => value <= 0.0));
        Assert.IsTrue(filter.TargetAverageResponseDb.All(value => value <= 0.0));
        for (int band = 0; band < filter.FrequencyBandsHz.Count; band++)
        {
            double expectedAverage = Math.Clamp(
                filter.RollingAverageResponseDb[band] +
                filter.CorrectionCurveDb[band],
                -144.0,
                0.0);
            double expectedPeak = Math.Clamp(
                filter.RollingPeakResponseDb[band] +
                filter.CorrectionCurveDb[band],
                -144.0,
                0.0);
            Assert.AreEqual(expectedAverage, filter.TargetAverageResponseDb[band], 0.001);
            Assert.AreEqual(expectedPeak, filter.TargetPeakResponseDb[band], 0.001);
            if (filter.FrequencyBandsHz[band] >= filter.LowerCorrectionFrequencyHz &&
                filter.FrequencyBandsHz[band] <= filter.UpperCorrectionFrequencyHz)
            {
                Assert.IsTrue(
                    filter.CorrectionCurveDb[band] <=
                        Math.Max(0.0, -filter.RollingPeakResponseDb[band]) + 0.1,
                    $"Correction exceeded headroom at {filter.FrequencyBandsHz[band]:0.0} Hz.");
            }
        }
        Assert.IsTrue(filter.ActiveCorrections.All(item => item.GainDb >= 0.0));
    }

    [TestMethod]
    public void ResetAnalysis_ClearsRollingDataOnNextTransform()
    {
        var filter = new BassRestore();
        filter.ResetSampleRate(48000);

        filter.ResetAnalysis();
        Assert.IsTrue(filter.AnalysisResetPending);

        filter.Transform(new double[1], new DSP_Stream());

        Assert.IsFalse(filter.AnalysisResetPending);
        Assert.IsTrue(filter.RollingPeakResponseDb.All(value => value == -144.0));
        Assert.IsTrue(filter.RollingAverageResponseDb.All(value => value == -144.0));
        Assert.IsTrue(filter.CorrectionCurveDb.All(value => value == 0.0));
        Assert.IsTrue(filter.ActiveCorrections.All(item => item.GainDb == 0.0));
    }

    [TestMethod]
    public void HouseCurveAndDeepCloneAreSupported()
    {
        var filter = new BassRestore
        {
            SelectedHouseCurve = BassRestore.HouseCurve.BassBoost12dB,
            LowerCorrectionFrequencyHz = 1.0,
            UpperCorrectionFrequencyHz = 30.0
        };
        filter.ResetSampleRate(48000);
        filter.ApplySettings();

        var clone = (BassRestore)filter.DeepClone();

        Assert.AreEqual(
            BassRestore.HouseCurve.BassBoost12dB,
            clone.SelectedHouseCurve);
        Assert.AreEqual(FilterTypes.BassRestore, clone.FilterType);
        Assert.AreEqual(1.0, clone.LowerCorrectionFrequencyHz);
        Assert.AreEqual(30.0, clone.UpperCorrectionFrequencyHz);
    }

    [TestMethod]
    public void ApplySettings_AnchorsLowShelfAtUpperCorrectionFrequency()
    {
        var filter = new BassRestore
        {
            LowerCorrectionFrequencyHz = 1.0,
            UpperCorrectionFrequencyHz = 30.0
        };
        filter.ResetSampleRate(48000);

        filter.ApplySettings();

        Assert.AreEqual(30.0, filter.ActiveCorrections[0].FrequencyHz);
    }

    [TestMethod]
    public void LowerCorrectionFrequency_DisablesLowerShelvesAndBoundsPeqFrequencies()
    {
        const double lowerFrequencyHz = 40.0;
        var filter = new BassRestore
        {
            SelectedHouseCurve = BassRestore.HouseCurve.BassBoost24dB,
            LowerCorrectionFrequencyHz = lowerFrequencyHz,
            UpperCorrectionFrequencyHz = 200.0,
            PollingIntervalSeconds = 0.1
        };
        filter.ResetSampleRate(48000);

        var random = new Random(42);
        var input = new double[32768];
        for (int i = 0; i < input.Length; i++)
            input[i] = (random.NextDouble() - 0.5) * 0.2;

        filter.Transform(input, new DSP_Stream());

        var lowShelfCorrections = filter.ActiveCorrections
            .Where(item => item.Type == "DEQ LS");
        Assert.AreEqual(3, lowShelfCorrections.Count());
        Assert.IsTrue(lowShelfCorrections.All(item => item.GainDb == 0.0));

        var peqCorrections = filter.ActiveCorrections
            .Where(item => item.Type == "DEQ PEQ");
        Assert.IsTrue(peqCorrections.All(item =>
            item.FrequencyHz >= lowerFrequencyHz &&
            item.FrequencyHz <= filter.UpperCorrectionFrequencyHz));
    }

    [TestMethod]
    public void PeakingEqGainUpdate_DoesNotAddBroadbandOffset()
    {
        var peq = new BiQuadFilter();
        peq.PeakingEQ(48000, 20.0, 1.2, 0.0);
        peq.UpdateGain(18.0);

        Assert.AreEqual(18.0, GetResponseDb(peq, 20.0, 48000), 0.01);
        Assert.AreEqual(0.0, GetResponseDb(peq, 20000.0, 48000), 0.01);
    }

    [TestMethod]
    public void CuttingRequiresExplicitUserApproval()
    {
        var filter = new BassRestore
        {
            AllowCutting = false
        };
        filter.ApplySettings();

        Assert.IsFalse(filter.AllowCutting);

        var clone = (BassRestore)filter.DeepClone();
        clone.AllowCutting = true;

        Assert.IsTrue(clone.AllowCutting);
    }

    private static double GetResponseDb(BiQuadFilter filter, double frequency, double sampleRate)
    {
        Complex z1 = Complex.FromPolarCoordinates(
            1.0,
            -2.0 * Math.PI * frequency / sampleRate);
        Complex z2 = z1 * z1;
        Complex numerator = filter.a0 + filter.a1 * z1 + filter.a2 * z2;
        Complex denominator = Complex.One + filter.a3 * z1 + filter.a4 * z2;
        return 20.0 * Math.Log10(numerator.Magnitude / denominator.Magnitude);
    }

    [TestMethod]
    public void NearFullScalePeakLeavesNoBoostHeadroom()
    {
        var filter = new BassRestore
        {
            PollingIntervalSeconds = 0.1
        };
        filter.ResetSampleRate(48000);

        var input = new double[32768];
        for (int i = 0; i < input.Length; i++)
            input[i] = 0.999 * Math.Sin(2.0 * Math.PI * 20.0 * i / 48000.0);

        filter.Transform(input, new DSP_Stream());

        Assert.IsTrue(filter.ActiveCorrections.All(item => item.GainDb <= 0.1));
    }
}
