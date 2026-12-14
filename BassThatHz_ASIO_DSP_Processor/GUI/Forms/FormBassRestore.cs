#nullable enable

namespace BassThatHz_ASIO_DSP_Processor.GUI.Forms;

#region Usings
using DSPLib;
using NAudio.Dsp;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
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

public partial class FormBassRestore : Form
{
    #region Variables       
    private const double MagnitudeAxisIntervalDb = 12.0;

    protected List<IFilter>? ParentFilters;

    protected List<IFilter> Filters = new();
    // Cached chart/series references to avoid repeated name lookups and allocations
    private ChartArea? _chartArea0;
    private Series? _seriesMag;
    private Series? _seriesDummy;
    private BassRestore? _bassRestore;
    private ComboBox? _houseCurveCombo;
    private TrackBar? _memoryTrackBar;
    private TrackBar? _pollTrackBar;
    private TrackBar? _maximumCorrectionTrackBar;
    private TrackBar? _chartFloorTrackBar;
    private TextBox? _lowerFrequencyText;
    private TextBox? _upperFrequencyText;
    private CheckBox? _allowCuttingCheckBox;
    private ListBox? _activeFiltersList;
    private System.Windows.Forms.Timer? _refreshTimer;
    private Label? _memoryLabel;
    private Label? _pollLabel;
    private Label? _maximumCorrectionLabel;
    private Label? _chartFloorLabel;
    private Button? _saveButton;
    private Button? _resetButton;
    #endregion

    #region Constructor and Init
    public FormBassRestore()
    {
        InitializeComponent();
        this.InitDefaults();
    }
    #endregion

    #region Public
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SavedChanges { get; protected set; } = false;

    public void SetBassRestore(BassRestore filter)
    {
        _bassRestore = filter ?? throw new ArgumentNullException(nameof(filter));
        InitializeBassRestoreControls();
        RefreshBassRestoreChart();
        FormClosed += (s, e) =>
        {
            if (_refreshTimer != null)
            {
                _refreshTimer.Stop();
                _refreshTimer.Dispose();
                _refreshTimer = null;
            }
        };
    }
    #endregion

    #region Event Handlers

    protected void SaveAndClose_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            //Suppressed (non-interactive/test) default is Yes: the save was explicitly requested.
            DialogResult result = Debug.ShowMessage(
            "Are you sure you want to save changes and close this form?",
            "Confirm Save Changes",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, DialogResult.Yes);

            if (result == DialogResult.Yes)
            {
                //Save Changes
                ApplyBassRestoreSettings();
                this.SavedChanges = true;
                this.ParentFilters?.Clear();
                this.ParentFilters?.AddRange(this.Filters);

                // Close the current form
                this.Close();
            }
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void DiscardAndClose_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            //Suppressed (non-interactive/test) default is Yes: the discard was explicitly requested.
            DialogResult result = Debug.ShowMessage(
            "Are you sure you want to discard changes and close this form?",
            "Confirm Discard Changes",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, DialogResult.Yes);

            if (result == DialogResult.Yes)
                this.Close();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }
    #endregion

    #region Protected Functions

    protected void InitDefaults()
    {
        this.GPEQ_Chart.SuppressExceptions = true;

        // Cache chart elements for performance to avoid repeated dictionary lookups
        if (this.GPEQ_Chart.ChartAreas.Count > 0)
            _chartArea0 = this.GPEQ_Chart.ChartAreas[0];

        if (this.GPEQ_Chart.Series.FindByName("Series1") != null)
            _seriesMag = this.GPEQ_Chart.Series["Series1"];

        // Ensure a Dummy series exists once
        if (this.GPEQ_Chart.Series.FindByName("Dummy") == null)
        {
            _seriesDummy = new Series("Dummy");
            _seriesDummy.ChartType = SeriesChartType.Point;
            _seriesDummy.YAxisType = AxisType.Primary;
            _seriesDummy.IsVisibleInLegend = false;
            _seriesDummy.Points.AddXY(0, 0);
            this.GPEQ_Chart.Series.Add(_seriesDummy);
        }
        else
        {
            _seriesDummy = this.GPEQ_Chart.Series["Dummy"];
        }

        EnsureBassRestoreSeries();
    }

    private void InitializeBassRestoreControls()
    {
        if (_bassRestore == null || _houseCurveCombo != null)
        {
            RefreshBassRestoreChart();
            return;
        }

        var houseLabel = new Label
        {
            Location = new System.Drawing.Point(10, 350),
            Size = new System.Drawing.Size(90, 20),
            Text = "House curve:"
        };
        _houseCurveCombo = new ComboBox
        {
            Location = new System.Drawing.Point(100, 347),
            Size = new System.Drawing.Size(150, 23),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _houseCurveCombo.Items.AddRange(Enum.GetNames(typeof(BassRestore.HouseCurve)));
        _houseCurveCombo.SelectedIndex =
            (int)_bassRestore.SelectedHouseCurve;
        _houseCurveCombo.SelectedIndexChanged += (s, e) =>
            RefreshBassRestoreChart();

        _memoryLabel = new Label
        {
            Location = new System.Drawing.Point(265, 350),
            Size = new System.Drawing.Size(110, 20),
            Text = "Memory:"
        };
        _memoryTrackBar = new TrackBar
        {
            Location = new System.Drawing.Point(375, 344),
            Size = new System.Drawing.Size(165, 32),
            AutoSize = false,
            Minimum = 1,
            Maximum = 480,
            TickFrequency = 30,
            Value = (int)Math.Clamp(
                _bassRestore.AnalysisMemorySeconds / 60.0, 1, 480)
        };
        _memoryTrackBar.ValueChanged += (s, e) =>
        {
            if (_memoryLabel != null)
                _memoryLabel.Text =
                    $"Memory: {_memoryTrackBar.Value} min";
        };
        _memoryLabel.Text =
            $"Memory: {_memoryTrackBar.Value} min";

        _pollLabel = new Label
        {
            Location = new System.Drawing.Point(540, 350),
            Size = new System.Drawing.Size(105, 20),
            Text = "Polling:"
        };
        _pollTrackBar = new TrackBar
        {
            Location = new System.Drawing.Point(650, 344),
            Size = new System.Drawing.Size(130, 32),
            AutoSize = false,
            Minimum = 1,
            Maximum = 100,
            TickFrequency = 10,
            Value = (int)Math.Clamp(
                _bassRestore.PollingIntervalSeconds * 10.0, 1, 100)
        };
        _pollTrackBar.ValueChanged += (s, e) =>
        {
            if (_pollLabel != null)
                _pollLabel.Text =
                    $"Polling: {_pollTrackBar.Value / 10.0:0.0} s";
        };
        _pollLabel.Text =
            $"Polling: {_pollTrackBar.Value / 10.0:0.0} s";

        _maximumCorrectionLabel = new Label
        {
            Location = new System.Drawing.Point(785, 350),
            Size = new System.Drawing.Size(105, 20),
            Text = "Max DEQ:"
        };
        _maximumCorrectionTrackBar = new TrackBar
        {
            Location = new System.Drawing.Point(890, 344),
            Size = new System.Drawing.Size(225, 32),
            AutoSize = false,
            Minimum = 1,
            Maximum = 32,
            TickFrequency = 3,
            Value = (int)Math.Clamp(
                Math.Round(
                    _bassRestore.MaximumCorrectionDb / 3.0,
                    MidpointRounding.AwayFromZero),
                1,
                32)
        };
        _maximumCorrectionTrackBar.ValueChanged += (s, e) =>
        {
            if (_maximumCorrectionLabel != null)
                _maximumCorrectionLabel.Text =
                    $"Max DEQ: {_maximumCorrectionTrackBar.Value * 3} dB";
        };
        _maximumCorrectionLabel.Text =
            $"Max DEQ: {_maximumCorrectionTrackBar.Value * 3} dB";

        var lowerLabel = new Label
        {
            Location = new System.Drawing.Point(10, 390),
            Size = new System.Drawing.Size(160, 20),
            Text = "Lower correction Hz:"
        };
        _lowerFrequencyText = new TextBox
        {
            Location = new System.Drawing.Point(170, 387),
            Size = new System.Drawing.Size(80, 23),
            Text = _bassRestore.LowerCorrectionFrequencyHz.ToString(
                System.Globalization.CultureInfo.InvariantCulture)
        };

        var upperLabel = new Label
        {
            Location = new System.Drawing.Point(260, 390),
            Size = new System.Drawing.Size(160, 20),
            Text = "Upper correction Hz:"
        };
        _upperFrequencyText = new TextBox
        {
            Location = new System.Drawing.Point(420, 387),
            Size = new System.Drawing.Size(80, 23),
            Text = _bassRestore.UpperCorrectionFrequencyHz.ToString(
                System.Globalization.CultureInfo.InvariantCulture)
        };

        _allowCuttingCheckBox = new CheckBox
        {
            Location = new System.Drawing.Point(530, 388),
            Size = new System.Drawing.Size(160, 24),
            Text = "Allow cutting EQ",
            Checked = _bassRestore.AllowCutting,
            AutoSize = true
        };

        _chartFloorLabel = new Label
        {
            Location = new System.Drawing.Point(700, 390),
            Size = new System.Drawing.Size(135, 20)
        };
        _chartFloorTrackBar = new TrackBar
        {
            Location = new System.Drawing.Point(835, 384),
            Size = new System.Drawing.Size(280, 32),
            AutoSize = false,
            Minimum = -144,
            Maximum = -36,
            TickFrequency = 12,
            Value = -120
        };
        _chartFloorTrackBar.ValueChanged += (s, e) =>
        {
            if (_chartFloorLabel != null)
                _chartFloorLabel.Text =
                    $"Chart floor: {_chartFloorTrackBar.Value} dBFS";
            if (_chartArea0 != null)
            {
                ConfigureMagnitudeAxis(_chartArea0, _chartFloorTrackBar.Value);
                GPEQ_Chart.Invalidate();
            }
        };
        _chartFloorLabel.Text =
            $"Chart floor: {_chartFloorTrackBar.Value} dBFS";

        _activeFiltersList = new ListBox
        {
            Location = new System.Drawing.Point(10, 420),
            Size = new System.Drawing.Size(1110, 165),
            Font = new System.Drawing.Font(
                "Consolas",
                9F,
                System.Drawing.FontStyle.Regular)
        };

        Controls.Add(houseLabel);
        Controls.Add(_houseCurveCombo);
        Controls.Add(_memoryLabel);
        Controls.Add(_memoryTrackBar);
        Controls.Add(_pollLabel);
        Controls.Add(_pollTrackBar);
        Controls.Add(_maximumCorrectionLabel);
        Controls.Add(_maximumCorrectionTrackBar);
        Controls.Add(lowerLabel);
        Controls.Add(_lowerFrequencyText);
        Controls.Add(upperLabel);
        Controls.Add(_upperFrequencyText);
        Controls.Add(_allowCuttingCheckBox);
        Controls.Add(_chartFloorLabel);
        Controls.Add(_chartFloorTrackBar);
        Controls.Add(_activeFiltersList);

        _lowerFrequencyText.BringToFront();
        _upperFrequencyText.BringToFront();

        SaveAndClose_BTN.Location = new System.Drawing.Point(780, 602);
        SaveAndClose_BTN.Size = new System.Drawing.Size(145, 25);
        SaveAndClose_BTN.Text = "Save and Close";
        DiscardAndClose_BTN.Location = new System.Drawing.Point(1010, 602);
        DiscardAndClose_BTN.Size = new System.Drawing.Size(115, 25);

        _saveButton = new Button
        {
            Location = new System.Drawing.Point(700, 602),
            Size = new System.Drawing.Size(70, 25),
            Text = "Save",
            UseVisualStyleBackColor = true
        };
        _saveButton.Click += (s, e) =>
        {
            try
            {
                ApplyBassRestoreSettings();
                SavedChanges = true;
            }
            catch (Exception ex)
            {
                Error(ex);
            }
        };
        _resetButton = new Button
        {
            Location = new System.Drawing.Point(610, 602),
            Size = new System.Drawing.Size(80, 25),
            Text = "Reset",
            UseVisualStyleBackColor = true
        };
        _resetButton.Click += (s, e) =>
        {
            try
            {
                _bassRestore.ResetAnalysis();
                ClearAnalysisDisplay();
            }
            catch (Exception ex)
            {
                Error(ex);
            }
        };
        Controls.Add(_saveButton);
        Controls.Add(_resetButton);

        _refreshTimer = new System.Windows.Forms.Timer
        {
            Interval = 500
        };
        _refreshTimer.Tick += (s, e) => RefreshBassRestoreChart();
        _refreshTimer.Start();
    }

    private void ApplyBassRestoreSettings()
    {
        if (_bassRestore == null)
            return;

        if (_houseCurveCombo != null &&
            Enum.TryParse<BassRestore.HouseCurve>(
                _houseCurveCombo.SelectedItem?.ToString(),
                out var houseCurve))
            _bassRestore.SelectedHouseCurve = houseCurve;
        if (_memoryTrackBar != null)
            _bassRestore.AnalysisMemorySeconds =
                _memoryTrackBar.Value * 60.0;
        if (_pollTrackBar != null)
            _bassRestore.PollingIntervalSeconds =
                _pollTrackBar.Value / 10.0;
        if (_maximumCorrectionTrackBar != null)
            _bassRestore.MaximumCorrectionDb =
                _maximumCorrectionTrackBar.Value * 3.0;
        if (_lowerFrequencyText != null &&
            double.TryParse(
                _lowerFrequencyText.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double lower))
            _bassRestore.LowerCorrectionFrequencyHz = lower;
        if (_upperFrequencyText != null &&
            double.TryParse(
                _upperFrequencyText.Text,
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out double upper))
            _bassRestore.UpperCorrectionFrequencyHz = upper;
        if (_allowCuttingCheckBox != null)
            _bassRestore.AllowCutting = _allowCuttingCheckBox.Checked;

        _bassRestore.ApplySettings();
        _bassRestore.ResetAnalysis();
        ClearAnalysisDisplay();
    }

    private void EnsureBassRestoreSeries()
    {
        string[] names =
        {
            "Target Peak",
            "Target Average",
            "Rolling Peak",
            "Rolling Average",
            "Correction EQ"
        };
        System.Drawing.Color[] colors =
        {
            System.Drawing.Color.Red,
            System.Drawing.Color.Orange,
            System.Drawing.Color.Blue,
            System.Drawing.Color.Green,
            System.Drawing.Color.Purple
        };

        if (GPEQ_Chart.Legends.FindByName("BassRestoreLegend") == null)
        {
            GPEQ_Chart.Legends.Add(new Legend("BassRestoreLegend")
            {
                Docking = Docking.Top,
                Alignment = System.Drawing.StringAlignment.Center,
                IsDockedInsideChartArea = false
            });
        }

        if (GPEQ_Chart.Series.FindByName("Series1") is Series originalSeries1)
            originalSeries1.IsVisibleInLegend = false;
        if (GPEQ_Chart.Series.FindByName("Series2") is Series originalSeries2)
            originalSeries2.IsVisibleInLegend = false;

        for (int i = 0; i < names.Length; i++)
        {
            var series = GPEQ_Chart.Series.FindByName(names[i])
                ?? GPEQ_Chart.Series.Add(names[i]);
            series.ChartType = SeriesChartType.Line;
            series.ChartArea = "ChartArea1";
            series.BorderWidth = i < 2 ? 2 : 3;
            series.Color = colors[i];
            series.IsVisibleInLegend = true;
            series.Legend = "BassRestoreLegend";
            series.YAxisType = i == names.Length - 1
                ? AxisType.Secondary
                : AxisType.Primary;
        }
    }

    private void RefreshBassRestoreChart()
    {
        if (_bassRestore == null)
            return;
        if (_bassRestore.AnalysisResetPending)
            return;

        EnsureBassRestoreSeries();
        var frequencies = _bassRestore.FrequencyBandsHz;
        var targetAverage = _bassRestore.TargetAverageResponseDb;
        var targetPeak = _bassRestore.TargetPeakResponseDb;
        var rollingAverage = _bassRestore.RollingAverageResponseDb;
        var rollingPeak = _bassRestore.RollingPeakResponseDb;
        var correctionCurve = _bassRestore.CorrectionCurveDb;

        GPEQ_Chart.SuspendLayout();
        BindBassRestoreSeries("Target Peak", frequencies, targetPeak);
        BindBassRestoreSeries("Target Average", frequencies, targetAverage);
        BindBassRestoreSeries("Rolling Peak", frequencies, rollingPeak);
        BindBassRestoreSeries("Rolling Average", frequencies, rollingAverage);
        BindBassRestoreSeries("Correction EQ", frequencies, correctionCurve);

        double correctionAxisLimit = 24.0;
        for (int i = 0; i < correctionCurve.Count; i++)
        {
            double correctionMagnitude = Math.Abs(correctionCurve[i]);
            if (double.IsFinite(correctionMagnitude))
                correctionAxisLimit = Math.Max(correctionAxisLimit, correctionMagnitude);
        }
        correctionAxisLimit = Math.Ceiling(correctionAxisLimit / 6.0) * 6.0;

        if (_chartArea0 != null)
        {
            _chartArea0.AxisX.Minimum = 1;
            _chartArea0.AxisX.Maximum = 20000;
            _chartArea0.AxisX.IsLogarithmic = true;
            ConfigureMagnitudeAxis(
                _chartArea0,
                _chartFloorTrackBar?.Value ?? -120);
            _chartArea0.AxisY2.Minimum = -correctionAxisLimit;
            _chartArea0.AxisY2.Maximum = correctionAxisLimit;
            _chartArea0.AxisY2.Interval = 6;
            _chartArea0.AxisY2.Title = "Correction EQ (dB)";
            _chartArea0.AxisY2.MajorGrid.Enabled = false;
        }

        GPEQ_Chart.ResumeLayout();

        if (_activeFiltersList != null)
        {
            _activeFiltersList.BeginUpdate();
            _activeFiltersList.Items.Clear();
            foreach (var correction in _bassRestore.ActiveCorrections)
            {
                if (correction.Type == "DEQ PEQ" &&
                    Math.Round(correction.GainDb, 1, MidpointRounding.AwayFromZero) == 0.0)
                    continue;

                _activeFiltersList.Items.Add(
                    $"{correction.Type} | " +
                    $"{correction.FrequencyHz:0.0} Hz | " +
                    $"{correction.GainDb:+0.0;-0.0;0.0} dB | " +
                    $"Q {correction.Q:0.00} | " +
                    $"Max {correction.MaximumGainDb:0.0} dB");
            }
            _activeFiltersList.EndUpdate();
        }
    }

    private void ClearAnalysisDisplay()
    {
        foreach (string seriesName in new[]
        {
            "Rolling Peak",
            "Rolling Average",
            "Correction EQ"
        })
        {
            var series = GPEQ_Chart.Series.FindByName(seriesName);
            series?.Points.Clear();
        }

        _activeFiltersList?.Items.Clear();
    }

    private static void ConfigureMagnitudeAxis(ChartArea chartArea, double minimum)
    {
        chartArea.AxisY.Minimum = minimum;
        chartArea.AxisY.Maximum = 0.0;
        chartArea.AxisY.Interval = MagnitudeAxisIntervalDb;
        chartArea.AxisY.IntervalType = DateTimeIntervalType.Number;
        chartArea.AxisY.IntervalOffset =
            (-minimum) % MagnitudeAxisIntervalDb;
        chartArea.AxisY.IntervalOffsetType = DateTimeIntervalType.Number;
        chartArea.AxisY.Title = "Magnitude (dBFS)";
    }

    private void BindBassRestoreSeries(
        string name,
        IReadOnlyList<double> frequencies,
        IReadOnlyList<double> values)
    {
        var series = GPEQ_Chart.Series[name];
        series.Points.Clear();
        for (int i = 0; i < frequencies.Count; i++)
            series.Points.AddXY(frequencies[i], values[i]);
    }

    protected void DisplayMagnitudeResponse()
    {
        int FFTSize = 262144; // Size of FFT
        int ZeroPadding = 0;              // Additional zero-padding (if desired)
        double WindowScaleFactor = 1.0;   // Window compensation factor (if using window)
        var WindowType = DSP.Window.Type.None;
        double sampleRate = Program.DSP_Info.InSampleRate;
        var temp_FFT = new FFT(FFTSize, ZeroPadding);

        double[] TestSignal = BuildTestSignal(temp_FFT, FFTSize);

        // Put clean copies of the enabled filters through the test signal. BiQuadFilter is
        // stateful: transforming the live instances here would leave their delay history changed
        // after every redraw. Shelves can have particularly long low-frequency tails, making the
        // resulting response appear to drift or disappear after repeated redraws.
        double[] DataBuffer = (double[])TestSignal.Clone();
        int FilterCount = this.Filters.Count;
        for (int i = 0; i < FilterCount; i++)
        {
            var Filter = this.Filters[i];
            if (Filter == null || !Filter.FilterEnabled)
                continue;
        }

        // Calculate windowing
        var WindowCoefficients = DSP.Window.Coefficients(WindowType, FFTSize);
        WindowScaleFactor = DSP.Window.ScaleFactor.Signal(WindowCoefficients);

        // Calculate frequency axis for plotting
        double[] freqSpan = temp_FFT.FrequencySpan(sampleRate);
        freqSpan[0] = 0.0001; // avoid log(0)

        // Convert FFT results to magnitude in decibels and phase
        ComputeResponse(temp_FFT, WindowCoefficients, DataBuffer, out var magLog, out var phaseDeg);

        // Plot both magnitude and phase
        int MinHz = 1;
        int MaxHz = (int)(sampleRate / 2.0);
        Plot_FFT(this.GPEQ_Chart, MinHz, MaxHz, freqSpan, magLog, phaseDeg);
    }

    /// <summary>
    /// Builds the flat-magnitude / zero-phase test signal that every response measurement uses.
    /// </summary>
    protected static double[] BuildTestSignal(FFT fft, int fftSize)
    {
        // Create test signal (symmetric spectrum -> real time-domain signal)
        var TestSignal = new Complex[fftSize];
        for (int i = 0; i < fftSize; i++)
        {
            if (i <= fftSize / 2)
                TestSignal[i] = new Complex(1.0, 0.0); // Flat magnitude, zero phase
            else
                TestSignal[i] = Complex.Conjugate(TestSignal[fftSize - i]);
        }

        return fft.Perform_IFFT(TestSignal);
    }

    /// <summary>
    /// FFTs a filtered test signal and hands back the real (non-mirrored) half of the spectrum as
    /// magnitude in dBV and phase in degrees.
    /// </summary>
    protected static void ComputeResponse(FFT fft, double[] windowCoefficients, double[] dataBuffer,
                                          out double[] magLog, out double[] phaseDeg)
    {
        // Perform FFT of the result
        Complex[] FreqResponseFFT = fft.Perform_FFT(dataBuffer, windowCoefficients);

        // Keep only the real (non-mirrored) half of the spectrum
        int HalfLen = FreqResponseFFT.Length / 2 + 1;
        var RealHalf = new Complex[HalfLen];
        Array.Copy(FreqResponseFFT, RealHalf, HalfLen);

        double[] Mag = DSP.ConvertComplex.ToMagnitude(RealHalf);
        magLog = DSP.ConvertMagnitude.ToMagnitudeDBV(Mag);
        phaseDeg = DSP.ConvertComplex.ToPhaseDegrees(RealHalf);
    }

    protected void Plot_FFT(Chart chartControl, double min, double max, double[] xData, double[] magData, double[] phaseData)
    {

        chartControl.SuspendLayout();

        var chartArea = _chartArea0 ?? chartControl.ChartAreas[0];

        // The primary left axis shows dBFS; correction gain uses AxisY2 on the right.
        ConfigureMagnitudeAxis(
            chartArea,
            _chartFloorTrackBar?.Value ?? -120);
        //DEFECT FIX: double.Parse on user-editable text boxes escalated a half-typed value into
        //the "A fatal error has occured / abort the app?" dialog. Fall back to the existing axis
        //bounds when the text is not a valid number.
        chartArea.AxisY.MinorGrid.Enabled = true;
        chartArea.AxisY.MinorGrid.Interval = 6;
        chartArea.AxisY.Title = "Magnitude (dBFS)";

        // Configure X-axis (frequency)
        chartArea.AxisX.IntervalType = DateTimeIntervalType.Number;
        chartArea.AxisX.MinorGrid.Enabled = true;
        chartArea.AxisX.MinorGrid.Interval = 1;
        chartArea.AxisX.Minimum = min;
        chartArea.AxisX.Maximum = max;
        chartArea.AxisX.IsLogarithmic = true;
        chartArea.AxisX.Title = "Frequency (Hz)";

        // Configure secondary Y-axis for correction gain in dB.
        chartArea.AxisY2.Title = "Correction EQ (dB)";
        chartArea.AxisY2.MajorGrid.Enabled = false;
        chartArea.AxisY2.MinorGrid.Enabled = false;
        chartArea.AxisY2.Minimum = -24;
        chartArea.AxisY2.Maximum = 24;
        chartArea.AxisY2.Interval = 6;

        var series1 = _seriesMag ?? chartControl.Series.FindByName("Series1") ?? chartControl.Series.Add("Series1");

        series1.YAxisType = AxisType.Primary;
        series1.ChartType = SeriesChartType.Line;
        series1.Color = System.Drawing.Color.Blue;
        series1.BorderWidth = 2;

        series1.Points.Clear();
        series1.Points.DataBindXY(xData, magData);

        if (_seriesDummy == null)
        {
            if (chartControl.Series.FindByName("Dummy") == null)
            {
                _seriesDummy = new Series("Dummy");
                _seriesDummy.ChartType = SeriesChartType.Point;
                _seriesDummy.YAxisType = AxisType.Primary;
                _seriesDummy.IsVisibleInLegend = false;
                _seriesDummy.Points.AddXY(0, 0);
                chartControl.Series.Add(_seriesDummy);
            }
            else
            {
                _seriesDummy = chartControl.Series["Dummy"];
            }
        }
        if (_seriesDummy != null)
            _seriesDummy.Enabled = true;

        chartControl.ResumeLayout();
    }

    #endregion

    #region Error Handling
    protected void Error(Exception ex)
    {
        Debug.Error(ex);
    }
    #endregion
}