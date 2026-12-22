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
using System.Threading.Tasks;
using REW_API;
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

public partial class FormGPEQ : Form
{
    #region Variables       
    protected List<IFilter>? ParentFilters;

    protected List<IFilter> Filters = new();
    private readonly REW_API REW_API = new();
    // Cached chart/series references to avoid repeated name lookups and allocations
    private ChartArea? _chartArea0;
    private Series? _seriesMag;
    private Series? _seriesPhase;
    private Series? _seriesDummy;

    // Per-filter (Component / Individual) traces. Unlike the three series above these are created
    // and destroyed on demand, because how many of them there are depends on the filter list.
    private readonly List<Series> _perFilterSeries = new();

    // Every trace gets its own colour - a filter's magnitude and phase included - so each one can be
    // picked out of a chart that carries all of them at once. Colours are keyed on the filter
    // INSTANCE, not on its list index, so they survive a filter being moved up/down or deleted. A
    // plain list is enough: the lookup runs once per filter per redraw over a handful of filters.
    private readonly List<(IFilter Filter, System.Drawing.Color MagColor, System.Drawing.Color PhaseColor)> _filterColors = new();

    // Where the last trace colour was taken from along the usable hue arcs. Negative until the
    // first colour is handed out, which is when the random starting point is chosen.
    private double _nextHuePosition = -1;
    private readonly Random _colorRandom = new();
    #endregion

    #region Constructor and Init
    public FormGPEQ()
    {
        InitializeComponent();
        this.InitDefaults();
    }
    #endregion

    #region Public
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SavedChanges { get; protected set; } = false;

    public ListBox.ObjectCollection GetListBoxItems()
    {
        if (this.SavedChanges)
        {
            return this.Filters_LSB.Items;
        }
        else
        {
            return new ListBox().Items;
        }
    }

    public void SetFilters(List<IFilter>? filters)
    {
        this.ParentFilters = filters;

        if (filters != null)
        {
            foreach (var Filter in filters)
            {
                var TempFilter = CopyFilter(Filter);
                if (TempFilter != null)
                    this.Filters.Add(TempFilter);
            }
        }

        this.DisplayFilters();
        this.SelectFirstListBoxItem();
        this.DisplayMagnitudeResponse();
    }

    public string GetListText(IFilter input)
    {
        var EnabledStatus = input.FilterEnabled ? "Enabled" : "Disabled";
        var ReturnValue = EnabledStatus;

        if (input is BiQuadFilter Biquad)
        {
            if (Biquad.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.LT)
            {
                ReturnValue += " LT Source: " + Biquad.LinkwitzSourceFrequency + " Hz / Q " + Biquad.LinkwitzSourceQ +
                    " Target: " + Biquad.LinkwitzTargetFrequency + " Hz / Q " + Biquad.LinkwitzTargetQ;
            }
            else
            {
                ReturnValue += " " + Biquad.BiQuadFilterType + " G: " + Biquad.Gain + " Q: " + Biquad.Q + " Hz: " + Biquad.Frequency;
            }
            if (Biquad.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.LS ||
                Biquad.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.HS)
                ReturnValue += " Slope: " + Biquad.Slope;
        }
        else if (input is Basic_HPF_LPF HPF_LPF)
        {
            string HPFText = " HPF: Hz(" + HPF_LPF.HPFFreq + ") " + HPF_LPF.HPFFilter.ToString();
            string LPFText = " LPF: Hz(" + HPF_LPF.LPFFreq + ") " + HPF_LPF.LPFFilter.ToString();
            ReturnValue += HPFText + LPFText;
        }

        return ReturnValue;
    }
    #endregion

    #region Event Handlers
    protected void ShowTotalMag_CHK_CheckedChanged(object sender, EventArgs e)
    {
        if (_seriesMag != null)
            _seriesMag.Enabled = this.ShowTotalMag_CHK.Checked;
        if (_chartArea0 != null)
            _chartArea0.AxisY.Enabled = AxisEnabled.True;
    }

    protected void ShowTotalPhase_CHK_CheckedChanged(object sender, EventArgs e)
    {
        if (_seriesPhase != null)
            _seriesPhase.Enabled = this.ShowTotalPhase_CHK.Checked;
        if (_chartArea0 != null)
            _chartArea0.AxisY2.Enabled = AxisEnabled.True;
    }

    protected void ShowComponentMag_CHK_CheckedChanged(object sender, EventArgs e)
    {
        this.RedrawChart();
    }

    protected void ShowComponentPhase_CHK_CheckedChanged(object sender, EventArgs e)
    {
        this.RedrawChart();
    }

    protected void ShowIndividualMag_CHK_CheckedChanged(object sender, EventArgs e)
    {
        this.RedrawChart();
    }

    protected void ShowIndividualPhase_CHK_CheckedChanged(object sender, EventArgs e)
    {
        this.RedrawChart();
    }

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

    protected void Refresh_BTN_Click(object sender, EventArgs e)
    {
        this.RedrawChart();
    }

    protected void Filters_LSB_SelectedIndexChanged(object sender, EventArgs e)
    {
        try
        {
            this.Apply_PEQ_BTN.Enabled = false;
            this.Apply_HPFLPF_BTN.Enabled = false;

            var SelectedIndex = this.Filters_LSB.SelectedIndex;
            if (SelectedIndex > -1 && this.Filters.Count > 0 && SelectedIndex < this.Filters.Count)
            {
                var TempFilter = this.Filters[SelectedIndex];
                if (TempFilter != null)
                {
                    if (TempFilter is BiQuadFilter BiquadFilter)
                    {
                        bool IsLinkwitz = BiquadFilter.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.LT;
                        this.txtF.Text = (IsLinkwitz ? BiquadFilter.LinkwitzSourceFrequency : BiquadFilter.Frequency).ToString();
                        this.txtQ.Text = (IsLinkwitz ? BiquadFilter.LinkwitzSourceQ : BiquadFilter.Q).ToString();
                        this.txtG.Text = BiquadFilter.Gain.ToString();
                        this.BiQuadType_CBO.SelectedItem = BiquadFilter.BiQuadFilterType;
                        this.txtSlope.Text = BiquadFilter.Slope.ToString();
                        this.txtLinkwitzTargetFrequency.Text =
                            (IsLinkwitz ? BiquadFilter.LinkwitzTargetFrequency : BiquadFilter.Frequency).ToString();
                        this.txtLinkwitzTargetQ.Text =
                            (IsLinkwitz ? BiquadFilter.LinkwitzTargetQ : BiquadFilter.Q).ToString();
                        this.UpdateSlopeEditor();

                        this.PEQEnabled_CHK.Checked = BiquadFilter.FilterEnabled;
                        this.Apply_PEQ_BTN.Enabled = true;
                    }
                    else if (TempFilter is Basic_HPF_LPF HPF_LPF_Filter)
                    {
                        this.HPFFreq_TXT.Text = HPF_LPF_Filter.HPFFreq.ToString();
                        this.HPF_CBO.SelectedItem = HPF_LPF_Filter.HPFFilter;

                        this.LPFFreq_TXT.Text = HPF_LPF_Filter.LPFFreq.ToString();
                        this.LPF_CBO.SelectedItem = HPF_LPF_Filter.LPFFilter;

                        this.HPF_LPF_Enabled_CHK.Checked = HPF_LPF_Filter.FilterEnabled;
                        this.Apply_HPFLPF_BTN.Enabled = true;
                    }
                }
            }

            // The Individual traces follow the list selection, so they have to be recomputed here.
            // Nothing to do when the Component traces are the ones on screen: they already cover
            // every filter and do not depend on which one is selected.
            if (this.IsIndividualMagVisible || this.IsIndividualPhaseVisible)
                this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void Add_HPFLPF_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            var Temp_Filter = new Basic_HPF_LPF();
            this.AddFilter(Temp_Filter);
            this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void Add_PEQ_BTN_Click(object sender, System.EventArgs e)
    {
        try
        {
            var Temp_Filter = new BiQuadFilter();
            this.AddFilter(Temp_Filter);
            this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void Apply_HPFLPF_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            this.ApplySettingsToCurrentSelectedFilterItem();
            this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void Apply_PEQ_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            this.ApplySettingsToCurrentSelectedFilterItem();
            this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void DeleteFilter_BTN_Click(object sender, System.EventArgs e)
    {
        try
        {
            var Index = this.Filters_LSB.SelectedIndex;
            if (Index < 0)
                return;

            this.Filters_LSB.Items.RemoveAt(Index);
            this.Filters.RemoveAt(Index);

            int NewSelectedIndex = Index - 1;
            if (NewSelectedIndex < 0 && this.Filters_LSB.Items.Count > 0)
            {
                NewSelectedIndex = 0;
            }

            this.Filters_LSB.SelectedIndex = NewSelectedIndex;

            this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void MoveFilterUp_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            var SelectedIndex = this.Filters_LSB.SelectedIndex;
            if (SelectedIndex == -1)
                return;

            var OldIndex = SelectedIndex;
            var NewIndex = OldIndex - 1;
            if (NewIndex > -1)
            {
                var SelectedFilter = this.Filters[OldIndex];
                this.Filters.RemoveAt(OldIndex);
                this.Filters.Insert(NewIndex, SelectedFilter);
                this.DisplayFilters();
                this.Filters_LSB.SelectedIndex = NewIndex;
            }
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void MoveFilterDown_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            var SelectedIndex = this.Filters_LSB.SelectedIndex;
            if (SelectedIndex == -1)
                return;

            var OldIndex = SelectedIndex;
            var NewIndex = OldIndex + 1;
            if (NewIndex < this.Filters.Count)
            {
                var SelectedFilter = this.Filters[OldIndex];
                this.Filters.RemoveAt(OldIndex);
                this.Filters.Insert(NewIndex, SelectedFilter);
                this.DisplayFilters();
                this.Filters_LSB.SelectedIndex = NewIndex;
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

    protected async void ImportFromREW_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            await this.ImportFromREW_API();
        }
        catch (Exception ex)
        {
            Debug.ShowMessage("Error importing from REW: " + ex.Message, "REW API error");
        }
    }

    protected async void ExportToREW_BTN_Click(object sender, EventArgs e)
    {
        try
        {
            await this.ExportToREW_API();
        }
        catch (Exception ex)
        {
            Debug.ShowMessage("Error exporting to REW: " + ex.Message, "REW API error");
        }
    }
    #endregion

    #region Protected Functions

    protected async Task ImportFromREW_API()
    {
        string hostname = Program.DSP_Info.REW_API_Host;
        string port = Program.DSP_Info.REW_API_Port.ToString();
        if (string.IsNullOrEmpty(hostname) || string.IsNullOrEmpty(port))
            return;

        string rewId = this.REW_ID_TXT.Text;
        var targetSettings = await this.REW_API.GetTargetSettingsFromREW_API(rewId, hostname, port);
        var rewFilters = await this.REW_API.GetFiltersFromREW_API(rewId, hostname, port);

        var importedFilters = new List<IFilter>();
        if (rewFilters != null)
        {
            foreach (var rewFilter in rewFilters)
            {
                if (rewFilter != null && !string.IsNullOrWhiteSpace(rewFilter.type) &&
                    !string.Equals(rewFilter.type, "None", StringComparison.OrdinalIgnoreCase))
                    importedFilters.Add(this.CreateBiquadFilterFromREW(rewFilter));
            }
        }

        if (targetSettings != null)
            importedFilters.Add(this.CreateCrossoverFromREW(targetSettings));

        foreach (var filter in importedFilters)
            filter.ApplySettings();

        this.Filters.AddRange(importedFilters);
        this.DisplayFilters();
        if (this.Filters_LSB.Items.Count > 0)
            this.Filters_LSB.SelectedIndex = this.Filters_LSB.Items.Count - 1;
        this.DisplayMagnitudeResponse();
    }

    protected async Task ExportToREW_API()
    {
        string hostname = Program.DSP_Info.REW_API_Host;
        string port = Program.DSP_Info.REW_API_Port.ToString();
        if (string.IsNullOrEmpty(hostname) || string.IsNullOrEmpty(port))
            return;

        var targetSettings = new REW_API.REW_TargetSettings();
        var rewFilters = new List<REW_API.REW_Filter>();
        int index = 0;
        foreach (var filter in this.Filters)
        {
            if (filter is BiQuadFilter biquad)
            {
                rewFilters.Add(this.CreateREWFilter(biquad, ++index));
            }
            else if (filter is Basic_HPF_LPF crossover)
            {
                targetSettings.highPassCutoffHz = Convert.ToInt32(crossover.HPFFreq);
                targetSettings.lowPassCutoffHz = Convert.ToInt32(crossover.LPFFreq);
                targetSettings.highPassCrossoverType = this.REW_API.FilterOrderToREW(crossover.HPFFilter);
                targetSettings.lowPassCrossoverType = this.REW_API.FilterOrderToREW(crossover.LPFFilter);
                targetSettings.shape = crossover.FilterEnabled ? "Driver" : "None";
            }
        }

        await this.REW_API.PostToREW_API(this.REW_ID_TXT.Text, hostname, port, targetSettings, rewFilters);
    }

    protected BiQuadFilter CreateBiquadFilterFromREW(REW_API.REW_Filter rewFilter)
    {
        var filterType = this.REW_API.REW_To_FilterType(rewFilter.type);
        double sampleRate = Program.DSP_Info.InSampleRate;
        double frequency = rewFilter.frequency;
        double q = rewFilter.q ?? 0.7071067811865476;
        double gain = rewFilter.gaindB ?? 0.0;

        if (!IsFinite(sampleRate) || sampleRate <= 0 ||
            !IsFinite(frequency) || frequency <= 0 || frequency >= sampleRate / 2.0)
            throw new ArgumentOutOfRangeException(nameof(rewFilter), "REW filter frequency must be below Nyquist and greater than 0 Hz.");
        if (!IsFinite(q))
            throw new ArgumentOutOfRangeException(nameof(rewFilter), "REW filter Q must be finite.");
        if (!IsFinite(gain))
            throw new ArgumentOutOfRangeException(nameof(rewFilter), "REW filter gain must be finite.");
        q = Math.Max(0.001d, q);

        var biquad = new BiQuadFilter
        {
            FilterType = filterType,
            FilterEnabled = rewFilter.enabled
        };

        switch (filterType)
        {
            case FilterTypes.PEQ:
                biquad.PeakingEQ(sampleRate, frequency, q, gain);
                break;
            case FilterTypes.Adv_High_Pass:
                biquad.HighPassFilter(sampleRate, frequency, q);
                break;
            case FilterTypes.Adv_Low_Pass:
                biquad.LowPassFilter(sampleRate, frequency, q);
                break;
            case FilterTypes.Low_Shelf:
                biquad.LowShelf(sampleRate, frequency, 1.0, gain);
                break;
            case FilterTypes.High_Shelf:
                biquad.HighShelf(sampleRate, frequency, 1.0, gain);
                break;
            case FilterTypes.Notch:
                biquad.NotchFilter(sampleRate, frequency, q);
                break;
            case FilterTypes.All_Pass:
                biquad.AllPassFilter(sampleRate, frequency, q);
                break;
            default:
                throw new NotSupportedException($"REW filter type '{rewFilter.type}' is not supported by GPEQ.");
        }

        biquad.Frequency = frequency;
        biquad.Q = q;
        biquad.Gain = gain;
        return biquad;
    }

    protected Basic_HPF_LPF CreateCrossoverFromREW(REW_API.REW_TargetSettings targetSettings)
    {
        return new Basic_HPF_LPF
        {
            FilterEnabled = targetSettings.shape != "None",
            HPFFreq = targetSettings.highPassCutoffHz,
            HPFFilter = this.REW_API.REW_To_FilterOrder(targetSettings.highPassCrossoverType),
            LPFFreq = targetSettings.lowPassCutoffHz,
            LPFFilter = this.REW_API.REW_To_FilterOrder(targetSettings.lowPassCrossoverType)
        };
    }

    protected REW_API.REW_Filter CreateREWFilter(BiQuadFilter biquad, int index)
    {
        var rewFilter = new REW_API.REW_Filter
        {
            index = index,
            type = this.REW_API.FilterTypeToREW(biquad.FilterType),
            enabled = biquad.FilterEnabled,
            isAuto = false,
            frequency = biquad.Frequency,
            q = biquad.Q
        };

        if (biquad.FilterType is FilterTypes.All_Pass or FilterTypes.Adv_High_Pass or
            FilterTypes.Adv_Low_Pass or FilterTypes.Notch)
            rewFilter.gaindB = null;
        else
            rewFilter.gaindB = biquad.Gain;

        return rewFilter;
    }

    protected void InitDefaults()
    {
        this.FFTSize_CBO.SelectedIndex = 0;

        this.Filters_LSB.Items.Clear();

        this.BiQuadType_CBO.Items.Clear();
        this.BiQuadType_CBO.Items.AddRange(Enum.GetValues(typeof(BiQuadFilter.BiQuadFilterTypes)).Cast<object>().ToArray());
        this.BiQuadType_CBO.SelectedItem = BiQuadFilter.BiQuadFilterTypes.PEQ;
        this.UpdateSlopeEditor();

        this.HPF_CBO.Items.Clear();
        this.LPF_CBO.Items.Clear();
        var EnumArray = Enum.GetValues(typeof(Basic_HPF_LPF.FilterOrder)).Cast<object>().ToArray();
        this.HPF_CBO.Items.AddRange(EnumArray);
        this.HPF_CBO.SelectedIndex = this.HPF_CBO.Items.Count - 1;
        this.LPF_CBO.Items.AddRange(EnumArray);
        this.LPF_CBO.SelectedIndex = this.HPF_CBO.Items.Count - 1;

        this.HPFFreq_TXT.MaxLength = 9;
        this.LPFFreq_TXT.MaxLength = 9;

        this.GPEQ_Chart.SuppressExceptions = true;

        // Cache chart elements for performance to avoid repeated dictionary lookups
        if (this.GPEQ_Chart.ChartAreas.Count > 0)
            _chartArea0 = this.GPEQ_Chart.ChartAreas[0];

        if (this.GPEQ_Chart.Series.FindByName("Series1") != null)
            _seriesMag = this.GPEQ_Chart.Series["Series1"];
        if (this.GPEQ_Chart.Series.FindByName("Series2") != null)
            _seriesPhase = this.GPEQ_Chart.Series["Series2"];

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

    protected void ApplySettingsToCurrentSelectedFilterItem()
    {
        var SelectedIndex = this.Filters_LSB.SelectedIndex;
        if (SelectedIndex > -1 && this.Filters.Count > 0 && SelectedIndex < this.Filters.Count)
        {
            var Filter = this.Filters[SelectedIndex];
            if (Filter != null)
            {
                this.SetFilterOptions(Filter);
                Filter.ApplySettings();
                this.DisplayFilters();
                this.Filters_LSB.SelectedIndex = SelectedIndex;
            }
        }
    }

    protected void AddFilter(IFilter input)
    {
        this.SetFilterOptions(input);
        input.ApplySettings();

        this.Filters.Add(input);
        this.DisplayFilters();
        this.Filters_LSB.SelectedIndex = this.Filters_LSB.Items.Count - 1;
    }

    protected void DisplayFilters()
    {
        this.Filters_LSB.BeginUpdate();
        try
        {
            int i = 1;
            this.Filters_LSB.Items.Clear();
            foreach (var filter in this.Filters)
            {
                if (filter != null)
                {
                    this.Filters_LSB.Items.Add(string.Concat(i, " ", this.GetListText(filter)));
                }
                i++;
            }
        }
        finally
        {
            this.Filters_LSB.EndUpdate();
        }
    }

    protected void SelectFirstListBoxItem()
    {
        if (this.Filters_LSB.Items.Count > 0)
            this.Filters_LSB.SelectedIndex = 0;
    }

    protected void SetFilterOptions(IFilter input)
    {
        if (input is BiQuadFilter Temp_Biquad)
        {
            double Freq = Temp_Biquad.Frequency;
            double Q = Temp_Biquad.Q;
            double Gain = Temp_Biquad.Gain;
            double Slope = Temp_Biquad.Slope;

            if (!string.IsNullOrWhiteSpace(this.txtF.Text) && double.TryParse(this.txtF.Text, out var tF))
                Freq = tF;
            // Keep Q valid even for filter types that do not currently use it. This avoids
            // carrying a zero/uninitialized Q into a later type change (for example, LS -> PEQ).
            // 1/sqrt(2) is the conventional Butterworth-style default for biquad Q.
            const double DefaultQ = 0.7071067811865476;
            bool QWasInvalid = false;
            if (!string.IsNullOrWhiteSpace(this.txtQ.Text))
            {
                if (double.TryParse(this.txtQ.Text, out var tQ) && IsFinite(tQ) && tQ > 0.0)
                    Q = tQ;
                else
                {
                    Q = DefaultQ;
                    QWasInvalid = true;
                }
            }
            else if (!IsFinite(Q) || Q <= 0.0)
            {
                Q = DefaultQ;
                QWasInvalid = true;
            }

            // Reflect the fallback in the editor so the displayed value always matches
            // the value actually applied to the filter.
            if (QWasInvalid)
                this.txtQ.Text = Q.ToString("0.########");

            if (!string.IsNullOrWhiteSpace(this.txtG.Text) && double.TryParse(this.txtG.Text, out var tG))
                Gain = tG;

            var FilterType = this.BiQuadType_CBO.SelectedItem is BiQuadFilter.BiQuadFilterTypes SelectedType
                ? SelectedType
                : Temp_Biquad.BiQuadFilterType;

            bool IsShelf = FilterType == BiQuadFilter.BiQuadFilterTypes.LS ||
                           FilterType == BiQuadFilter.BiQuadFilterTypes.HS;

            // PEQ/HPF/LPF filters normally have Slope == 0. When the user changes one of those
            // existing filters to LS/HS, that zero used to be carried into the shelf formula.
            // Both shelf coefficient routines divide by Slope, producing Infinity/NaN and a
            // response that the chart cannot render reliably. Use a valid explicit value, then a
            // previously stored shelf value, and finally the RBJ default of 1.0.
            if (IsShelf)
            {
                if (double.TryParse(this.txtSlope.Text, out var EnteredSlope))
                {
                    if (!IsValidShelfSlope(EnteredSlope))
                        throw new ArgumentOutOfRangeException(nameof(this.txtSlope),
                            "Shelf slope must be greater than 0 and no greater than 1.");
                    Slope = EnteredSlope;
                }
                else if (!IsValidShelfSlope(Slope))
                {
                    Slope = 1.0;
                }
            }

            double SampleRate = Program.DSP_Info.InSampleRate;
            if (!IsFinite(Freq) || Freq <= 0 || !IsFinite(SampleRate) || SampleRate <= 0 || Freq >= SampleRate / 2.0)
                throw new ArgumentOutOfRangeException(nameof(this.txtF),
                    "Filter frequency must be greater than 0 Hz and below the Nyquist frequency.");

            bool IsLinkwitzTransform = FilterType == BiQuadFilter.BiQuadFilterTypes.LT;
            if (!IsLinkwitzTransform && !IsFinite(Gain))
                throw new ArgumentOutOfRangeException(nameof(this.txtG), "Gain must be a finite number.");

            // Q is normalized above instead of throwing, including for filter types that
            // do not use Q. The editor therefore always displays the safe applied value.

            switch (FilterType)
            {
                case BiQuadFilter.BiQuadFilterTypes.PEQ:
                    Temp_Biquad.PeakingEQ(SampleRate, Freq, Q, Gain);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.HPF:
                    Temp_Biquad.HighPassFilter(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.HPF1st:
                    Temp_Biquad.HighPassFilter1st(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.LPF:
                    Temp_Biquad.LowPassFilter(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.LPF1st:
                    Temp_Biquad.LowPassFilter1st(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.LS:
                    Temp_Biquad.LowShelf(SampleRate, Freq, Slope, Gain);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.HS:
                    Temp_Biquad.HighShelf(SampleRate, Freq, Slope, Gain);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.NF:
                    Temp_Biquad.NotchFilter(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.BPF:
                    Temp_Biquad.BandPassFilterConstantPeakGain(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.APF:
                    Temp_Biquad.AllPassFilter(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.Inv:
                    Temp_Biquad.PhaseInvertFilter(SampleRate, Freq, Q);
                    break;
                case BiQuadFilter.BiQuadFilterTypes.LT:
                    if (!double.TryParse(this.txtLinkwitzTargetFrequency.Text, out var TargetFreq) ||
                        !IsFinite(TargetFreq) || TargetFreq <= 0 || TargetFreq >= SampleRate / 2.0)
                        throw new ArgumentOutOfRangeException(nameof(this.txtLinkwitzTargetFrequency),
                            "Target frequency must be greater than 0 Hz and below the Nyquist frequency.");
                    if (!double.TryParse(this.txtLinkwitzTargetQ.Text, out var TargetQ) ||
                        !IsFinite(TargetQ) || TargetQ <= 0)
                        throw new ArgumentOutOfRangeException(nameof(this.txtLinkwitzTargetQ),
                            "Target Q must be finite and greater than 0.");
                    Temp_Biquad.LinkwitzTransform(SampleRate, Freq, Q, TargetFreq, TargetQ);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported biquad filter type: {FilterType}");
            }

            // Catch invalid coefficients at the point of creation instead of allowing NaN/
            // Infinity to propagate through the FFT and chart renderer.
            if (!IsFinite(Temp_Biquad.a0) || !IsFinite(Temp_Biquad.a1) ||
                !IsFinite(Temp_Biquad.a2) || !IsFinite(Temp_Biquad.a3) ||
                !IsFinite(Temp_Biquad.a4))
                throw new InvalidOperationException("The selected filter settings produced invalid coefficients. Check frequency, gain, Q and slope.");

            Temp_Biquad.FilterEnabled = this.PEQEnabled_CHK.Checked;
        }
        else if (input is Basic_HPF_LPF Temp_HPF_LPF)
        {
            if (!string.IsNullOrWhiteSpace(this.HPFFreq_TXT.Text) && double.TryParse(this.HPFFreq_TXT.Text, out var hpf))
                Temp_HPF_LPF.HPFFreq = hpf;
            if (this.HPF_CBO.SelectedItem != null)
                Temp_HPF_LPF.HPFFilter = (Basic_HPF_LPF.FilterOrder)this.HPF_CBO.SelectedItem;

            if (!string.IsNullOrWhiteSpace(this.LPFFreq_TXT.Text) && double.TryParse(this.LPFFreq_TXT.Text, out var lpf))
                Temp_HPF_LPF.LPFFreq = lpf;
            if (this.LPF_CBO.SelectedItem != null)
                Temp_HPF_LPF.LPFFilter = (Basic_HPF_LPF.FilterOrder)this.LPF_CBO.SelectedItem;

            Temp_HPF_LPF.FilterEnabled = this.HPF_LPF_Enabled_CHK.Checked;
        }
    }

    protected void BiQuadType_CBO_SelectedIndexChanged(object sender, EventArgs e)
    {
        this.UpdateSlopeEditor();
    }

    protected void UpdateSlopeEditor()
    {
        BiQuadFilter.BiQuadFilterTypes? SelectedType =
            this.BiQuadType_CBO.SelectedItem is BiQuadFilter.BiQuadFilterTypes FilterType ? FilterType : null;
        bool IsShelf = SelectedType == BiQuadFilter.BiQuadFilterTypes.LS ||
            SelectedType == BiQuadFilter.BiQuadFilterTypes.HS;
        bool IsLinkwitz = SelectedType == BiQuadFilter.BiQuadFilterTypes.LT;

        this.lblSlope.Visible = IsShelf;
        this.txtSlope.Visible = IsShelf;
        this.txtSlope.Enabled = IsShelf;
        this.label5.Visible = !IsLinkwitz;
        this.txtG.Visible = !IsLinkwitz;
        this.lblLinkwitzTargetFrequency.Visible = IsLinkwitz;
        this.txtLinkwitzTargetFrequency.Visible = IsLinkwitz;
        this.lblLinkwitzTargetQ.Visible = IsLinkwitz;
        this.txtLinkwitzTargetQ.Visible = IsLinkwitz;
        this.label6.Text = IsLinkwitz ? "Source Freq:" : "Frequency:";
        this.label3.Text = IsLinkwitz ? "Source Q:" : "Q:";

        // A non-shelf biquad has no meaningful shelf slope and normally stores zero. If the user
        // changes its type to LS/HS, present a usable default instead of carrying that zero over.
        if (IsShelf && (!double.TryParse(this.txtSlope.Text, out var Slope) || !IsValidShelfSlope(Slope)))
            this.txtSlope.Text = "1";

        if (IsLinkwitz)
        {
            if (string.IsNullOrWhiteSpace(this.txtLinkwitzTargetFrequency.Text))
                this.txtLinkwitzTargetFrequency.Text = this.txtF.Text;
            if (string.IsNullOrWhiteSpace(this.txtLinkwitzTargetQ.Text))
                this.txtLinkwitzTargetQ.Text = this.txtQ.Text;
        }
    }

    private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

    private static bool IsValidShelfSlope(double value) => IsFinite(value) && value > 0.0 && value <= 1.0;

    protected void RedrawChart()
    {
        try
        {
            this.DisplayMagnitudeResponse();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void DisplayMagnitudeResponse()
    {
        int FFTSize = this.FFTSize_CBO.SelectedIndex == 0 ? 8192 : 262144; // Size of FFT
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

            var FilterCopy = CopyFilter(Filter);
            if (FilterCopy != null)
                DataBuffer = FilterCopy.Transform(DataBuffer, new DSP_Stream());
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

        // Plot the Component / Individual traces on top of the total
        this.Plot_PerFilterResponses(temp_FFT, WindowCoefficients, TestSignal, freqSpan);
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

    /// <summary>
    /// True when the Individual Mag trace should be drawn. The Component trace wins when both are
    /// ticked, because the Individual trace would only duplicate one of the Component traces.
    /// </summary>
    protected bool IsIndividualMagVisible =>
        this.ShowIndividualMag_CHK.Checked && !this.ShowComponentMag_CHK.Checked;

    /// <summary>
    /// True when the Individual Phase trace should be drawn. See <see cref="IsIndividualMagVisible"/>.
    /// </summary>
    protected bool IsIndividualPhaseVisible =>
        this.ShowIndividualPhase_CHK.Checked && !this.ShowComponentPhase_CHK.Checked;

    /// <summary>
    /// Draws one trace per filter: every enabled filter for Component, or only the filter currently
    /// selected in the list box for Individual. Each filter is measured on its own copy of the test
    /// signal, so what is drawn is that filter's own contribution rather than the running total.
    /// </summary>
    protected void Plot_PerFilterResponses(FFT fft, double[] windowCoefficients, double[] testSignal, double[] freqSpan)
    {
        this.ClearPerFilterSeries();

        bool ShowComponentMag = this.ShowComponentMag_CHK.Checked;
        bool ShowComponentPhase = this.ShowComponentPhase_CHK.Checked;
        bool ShowIndividualMag = this.IsIndividualMagVisible;
        bool ShowIndividualPhase = this.IsIndividualPhaseVisible;

        if (!ShowComponentMag && !ShowComponentPhase && !ShowIndividualMag && !ShowIndividualPhase)
            return;

        var SelectedIndex = this.Filters_LSB.SelectedIndex;

        this.GPEQ_Chart.SuspendLayout();
        try
        {
            int FilterCount = this.Filters.Count;
            for (int i = 0; i < FilterCount; i++)
            {
                var Filter = this.Filters[i];

                // A disabled filter contributes nothing to the total, so it contributes no
                // component trace either.
                if (Filter == null || !Filter.FilterEnabled)
                    continue;

                bool IsSelected = i == SelectedIndex;
                bool NeedsMag = ShowComponentMag || (ShowIndividualMag && IsSelected);
                bool NeedsPhase = ShowComponentPhase || (ShowIndividualPhase && IsSelected);
                if (!NeedsMag && !NeedsPhase)
                    continue;

                var FilterOutput = GetSingleFilterResponse(Filter, testSignal);
                ComputeResponse(fft, windowCoefficients, FilterOutput, out var MagLog, out var PhaseDeg);

                var TraceColors = this.GetFilterColors(Filter);

                if (NeedsMag)
                    this.AddPerFilterSeries("Filter_Mag_" + i, AxisType.Primary, TraceColors.MagColor, freqSpan, MagLog);

                if (NeedsPhase)
                    this.AddPerFilterSeries("Filter_Phase_" + i, AxisType.Secondary, TraceColors.PhaseColor, freqSpan, PhaseDeg);
            }
        }
        finally
        {
            this.GPEQ_Chart.ResumeLayout();
        }
    }

    /// <summary>
    /// Runs the test signal through a single filter, on a copy of both the signal and the filter, so
    /// neither the buffer nor the filter state used by the total trace is disturbed.
    /// </summary>
    protected static double[] GetSingleFilterResponse(IFilter filter, double[] testSignal)
    {
        var DataBuffer = (double[])testSignal.Clone();

        var TempFilter = CopyFilter(filter);
        if (TempFilter == null)
            return DataBuffer;

        return TempFilter.Transform(DataBuffer, new DSP_Stream());
    }

    /// <summary>
    /// Copies a filter's settings onto a brand new instance of the same type, or returns null for a
    /// filter type this form does not handle. The copy starts with clean biquad history, so it can
    /// be measured in isolation.
    /// </summary>
    protected static IFilter? CopyFilter(IFilter? input)
    {
        if (input is BiQuadFilter BiQuadFilter)
        {
            var TempFilter = new BiQuadFilter()
            {
                aa0 = BiQuadFilter.aa0,
                aa1 = BiQuadFilter.aa1,
                aa2 = BiQuadFilter.aa2,
                a0 = BiQuadFilter.a0,
                a1 = BiQuadFilter.a1,
                a2 = BiQuadFilter.a2,
                a3 = BiQuadFilter.a3,
                a4 = BiQuadFilter.a4,
                b0 = BiQuadFilter.b0,
                b1 = BiQuadFilter.b1,
                b2 = BiQuadFilter.b2,
                FilterEnabled = BiQuadFilter.FilterEnabled,
                BiQuadFilterType = BiQuadFilter.BiQuadFilterType,
                FilterType = BiQuadFilter.FilterType,
                Frequency = BiQuadFilter.Frequency,
                LinkwitzSourceFrequency = BiQuadFilter.LinkwitzSourceFrequency,
                LinkwitzSourceQ = BiQuadFilter.LinkwitzSourceQ,
                LinkwitzTargetFrequency = BiQuadFilter.LinkwitzTargetFrequency,
                LinkwitzTargetQ = BiQuadFilter.LinkwitzTargetQ,
                Gain = BiQuadFilter.Gain,
                Q = BiQuadFilter.Q,
                Slope = BiQuadFilter.Slope,
                SampleRate = BiQuadFilter.SampleRate,
            };

            // Repair shelf filters created by the earlier editor revision. If the selected PEQ
            // had Slope == 0 when it was converted to LS/HS, its stored shelf coefficients may
            // already be NaN/Infinity. Rebuild shelf coefficients from the saved parameters,
            // using a safe default slope for those older invalid entries.
            if ((TempFilter.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.LS ||
                 TempFilter.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.HS) &&
                IsFinite(TempFilter.SampleRate) && TempFilter.SampleRate > 0 &&
                IsFinite(TempFilter.Frequency) && TempFilter.Frequency > 0 &&
                TempFilter.Frequency < TempFilter.SampleRate / 2.0 && IsFinite(TempFilter.Gain))
            {
                if (!IsValidShelfSlope(TempFilter.Slope))
                    TempFilter.Slope = 1.0;

                if (TempFilter.BiQuadFilterType == BiQuadFilter.BiQuadFilterTypes.LS)
                    TempFilter.LowShelf(TempFilter.SampleRate, TempFilter.Frequency, TempFilter.Slope, TempFilter.Gain);
                else
                    TempFilter.HighShelf(TempFilter.SampleRate, TempFilter.Frequency, TempFilter.Slope, TempFilter.Gain);
            }

            TempFilter.ApplySettings();
            return TempFilter;
        }

        if (input is Basic_HPF_LPF HPF_LPF)
        {
            var TempFilter = new Basic_HPF_LPF()
            {
                FilterEnabled = HPF_LPF.FilterEnabled,
                HPFFreq = HPF_LPF.HPFFreq,
                LPFFreq = HPF_LPF.LPFFreq,
                HPFFilter = HPF_LPF.HPFFilter,
                LPFFilter = HPF_LPF.LPFFilter,
            };
            TempFilter.ApplySettings();
            return TempFilter;
        }

        return null;
    }

    protected void ClearPerFilterSeries()
    {
        foreach (var TempSeries in this._perFilterSeries)
            this.GPEQ_Chart.Series.Remove(TempSeries);

        this._perFilterSeries.Clear();
    }

    protected void AddPerFilterSeries(string name, AxisType axisType, System.Drawing.Color color,
                                      double[] xData, double[] yData)
    {
        var TempSeries = new Series(name)
        {
            ChartArea = (this._chartArea0 ?? this.GPEQ_Chart.ChartAreas[0]).Name,
            ChartType = SeriesChartType.Line,
            YAxisType = axisType,
            Color = color,
            BorderWidth = 1,
            IsVisibleInLegend = false,
        };

        // Phase traces are dashed, which is what says a trace reads against the right hand axis
        // rather than the left. The colour says WHICH trace it is; the dashes say what it measures.
        if (axisType == AxisType.Secondary)
            TempSeries.BorderDashStyle = ChartDashStyle.Dash;

        TempSeries.Points.DataBindXY(xData, yData);

        this.GPEQ_Chart.Series.Add(TempSeries);
        this._perFilterSeries.Add(TempSeries);
    }

    /// <summary>
    /// Hands out a pair of random colours per filter, one for its magnitude trace and a different
    /// one for its phase trace. They are remembered for as long as the form is open, so the traces
    /// do not change colour on every redraw.
    /// </summary>
    protected (System.Drawing.Color MagColor, System.Drawing.Color PhaseColor) GetFilterColors(IFilter filter)
    {
        foreach (var Entry in this._filterColors)
        {
            if (ReferenceEquals(Entry.Filter, filter))
                return (Entry.MagColor, Entry.PhaseColor);
        }

        var MagColor = ColorFromHue(this.NextTraceHue());
        var PhaseColor = ColorFromHue(this.NextTraceHue());

        this._filterColors.Add((filter, MagColor, PhaseColor));
        return (MagColor, PhaseColor);
    }

    #region Hue Arcs
    // The total magnitude is blue (hue 240) and the total phase is red (hue 0/360), so a 20 degree
    // band around each of those is skipped: arc A is 20..220, arc B is 260..340. Positions run
    // 0..280 across the two arcs end to end, and map back onto a hue below.
    protected const double ArcAStart = 20.0;
    protected const double ArcAWidth = 200.0;
    protected const double ArcBStart = 260.0;
    protected const double ArcBWidth = 80.0;
    protected const double UsableHueWidth = ArcAWidth + ArcBWidth;

    // Stepping by the golden ratio drops each new trace into the widest gap left by the previous
    // ones, so colours stay well apart however many traces there are. Picking a hue at random each
    // time cannot promise that: two traces can land on top of each other by chance.
    protected const double GoldenHueStep = UsableHueWidth * 0.6180339887498949;
    #endregion

    /// <summary>
    /// Hands out the next trace hue: a random starting point, then a golden-ratio step per trace.
    /// The start is what makes the palette come out different each time the form is opened; the step
    /// is what keeps the traces on one chart tellable apart.
    /// </summary>
    protected double NextTraceHue()
    {
        this._nextHuePosition = this._nextHuePosition < 0
            ? this._colorRandom.NextDouble() * UsableHueWidth
            : (this._nextHuePosition + GoldenHueStep) % UsableHueWidth;

        return this._nextHuePosition < ArcAWidth
            ? ArcAStart + this._nextHuePosition
            : ArcBStart + (this._nextHuePosition - ArcAWidth);
    }

    /// <summary>
    /// Random hue at a fixed saturation and brightness, which keeps every generated colour readable
    /// against the white plot area (a plain random RGB triple can land on near-white or near-black).
    /// </summary>
    protected static System.Drawing.Color ColorFromHue(double hue)
    {
        const double Saturation = 0.85;
        const double Brightness = 0.75;

        double C = Brightness * Saturation;
        double X = C * (1.0 - Math.Abs(hue / 60.0 % 2.0 - 1.0));
        double M = Brightness - C;

        double R, G, B;
        if (hue < 60) { R = C; G = X; B = 0; }
        else if (hue < 120) { R = X; G = C; B = 0; }
        else if (hue < 180) { R = 0; G = C; B = X; }
        else if (hue < 240) { R = 0; G = X; B = C; }
        else if (hue < 300) { R = X; G = 0; B = C; }
        else { R = C; G = 0; B = X; }

        return System.Drawing.Color.FromArgb(
            (int)Math.Round((R + M) * 255.0),
            (int)Math.Round((G + M) * 255.0),
            (int)Math.Round((B + M) * 255.0));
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
        if (double.TryParse(this.maxdB_TXT.Text, out double Local_MaxDb))
            chartArea.AxisY.Maximum = Local_MaxDb;
        if (double.TryParse(this.mindB_TXT.Text, out double Local_MinDb))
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

        if (series1 != null)
            series1.Enabled = this.ShowTotalMag_CHK.Checked;
        if (series2 != null)
            series2.Enabled = this.ShowTotalPhase_CHK.Checked;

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