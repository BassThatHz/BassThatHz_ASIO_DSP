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
    protected List<IFilter>? ParentFilters;

    protected List<IFilter> Filters = new();
    // Cached chart/series references to avoid repeated name lookups and allocations
    private ChartArea? _chartArea0;
    private Series? _seriesMag;
    private Series? _seriesPhase;
    private Series? _seriesDummy;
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

        // Configure magnitude axis (primary Y-axis)
        chartArea.AxisY.Interval = 12;
        chartArea.AxisY.IntervalType = DateTimeIntervalType.Number;
        //DEFECT FIX: double.Parse on user-editable text boxes escalated a half-typed value into
        //the "A fatal error has occured / abort the app?" dialog. Fall back to the existing axis
        //bounds when the text is not a valid number.
        double Local_MaxDb = 0;
        chartArea.AxisY.Maximum = Local_MaxDb;

        double Local_MinDb = -144; 
        chartArea.AxisY.Minimum = Local_MinDb;

        chartArea.AxisY.MinorGrid.Enabled = true;
        chartArea.AxisY.MinorGrid.Interval = 3;
        chartArea.AxisY.Title = "Magnitude (dB)";

        // Configure X-axis (frequency)
        chartArea.AxisX.IntervalType = DateTimeIntervalType.Number;
        chartArea.AxisX.MinorGrid.Enabled = true;
        chartArea.AxisX.MinorGrid.Interval = 1;
        chartArea.AxisX.Minimum = min;
        chartArea.AxisX.Maximum = max;
        chartArea.AxisX.IsLogarithmic = true;
        chartArea.AxisX.Title = "Frequency (Hz)";

        // Configure secondary Y-axis for Phase
        chartArea.AxisY2.Title = "Phase (Degrees)";
        chartArea.AxisY2.MajorGrid.Enabled = false;
        chartArea.AxisY2.MinorGrid.Enabled = false;
        chartArea.AxisY2.Minimum = -180;
        chartArea.AxisY2.Maximum = 180;
        chartArea.AxisY2.Interval = 90;

        var series1 = _seriesMag ?? chartControl.Series.FindByName("Series1") ?? chartControl.Series.Add("Series1");
        var series2 = _seriesPhase ?? chartControl.Series.FindByName("Series2") ?? chartControl.Series.Add("Series2");

        series1.YAxisType = AxisType.Primary;
        series1.ChartType = SeriesChartType.Line;
        series1.Color = System.Drawing.Color.Blue;
        series1.BorderWidth = 2;

        series2.YAxisType = AxisType.Secondary;
        series2.ChartType = SeriesChartType.Line;
        series2.Color = System.Drawing.Color.Red;
        series2.BorderWidth = 2;

        series1.Points.Clear();
        series1.Points.DataBindXY(xData, magData);

        series2.Points.Clear();
        series2.Points.DataBindXY(xData, phaseData);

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