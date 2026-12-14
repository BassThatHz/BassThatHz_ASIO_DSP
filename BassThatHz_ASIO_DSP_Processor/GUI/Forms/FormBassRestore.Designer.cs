namespace BassThatHz_ASIO_DSP_Processor.GUI.Forms
{
    partial class FormBassRestore
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        protected System.ComponentModel.IContainer components = null;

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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        protected void InitializeComponent()
        {
            System.Windows.Forms.DataVisualization.Charting.ChartArea chartArea2 = new System.Windows.Forms.DataVisualization.Charting.ChartArea();
            System.Windows.Forms.DataVisualization.Charting.Series series3 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.Windows.Forms.DataVisualization.Charting.Series series4 = new System.Windows.Forms.DataVisualization.Charting.Series();
            System.Windows.Forms.DataVisualization.Charting.Title title7 = new System.Windows.Forms.DataVisualization.Charting.Title();
            System.Windows.Forms.DataVisualization.Charting.Title title8 = new System.Windows.Forms.DataVisualization.Charting.Title();
            System.Windows.Forms.DataVisualization.Charting.Title title9 = new System.Windows.Forms.DataVisualization.Charting.Title();
            System.Windows.Forms.DataVisualization.Charting.Title title10 = new System.Windows.Forms.DataVisualization.Charting.Title();
            System.Windows.Forms.DataVisualization.Charting.Title title11 = new System.Windows.Forms.DataVisualization.Charting.Title();
            System.Windows.Forms.DataVisualization.Charting.Title title12 = new System.Windows.Forms.DataVisualization.Charting.Title();
            GPEQ_Chart = new System.Windows.Forms.DataVisualization.Charting.Chart();
            SaveAndClose_BTN = new System.Windows.Forms.Button();
            DiscardAndClose_BTN = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)GPEQ_Chart).BeginInit();
            SuspendLayout();
            // 
            // GPEQ_Chart
            // 
            chartArea2.Name = "ChartArea1";
            GPEQ_Chart.ChartAreas.Add(chartArea2);
            GPEQ_Chart.Location = new System.Drawing.Point(5, 4);
            GPEQ_Chart.Margin = new System.Windows.Forms.Padding(1);
            GPEQ_Chart.Name = "GPEQ_Chart";
            series3.ChartArea = "ChartArea1";
            series3.ChartType = System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Line;
            series3.Name = "Series1";
            series4.ChartArea = "ChartArea1";
            series4.ChartType = System.Windows.Forms.DataVisualization.Charting.SeriesChartType.Line;
            series4.Name = "Series2";
            GPEQ_Chart.Series.Add(series3);
            GPEQ_Chart.Series.Add(series4);
            GPEQ_Chart.Size = new System.Drawing.Size(1130, 340);
            GPEQ_Chart.TabIndex = 297;
            GPEQ_Chart.Text = "chart3";
            title7.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold);
            title7.Name = "Title";
            title7.Text = "FFT";
            title8.Alignment = System.Drawing.ContentAlignment.TopRight;
            title8.Docking = System.Windows.Forms.DataVisualization.Charting.Docking.Bottom;
            title8.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F);
            title8.Name = "AxisX";
            title8.Text = "Hz";
            title9.Docking = System.Windows.Forms.DataVisualization.Charting.Docking.Left;
            title9.Font = new System.Drawing.Font("Microsoft Sans Serif", 10.2F);
            title9.Name = "AxisY";
            title9.Text = "dBFS";
            title10.Alignment = System.Drawing.ContentAlignment.BottomLeft;
            title10.Docking = System.Windows.Forms.DataVisualization.Charting.Docking.Bottom;
            title10.IsDockedInsideChartArea = false;
            title10.Name = "Max";
            title10.Position.Auto = false;
            title10.Position.Width = 87.22672F;
            title10.Position.X = 5F;
            title10.Position.Y = 96F;
            title10.Text = "Max: 0 | -0";
            title10.TextOrientation = System.Windows.Forms.DataVisualization.Charting.TextOrientation.Horizontal;
            title11.Alignment = System.Drawing.ContentAlignment.BottomLeft;
            title11.Docking = System.Windows.Forms.DataVisualization.Charting.Docking.Bottom;
            title11.IsDockedInsideChartArea = false;
            title11.Name = "Min";
            title11.Position.Auto = false;
            title11.Position.Width = 70F;
            title11.Position.X = 30F;
            title11.Position.Y = 96F;
            title11.Text = "Min: 0 | -0";
            title11.TextOrientation = System.Windows.Forms.DataVisualization.Charting.TextOrientation.Horizontal;
            title12.Alignment = System.Drawing.ContentAlignment.BottomLeft;
            title12.Docking = System.Windows.Forms.DataVisualization.Charting.Docking.Bottom;
            title12.IsDockedInsideChartArea = false;
            title12.Name = "Mouse";
            title12.Position.Auto = false;
            title12.Position.Width = 40F;
            title12.Position.X = 60F;
            title12.Position.Y = 96F;
            title12.Text = "Mouse: 0 | -0";
            title12.TextOrientation = System.Windows.Forms.DataVisualization.Charting.TextOrientation.Horizontal;
            GPEQ_Chart.Titles.Add(title7);
            GPEQ_Chart.Titles.Add(title8);
            GPEQ_Chart.Titles.Add(title9);
            GPEQ_Chart.Titles.Add(title10);
            GPEQ_Chart.Titles.Add(title11);
            GPEQ_Chart.Titles.Add(title12);
            // 
            // SaveAndClose_BTN
            // 
            SaveAndClose_BTN.Location = new System.Drawing.Point(1033, 348);
            SaveAndClose_BTN.Name = "SaveAndClose_BTN";
            SaveAndClose_BTN.Size = new System.Drawing.Size(102, 23);
            SaveAndClose_BTN.TabIndex = 304;
            SaveAndClose_BTN.Text = "Save and Close";
            SaveAndClose_BTN.UseVisualStyleBackColor = true;
            SaveAndClose_BTN.Click += SaveAndClose_BTN_Click;
            // 
            // DiscardAndClose_BTN
            // 
            DiscardAndClose_BTN.Location = new System.Drawing.Point(1010, 602);
            DiscardAndClose_BTN.Name = "DiscardAndClose_BTN";
            DiscardAndClose_BTN.Size = new System.Drawing.Size(115, 25);
            DiscardAndClose_BTN.TabIndex = 305;
            DiscardAndClose_BTN.Text = "Discard and Close";
            DiscardAndClose_BTN.UseVisualStyleBackColor = true;
            DiscardAndClose_BTN.Click += DiscardAndClose_BTN_Click;
            // 
            // FormBassRestore
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1137, 632);
            ControlBox = false;
            Controls.Add(DiscardAndClose_BTN);
            Controls.Add(SaveAndClose_BTN);
            Controls.Add(GPEQ_Chart);
            Margin = new System.Windows.Forms.Padding(2, 1, 2, 1);
            Name = "FormBassRestore";
            Text = "Configure Bass Restore";
            ((System.ComponentModel.ISupportInitialize)GPEQ_Chart).EndInit();
            ResumeLayout(false);
        }

        #endregion
        protected System.Windows.Forms.DataVisualization.Charting.Chart GPEQ_Chart;
        protected System.Windows.Forms.Button SaveAndClose_BTN;
        protected System.Windows.Forms.Button DiscardAndClose_BTN;
    }
}