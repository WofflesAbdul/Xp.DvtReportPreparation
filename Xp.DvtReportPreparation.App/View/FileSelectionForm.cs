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
    private ToolStripLabel versionLabel;
    private ToolStripLabel versionCaptionLabel;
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
    private ToolStripSeparator templateMenuEndSeparator;

    public FileSelectionForm()
    {
        InitializeComponent();

        presenter = new FileSelectionPresenter(new FileSelectionModel(), this);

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
        versionLabel.Text = Assembly.GetExecutingAssembly().GetName().Version.ToString();
        versionLabel.AutoSize = true;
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

    private void InitializeComponent()
    {
        mainPanel = new Panel();
        statusStrip = new ToolStrip();
        versionLabel = new ToolStripLabel();
        versionCaptionLabel = new ToolStripLabel();
        versionSeparator = new ToolStripSeparator();
        operationProgressBar = new ToolStripProgressBar();
        progressCaptionLabel = new ToolStripLabel();
        progressSeparator = new ToolStripSeparator();
        operationStatusLabel = new ToolStripLabel();
        statusSeparator = new ToolStripSeparator();
        completionStatusLabel = new ToolStripLabel();

        mainLayoutTable = new TableLayoutPanel();
        mergeAndSortButton = new Button();
        sourceFilesPanel = new Panel();
        sourceFilesBrowseButton = new Button();
        sourceFilesTextBox = new TextBox();
        destinationPanel = new Panel();
        destinationBrowseButton = new Button();
        destinationFileNameTextBox = new TextBox();
        sourceFilesLabel = new Label();
        destinationLabel = new Label();
        mergeButton = new Button();
        sortButton = new Button();
        directoryPathPanel = new Panel();
        directoryPathLabel = new Label();
        targetModePanel = new Panel();
        createNewFileRadioButton = new RadioButton();
        useExistingFileRadioButton = new RadioButton();

        mainMenuStrip = new ToolStrip();
        fileMenuButton = new ToolStripDropDownButton();
        openFileMenuItem = new ToolStripMenuItem();
        openContainingFolderMenuItem = new ToolStripMenuItem();
        fileMenuOpenSeparator = new ToolStripSeparator();
        loadLastFileMenuItem = new ToolStripMenuItem();
        fileMenuResetSeparator = new ToolStripSeparator();
        resetProgramMenuItem = new ToolStripMenuItem();
        mainMenuSeparator = new ToolStripSeparator();

        templateMenuButton = new ToolStripDropDownButton();
        addCoverPageMenuItem = new ToolStripMenuItem();
        addSummaryPageMenuItem = new ToolStripMenuItem();
        downloadTemplateFileMenuItem = new ToolStripMenuItem();
        mergeReportWorkbookMenuItem = new ToolStripMenuItem();
        mergeCoverPageMenuItem = new ToolStripMenuItem();
        mergeSummaryPageMenuItem = new ToolStripMenuItem();
        templateMenuDownloadSeparator = new ToolStripSeparator();
        templateMenuMergeSeparator = new ToolStripSeparator();
        templateMenuEndSeparator = new ToolStripSeparator();

        SuspendLayout();
        mainPanel.SuspendLayout();
        statusStrip.SuspendLayout();
        mainLayoutTable.SuspendLayout();
        sourceFilesPanel.SuspendLayout();
        destinationPanel.SuspendLayout();
        directoryPathPanel.SuspendLayout();
        targetModePanel.SuspendLayout();
        mainMenuStrip.SuspendLayout();

        // Main panel

        mainPanel.Controls.Add(statusStrip);
        mainPanel.Controls.Add(mainLayoutTable);
        mainPanel.Controls.Add(mainMenuStrip);
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Location = new Point(0, 0);
        mainPanel.Name = "mainPanel";
        mainPanel.Size = new Size(1164, 370);
        mainPanel.TabIndex = 0;

        // Status strip

        statusStrip.Dock = DockStyle.Bottom;
        statusStrip.GripStyle = ToolStripGripStyle.Hidden;
        statusStrip.Items.AddRange(new ToolStripItem[]
        {
            versionLabel,
            versionCaptionLabel,
            versionSeparator,
            operationProgressBar,
            progressCaptionLabel,
            progressSeparator,
            operationStatusLabel,
            statusSeparator,
            completionStatusLabel
        });
        statusStrip.Location = new Point(0, 343);
        statusStrip.Name = "statusStrip";
        statusStrip.RenderMode = ToolStripRenderMode.Professional;
        statusStrip.Size = new Size(1164, 27);
        statusStrip.TabIndex = 2;
        statusStrip.Text = "statusStrip";

        versionLabel.Alignment = ToolStripItemAlignment.Right;
        versionLabel.AutoSize = false;
        versionLabel.DisplayStyle = ToolStripItemDisplayStyle.Text;
        versionLabel.Margin = new Padding(2);
        versionLabel.Name = "versionLabel";
        versionLabel.Size = new Size(45, 22);

        versionCaptionLabel.Alignment = ToolStripItemAlignment.Right;
        versionCaptionLabel.DisplayStyle = ToolStripItemDisplayStyle.Text;
        versionCaptionLabel.Margin = new Padding(2);
        versionCaptionLabel.Name = "versionCaptionLabel";
        versionCaptionLabel.Size = new Size(45, 23);
        versionCaptionLabel.Text = "Version";

        versionSeparator.Alignment = ToolStripItemAlignment.Right;
        versionSeparator.Margin = new Padding(0, 2, 0, 2);
        versionSeparator.Name = "versionSeparator";
        versionSeparator.Size = new Size(6, 23);

        operationProgressBar.Alignment = ToolStripItemAlignment.Right;
        operationProgressBar.ForeColor = Color.SpringGreen;
        operationProgressBar.Margin = new Padding(0, 2, 2, 2);
        operationProgressBar.Name = "operationProgressBar";
        operationProgressBar.Padding = new Padding(2);
        operationProgressBar.Size = new Size(82, 23);
        operationProgressBar.Step = 1;

        progressCaptionLabel.Alignment = ToolStripItemAlignment.Right;
        progressCaptionLabel.AutoSize = false;
        progressCaptionLabel.DisplayStyle = ToolStripItemDisplayStyle.Text;
        progressCaptionLabel.Margin = new Padding(2, 2, 0, 2);
        progressCaptionLabel.Name = "progressCaptionLabel";
        progressCaptionLabel.Size = new Size(60, 22);
        progressCaptionLabel.Text = "Progress";

        progressSeparator.Alignment = ToolStripItemAlignment.Right;
        progressSeparator.Margin = new Padding(0, 2, 0, 2);
        progressSeparator.Name = "progressSeparator";
        progressSeparator.Size = new Size(6, 23);

        operationStatusLabel.AutoSize = false;
        operationStatusLabel.DisplayStyle = ToolStripItemDisplayStyle.Text;
        operationStatusLabel.Name = "operationStatusLabel";
        operationStatusLabel.Size = new Size(200, 24);
        operationStatusLabel.Text = "Status: Standby";
        operationStatusLabel.TextAlign = ContentAlignment.MiddleLeft;

        statusSeparator.Name = "statusSeparator";
        statusSeparator.Size = new Size(6, 27);

        completionStatusLabel.AutoSize = false;
        completionStatusLabel.Name = "completionStatusLabel";
        completionStatusLabel.Size = new Size(400, 24);
        completionStatusLabel.TextAlign = ContentAlignment.MiddleLeft;

        // Main layout table

        mainLayoutTable.ColumnCount = 14;

        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));
        mainLayoutTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 7.142858F));

        mainLayoutTable.Controls.Add(mergeAndSortButton, 5, 6);
        mainLayoutTable.Controls.Add(sourceFilesPanel, 3, 4);
        mainLayoutTable.Controls.Add(destinationPanel, 3, 2);
        mainLayoutTable.Controls.Add(sourceFilesLabel, 1, 4);
        mainLayoutTable.Controls.Add(destinationLabel, 1, 2);
        mainLayoutTable.Controls.Add(mergeButton, 5, 7);
        mainLayoutTable.Controls.Add(sortButton, 7, 7);
        mainLayoutTable.Controls.Add(directoryPathPanel, 3, 3);
        mainLayoutTable.Controls.Add(targetModePanel, 3, 1);

        mainLayoutTable.Dock = DockStyle.Fill;
        mainLayoutTable.Location = new Point(0, 25);
        mainLayoutTable.Margin = new Padding(0);
        mainLayoutTable.Name = "mainLayoutTable";
        mainLayoutTable.RowCount = 9;
        mainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
        mainLayoutTable.RowStyles.Add(new RowStyle());
        mainLayoutTable.RowStyles.Add(new RowStyle());
        mainLayoutTable.RowStyles.Add(new RowStyle());
        mainLayoutTable.RowStyles.Add(new RowStyle());
        mainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Percent, 20F));
        mainLayoutTable.RowStyles.Add(new RowStyle());
        mainLayoutTable.RowStyles.Add(new RowStyle());
        mainLayoutTable.RowStyles.Add(new RowStyle(SizeType.Percent, 40F));
        mainLayoutTable.Size = new Size(1164, 345);
        mainLayoutTable.TabIndex = 1;

        // Merge and sort button

        mergeAndSortButton.AutoSize = true;
        mergeAndSortButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        mainLayoutTable.SetColumnSpan(mergeAndSortButton, 4);
        mergeAndSortButton.Dock = DockStyle.Fill;
        mergeAndSortButton.Enabled = false;
        mergeAndSortButton.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        mergeAndSortButton.Location = new Point(418, 227);
        mergeAndSortButton.Name = "mergeAndSortButton";
        mergeAndSortButton.Size = new Size(326, 29);
        mergeAndSortButton.TabIndex = 14;
        mergeAndSortButton.Text = "Merge && Sort";
        mergeAndSortButton.UseVisualStyleBackColor = true;
        mergeAndSortButton.Click += ButtonMergeAndSort_Click;

        // Source files panel

        sourceFilesPanel.AutoSize = true;
        mainLayoutTable.SetColumnSpan(sourceFilesPanel, 10);
        sourceFilesPanel.Controls.Add(sourceFilesBrowseButton);
        sourceFilesPanel.Controls.Add(sourceFilesTextBox);
        sourceFilesPanel.Dock = DockStyle.Fill;
        sourceFilesPanel.Location = new Point(249, 154);
        sourceFilesPanel.Margin = new Padding(0);
        sourceFilesPanel.Name = "sourceFilesPanel";
        sourceFilesPanel.Size = new Size(830, 46);
        sourceFilesPanel.TabIndex = 10;

        sourceFilesBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        sourceFilesBrowseButton.FlatStyle = FlatStyle.System;
        sourceFilesBrowseButton.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        sourceFilesBrowseButton.Location = new Point(711, 9);
        sourceFilesBrowseButton.Name = "sourceFilesBrowseButton";
        sourceFilesBrowseButton.Size = new Size(115, 34);
        sourceFilesBrowseButton.TabIndex = 1;
        sourceFilesBrowseButton.Text = "Select File(s)";
        sourceFilesBrowseButton.UseVisualStyleBackColor = true;
        sourceFilesBrowseButton.Click += ButtonSelectionFile_Click;

        sourceFilesTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        sourceFilesTextBox.BackColor = SystemColors.ControlLightLight;
        sourceFilesTextBox.BorderStyle = BorderStyle.FixedSingle;
        sourceFilesTextBox.Font = new Font("Calibri", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
        sourceFilesTextBox.Location = new Point(3, 9);
        sourceFilesTextBox.MinimumSize = new Size(300, 34);
        sourceFilesTextBox.Multiline = true;
        sourceFilesTextBox.Name = "sourceFilesTextBox";
        sourceFilesTextBox.ReadOnly = true;
        sourceFilesTextBox.Size = new Size(703, 34);
        sourceFilesTextBox.TabIndex = 0;
        sourceFilesTextBox.WordWrap = false;

        // Destination panel

        destinationPanel.AutoSize = true;
        destinationPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        mainLayoutTable.SetColumnSpan(destinationPanel, 10);
        destinationPanel.Controls.Add(destinationBrowseButton);
        destinationPanel.Controls.Add(destinationFileNameTextBox);
        destinationPanel.Dock = DockStyle.Fill;
        destinationPanel.Location = new Point(249, 73);
        destinationPanel.Margin = new Padding(0);
        destinationPanel.Name = "destinationPanel";
        destinationPanel.Size = new Size(830, 47);
        destinationPanel.TabIndex = 1;

        destinationBrowseButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        destinationBrowseButton.FlatStyle = FlatStyle.System;
        destinationBrowseButton.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        destinationBrowseButton.Location = new Point(711, 7);
        destinationBrowseButton.Name = "destinationBrowseButton";
        destinationBrowseButton.Size = new Size(115, 34);
        destinationBrowseButton.TabIndex = 1;
        destinationBrowseButton.Text = "Select";
        destinationBrowseButton.UseVisualStyleBackColor = true;
        destinationBrowseButton.Click += ButtonTargetFile_Click;

        destinationFileNameTextBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        destinationFileNameTextBox.BackColor = SystemColors.ControlLightLight;
        destinationFileNameTextBox.BorderStyle = BorderStyle.FixedSingle;
        destinationFileNameTextBox.Font = new Font("Calibri", 12F, FontStyle.Regular, GraphicsUnit.Point, 0);
        destinationFileNameTextBox.Location = new Point(3, 7);
        destinationFileNameTextBox.MinimumSize = new Size(300, 34);
        destinationFileNameTextBox.Multiline = true;
        destinationFileNameTextBox.Name = "destinationFileNameTextBox";
        destinationFileNameTextBox.ReadOnly = true;
        destinationFileNameTextBox.Size = new Size(703, 34);
        destinationFileNameTextBox.TabIndex = 0;
        destinationFileNameTextBox.WordWrap = false;
        destinationFileNameTextBox.Enter += TextBoxTargetFileFilename_Enter;
        destinationFileNameTextBox.KeyDown += TextBoxTargetFileFilename_KeyDown;
        destinationFileNameTextBox.Leave += TextBoxTargetFileFilename_Leave;

        // Source files label

        mainLayoutTable.SetColumnSpan(sourceFilesLabel, 2);
        sourceFilesLabel.Dock = DockStyle.Right;
        sourceFilesLabel.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        sourceFilesLabel.Location = new Point(90, 157);
        sourceFilesLabel.Margin = new Padding(3);
        sourceFilesLabel.Name = "sourceFilesLabel";
        sourceFilesLabel.Size = new Size(156, 40);
        sourceFilesLabel.TabIndex = 6;
        sourceFilesLabel.Text = "Select Source File";
        sourceFilesLabel.TextAlign = ContentAlignment.MiddleRight;

        // Destination label

        mainLayoutTable.SetColumnSpan(destinationLabel, 2);
        destinationLabel.Dock = DockStyle.Right;
        destinationLabel.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        destinationLabel.Location = new Point(86, 76);
        destinationLabel.Margin = new Padding(3);
        destinationLabel.Name = "destinationLabel";
        destinationLabel.Size = new Size(160, 41);
        destinationLabel.TabIndex = 9;
        destinationLabel.Text = "Select Destination File";
        destinationLabel.TextAlign = ContentAlignment.MiddleRight;

        // Merge button

        mergeButton.AutoSize = true;
        mainLayoutTable.SetColumnSpan(mergeButton, 2);
        mergeButton.Dock = DockStyle.Fill;
        mergeButton.Enabled = false;
        mergeButton.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        mergeButton.Location = new Point(418, 262);
        mergeButton.Name = "mergeButton";
        mergeButton.Size = new Size(160, 29);
        mergeButton.TabIndex = 4;
        mergeButton.Text = "Merge";
        mergeButton.UseVisualStyleBackColor = true;
        mergeButton.Click += ButtonMerge_Click;

        // Sort button

        sortButton.AutoSize = true;
        mainLayoutTable.SetColumnSpan(sortButton, 2);
        sortButton.Dock = DockStyle.Fill;
        sortButton.Enabled = false;
        sortButton.Font = new Font("Calibri", 12F, FontStyle.Bold, GraphicsUnit.Point, 0);
        sortButton.Location = new Point(584, 262);
        sortButton.Name = "sortButton";
        sortButton.Size = new Size(160, 29);
        sortButton.TabIndex = 5;
        sortButton.Text = "Sort";
        sortButton.UseVisualStyleBackColor = true;
        sortButton.Click += ButtonSort_Click;

        // Directory path panel

        directoryPathPanel.AutoSize = true;
        mainLayoutTable.SetColumnSpan(directoryPathPanel, 10);
        directoryPathPanel.Controls.Add(directoryPathLabel);
        directoryPathPanel.Dock = DockStyle.Fill;
        directoryPathPanel.Location = new Point(252, 123);
        directoryPathPanel.Name = "directoryPathPanel";
        directoryPathPanel.Size = new Size(824, 28);
        directoryPathPanel.TabIndex = 12;

        directoryPathLabel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        directoryPathLabel.Font = new Font("Calibri", 9F, FontStyle.Italic, GraphicsUnit.Point, 0);
        directoryPathLabel.Location = new Point(-1, -3);
        directoryPathLabel.Margin = new Padding(3);
        directoryPathLabel.Name = "directoryPathLabel";
        directoryPathLabel.Size = new Size(825, 28);
        directoryPathLabel.TabIndex = 11;

        // Target mode panel

        targetModePanel.AutoSize = true;
        mainLayoutTable.SetColumnSpan(targetModePanel, 10);
        targetModePanel.Controls.Add(createNewFileRadioButton);
        targetModePanel.Controls.Add(useExistingFileRadioButton);
        targetModePanel.Dock = DockStyle.Fill;
        targetModePanel.Location = new Point(249, 49);
        targetModePanel.Margin = new Padding(0);
        targetModePanel.Name = "targetModePanel";
        targetModePanel.Size = new Size(830, 24);
        targetModePanel.TabIndex = 13;

        createNewFileRadioButton.AutoSize = true;
        createNewFileRadioButton.Font = new Font("Calibri", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
        createNewFileRadioButton.Location = new Point(101, 3);
        createNewFileRadioButton.Name = "createNewFileRadioButton";
        createNewFileRadioButton.Size = new Size(83, 18);
        createNewFileRadioButton.TabIndex = 1;
        createNewFileRadioButton.Text = "Create New";
        createNewFileRadioButton.UseVisualStyleBackColor = true;
        createNewFileRadioButton.CheckedChanged += TargetFileMode_CheckedChanged;

        useExistingFileRadioButton.AutoSize = true;
        useExistingFileRadioButton.Font = new Font("Calibri", 9F, FontStyle.Bold, GraphicsUnit.Point, 0);
        useExistingFileRadioButton.Location = new Point(5, 3);
        useExistingFileRadioButton.Name = "useExistingFileRadioButton";
        useExistingFileRadioButton.Size = new Size(86, 18);
        useExistingFileRadioButton.TabIndex = 0;
        useExistingFileRadioButton.Text = "Use Existing";
        useExistingFileRadioButton.UseVisualStyleBackColor = true;
        useExistingFileRadioButton.CheckedChanged += TargetFileMode_CheckedChanged;

        // Main menu strip

        mainMenuStrip.Items.AddRange(new ToolStripItem[]
        {
            fileMenuButton,
            mainMenuSeparator,
            templateMenuButton,
            templateMenuEndSeparator
        });
        mainMenuStrip.Location = new Point(0, 0);
        mainMenuStrip.Name = "mainMenuStrip";
        mainMenuStrip.RenderMode = ToolStripRenderMode.Professional;
        mainMenuStrip.Size = new Size(1164, 25);
        mainMenuStrip.TabIndex = 0;
        mainMenuStrip.Text = "mainMenuStrip";

        // File menu

        fileMenuButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        fileMenuButton.DropDownItems.AddRange(new ToolStripItem[]
        {
            openFileMenuItem,
            openContainingFolderMenuItem,
            fileMenuOpenSeparator,
            loadLastFileMenuItem,
            fileMenuResetSeparator,
            resetProgramMenuItem
        });
        fileMenuButton.Margin = new Padding(2, 0, 2, 0);
        fileMenuButton.Name = "fileMenuButton";
        fileMenuButton.Size = new Size(38, 25);
        fileMenuButton.Text = "File";

        openFileMenuItem.Enabled = false;
        openFileMenuItem.Name = "openFileMenuItem";
        openFileMenuItem.Size = new Size(201, 22);
        openFileMenuItem.Text = "Open File";
        openFileMenuItem.Click += ButtonOpenFile_Click;

        openContainingFolderMenuItem.Enabled = false;
        openContainingFolderMenuItem.Name = "openContainingFolderMenuItem";
        openContainingFolderMenuItem.Size = new Size(201, 22);
        openContainingFolderMenuItem.Text = "Open Containing Folder";
        openContainingFolderMenuItem.Click += ButtonOpenFolder_Click;

        fileMenuOpenSeparator.Name = "fileMenuOpenSeparator";
        fileMenuOpenSeparator.Size = new Size(198, 6);

        loadLastFileMenuItem.Name = "loadLastFileMenuItem";
        loadLastFileMenuItem.Size = new Size(201, 22);
        loadLastFileMenuItem.Text = "Load Last File";
        loadLastFileMenuItem.Click += LoadLastFileToolStripMenuItem_Click;

        fileMenuResetSeparator.Name = "fileMenuResetSeparator";
        fileMenuResetSeparator.Size = new Size(198, 6);

        resetProgramMenuItem.Name = "resetProgramMenuItem";
        resetProgramMenuItem.Size = new Size(201, 22);
        resetProgramMenuItem.Text = "Reset Program";
        resetProgramMenuItem.Click += ButtonReset_Click;

        mainMenuSeparator.Name = "mainMenuSeparator";
        mainMenuSeparator.Size = new Size(6, 25);

        // Template menu

        templateMenuButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
        templateMenuButton.DropDownItems.AddRange(new ToolStripItem[]
        {
            addCoverPageMenuItem,
            addSummaryPageMenuItem,
            templateMenuDownloadSeparator,
            downloadTemplateFileMenuItem,
            mergeReportWorkbookMenuItem,
            templateMenuMergeSeparator,
            mergeCoverPageMenuItem,
            mergeSummaryPageMenuItem
        });
        templateMenuButton.Name = "templateMenuButton";
        templateMenuButton.Size = new Size(69, 22);
        templateMenuButton.Text = "Template";

        addCoverPageMenuItem.Name = "addCoverPageMenuItem";
        addCoverPageMenuItem.Size = new Size(204, 22);
        addCoverPageMenuItem.Text = "Add Cover Page";
        addCoverPageMenuItem.Click += AddCoverPageToolStripMenuItem_Click;

        addSummaryPageMenuItem.Name = "addSummaryPageMenuItem";
        addSummaryPageMenuItem.Size = new Size(204, 22);
        addSummaryPageMenuItem.Text = "Add Summary Page";
        addSummaryPageMenuItem.Click += AddSummaryPageToolStripMenuItem_Click;

        templateMenuDownloadSeparator.Name = "templateMenuDownloadSeparator";
        templateMenuDownloadSeparator.Size = new Size(201, 6);

        downloadTemplateFileMenuItem.Name = "downloadTemplateFileMenuItem";
        downloadTemplateFileMenuItem.Size = new Size(204, 22);
        downloadTemplateFileMenuItem.Text = "Download Template File";
        downloadTemplateFileMenuItem.Click += DownloadTemplateFileToolStripMenuItem_Click;

        mergeReportWorkbookMenuItem.Name = "mergeReportWorkbookMenuItem";
        mergeReportWorkbookMenuItem.Size = new Size(204, 22);
        mergeReportWorkbookMenuItem.Text = "Merge Report Workbook";
        mergeReportWorkbookMenuItem.Click += MergeReportWorkbookToolStripMenuItem_Click;

        templateMenuMergeSeparator.Name = "templateMenuMergeSeparator";
        templateMenuMergeSeparator.Size = new Size(201, 6);

        mergeCoverPageMenuItem.Name = "mergeCoverPageMenuItem";
        mergeCoverPageMenuItem.Size = new Size(204, 22);
        mergeCoverPageMenuItem.Text = "Merge Cover Page";
        mergeCoverPageMenuItem.Click += MergeCoverPageToolStripMenuItem_Click;

        mergeSummaryPageMenuItem.Name = "mergeSummaryPageMenuItem";
        mergeSummaryPageMenuItem.Size = new Size(204, 22);
        mergeSummaryPageMenuItem.Text = "Merge Summary Page";
        mergeSummaryPageMenuItem.Click += MergeSummaryPageToolStripMenuItem_Click;

        templateMenuEndSeparator.Name = "templateMenuEndSeparator";
        templateMenuEndSeparator.Size = new Size(6, 25);

        // Form

        AutoScaleDimensions = new SizeF(6F, 13F);
        AutoScaleMode = AutoScaleMode.Font;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.LightCyan;
        ClientSize = new Size(1164, 370);
        Controls.Add(mainPanel);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FileSelectionForm";
        SizeGripStyle = SizeGripStyle.Hide;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "XP DVT Report Preparation";
        Load += Form1_Load;

        mainPanel.ResumeLayout(false);
        mainPanel.PerformLayout();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        mainLayoutTable.ResumeLayout(false);
        mainLayoutTable.PerformLayout();
        sourceFilesPanel.ResumeLayout(false);
        sourceFilesPanel.PerformLayout();
        destinationPanel.ResumeLayout(false);
        destinationPanel.PerformLayout();
        directoryPathPanel.ResumeLayout(false);
        targetModePanel.ResumeLayout(false);
        targetModePanel.PerformLayout();
        mainMenuStrip.ResumeLayout(false);
        mainMenuStrip.PerformLayout();
        ResumeLayout(false);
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