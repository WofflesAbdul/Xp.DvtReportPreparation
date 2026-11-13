using Microsoft.Vbe.Interop;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Xp.DvtReportWorkbookToolkit;

public class FileSelectionPresenter : IFileSelectionPresenter
{
    private readonly IFileSelectionView view;
    private readonly FileSelectionModel model;
    private bool isRunning = false;
    private OperationRequested currentOperation = OperationRequested.None;

    public FileSelectionPresenter(FileSelectionModel model, IFileSelectionView view)
    {
        this.model = model ?? throw new ArgumentNullException(nameof(model));
        this.view = view ?? throw new ArgumentNullException(nameof(view));

        model.ModelStateChanged += OnModelStateChanged;

        // GUI triggers → presenter
        view.OpenFileClicked += OnOpenFileClicked;
        view.OpenFolderClicked += OnOpenFolderClicked;
        view.TargetFileModeChanged += OnTargetFileModeChanged;
        view.ReportMenuOpening += OnReportMenuOpening;

        view.ResetRequested += OnReset;
    }

    public TargetFileMode TargetFileMode { get; private set; }

    public void SelectBaseFile()
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Filter = "Excel Files|*.xlsx;*.xls";
            dlg.Title = "Select Base Excel File";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                model.ExistingBaseFilePath = dlg.FileName;
            }
        }
    }

    public void SelectDirectoryPath()
    {
        using (FolderBrowserDialog dlg = new FolderBrowserDialog())
        {
            dlg.Description = "Select directory for new base file";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                model.DirectoryPath = dlg.SelectedPath;
            }
        }
    }

    public void SelectTargetFiles()
    {
        using (OpenFileDialog dlg = new OpenFileDialog())
        {
            dlg.Filter = "Excel Files|*.xlsx;*.xls";
            dlg.Title = "Select Target Excel Files";
            dlg.Multiselect = true;

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                model.AddTargetFiles(dlg.FileNames);
            }
        }
    }

    public void OnFilenameSet(string filename)
    {
        model.NewFileName = filename;
    }

    public void OnReset(object sender, EventArgs e)
    {
        model.ExistingBaseFilePath = null;
        model.NewFileName = null;
        model.DirectoryPath = null;
        model.ClearTargetFiles();
    }

    public void OnTargetFileModeChanged(object sender, TargetFileMode mode)
    {
        model.ExistingBaseFilePath = null;
        model.NewFileName = null;
        model.DirectoryPath = null;
        TargetFileMode = mode;
    }

    public void OnOpenFileClicked(object sender, EventArgs e)
    {
        if (!string.IsNullOrEmpty(model.ExistingBaseFilePath) && File.Exists(model.ExistingBaseFilePath))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = model.ExistingBaseFilePath,
                UseShellExecute = true,
            });
        }
    }

    public void OnOpenFolderClicked(object sender, EventArgs e)
    {
        string folderPath;

        if (!string.IsNullOrEmpty(model.DirectoryPath) && Directory.Exists(model.DirectoryPath))
        {
            folderPath = model.DirectoryPath;
        }
        else
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = folderPath,
            UseShellExecute = true,
        });
    }

    public void OnModelStateChanged(object sender, ModelStateChangedEventArgs e)
    {
        (view as Control)?.SafeInvoke(() => UpdateView(e));
    }

    public async Task<bool> RunOperationAsync(OperationRequested op, Func<Task> action)
    {
        var info = OperationRegistry.Get(op);

        // Prevent another operation from running concurrently.
        if (isRunning)
        {
            view.SetCompletionStatus($"{info.ErrorMessage} {OperationRegistry.Get(currentOperation).OngoingMessage} is already running.");

            return false;
        }

        isRunning = true;
        currentOperation = op;

        try
        {
            // Display ongoing status and lock controls.
            view.SetOngoingStatus(info.OngoingMessage);
            view.LockControls(true);
            view.SetProgress(0);

            // Execute the actual operation.
            await action();

            // Display success message.
            view.SetCompletionStatus(info.CompletedMessage);

            _ = op == OperationRequested.CreateNewFile
                ? MessageBoxHelper.ShowMessageAsync("Success", info.CompletedMessage, 10000)
                : MessageBoxHelper.ShowMessageAsync("Success", info.CompletedMessage);

            // Clear target files after merging.
            if (op == OperationRequested.Merge ||
                op == OperationRequested.MergeAndSort)
            {
                model.ClearTargetFiles();
            }

            global::Xp.DvtReportPreparation.App.Properties.Settings.Default.LastSavedFile =
                model.ExistingBaseFilePath;

            global::Xp.DvtReportPreparation.App.Properties.Settings.Default.Save();

            return true;
        }
        catch (Exception ex)
        {
            view.SetCompletionStatus($"{info.ErrorMessage} {ex.Message}");
            view.ShowError(info.ErrorMessage, ex);

            return false;
        }
        finally
        {
            // Unlock controls and reset operation state.
            view.LockControls(false);
            view.SetOngoingStatus("Status: Standby");

            isRunning = false;
            currentOperation = OperationRequested.None;

            _ = Task.Delay(3000).ContinueWith(_ =>
            {
                view.SetProgress(0);
            });
        }
    }

    public Task MergeAction()
    {
        return RunOnStaThreadAsync(() =>
        {
            var merger = new ExcelWorkbookMerger();

            merger.MergeFiles(baseFile: model.ExistingBaseFilePath, targets: model.TargetFilePaths.ToList(), reportProgress: percent => view.SetProgress(percent), reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public Task MergeAndSortAction()
    {
        return RunOnStaThreadAsync(() =>
        {
            var merger = new ExcelWorkbookMerger();

            merger.MergeAndSortFiles(baseFile: model.ExistingBaseFilePath, targets: model.TargetFilePaths.ToList(), reportProgress: percent => view.SetProgress(percent), reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public Task SortAction()
    {
        return RunOnStaThreadAsync(() =>
        {
            var sorter = new ExcelWorkbookSorter();

            sorter.SortSheets(filePath: model.ExistingBaseFilePath, reportProgress: percent => view.SetProgress(percent), reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public Task CreateNewFileAction()
    {
        return RunOnStaThreadAsync(() =>
        {
            string createdFilePath = ExcelWorkbookCreator.CreateNewExcel(directoryPath: model.DirectoryPath, fileName: model.NewFileName);

            (view as Control)?.SafeInvoke(() => view.NewFileCreated());

            model.NewFileName = null;
            model.DirectoryPath = null;
            model.ExistingBaseFilePath = createdFilePath;
        });
    }

    public void LoadLastFile()
    {
        string lastSavedFile = global::Xp.DvtReportPreparation.App.Properties.Settings.Default.LastSavedFile;

        if (string.IsNullOrEmpty(lastSavedFile))
        {
            return;
        }

        switch (TargetFileMode)
        {
            case TargetFileMode.ExistingFile:
                model.ExistingBaseFilePath = lastSavedFile;
                break;

            /// <remarks> DO NOT USE, unless placeholder font is reverted to default upon use. </remarks>
            case TargetFileMode.NewFile:
                // model.NewFileName = Path.GetFileName(lastSavedFile);
                model.DirectoryPath = Path.GetDirectoryName(lastSavedFile);
                break;
        }
    }

    public Task AddCoverPageAction()
    {
        return RunOnStaThreadAsync(() =>
        {
            var adder = new ExcelWorksheetAdderCoverPage();

            adder.AddCoverPage(
                baseFile: model.ExistingBaseFilePath,
                templateFile: GetReportTemplatePath(),
                reportProgress: percent => view.SetProgress(percent),
                reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public Task AddSummaryPageAction()
    {
        return RunOnStaThreadAsync(() =>
        {
            var adder = new ExcelWorksheetAdderSummaryPage();

            adder.AddSummaryPage(
                baseFile: model.ExistingBaseFilePath,
                templateFile: GetReportTemplatePath(),
                reportProgress: percent => view.SetProgress(percent),
                reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public string SelectTemplateDestination()
    {
        using (var dialog = new SaveFileDialog())
        {
            dialog.Title = "Download Report Template";
            dialog.Filter = "Excel Workbook (*.xlsx)|*.xlsx";
            dialog.FileName = "DvtReportTemplate.xlsx";
            dialog.DefaultExt = "xlsx";
            dialog.AddExtension = true;
            dialog.OverwritePrompt = true;

            return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        }
    }

    public async Task DownloadTemplateFileAsync(string destinationPath)
    {
        string templatePath = GetReportTemplatePath();

        if (!File.Exists(templatePath))
        {
            throw new FileNotFoundException(
                "The report template could not be found.",
                templatePath);
        }

        await RunOnStaThreadAsync(() =>
        {
            Microsoft.Office.Interop.Excel.Application excel = null;
            Microsoft.Office.Interop.Excel.Workbook workbook = null;

            try
            {
                excel = new Microsoft.Office.Interop.Excel.Application
                {
                    Visible = false,
                    DisplayAlerts = false
                };

                workbook = excel.Workbooks.Open(templatePath);

                workbook.SaveAs(
                    destinationPath,
                    Microsoft.Office.Interop.Excel.XlFileFormat.xlOpenXMLWorkbook);
            }
            finally
            {
                if (workbook != null)
                {
                    try
                    {
                        workbook.Close(SaveChanges: false);
                    }
                    finally
                    {
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
                    }
                }

                if (excel != null)
                {
                    try
                    {
                        excel.Quit();
                    }
                    finally
                    {
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(excel);
                    }
                }
            }
        });
    }

    public string SelectSourceWorkbook()
    {
        using (var dialog = new OpenFileDialog())
        {
            dialog.Filter = "Excel Workbooks (*.xlsx;*.xlsm;*.xls)|*.xlsx;*.xlsm;*.xls";
            dialog.Title = "Select Source Workbook";

            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(model.ExistingBaseFilePath) &&
                string.Equals(
                    Path.GetFullPath(dialog.FileName),
                    Path.GetFullPath(model.ExistingBaseFilePath),
                    StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(
                    "The source workbook must be different from the destination workbook.",
                    "Invalid Source Workbook",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return null;
            }

            return dialog.FileName;
        }
    }

    public Task MergeCoverPageAction(string sourceFile)
    {
        return RunOnStaThreadAsync(() =>
        {
            var merger = new ExcelWorksheetMergerCoverPage();

            merger.MergeCoverPage(
                baseFile: model.ExistingBaseFilePath,
                sourceFile: sourceFile,
                reportProgress: percent => view.SetProgress(percent),
                reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public Task MergeSummaryPageAction(string sourceFile)
    {
        return RunOnStaThreadAsync(() =>
        {
            var merger = new ExcelWorksheetMergerSummaryPage();

            merger.MergeSummaryPage(
                baseFile: model.ExistingBaseFilePath,
                sourceFile: sourceFile,
                reportProgress: percent => view.SetProgress(percent),
                reportStatus: message => view.SetOngoingStatus(message));
        });
    }

    public Task MergeReportWorkbookAction(string sourceFile)
    {
        return RunOnStaThreadAsync(() =>
            ExcelWorksheetMergerReport.MergeReportWorkbook(
                destinationFile: model.ExistingBaseFilePath,
                sourceFile: sourceFile,
                reportProgress: percent => view.SetProgress(percent),
                reportStatus: message => view.SetOngoingStatus(message)));
    }

    private static string GetReportTemplatePath()
    {
        return Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "Resource",
            "DvtReportTemplate.xltx");
    }

    private static Task RunOnStaThreadAsync(Action action)
    {
        var completion = new TaskCompletionSource<object>();

        var thread = new Thread(() =>
        {
            try
            {
                action();
                completion.SetResult(null);
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        });

        thread.IsBackground = true;
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        return completion.Task;
    }

    private void UpdateView(ModelStateChangedEventArgs e)
    {
        view.DisplayFileName(TargetFileMode == TargetFileMode.ExistingFile ? Path.GetFileName(e.ExistingBaseFilePath) : e.NewFileName);
        view.DisplayDirectoryPath(e.DirectoryPath);
        view.DisplayTargetFilePaths(e.TargetFilePaths.Select(p => Path.GetFileName(p)));

        view.SetMergeButtonEnabled(e.CanMerge);
        view.SetSortButtonEnabled(e.HasValidBaseFile);
        view.SetOpenFileButtonEnabled(e.HasValidBaseFile);
        view.SetOpenFolderButtonEnabled(e.HasDirectoryPath);
    }

    private void OnReportMenuOpening(object sender, EventArgs e)
    {
        bool hasValidBaseFile = TargetFileMode == TargetFileMode.ExistingFile
            && !string.IsNullOrWhiteSpace(model.ExistingBaseFilePath)
            && File.Exists(model.ExistingBaseFilePath);

        view.SetReportActionsEnabled(hasValidBaseFile);
    }
}