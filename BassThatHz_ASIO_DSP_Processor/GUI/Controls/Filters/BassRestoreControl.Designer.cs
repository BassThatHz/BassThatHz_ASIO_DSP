#nullable enable

namespace BassThatHz_ASIO_DSP_Processor.GUI.Controls.Filters;

partial class BassRestoreControl
{
    private System.ComponentModel.IContainer? components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        _configureButton = new System.Windows.Forms.Button();
        _summaryLabel = new System.Windows.Forms.Label();
        SuspendLayout();
        //
        // _configureButton
        //
        _configureButton.Location = new System.Drawing.Point(19, 16);
        _configureButton.Name = "_configureButton";
        _configureButton.Size = new System.Drawing.Size(150, 24);
        _configureButton.TabIndex = 0;
        _configureButton.Text = "Configure Bass Restore";
        _configureButton.UseVisualStyleBackColor = true;
        _configureButton.Click += ConfigureButtonClick;
        //
        // _summaryLabel
        //
        _summaryLabel.Location = new System.Drawing.Point(180, 18);
        _summaryLabel.Name = "_summaryLabel";
        _summaryLabel.Size = new System.Drawing.Size(1045, 24);
        _summaryLabel.TabIndex = 1;
        _summaryLabel.Text = "Target curves, rolling FFT analysis and DEQ correction";
        //
        // BassRestoreControl
        //
        AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
        Controls.Add(_summaryLabel);
        Controls.Add(_configureButton);
        Name = "BassRestoreControl";
        Size = new System.Drawing.Size(1247, 55);
        ResumeLayout(false);
    }

    private System.Windows.Forms.Button _configureButton = null!;
    private System.Windows.Forms.Label _summaryLabel = null!;
}
