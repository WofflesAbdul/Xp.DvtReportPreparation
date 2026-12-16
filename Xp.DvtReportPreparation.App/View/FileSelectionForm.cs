using ExcelMerge;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

public partial class FileSelectionForm : Form, IFileSelectionView
{
    private const string PlaceholderText = "Enter filename here";
    private readonly IFileSelectionPresenter presenter;
    private readonly List<Control> controlsToDisable = new List<Control>();
    private readonly List<ToolStripDropDownButton> toolStripButtonsToDisable = new List<ToolStripDropDownButton>();
    private System.ComponentModel.IContainer components = null;

    // Main layout
    private Panel mainPanel;
    private TableLayoutPanel mainLayoutTable;

    // Destination controls
    private Panel destinationPanel;
    private Label destinationLabel;
    private TextBox destinationFileNameTextBox;
    private Button destinationBrowseButton;

    // Source controls
    private Panel sourceFilesPanel;
    private Label sourceFilesLabel;
    private TextBox sourceFilesTextBox;
    private Button sourceFilesBrowseButton;

    // Directory and target mode controls
    private Panel directoryPathPanel;
    private Label directoryPathLabel;
    private Panel targetModePanel;
    private RadioButton useExistingFileRadioButton;
    private RadioButton createNewFileRadioButton;

    // Operation buttons
    private Button mergeButton;
    private Button sortButton;
    private Button mergeAndSortButton;

    // Main menu
    private ToolStrip mainMenuStrip;
    private ToolStripDropDownButton fileMenuButton;
    private ToolStripMenuItem openFileMenuItem;
    private ToolStripMenuItem openContainingFolderMenuItem;
    private ToolStripMenuItem loadLastFileMenuItem;
    private ToolStripMenuItem resetProgramMenuItem;

    private ToolStripDropDownButton templateMenuButton;
    private ToolStripMenuItem addCoverPageMenuItem;
    private ToolStripMenuItem addSummaryPageMenuItem;
    private ToolStripMenuItem downloadTemplateFileMenuItem;
    private ToolStripMenuItem mergeCoverPageMenuItem;
    private ToolStripMenuItem mergeSummaryPageMenuItem;
    private ToolStripMenuItem mergeReportWorkbookMenuItem;

    // Status strip
    private ToolStrip statusStrip;
    private ToolStripSeparator versionSeparator;
    private ToolStripProgressBar operationProgressBar;
    private ToolStripLabel progressCaptionLabel;
    private ToolStripSeparator progressSeparator;
    private ToolStripLabel operationStatusLabel;
    private ToolStripSeparator statusSeparator;
    private ToolStripLabel completionStatusLabel;

    // Menu separators
    private ToolStripSeparator fileMenuOpenSeparator;
    private ToolStripSeparator fileMenuResetSeparator;
    private ToolStripSeparator mainMenuSeparator;
    private ToolStripSeparator templateMenuDownloadSeparator;
    private ToolStripSeparator templateMenuMergeSeparator;
    private ToolStripButton aboutButton;
    private ToolStripSeparator toolStripSeparator1;
    private ToolStripSeparator templateMenuEndSeparator;


    public FileSelectionForm()
    {
        InitializeComponent();
        this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

        presenter = new FileSelectionPresenter(new FileSelectionModel(), this);

        // Form events
        Load += Form1_Load;

        // File menu events
        openFileMenuItem.Click += ButtonOpenFile_Click;
        openContainingFolderMenuItem.Click += ButtonOpenFolder_Click;
        loadLastFileMenuItem.Click += LoadLastFileToolStripMenuItem_Click;
        resetProgramMenuItem.Click += ButtonReset_Click;

        // Template menu events
        addCoverPageMenuItem.Click += AddCoverPageToolStripMenuItem_Click;
        addSummaryPageMenuItem.Click += AddSummaryPageToolStripMenuItem_Click;
        downloadTemplateFileMenuItem.Click += DownloadTemplateFileToolStripMenuItem_Click;
        mergeReportWorkbookMenuItem.Click += MergeReportWorkbookToolStripMenuItem_Click;
        mergeCoverPageMenuItem.Click += MergeCoverPageToolStripMenuItem_Click;
        mergeSummaryPageMenuItem.Click += MergeSummaryPageToolStripMenuItem_Click;

        // Main operation buttons
        mergeAndSortButton.Click += ButtonMergeAndSort_Click;
        mergeButton.Click += ButtonMerge_Click;
        sortButton.Click += ButtonSort_Click;

        // File selection buttons
        sourceFilesBrowseButton.Click += ButtonSelectionFile_Click;
        destinationBrowseButton.Click += ButtonTargetFile_Click;

        // About button
        aboutButton.Click += AboutButton_Click;

        // Destination filename events
        destinationFileNameTextBox.Enter += TextBoxTargetFileFilename_Enter;
        destinationFileNameTextBox.KeyDown += TextBoxTargetFileFilename_KeyDown;
        destinationFileNameTextBox.Leave += TextBoxTargetFileFilename_Leave;

        // Target file mode events
        useExistingFileRadioButton.CheckedChanged += TargetFileMode_CheckedChanged;
        createNewFileRadioButton.CheckedChanged += TargetFileMode_CheckedChanged;

        controlsToDisable.AddRange(new Control[]
        {
            destinationBrowseButton,
            sourceFilesBrowseButton
        });

        toolStripButtonsToDisable.Add(fileMenuButton);
        toolStripButtonsToDisable.Add(templateMenuButton);

        useExistingFileRadioButton.Checked = true;

        templateMenuButton.DropDownOpening += (sender, e) => ReportMenuOpening?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler ResetRequested;
    public event EventHandler OpenFileClicked;
    public event EventHandler OpenFolderClicked;
    public event EventHandler ReportMenuOpening;
    public event EventHandler<TargetFileMode> TargetFileModeChanged;

    public void DisplayFileName(string fileName) => RunOnUiThread(() => destinationFileNameTextBox.Text = fileName);

    public void DisplayDirectoryPath(string directoryPath) => RunOnUiThread(() => directoryPathLabel.Text = directoryPath);

    public void DisplayTargetFilePaths(IEnumerable<string> targetFileNames) => RunOnUiThread(() => sourceFilesTextBox.Text = string.Join(", ", targetFileNames));

    public void SetMergeButtonEnabled(bool enabled)
    {
        RunOnUiThread(() =>
        {
            mergeButton.Enabled = enabled;
            mergeAndSortButton.Enabled = enabled;
        });
    }

    public void SetSortButtonEnabled(bool enabled) => RunOnUiThread(() => sortButton.Enabled = enabled);

    public void SetOpenFileButtonEnabled(bool enabled) => RunOnUiThread(() => openFileMenuItem.Enabled = enabled);

    public void SetOpenFolderButtonEnabled(bool enabled) => RunOnUiThread(() => openContainingFolderMenuItem.Enabled = enabled);

    public void LockControls(bool locked)
    {
        RunOnUiThread(() =>
        {
            foreach (Control control in controlsToDisable)
            {
                control.Enabled = !locked;
            }

            foreach (ToolStripDropDownButton button in toolStripButtonsToDisable)
            {
                button.Enabled = !locked;
            }
        });
    }

    public void SetProgress(int percent)
    {
        RunOnUiThread(() =>
        {
            percent = Math.Max(operationProgressBar.Minimum, Math.Min(operationProgressBar.Maximum, percent));
            operationProgressBar.Value = percent;
        });
    }

    public void SetOngoingStatus(string message) => RunOnUiThread(() => operationStatusLabel.Text = message);

    public void SetCompletionStatus(string message, bool isError = false)
    {
        RunOnUiThread(() =>
        {
            completionStatusLabel.Text = message;
            completionStatusLabel.ForeColor = isError ? Color.Red : Color.Green;

            var timer = new System.Windows.Forms.Timer
            {
                Interval = 5000
            };

            timer.Tick += (sender, e) =>
            {
                completionStatusLabel.Text = string.Empty;
                completionStatusLabel.ForeColor = Color.Black;
                timer.Stop();
                timer.Dispose();
            };

            timer.Start();
        });
    }

    public async Task AnimateProgressBarAsync(int steps, int delayMs, CancellationToken token)
    {
        if (steps <= 0)
        {
            return;
        }

        SetProgress(0);

        int maxValue = (int)(operationProgressBar.Maximum * 0.9);
        int stepValue = maxValue / steps;

        for (int i = 1; i <= steps; i++)
        {
            token.ThrowIfCancellationRequested();

            await Task.Delay(delayMs, token);

            token.ThrowIfCancellationRequested();

            SetProgress(Math.Min(stepValue * i, maxValue));
        }
    }

    public void NewFileCreated() =>
        RunOnUiThread(() => useExistingFileRadioButton.Checked = true);

    public void SetReportActionsEnabled(bool enabled)
    {
        RunOnUiThread(() =>
        {
            addCoverPageMenuItem.Enabled = enabled;
            addSummaryPageMenuItem.Enabled = enabled;
            mergeCoverPageMenuItem.Enabled = enabled;
            mergeSummaryPageMenuItem.Enabled = enabled;
            mergeReportWorkbookMenuItem.Enabled = enabled;
            downloadTemplateFileMenuItem.Enabled = true;
        });
    }

    public void ShowError(string title, Exception ex) => RunOnUiThread(() => ExceptionDialog.Show(this, ex));

    private void RunOnUiThread(Action action)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        if (InvokeRequired)
        {
            if (IsHandleCreated)
            {
                Invoke(action);
            }

            return;
        }

        action();
    }

    private void Form1_Load(object sender, EventArgs e)
    {
    }

    private void ButtonTargetFile_Click(object sender, EventArgs e)
    {
        switch (presenter.TargetFileMode)
        {
            case TargetFileMode.ExistingFile: presenter.SelectBaseFile(); break;
            case TargetFileMode.NewFile: presenter.SelectDirectoryPath(); break;
        }
    }

    private void ButtonSelectionFile_Click(object sender, EventArgs e) =>
        presenter.SelectTargetFiles();

    private async void ButtonMerge_Click(object sender, EventArgs e)
    {
        if (presenter.TargetFileMode == TargetFileMode.NewFile)
        {
            bool created = await presenter.RunOperationAsync(OperationRequested.CreateNewFile, presenter.CreateNewFileAction);

            if (!created)
            {
                return;
            }
        }

        await presenter.RunOperationAsync(OperationRequested.Merge, presenter.MergeAction);
    }

    private async void ButtonSort_Click(object sender, EventArgs e) => await presenter.RunOperationAsync(OperationRequested.Sort, presenter.SortAction);

    private async void ButtonMergeAndSort_Click(object sender, EventArgs e)
    {
        if (presenter.TargetFileMode == TargetFileMode.NewFile)
        {
            bool created = await presenter.RunOperationAsync(OperationRequested.CreateNewFile, presenter.CreateNewFileAction);

            if (!created)
            {
                return;
            }
        }

        await presenter.RunOperationAsync(OperationRequested.MergeAndSort, presenter.MergeAndSortAction);
    }

    private void ButtonReset_Click(object sender, EventArgs e) => ResetRequested?.Invoke(this, EventArgs.Empty);

    private void ButtonOpenFile_Click(object sender, EventArgs e) => OpenFileClicked?.Invoke(this, EventArgs.Empty);

    private void ButtonOpenFolder_Click(object sender, EventArgs e) => OpenFolderClicked?.Invoke(this, EventArgs.Empty);

    private void TargetFileMode_CheckedChanged(object sender, EventArgs e)
    {
        if (useExistingFileRadioButton.Checked)
        {
            TargetFileModeChanged?.Invoke(sender, TargetFileMode.ExistingFile);

            destinationFileNameTextBox.ReadOnly = true;
            destinationFileNameTextBox.ForeColor = SystemColors.WindowText;
            destinationFileNameTextBox.Font = new Font(destinationFileNameTextBox.Font, FontStyle.Regular);

            destinationBrowseButton.Text = "Select File";
        }
        else if (createNewFileRadioButton.Checked)
        {
            TargetFileModeChanged?.Invoke(sender, TargetFileMode.NewFile);

            destinationFileNameTextBox.ReadOnly = false;
            TextBoxTargetFileFilename_Leave(destinationFileNameTextBox, EventArgs.Empty);

            destinationBrowseButton.Text = "Select Folder";
        }
    }

    private void TextBoxTargetFileFilename_Enter(object sender, EventArgs e)
    {
        if (presenter.TargetFileMode == TargetFileMode.NewFile)
        {
            destinationFileNameTextBox.Text = string.Empty;
            destinationFileNameTextBox.ForeColor = SystemColors.WindowText;
            destinationFileNameTextBox.Font = new Font(destinationFileNameTextBox.Font, FontStyle.Regular);
        }
    }

    private void TextBoxTargetFileFilename_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && presenter.TargetFileMode == TargetFileMode.NewFile)
        {
            e.SuppressKeyPress = true;
            SelectNextControl(destinationFileNameTextBox, true, true, true, true);
        }
    }

    private void TextBoxTargetFileFilename_Leave(object sender, EventArgs e)
    {
        if (presenter.TargetFileMode == TargetFileMode.NewFile)
        {
            presenter.OnFilenameSet(destinationFileNameTextBox.Text.Trim());

            if (string.IsNullOrEmpty(destinationFileNameTextBox.Text))
            {
                destinationFileNameTextBox.Text = PlaceholderText;
                destinationFileNameTextBox.ForeColor = SystemColors.GrayText;
                destinationFileNameTextBox.Font =
                    new Font(destinationFileNameTextBox.Font, FontStyle.Italic);
            }
        }
    }

    private void LoadLastFileToolStripMenuItem_Click(object sender, EventArgs e) => presenter.LoadLastFile();

    private async void AddCoverPageToolStripMenuItem_Click(object sender, EventArgs e) => await presenter.RunOperationAsync(OperationRequested.AddCoverPage, presenter.AddCoverPageAction);

    private async void AddSummaryPageToolStripMenuItem_Click(object sender, EventArgs e) => await presenter.RunOperationAsync(OperationRequested.AddSummaryPage, presenter.AddSummaryPageAction);

    private async void DownloadTemplateFileToolStripMenuItem_Click(object sender, EventArgs e)
    {
        MessageBox.Show(
            "This will download an Excel template (.xltx).\n\n" +
            "Opening the downloaded file in Excel will create a new workbook based on the template. " +
            "The original template will remain unchanged.",
            "Download Report Template",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

        string destinationPath = presenter.SelectTemplateDestination();

        if (string.IsNullOrWhiteSpace(destinationPath))
        {
            return;
        }

        await presenter.RunOperationAsync(OperationRequested.DownloadTemplateFile, () => presenter.DownloadTemplateFileAsync(destinationPath));
    }

    private async void MergeCoverPageToolStripMenuItem_Click(object sender, EventArgs e)
    {
        string sourceFile = presenter.SelectSourceWorkbook();

        if (string.IsNullOrWhiteSpace(sourceFile))
        {
            return;
        }

        await presenter.RunOperationAsync(OperationRequested.MergeCoverPage, () => presenter.MergeCoverPageAction(sourceFile));
    }

    private async void MergeSummaryPageToolStripMenuItem_Click(object sender, EventArgs e)
    {
        string sourceFile = presenter.SelectSourceWorkbook();

        if (string.IsNullOrWhiteSpace(sourceFile))
        {
            return;
        }

        await presenter.RunOperationAsync(OperationRequested.MergeSummaryPage, () => presenter.MergeSummaryPageAction(sourceFile));
    }

    private async void MergeReportWorkbookToolStripMenuItem_Click(object sender, EventArgs e)
    {
        string sourceFile = presenter.SelectSourceWorkbook();

        if (string.IsNullOrWhiteSpace(sourceFile))
        {
            return;
        }

        await presenter.RunOperationAsync(OperationRequested.MergeReportWorkbook, () => presenter.MergeReportWorkbookAction(sourceFile));
    }

    private void AboutButton_Click(object sender, EventArgs e)
    {
        using (var aboutForm = new Xp.DvtReportPreparation.App.View.AboutForm())
        {
            aboutForm.ShowDialog(this);
        }
    }

    private void InitializeComponent()
    {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FileSelectionForm));
            this.mainPanel = new System.Windows.Forms.Panel();
            this.statusStrip = new System.Windows.Forms.ToolStrip();
            this.versionSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.operationProgressBar = new System.Windows.Forms.ToolStripProgressBar();
            this.progressCaptionLabel = new System.Windows.Forms.ToolStripLabel();
            this.progressSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.operationStatusLabel = new System.Windows.Forms.ToolStripLabel();
            this.statusSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.completionStatusLabel = new System.Windows.Forms.ToolStripLabel();
            this.mainLayoutTable = new System.Windows.Forms.TableLayoutPanel();
            this.mergeAndSortButton = new System.Windows.Forms.Button();
            this.sourceFilesPanel = new System.Windows.Forms.Panel();
            this.sourceFilesBrowseButton = new System.Windows.Forms.Button();
            this.sourceFilesTextBox = new System.Windows.Forms.TextBox();
            this.destinationPanel = new System.Windows.Forms.Panel();
            this.destinationBrowseButton = new System.Windows.Forms.Button();
            this.destinationFileNameTextBox = new System.Windows.Forms.TextBox();
            this.sourceFilesLabel = new System.Windows.Forms.Label();
            this.destinationLabel = new System.Windows.Forms.Label();
            this.mergeButton = new System.Windows.Forms.Button();
            this.sortButton = new System.Windows.Forms.Button();
            this.directoryPathPanel = new System.Windows.Forms.Panel();
            this.directoryPathLabel = new System.Windows.Forms.Label();
            this.targetModePanel = new System.Windows.Forms.Panel();
            this.createNewFileRadioButton = new System.Windows.Forms.RadioButton();
            this.useExistingFileRadioButton = new System.Windows.Forms.RadioButton();
            this.mainMenuStrip = new System.Windows.Forms.ToolStrip();
            this.fileMenuButton = new System.Windows.Forms.ToolStripDropDownButton();
            this.openFileMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.openContainingFolderMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.fileMenuOpenSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.loadLastFileMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.fileMenuResetSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.resetProgramMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.mainMenuSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.templateMenuButton = new System.Windows.Forms.ToolStripDropDownButton();
            this.addCoverPageMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.addSummaryPageMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.templateMenuDownloadSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.downloadTemplateFileMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.mergeReportWorkbookMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.templateMenuMergeSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.mergeCoverPageMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.mergeSummaryPageMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.templateMenuEndSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.aboutButton = new System.Windows.Forms.ToolStripButton();
            this.toolStripSeparator1 = new System.Windows.Forms.ToolStripSeparator();
            this.mainPanel.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.mainLayoutTable.SuspendLayout();
            this.sourceFilesPanel.SuspendLayout();
            this.destinationPanel.SuspendLayout();
            this.directoryPathPanel.SuspendLayout();
            this.targetModePanel.SuspendLayout();
            this.mainMenuStrip.SuspendLayout();
            this.SuspendLayout();
            // 
            // mainPanel
            // 
            this.mainPanel.Controls.Add(this.statusStrip);
            this.mainPanel.Controls.Add(this.mainLayoutTable);
            this.mainPanel.Controls.Add(this.mainMenuStrip);
            this.mainPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mainPanel.Location = new System.Drawing.Point(0, 0);
            this.mainPanel.Name = "mainPanel";
            this.mainPanel.Size = new System.Drawing.Size(1164, 370);
            this.mainPanel.TabIndex = 0;
            // 
            // statusStrip
            // 
            this.statusStrip.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.statusStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.toolStripSeparator1,
            this.aboutButton,
            this.versionSeparator,
            this.operationProgressBar,
            this.progressCaptionLabel,
            this.progressSeparator,
            this.operationStatusLabel,
            this.statusSeparator,
            this.completionStatusLabel});
            this.statusStrip.Location = new System.Drawing.Point(0, 343);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.RenderMode = System.Windows.Forms.ToolStripRenderMode.Professional;
            this.statusStrip.Size = new System.Drawing.Size(1164, 27);
            this.statusStrip.TabIndex = 2;
            this.statusStrip.Text = "statusStrip";
            // 
            // versionSeparator
            // 
            this.versionSeparator.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.versionSeparator.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.versionSeparator.Name = "versionSeparator";
            this.versionSeparator.Size = new System.Drawing.Size(6, 23);
            // 
            // operationProgressBar
            // 
            this.operationProgressBar.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.operationProgressBar.ForeColor = System.Drawing.Color.SpringGreen;
            this.operationProgressBar.Margin = new System.Windows.Forms.Padding(0, 2, 2, 2);
            this.operationProgressBar.Name = "operationProgressBar";
            this.operationProgressBar.Padding = new System.Windows.Forms.Padding(2);
            this.operationProgressBar.Size = new System.Drawing.Size(82, 23);
            this.operationProgressBar.Step = 1;
            // 
            // progressCaptionLabel
            // 
            this.progressCaptionLabel.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.progressCaptionLabel.AutoSize = false;
            this.progressCaptionLabel.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.progressCaptionLabel.Margin = new System.Windows.Forms.Padding(2, 2, 0, 2);
            this.progressCaptionLabel.Name = "progressCaptionLabel";
            this.progressCaptionLabel.Size = new System.Drawing.Size(60, 22);
            this.progressCaptionLabel.Text = "Progress";
            // 
            // progressSeparator
            // 
            this.progressSeparator.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.progressSeparator.Margin = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.progressSeparator.Name = "progressSeparator";
            this.progressSeparator.Size = new System.Drawing.Size(6, 23);
            // 
            // operationStatusLabel
            // 
            this.operationStatusLabel.AutoSize = false;
            this.operationStatusLabel.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.operationStatusLabel.Name = "operationStatusLabel";
            this.operationStatusLabel.Size = new System.Drawing.Size(200, 24);
            this.operationStatusLabel.Text = "Status: Standby";
            this.operationStatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // statusSeparator
            // 
            this.statusSeparator.Name = "statusSeparator";
            this.statusSeparator.Size = new System.Drawing.Size(6, 27);
            // 
            // completionStatusLabel
            // 
            this.completionStatusLabel.AutoSize = false;
            this.completionStatusLabel.Name = "completionStatusLabel";
            this.completionStatusLabel.Size = new System.Drawing.Size(400, 24);
            this.completionStatusLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // mainLayoutTable
            // 
            this.mainLayoutTable.ColumnCount = 14;
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 7.142858F));
            this.mainLayoutTable.Controls.Add(this.mergeAndSortButton, 5, 6);
            this.mainLayoutTable.Controls.Add(this.sourceFilesPanel, 3, 4);
            this.mainLayoutTable.Controls.Add(this.destinationPanel, 3, 2);
            this.mainLayoutTable.Controls.Add(this.sourceFilesLabel, 1, 4);
            this.mainLayoutTable.Controls.Add(this.destinationLabel, 1, 2);
            this.mainLayoutTable.Controls.Add(this.mergeButton, 5, 7);
            this.mainLayoutTable.Controls.Add(this.sortButton, 7, 7);
            this.mainLayoutTable.Controls.Add(this.directoryPathPanel, 3, 3);
            this.mainLayoutTable.Controls.Add(this.targetModePanel, 3, 1);
            this.mainLayoutTable.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mainLayoutTable.Location = new System.Drawing.Point(0, 25);
            this.mainLayoutTable.Margin = new System.Windows.Forms.Padding(0);
            this.mainLayoutTable.Name = "mainLayoutTable";
            this.mainLayoutTable.RowCount = 9;
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 20F));
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.mainLayoutTable.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            this.mainLayoutTable.Size = new System.Drawing.Size(1164, 345);
            this.mainLayoutTable.TabIndex = 1;
            // 
            // mergeAndSortButton
            // 
            this.mergeAndSortButton.AutoSize = true;
            this.mergeAndSortButton.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.mainLayoutTable.SetColumnSpan(this.mergeAndSortButton, 4);
            this.mergeAndSortButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mergeAndSortButton.Enabled = false;
            this.mergeAndSortButton.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.mergeAndSortButton.Location = new System.Drawing.Point(418, 227);
            this.mergeAndSortButton.Name = "mergeAndSortButton";
            this.mergeAndSortButton.Size = new System.Drawing.Size(326, 29);
            this.mergeAndSortButton.TabIndex = 14;
            this.mergeAndSortButton.Text = "Merge && Sort";
            this.mergeAndSortButton.UseVisualStyleBackColor = true;
            // 
            // sourceFilesPanel
            // 
            this.sourceFilesPanel.AutoSize = true;
            this.mainLayoutTable.SetColumnSpan(this.sourceFilesPanel, 10);
            this.sourceFilesPanel.Controls.Add(this.sourceFilesBrowseButton);
            this.sourceFilesPanel.Controls.Add(this.sourceFilesTextBox);
            this.sourceFilesPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sourceFilesPanel.Location = new System.Drawing.Point(249, 154);
            this.sourceFilesPanel.Margin = new System.Windows.Forms.Padding(0);
            this.sourceFilesPanel.Name = "sourceFilesPanel";
            this.sourceFilesPanel.Size = new System.Drawing.Size(830, 46);
            this.sourceFilesPanel.TabIndex = 10;
            // 
            // sourceFilesBrowseButton
            // 
            this.sourceFilesBrowseButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.sourceFilesBrowseButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
            this.sourceFilesBrowseButton.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.sourceFilesBrowseButton.Location = new System.Drawing.Point(711, 9);
            this.sourceFilesBrowseButton.Name = "sourceFilesBrowseButton";
            this.sourceFilesBrowseButton.Size = new System.Drawing.Size(115, 34);
            this.sourceFilesBrowseButton.TabIndex = 1;
            this.sourceFilesBrowseButton.Text = "Select File(s)";
            this.sourceFilesBrowseButton.UseVisualStyleBackColor = true;
            // 
            // sourceFilesTextBox
            // 
            this.sourceFilesTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.sourceFilesTextBox.BackColor = System.Drawing.SystemColors.ControlLightLight;
            this.sourceFilesTextBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.sourceFilesTextBox.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.sourceFilesTextBox.Location = new System.Drawing.Point(3, 9);
            this.sourceFilesTextBox.MinimumSize = new System.Drawing.Size(300, 34);
            this.sourceFilesTextBox.Multiline = true;
            this.sourceFilesTextBox.Name = "sourceFilesTextBox";
            this.sourceFilesTextBox.ReadOnly = true;
            this.sourceFilesTextBox.Size = new System.Drawing.Size(703, 34);
            this.sourceFilesTextBox.TabIndex = 0;
            this.sourceFilesTextBox.WordWrap = false;
            // 
            // destinationPanel
            // 
            this.destinationPanel.AutoSize = true;
            this.destinationPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.mainLayoutTable.SetColumnSpan(this.destinationPanel, 10);
            this.destinationPanel.Controls.Add(this.destinationBrowseButton);
            this.destinationPanel.Controls.Add(this.destinationFileNameTextBox);
            this.destinationPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.destinationPanel.Location = new System.Drawing.Point(249, 73);
            this.destinationPanel.Margin = new System.Windows.Forms.Padding(0);
            this.destinationPanel.Name = "destinationPanel";
            this.destinationPanel.Size = new System.Drawing.Size(830, 47);
            this.destinationPanel.TabIndex = 1;
            // 
            // destinationBrowseButton
            // 
            this.destinationBrowseButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.destinationBrowseButton.FlatStyle = System.Windows.Forms.FlatStyle.System;
            this.destinationBrowseButton.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.destinationBrowseButton.Location = new System.Drawing.Point(711, 7);
            this.destinationBrowseButton.Name = "destinationBrowseButton";
            this.destinationBrowseButton.Size = new System.Drawing.Size(115, 34);
            this.destinationBrowseButton.TabIndex = 1;
            this.destinationBrowseButton.Text = "Select";
            this.destinationBrowseButton.UseVisualStyleBackColor = true;
            // 
            // destinationFileNameTextBox
            // 
            this.destinationFileNameTextBox.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.destinationFileNameTextBox.BackColor = System.Drawing.SystemColors.ControlLightLight;
            this.destinationFileNameTextBox.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.destinationFileNameTextBox.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.destinationFileNameTextBox.Location = new System.Drawing.Point(3, 7);
            this.destinationFileNameTextBox.MinimumSize = new System.Drawing.Size(300, 34);
            this.destinationFileNameTextBox.Multiline = true;
            this.destinationFileNameTextBox.Name = "destinationFileNameTextBox";
            this.destinationFileNameTextBox.ReadOnly = true;
            this.destinationFileNameTextBox.Size = new System.Drawing.Size(703, 34);
            this.destinationFileNameTextBox.TabIndex = 0;
            this.destinationFileNameTextBox.WordWrap = false;
            // 
            // sourceFilesLabel
            // 
            this.mainLayoutTable.SetColumnSpan(this.sourceFilesLabel, 2);
            this.sourceFilesLabel.Dock = System.Windows.Forms.DockStyle.Right;
            this.sourceFilesLabel.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.sourceFilesLabel.Location = new System.Drawing.Point(90, 157);
            this.sourceFilesLabel.Margin = new System.Windows.Forms.Padding(3);
            this.sourceFilesLabel.Name = "sourceFilesLabel";
            this.sourceFilesLabel.Size = new System.Drawing.Size(156, 40);
            this.sourceFilesLabel.TabIndex = 6;
            this.sourceFilesLabel.Text = "Select Source File";
            this.sourceFilesLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // destinationLabel
            // 
            this.mainLayoutTable.SetColumnSpan(this.destinationLabel, 2);
            this.destinationLabel.Dock = System.Windows.Forms.DockStyle.Right;
            this.destinationLabel.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.destinationLabel.Location = new System.Drawing.Point(86, 76);
            this.destinationLabel.Margin = new System.Windows.Forms.Padding(3);
            this.destinationLabel.Name = "destinationLabel";
            this.destinationLabel.Size = new System.Drawing.Size(160, 41);
            this.destinationLabel.TabIndex = 9;
            this.destinationLabel.Text = "Select Destination File";
            this.destinationLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // mergeButton
            // 
            this.mergeButton.AutoSize = true;
            this.mainLayoutTable.SetColumnSpan(this.mergeButton, 2);
            this.mergeButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mergeButton.Enabled = false;
            this.mergeButton.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.mergeButton.Location = new System.Drawing.Point(418, 262);
            this.mergeButton.Name = "mergeButton";
            this.mergeButton.Size = new System.Drawing.Size(160, 29);
            this.mergeButton.TabIndex = 4;
            this.mergeButton.Text = "Merge";
            this.mergeButton.UseVisualStyleBackColor = true;
            // 
            // sortButton
            // 
            this.sortButton.AutoSize = true;
            this.mainLayoutTable.SetColumnSpan(this.sortButton, 2);
            this.sortButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this.sortButton.Enabled = false;
            this.sortButton.Font = new System.Drawing.Font("Calibri", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.sortButton.Location = new System.Drawing.Point(584, 262);
            this.sortButton.Name = "sortButton";
            this.sortButton.Size = new System.Drawing.Size(160, 29);
            this.sortButton.TabIndex = 5;
            this.sortButton.Text = "Sort";
            this.sortButton.UseVisualStyleBackColor = true;
            // 
            // directoryPathPanel
            // 
            this.directoryPathPanel.AutoSize = true;
            this.mainLayoutTable.SetColumnSpan(this.directoryPathPanel, 10);
            this.directoryPathPanel.Controls.Add(this.directoryPathLabel);
            this.directoryPathPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.directoryPathPanel.Location = new System.Drawing.Point(252, 123);
            this.directoryPathPanel.Name = "directoryPathPanel";
            this.directoryPathPanel.Size = new System.Drawing.Size(824, 28);
            this.directoryPathPanel.TabIndex = 12;
            // 
            // directoryPathLabel
            // 
            this.directoryPathLabel.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.directoryPathLabel.Font = new System.Drawing.Font("Calibri", 9F, System.Drawing.FontStyle.Italic, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.directoryPathLabel.Location = new System.Drawing.Point(-1, -3);
            this.directoryPathLabel.Margin = new System.Windows.Forms.Padding(3);
            this.directoryPathLabel.Name = "directoryPathLabel";
            this.directoryPathLabel.Size = new System.Drawing.Size(825, 28);
            this.directoryPathLabel.TabIndex = 11;
            // 
            // targetModePanel
            // 
            this.targetModePanel.AutoSize = true;
            this.mainLayoutTable.SetColumnSpan(this.targetModePanel, 10);
            this.targetModePanel.Controls.Add(this.createNewFileRadioButton);
            this.targetModePanel.Controls.Add(this.useExistingFileRadioButton);
            this.targetModePanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.targetModePanel.Location = new System.Drawing.Point(249, 49);
            this.targetModePanel.Margin = new System.Windows.Forms.Padding(0);
            this.targetModePanel.Name = "targetModePanel";
            this.targetModePanel.Size = new System.Drawing.Size(830, 24);
            this.targetModePanel.TabIndex = 13;
            // 
            // createNewFileRadioButton
            // 
            this.createNewFileRadioButton.AutoSize = true;
            this.createNewFileRadioButton.Font = new System.Drawing.Font("Calibri", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.createNewFileRadioButton.Location = new System.Drawing.Point(101, 3);
            this.createNewFileRadioButton.Name = "createNewFileRadioButton";
            this.createNewFileRadioButton.Size = new System.Drawing.Size(83, 18);
            this.createNewFileRadioButton.TabIndex = 1;
            this.createNewFileRadioButton.Text = "Create New";
            this.createNewFileRadioButton.UseVisualStyleBackColor = true;
            // 
            // useExistingFileRadioButton
            // 
            this.useExistingFileRadioButton.AutoSize = true;
            this.useExistingFileRadioButton.Font = new System.Drawing.Font("Calibri", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.useExistingFileRadioButton.Location = new System.Drawing.Point(5, 3);
            this.useExistingFileRadioButton.Name = "useExistingFileRadioButton";
            this.useExistingFileRadioButton.Size = new System.Drawing.Size(86, 18);
            this.useExistingFileRadioButton.TabIndex = 0;
            this.useExistingFileRadioButton.Text = "Use Existing";
            this.useExistingFileRadioButton.UseVisualStyleBackColor = true;
            // 
            // mainMenuStrip
            // 
            this.mainMenuStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.fileMenuButton,
            this.mainMenuSeparator,
            this.templateMenuButton,
            this.templateMenuEndSeparator});
            this.mainMenuStrip.Location = new System.Drawing.Point(0, 0);
            this.mainMenuStrip.Name = "mainMenuStrip";
            this.mainMenuStrip.RenderMode = System.Windows.Forms.ToolStripRenderMode.Professional;
            this.mainMenuStrip.Size = new System.Drawing.Size(1164, 25);
            this.mainMenuStrip.TabIndex = 0;
            this.mainMenuStrip.Text = "mainMenuStrip";
            // 
            // fileMenuButton
            // 
            this.fileMenuButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.fileMenuButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.openFileMenuItem,
            this.openContainingFolderMenuItem,
            this.fileMenuOpenSeparator,
            this.loadLastFileMenuItem,
            this.fileMenuResetSeparator,
            this.resetProgramMenuItem});
            this.fileMenuButton.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.fileMenuButton.Name = "fileMenuButton";
            this.fileMenuButton.Size = new System.Drawing.Size(38, 25);
            this.fileMenuButton.Text = "File";
            // 
            // openFileMenuItem
            // 
            this.openFileMenuItem.Enabled = false;
            this.openFileMenuItem.Name = "openFileMenuItem";
            this.openFileMenuItem.Size = new System.Drawing.Size(201, 22);
            this.openFileMenuItem.Text = "Open File";
            // 
            // openContainingFolderMenuItem
            // 
            this.openContainingFolderMenuItem.Enabled = false;
            this.openContainingFolderMenuItem.Name = "openContainingFolderMenuItem";
            this.openContainingFolderMenuItem.Size = new System.Drawing.Size(201, 22);
            this.openContainingFolderMenuItem.Text = "Open Containing Folder";
            // 
            // fileMenuOpenSeparator
            // 
            this.fileMenuOpenSeparator.Name = "fileMenuOpenSeparator";
            this.fileMenuOpenSeparator.Size = new System.Drawing.Size(198, 6);
            // 
            // loadLastFileMenuItem
            // 
            this.loadLastFileMenuItem.Name = "loadLastFileMenuItem";
            this.loadLastFileMenuItem.Size = new System.Drawing.Size(201, 22);
            this.loadLastFileMenuItem.Text = "Load Last File";
            // 
            // fileMenuResetSeparator
            // 
            this.fileMenuResetSeparator.Name = "fileMenuResetSeparator";
            this.fileMenuResetSeparator.Size = new System.Drawing.Size(198, 6);
            // 
            // resetProgramMenuItem
            // 
            this.resetProgramMenuItem.Name = "resetProgramMenuItem";
            this.resetProgramMenuItem.Size = new System.Drawing.Size(201, 22);
            this.resetProgramMenuItem.Text = "Reset Program";
            // 
            // mainMenuSeparator
            // 
            this.mainMenuSeparator.Name = "mainMenuSeparator";
            this.mainMenuSeparator.Size = new System.Drawing.Size(6, 25);
            // 
            // templateMenuButton
            // 
            this.templateMenuButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.templateMenuButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.addCoverPageMenuItem,
            this.addSummaryPageMenuItem,
            this.templateMenuDownloadSeparator,
            this.downloadTemplateFileMenuItem,
            this.mergeReportWorkbookMenuItem,
            this.templateMenuMergeSeparator,
            this.mergeCoverPageMenuItem,
            this.mergeSummaryPageMenuItem});
            this.templateMenuButton.Name = "templateMenuButton";
            this.templateMenuButton.Size = new System.Drawing.Size(69, 22);
            this.templateMenuButton.Text = "Template";
            // 
            // addCoverPageMenuItem
            // 
            this.addCoverPageMenuItem.Name = "addCoverPageMenuItem";
            this.addCoverPageMenuItem.Size = new System.Drawing.Size(204, 22);
            this.addCoverPageMenuItem.Text = "Add Cover Page";
            // 
            // addSummaryPageMenuItem
            // 
            this.addSummaryPageMenuItem.Name = "addSummaryPageMenuItem";
            this.addSummaryPageMenuItem.Size = new System.Drawing.Size(204, 22);
            this.addSummaryPageMenuItem.Text = "Add Summary Page";
            // 
            // templateMenuDownloadSeparator
            // 
            this.templateMenuDownloadSeparator.Name = "templateMenuDownloadSeparator";
            this.templateMenuDownloadSeparator.Size = new System.Drawing.Size(201, 6);
            // 
            // downloadTemplateFileMenuItem
            // 
            this.downloadTemplateFileMenuItem.Name = "downloadTemplateFileMenuItem";
            this.downloadTemplateFileMenuItem.Size = new System.Drawing.Size(204, 22);
            this.downloadTemplateFileMenuItem.Text = "Download Template File";
            // 
            // mergeReportWorkbookMenuItem
            // 
            this.mergeReportWorkbookMenuItem.Name = "mergeReportWorkbookMenuItem";
            this.mergeReportWorkbookMenuItem.Size = new System.Drawing.Size(204, 22);
            this.mergeReportWorkbookMenuItem.Text = "Merge Report Workbook";
            // 
            // templateMenuMergeSeparator
            // 
            this.templateMenuMergeSeparator.Name = "templateMenuMergeSeparator";
            this.templateMenuMergeSeparator.Size = new System.Drawing.Size(201, 6);
            // 
            // mergeCoverPageMenuItem
            // 
            this.mergeCoverPageMenuItem.Name = "mergeCoverPageMenuItem";
            this.mergeCoverPageMenuItem.Size = new System.Drawing.Size(204, 22);
            this.mergeCoverPageMenuItem.Text = "Merge Cover Page";
            // 
            // mergeSummaryPageMenuItem
            // 
            this.mergeSummaryPageMenuItem.Name = "mergeSummaryPageMenuItem";
            this.mergeSummaryPageMenuItem.Size = new System.Drawing.Size(204, 22);
            this.mergeSummaryPageMenuItem.Text = "Merge Summary Page";
            // 
            // templateMenuEndSeparator
            // 
            this.templateMenuEndSeparator.Name = "templateMenuEndSeparator";
            this.templateMenuEndSeparator.Size = new System.Drawing.Size(6, 25);
            // 
            // aboutButton
            // 
            this.aboutButton.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.aboutButton.DisplayStyle = System.Windows.Forms.ToolStripItemDisplayStyle.Text;
            this.aboutButton.ImageTransparentColor = System.Drawing.Color.Magenta;
            this.aboutButton.Name = "aboutButton";
            this.aboutButton.Size = new System.Drawing.Size(44, 24);
            this.aboutButton.Text = "About";
            // 
            // toolStripSeparator1
            // 
            this.toolStripSeparator1.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.toolStripSeparator1.Name = "toolStripSeparator1";
            this.toolStripSeparator1.Size = new System.Drawing.Size(6, 27);
            // 
            // FileSelectionForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.BackColor = System.Drawing.Color.LightCyan;
            this.ClientSize = new System.Drawing.Size(1164, 370);
            this.Controls.Add(this.mainPanel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FileSelectionForm";
            this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "XP DVT Report Preparation";
            this.mainPanel.ResumeLayout(false);
            this.mainPanel.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.mainLayoutTable.ResumeLayout(false);
            this.mainLayoutTable.PerformLayout();
            this.sourceFilesPanel.ResumeLayout(false);
            this.sourceFilesPanel.PerformLayout();
            this.destinationPanel.ResumeLayout(false);
            this.destinationPanel.PerformLayout();
            this.directoryPathPanel.ResumeLayout(false);
            this.targetModePanel.ResumeLayout(false);
            this.targetModePanel.PerformLayout();
            this.mainMenuStrip.ResumeLayout(false);
            this.mainMenuStrip.PerformLayout();
            this.ResumeLayout(false);

    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }
}