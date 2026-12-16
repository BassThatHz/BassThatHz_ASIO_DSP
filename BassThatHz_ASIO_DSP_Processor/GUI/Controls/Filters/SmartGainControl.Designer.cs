namespace BassThatHz_ASIO_DSP_Processor.GUI.Controls
{

    partial class SmartGainControl
    {

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        protected void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            txtGain = new System.Windows.Forms.TextBox();
            label1 = new System.Windows.Forms.Label();
            btnApply = new System.Windows.Forms.Button();
            chkPeakHold = new System.Windows.Forms.CheckBox();
            txtDuration = new System.Windows.Forms.TextBox();
            label3 = new System.Windows.Forms.Label();
            label2 = new System.Windows.Forms.Label();
            label4 = new System.Windows.Forms.Label();
            label5 = new System.Windows.Forms.Label();
            lblHeadroom = new System.Windows.Forms.Label();
            lblAppliedGain = new System.Windows.Forms.Label();
            lblPeakLevel = new System.Windows.Forms.Label();
            RefreshStats_Timer = new System.Windows.Forms.Timer(components);
            chkPeak = new System.Windows.Forms.CheckBox();
            txtPeakLimit = new System.Windows.Forms.TextBox();
            lblPeakLimit = new System.Windows.Forms.Label();
            SuspendLayout();
            // 
            // txtGain
            // 
            txtGain.Location = new System.Drawing.Point(125, 3);
            txtGain.Margin = new System.Windows.Forms.Padding(2);
            txtGain.MaxLength = 9;
            txtGain.Name = "txtGain";
            txtGain.Size = new System.Drawing.Size(58, 23);
            txtGain.TabIndex = 173;
            txtGain.Text = "0";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(6, 7);
            label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            label1.Name = "label1";
            label1.Size = new System.Drawing.Size(117, 15);
            label1.TabIndex = 172;
            label1.Text = "Requested Gain (dB):";
            // 
            // btnApply
            // 
            btnApply.Location = new System.Drawing.Point(1011, 4);
            btnApply.Margin = new System.Windows.Forms.Padding(2);
            btnApply.Name = "btnApply";
            btnApply.Size = new System.Drawing.Size(76, 23);
            btnApply.TabIndex = 174;
            btnApply.Text = "Apply";
            btnApply.UseVisualStyleBackColor = true;
            btnApply.Click += btnApply_Click;
            // 
            // chkPeakHold
            // 
            chkPeakHold.AutoSize = true;
            chkPeakHold.Location = new System.Drawing.Point(429, 5);
            chkPeakHold.Margin = new System.Windows.Forms.Padding(2);
            chkPeakHold.Name = "chkPeakHold";
            chkPeakHold.Size = new System.Drawing.Size(80, 19);
            chkPeakHold.TabIndex = 183;
            chkPeakHold.Text = "Peak Hold";
            chkPeakHold.UseVisualStyleBackColor = true;
            chkPeakHold.CheckedChanged += chkPeakHold_CheckedChanged;
            // 
            // txtDuration
            // 
            txtDuration.Location = new System.Drawing.Point(600, 2);
            txtDuration.Margin = new System.Windows.Forms.Padding(2);
            txtDuration.MaxLength = 5;
            txtDuration.Name = "txtDuration";
            txtDuration.Size = new System.Drawing.Size(69, 23);
            txtDuration.TabIndex = 182;
            txtDuration.Text = "1";
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new System.Drawing.Point(516, 6);
            label3.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            label3.Name = "label3";
            label3.Size = new System.Drawing.Size(83, 15);
            label3.TabIndex = 181;
            label3.Text = "Duration (ms):";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new System.Drawing.Point(20, 28);
            label2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            label2.Name = "label2";
            label2.Size = new System.Drawing.Size(103, 15);
            label2.TabIndex = 184;
            label2.Text = "Applied Gain (dB):";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new System.Drawing.Point(374, 28);
            label4.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            label4.Name = "label4";
            label4.Size = new System.Drawing.Size(104, 15);
            label4.TabIndex = 185;
            label4.Text = "Headroom (dBFS):";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new System.Drawing.Point(205, 28);
            label5.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            label5.Name = "label5";
            label5.Size = new System.Drawing.Size(102, 15);
            label5.TabIndex = 186;
            label5.Text = "Peak Level (dBFS):";
            // 
            // lblHeadroom
            // 
            lblHeadroom.AutoSize = true;
            lblHeadroom.Location = new System.Drawing.Point(474, 28);
            lblHeadroom.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            lblHeadroom.Name = "lblHeadroom";
            lblHeadroom.Size = new System.Drawing.Size(34, 15);
            lblHeadroom.TabIndex = 187;
            lblHeadroom.Text = "000.0";
            // 
            // lblAppliedGain
            // 
            lblAppliedGain.AutoSize = true;
            lblAppliedGain.Location = new System.Drawing.Point(128, 28);
            lblAppliedGain.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            lblAppliedGain.Name = "lblAppliedGain";
            lblAppliedGain.Size = new System.Drawing.Size(34, 15);
            lblAppliedGain.TabIndex = 188;
            lblAppliedGain.Text = "000.0";
            // 
            // lblPeakLevel
            // 
            lblPeakLevel.AutoSize = true;
            lblPeakLevel.Location = new System.Drawing.Point(303, 28);
            lblPeakLevel.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            lblPeakLevel.Name = "lblPeakLevel";
            lblPeakLevel.Size = new System.Drawing.Size(34, 15);
            lblPeakLevel.TabIndex = 189;
            lblPeakLevel.Text = "000.0";
            // 
            // RefreshStats_Timer
            // 
            RefreshStats_Timer.Enabled = true;
            RefreshStats_Timer.Interval = 500;
            RefreshStats_Timer.Tick += RefreshStats_Timer_Tick;
            // 
            // chkPeak
            // 
            chkPeak.AutoSize = true;
            chkPeak.Checked = true;
            chkPeak.CheckState = System.Windows.Forms.CheckState.Checked;
            chkPeak.Location = new System.Drawing.Point(374, 5);
            chkPeak.Margin = new System.Windows.Forms.Padding(2);
            chkPeak.Name = "chkPeak";
            chkPeak.Size = new System.Drawing.Size(51, 19);
            chkPeak.TabIndex = 190;
            chkPeak.Text = "Peak";
            chkPeak.UseVisualStyleBackColor = true;
            chkPeak.CheckedChanged += chkPeak_CheckedChanged;
            // 
            // txtPeakLimit
            // 
            txtPeakLimit.Location = new System.Drawing.Point(309, 3);
            txtPeakLimit.Margin = new System.Windows.Forms.Padding(2);
            txtPeakLimit.MaxLength = 9;
            txtPeakLimit.Name = "txtPeakLimit";
            txtPeakLimit.Size = new System.Drawing.Size(58, 23);
            txtPeakLimit.TabIndex = 191;
            txtPeakLimit.Text = "-0.1";
            // 
            // lblPeakLimit
            // 
            lblPeakLimit.AutoSize = true;
            lblPeakLimit.Location = new System.Drawing.Point(205, 7);
            lblPeakLimit.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            lblPeakLimit.Name = "lblPeakLimit";
            lblPeakLimit.Size = new System.Drawing.Size(102, 15);
            lblPeakLimit.TabIndex = 192;
            lblPeakLimit.Text = "Peak Limit (dBFS):";
            // 
            // SmartGainControl
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            Controls.Add(chkPeak);
            Controls.Add(lblPeakLimit);
            Controls.Add(txtPeakLimit);
            Controls.Add(lblPeakLevel);
            Controls.Add(lblAppliedGain);
            Controls.Add(lblHeadroom);
            Controls.Add(label5);
            Controls.Add(label4);
            Controls.Add(label2);
            Controls.Add(chkPeakHold);
            Controls.Add(txtDuration);
            Controls.Add(label3);
            Controls.Add(btnApply);
            Controls.Add(txtGain);
            Controls.Add(label1);
            Margin = new System.Windows.Forms.Padding(2);
            Name = "SmartGainControl";
            Size = new System.Drawing.Size(1091, 52);
            ResumeLayout(false);
            PerformLayout();

        }

        #endregion
        protected System.Windows.Forms.TextBox txtGain;
        protected System.Windows.Forms.Label label1;
        protected System.Windows.Forms.Button btnApply;
        protected System.Windows.Forms.CheckBox chkPeakHold;
        protected System.Windows.Forms.TextBox txtDuration;
        protected System.Windows.Forms.Label label3;
        protected System.Windows.Forms.Label label2;
        protected System.Windows.Forms.Label label4;
        protected System.Windows.Forms.Label label5;
        protected System.Windows.Forms.Label lblHeadroom;
        protected System.Windows.Forms.Label lblAppliedGain;
        protected System.Windows.Forms.Label lblPeakLevel;
        protected System.Windows.Forms.Timer RefreshStats_Timer;
        protected System.Windows.Forms.CheckBox chkPeak;
        protected System.Windows.Forms.TextBox txtPeakLimit;
        protected System.Windows.Forms.Label lblPeakLimit;
        private System.ComponentModel.IContainer components;
    }
}