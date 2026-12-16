#nullable enable

namespace BassThatHz_ASIO_DSP_Processor.GUI.Controls.Filters;

#region Usings
using BassThatHz_ASIO_DSP_Processor.GUI.Forms;
using System;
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

public sealed partial class BassRestoreControl : UserControl, IFilterControl, ISetDeepClonedFilter
{
    private BassRestore _filter = new();
    private FormBassRestore? _form;

    public BassRestoreControl()
    {
        InitializeComponent();
        UpdateSummary();
    }

    private void ConfigureButtonClick(object? sender, EventArgs e)
    {
        _form?.Close();
        _form = new FormBassRestore();
        _form.SetBassRestore(_filter);
        _form.FormClosing += (s, args) =>
        {
            if (_form.SavedChanges)
                UpdateSummary();
        };
        Debug.ShowFormSafe(_form, this);
    }

    private void UpdateSummary()
    {
        _summaryLabel.Text =
            $"House curve type: {_filter.SelectedHouseCurve} | " +
            $"Max gain: {_filter.MaximumCorrectionDb:0.#} dB | " +
            $"Memory {_filter.AnalysisMemorySeconds / 60:0.#} min | " +
            $"Poll {_filter.PollingIntervalSeconds:0.0} s | " +
            $"{_filter.LowerCorrectionFrequencyHz:0.#}-{_filter.UpperCorrectionFrequencyHz:0.#} Hz";
    }

    public void ApplySettings()
    {
        _filter.ApplySettings();
    }

    public IFilter GetFilter => _filter;

    public void SetDeepClonedFilter(IFilter input)
    {
        if (input is BassRestore filter)
        {
            _filter = filter;
            _filter.ApplySettings();
            UpdateSummary();
        }
    }
}