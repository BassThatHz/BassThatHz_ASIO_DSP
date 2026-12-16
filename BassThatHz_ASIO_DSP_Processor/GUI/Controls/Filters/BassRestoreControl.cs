#nullable enable

namespace BassThatHz_ASIO_DSP_Processor.GUI.Controls.Filters;

using BassThatHz_ASIO_DSP_Processor.GUI.Forms;
using System;
using System.Windows.Forms;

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
