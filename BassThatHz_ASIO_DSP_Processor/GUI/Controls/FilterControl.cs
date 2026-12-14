#nullable enable

namespace BassThatHz_ASIO_DSP_Processor.GUI.Controls;

#region Usings
using GUI.Controls.Filters;
using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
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
public partial class FilterControl : UserControl
{
    #region Protected Variables
    protected bool Handle_cboFilterType_SelectedIndexChanged = true;
    #endregion

    #region Events
    public event EventHandler<FilterControl>? FilterDiscarded;
    public event EventHandler<FilterControl>? FilterCreated;
    #endregion

    #region Properties
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IFilterControl? CurrentFilterControl { get; protected set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Button Get_btnDown => this.btnDown;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Button Get_btnUp => this.btnUp;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CheckBox Get_chkEnabled => this.chkEnabled;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Button Get_btnDelete => this.btnDelete;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ComboBox Get_cboFilterType => this.cboFilterType;
    #endregion

    #region Constructor
    public FilterControl() : this(false)
    {
    }

    /// <summary>
    /// Creates a FilterControl, optionally deferring the initial filter creation.
    /// </summary>
    /// <param name="deferInitialFilterCreation">
    /// When true, assigning the ComboBox DataSource does NOT synchronously create the default
    /// filter, so the owner can subscribe to <see cref="FilterCreated"/>/<see cref="FilterDiscarded"/>
    /// first and then call <see cref="CreateInitialFilter"/>. Without this the very first
    /// FilterCreated notification is raised inside the constructor and is silently lost.
    /// </param>
    public FilterControl(bool deferInitialFilterCreation)
    {
        InitializeComponent();

        //Suppress the SelectedIndexChanged handler for the duration of the DataSource
        //assignment below, which otherwise fires CreateNewFilter() before anyone can subscribe.
        this.Handle_cboFilterType_SelectedIndexChanged = !deferInitialFilterCreation;

        // Use DataSource to avoid extra allocations/boxing from Cast<object>().ToArray()
        this.cboFilterType.DataSource = Enum.GetValues(typeof(FilterTypes));

        this.Handle_cboFilterType_SelectedIndexChanged = true;
    }
    #endregion

    #region Event Handlers
    public void chkEnabled_CheckedChanged(object? sender, EventArgs e)
    {
        try
        {
            var filter = this.CurrentFilterControl?.GetFilter;
            if (filter is not null)
                filter.FilterEnabled = this.chkEnabled.Checked;
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void cboFilterType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        try
        {
            if (this.Handle_cboFilterType_SelectedIndexChanged)
                this.CreateNewFilter();
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }
    #endregion

    #region Public Functions
    /// <summary>
    /// Creates the default filter for the currently selected filter type, raising
    /// <see cref="FilterDiscarded"/> and <see cref="FilterCreated"/>. Intended to be called by
    /// the owning control after it has subscribed, when the control was constructed with
    /// deferInitialFilterCreation = true.
    /// </summary>
    public void CreateInitialFilter()
    {
        if (this.CurrentFilterControl == null)
            this.CreateNewFilter();
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public void LoadConfigRefresh(IFilter input)
    {
        if (input == null)
            return;

        this.Handle_cboFilterType_SelectedIndexChanged = false;
        this.cboFilterType.SelectedIndex = this.cboFilterType.Items.IndexOf(input.FilterType);
        this.CreateFilterFromConfig(input);
        this.Handle_cboFilterType_SelectedIndexChanged = true;
    }
    #endregion

    #region Protected Functions
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    protected void CreateNewFilter()
    {
        try
        {
            if (this.cboFilterType.SelectedItem == null)
                return;

            this.FilterDiscarded?.Invoke(this, this);

            this.CreateFilterType(false, null);

            this.FilterCreated?.Invoke(this, this);
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    protected void CreateFilterFromConfig(IFilter input)
    {
        try
        {
            if (input == null)
                return;

            this.CreateFilterType(true, input);

            this.chkEnabled.Checked = input.FilterEnabled;
        }
        catch (Exception ex)
        {
            this.Error(ex);
        }
    }

    protected void CreateFilterType(bool setDeepClone, IFilter? input)
    {
        // Clear existing controls and optimize layout updates
        this.panel1.SuspendLayout();
        this.panel1.Controls.Clear();

        if (this.cboFilterType.SelectedItem is not FilterTypes selectedType)
        {
            this.panel1.ResumeLayout(false);
            return;
        }

        IFilterControl tempControl;
        switch (selectedType)
        {
            case FilterTypes.PEQ:
            case FilterTypes.Adv_High_Pass:
            case FilterTypes.Adv_Low_Pass:
            case FilterTypes.Low_Shelf:
            case FilterTypes.High_Shelf:
            case FilterTypes.Notch:
            case FilterTypes.Band_Pass:
            case FilterTypes.All_Pass:
                tempControl = new BiQuadFilterControl((FilterTypes)this.cboFilterType.SelectedItem);
                break;
            case FilterTypes.Polarity:
                tempControl = new PolarityControl();
                break;
            case FilterTypes.Delay:
                tempControl = new DelayControl();
                break;
            case FilterTypes.Floor:
                tempControl = new FloorControl();
                break;
            case FilterTypes.Limiter:
                tempControl = new LimiterControl();
                break;
            case FilterTypes.Anti_DC:
                tempControl = new AntiDCControl();
                break;
            case FilterTypes.SmartGain:
                tempControl = new SmartGainControl();
                break;
            case FilterTypes.FIR:
                tempControl = new FIRControl();
                break;
            case FilterTypes.Basic_HPF_LPF:
                tempControl = new Basic_HPF_LPFControl();
                break;
            case FilterTypes.Mixer:
                tempControl = new MixerControl();
                break;
            case FilterTypes.DynamicRangeCompressor:
                tempControl = new DynamicRangeCompressorControl();
                break;
            case FilterTypes.ClassicLimiter:
                tempControl = new ClassicLimiterControl();
                break;
            case FilterTypes.DEQ:
                tempControl = new DEQControl();
                break;
            case FilterTypes.AuxSet:
                tempControl = new AuxSetControl();
                break;
            case FilterTypes.AuxGet:
                tempControl = new AuxGetControl();
                break;
            case FilterTypes.ULF_FIR:
                tempControl = new ULF_FIRControl();
                break;
            case FilterTypes.GPEQ:
                tempControl = new GPEQControl();
                break;
            case FilterTypes.BassRestore:
                tempControl = new BassRestoreControl();
                break;
            default:
                this.panel1.ResumeLayout(false);
                throw new InvalidOperationException("FilterType not defined");
        }

        if (setDeepClone && input is not null && tempControl is ISetDeepClonedFilter clonable)
            clonable.SetDeepClonedFilter(input);

        this.CurrentFilterControl = tempControl;
        if (tempControl is System.Windows.Forms.Control ctrl)
            this.panel1.Controls.Add(ctrl);

        this.chkEnabled.Enabled = true;
        this.chkEnabled.Checked = this.CurrentFilterControl.GetFilter.FilterEnabled;

        this.panel1.ResumeLayout(false);
    }
    #endregion

    #region Error Handling
    protected void Error(Exception ex)
    {
        Debug.Error(ex);
    }
    #endregion
}