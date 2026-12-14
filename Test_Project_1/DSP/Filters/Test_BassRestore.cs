namespace Test_Project_1;

using BassThatHz_ASIO_DSP_Processor;
using System.Linq;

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
        Assert.AreEqual(24.0, filter.MaximumCorrectionDb);
        Assert.AreEqual(64, filter.FrequencyBandsHz.Count);
        Assert.AreEqual(64, filter.RollingAverageResponseDb.Count);
        Assert.AreEqual(64, filter.RollingPeakResponseDb.Count);
        Assert.AreEqual(64, filter.TargetAverageResponseDb.Count);
        Assert.AreEqual(64, filter.TargetPeakResponseDb.Count);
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
        Assert.IsTrue(filter.RollingPeakResponseDb.All(value => value == -120.0));
        Assert.IsTrue(filter.RollingAverageResponseDb.All(value => value == 0.0));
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
}
