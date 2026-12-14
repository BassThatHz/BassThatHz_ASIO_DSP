#nullable enable

namespace BassThatHz_ASIO_DSP_Processor.GUI.Controls.Filters;

using BassThatHz_ASIO_DSP_Processor.GUI.Forms;
using System;
using System.Windows.Forms;

public sealed class BassRestoreControl : UserControl, IFilterControl, ISetDeepClonedFilter
{
    private readonly Button _configureButton = new();
    private readonly Label _summaryLabel = new();
    private BassRestore _filter = new();
    private FormBassRestore? _form;

    public BassRestoreControl()
    {
        Size = new System.Drawing.Size(1090, 52);
        _configureButton.Location = new System.Drawing.Point(19, 16);
        _configureButton.Size = new System.Drawing.Size(150, 24);
        _configureButton.Text = "Configure Bass Restore";
        _configureButton.Click += ConfigureButtonClick;

        _summaryLabel.Location = new System.Drawing.Point(180, 18);
        _summaryLabel.Size = new System.Drawing.Size(850, 24);
        _summaryLabel.Text = "Target curves, rolling FFT analysis and DEQ correction";

        Controls.Add(_configureButton);
        Controls.Add(_summaryLabel);
    }

    private void ConfigureButtonClick(object? sender, EventArgs e)
    {
        _form?.Close();
        _form = new FormBassRestore();
        _form.SetBassRestore(_filter);
        _form.FormClosing += (s, args) =>
        {
            if (_form.SavedChanges)
                _summaryLabel.Text =
                    $"Memory {_filter.AnalysisMemorySeconds / 60:0.#} min | " +
                    $"Poll {_filter.PollingIntervalSeconds:0.0} s | " +
                    $"{_filter.LowerCorrectionFrequencyHz:0.#}-{_filter.UpperCorrectionFrequencyHz:0.#} Hz";
        };
        Debug.ShowFormSafe(_form, this);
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
            _summaryLabel.Text =
                $"Memory {_filter.AnalysisMemorySeconds / 60:0.#} min | " +
                $"Poll {_filter.PollingIntervalSeconds:0.0} s | " +
                $"{_filter.LowerCorrectionFrequencyHz:0.#}-{_filter.UpperCorrectionFrequencyHz:0.#} Hz";
        }
    }
}
