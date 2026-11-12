using System;
using System.Drawing;
using System.Windows.Forms;

namespace Xp.DvtReportPreparation.App
{
    public class Form1 : Form
    {
        private Label lblTitle;
        private Label lblSourceFile;
        private TextBox txtSourceFile;
        private Button btnBrowseSource;
        private Label lblDestination;
        private TextBox txtDestination;
        private Button btnBrowseDestination;
        private GroupBox grpOperation;
        private RadioButton rdoPrepareReport;
        private RadioButton rdoMergeReports;
        private RadioButton rdoSortSheets;
        private Label lblStatus;
        private ProgressBar progressBar;
        private Button btnRun;
        private Button btnCancel;

        public Form1()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            lblTitle = new Label();
            lblSourceFile = new Label();
            txtSourceFile = new TextBox();
            btnBrowseSource = new Button();
            lblDestination = new Label();
            txtDestination = new TextBox();
            btnBrowseDestination = new Button();
            grpOperation = new GroupBox();
            rdoPrepareReport = new RadioButton();
            rdoMergeReports = new RadioButton();
            rdoSortSheets = new RadioButton();
            lblStatus = new Label();
            progressBar = new ProgressBar();
            btnRun = new Button();
            btnCancel = new Button();

            SuspendLayout();

            // Form
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(760, 430);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "XP DVT Report Preparation";

            // Title
            lblTitle.AutoSize = true;
            lblTitle.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblTitle.Location = new Point(24, 20);
            lblTitle.Text = "DVT Report Preparation";

            // Source label
            lblSourceFile.AutoSize = true;
            lblSourceFile.Location = new Point(27, 72);
            lblSourceFile.Text = "Source workbook:";

            // Source textbox
            txtSourceFile.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtSourceFile.Location = new Point(27, 92);
            txtSourceFile.Size = new Size(615, 23);

            // Source browse button
            btnBrowseSource.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseSource.Location = new Point(650, 91);
            btnBrowseSource.Size = new Size(80, 25);
            btnBrowseSource.Text = "Browse...";
            btnBrowseSource.UseVisualStyleBackColor = true;

            // Destination label
            lblDestination.AutoSize = true;
            lblDestination.Location = new Point(27, 135);
            lblDestination.Text = "Destination folder:";

            // Destination textbox
            txtDestination.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtDestination.Location = new Point(27, 155);
            txtDestination.Size = new Size(615, 23);

            // Destination browse button
            btnBrowseDestination.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseDestination.Location = new Point(650, 154);
            btnBrowseDestination.Size = new Size(80, 25);
            btnBrowseDestination.Text = "Browse...";
            btnBrowseDestination.UseVisualStyleBackColor = true;

            // Operation group
            grpOperation.Location = new Point(27, 200);
            grpOperation.Size = new Size(703, 90);
            grpOperation.Text = "Operation";

            // Prepare report
            rdoPrepareReport.AutoSize = true;
            rdoPrepareReport.Checked = true;
            rdoPrepareReport.Location = new Point(20, 27);
            rdoPrepareReport.Text = "Prepare report";

            // Merge reports
            rdoMergeReports.AutoSize = true;
            rdoMergeReports.Location = new Point(180, 27);
            rdoMergeReports.Text = "Merge reports";

            // Sort sheets
            rdoSortSheets.AutoSize = true;
            rdoSortSheets.Location = new Point(330, 27);
            rdoSortSheets.Text = "Sort worksheets";

            grpOperation.Controls.Add(rdoPrepareReport);
            grpOperation.Controls.Add(rdoMergeReports);
            grpOperation.Controls.Add(rdoSortSheets);

            // Status
            lblStatus.AutoSize = true;
            lblStatus.Location = new Point(27, 315);
            lblStatus.Text = "Ready.";

            // Progress bar
            progressBar.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
            progressBar.Location = new Point(27, 340);
            progressBar.Size = new Size(703, 18);

            // Run
            btnRun.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnRun.Location = new Point(574, 375);
            btnRun.Size = new Size(75, 28);
            btnRun.Text = "Run";
            btnRun.UseVisualStyleBackColor = true;

            // Cancel
            btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnCancel.Location = new Point(655, 375);
            btnCancel.Size = new Size(75, 28);
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = true;

            // Controls
            Controls.Add(lblTitle);
            Controls.Add(lblSourceFile);
            Controls.Add(txtSourceFile);
            Controls.Add(btnBrowseSource);
            Controls.Add(lblDestination);
            Controls.Add(txtDestination);
            Controls.Add(btnBrowseDestination);
            Controls.Add(grpOperation);
            Controls.Add(lblStatus);
            Controls.Add(progressBar);
            Controls.Add(btnRun);
            Controls.Add(btnCancel);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}