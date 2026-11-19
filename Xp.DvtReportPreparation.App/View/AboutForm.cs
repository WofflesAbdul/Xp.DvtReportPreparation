using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml.Linq;

namespace Xp.DvtReportPreparation.App.View
{
    public class AboutForm : Form
    {
        private const int ComponentHeight = 50;
        private const int MaximumVisibleComponents = 3;
        private const string ReleaseVersionMetadataKey = "ReleaseVersion";

        private Label applicationVersionLabel;
        private FlowLayoutPanel componentsPanel;
        private Panel footerPanel;

        public AboutForm()
        {
            InitializeComponent();

            applicationVersionLabel.Text = GetApplicationVersion();

            LoadComponents();
        }

        private static string GetApplicationVersion()
        {
            var releaseVersion = Assembly.GetExecutingAssembly()
                .GetCustomAttributes(typeof(AssemblyMetadataAttribute), false)
                .OfType<AssemblyMetadataAttribute>()
                .FirstOrDefault(attribute =>
                    attribute.Key == ReleaseVersionMetadataKey);

            return releaseVersion == null
                || string.IsNullOrWhiteSpace(releaseVersion.Value)
                    ? "Development build"
                    : releaseVersion.Value;
        }

        private void LoadComponents()
        {
            componentsPanel.Controls.Clear();

            using (var stream = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("Xp.DvtReportPreparation.App.packages.config"))
            {
                if (stream == null)
                {
                    AddComponent("Component information unavailable", null, false);
                    UpdateComponentLayout();
                    return;
                }

                XDocument document = XDocument.Load(stream);

                var packages = document.Root?.Elements("package")
                    .OrderBy(package => (string)package.Attribute("id"));

                if (packages != null)
                {
                    foreach (XElement package in packages)
                    {
                        AddComponent(
                            (string)package.Attribute("id"),
                            (string)package.Attribute("version"),
                            true);
                    }
                }
            }

            UpdateComponentLayout();
        }

        private void AddComponent(string name, string version, bool isPackage)
        {
            var componentPanel = new Panel
            {
                Width = componentsPanel.ClientSize.Width - 5,
                Height = ComponentHeight - 4,
                Margin = new Padding(0, 0, 0, 4)
            };

            var nameLabel = new LinkLabel
            {
                AutoSize = true,
                Location = new Point(0, 0),
                Text = name,
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = isPackage
                    ? SystemColors.HotTrack
                    : SystemColors.ControlText,
                ActiveLinkColor = SystemColors.HotTrack,
                VisitedLinkColor = SystemColors.HotTrack
            };

            if (isPackage)
            {
                string packageUrl = string.IsNullOrEmpty(version)
                    ? "https://www.nuget.org/packages/" + Uri.EscapeDataString(name)
                    : "https://www.nuget.org/packages/"
                        + Uri.EscapeDataString(name) + "/"
                        + Uri.EscapeDataString(version);

                nameLabel.Links.Add(0, name.Length, packageUrl);

                nameLabel.LinkClicked += (sender, args) =>
                {
                    string url = args.Link.LinkData as string;

                    if (!string.IsNullOrEmpty(url))
                    {
                        Process.Start(new ProcessStartInfo(url)
                        {
                            UseShellExecute = true
                        });
                    }
                };
            }

            var versionLabel = new Label
            {
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
                Location = new Point(0, 22),
                Text = string.IsNullOrEmpty(version)
                    ? "Version unavailable"
                    : "Version " + version
            };

            componentPanel.Controls.Add(nameLabel);
            componentPanel.Controls.Add(versionLabel);

            componentsPanel.Controls.Add(componentPanel);
        }

        private void UpdateComponentLayout()
        {
            int componentCount = componentsPanel.Controls.Count;

            int visibleComponents = Math.Min(
                Math.Max(componentCount, 1),
                MaximumVisibleComponents);

            componentsPanel.Height = visibleComponents * ComponentHeight;
            componentsPanel.Visible = componentCount > 0;

            footerPanel.Location = new Point(
                0,
                componentsPanel.Bottom + 15);

            ClientSize = new Size(
                450,
                footerPanel.Bottom);
        }

        private void InitializeComponent()
        {
            applicationVersionLabel = new Label();
            componentsPanel = new FlowLayoutPanel();
            footerPanel = new Panel();

            var headerPanel = new Panel();
            var applicationNameLabel = new Label();
            var descriptionLabel = new Label();
            var headerSeparator = new Label();
            var applicationInformationLabel = new Label();
            var applicationVersionCaptionLabel = new Label();
            var frameworkCaptionLabel = new Label();
            var frameworkVersionLabel = new Label();
            var componentSeparator = new Label();
            var componentsLabel = new Label();
            var footerSeparator = new Label();
            var copyrightLabel = new Label();
            var closeButton = new Button();

            SuspendLayout();

            // headerPanel
            headerPanel.Location = new Point(0, 0);
            headerPanel.Size = new Size(450, 115);

            // applicationNameLabel
            applicationNameLabel.AutoSize = false;
            applicationNameLabel.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
            applicationNameLabel.Location = new Point(20, 25);
            applicationNameLabel.Size = new Size(410, 30);
            applicationNameLabel.Text = "XP DVT Report Preparation";
            applicationNameLabel.TextAlign = ContentAlignment.MiddleCenter;

            // descriptionLabel
            descriptionLabel.AutoSize = false;
            descriptionLabel.ForeColor = SystemColors.GrayText;
            descriptionLabel.Location = new Point(20, 65);
            descriptionLabel.Size = new Size(410, 22);
            descriptionLabel.Text = "Design Verification Testing";
            descriptionLabel.TextAlign = ContentAlignment.MiddleCenter;

            headerPanel.Controls.Add(applicationNameLabel);
            headerPanel.Controls.Add(descriptionLabel);

            // headerSeparator
            headerSeparator.BorderStyle = BorderStyle.Fixed3D;
            headerSeparator.Location = new Point(20, 115);
            headerSeparator.Size = new Size(410, 2);

            // applicationInformationLabel
            applicationInformationLabel.AutoSize = true;
            applicationInformationLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            applicationInformationLabel.Location = new Point(25, 140);
            applicationInformationLabel.Text = "Application";

            // applicationVersionCaptionLabel
            applicationVersionCaptionLabel.AutoSize = true;
            applicationVersionCaptionLabel.Location = new Point(40, 180);
            applicationVersionCaptionLabel.Text = "Application Version";

            // applicationVersionLabel
            applicationVersionLabel.AutoSize = false;
            applicationVersionLabel.Location = new Point(270, 178);
            applicationVersionLabel.Size = new Size(145, 22);
            applicationVersionLabel.TextAlign = ContentAlignment.MiddleRight;

            // frameworkCaptionLabel
            frameworkCaptionLabel.AutoSize = true;
            frameworkCaptionLabel.Location = new Point(40, 215);
            frameworkCaptionLabel.Text = "Framework";

            // frameworkVersionLabel
            frameworkVersionLabel.AutoSize = false;
            frameworkVersionLabel.Location = new Point(270, 213);
            frameworkVersionLabel.Size = new Size(145, 22);
            frameworkVersionLabel.Text = ".NET Framework 4.8";
            frameworkVersionLabel.TextAlign = ContentAlignment.MiddleRight;

            // componentSeparator
            componentSeparator.BorderStyle = BorderStyle.Fixed3D;
            componentSeparator.Location = new Point(20, 255);
            componentSeparator.Size = new Size(410, 2);

            // componentsLabel
            componentsLabel.AutoSize = true;
            componentsLabel.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            componentsLabel.Location = new Point(25, 275);
            componentsLabel.Text = "Components";

            // componentsPanel
            componentsPanel.AutoScroll = true;
            componentsPanel.FlowDirection = FlowDirection.TopDown;
            componentsPanel.Location = new Point(40, 315);
            componentsPanel.Size = new Size(375, ComponentHeight);
            componentsPanel.WrapContents = false;
            componentsPanel.Padding = new Padding(0);

            // footerPanel
            footerPanel.Size = new Size(450, 65);

            // footerSeparator
            footerSeparator.BorderStyle = BorderStyle.Fixed3D;
            footerSeparator.Location = new Point(20, 0);
            footerSeparator.Size = new Size(410, 2);

            // copyrightLabel
            copyrightLabel.AutoSize = true;
            copyrightLabel.ForeColor = SystemColors.GrayText;
            copyrightLabel.Location = new Point(20, 27);
            copyrightLabel.Text = "© 2026 XP Power";

            // closeButton
            closeButton.DialogResult = DialogResult.OK;
            closeButton.Location = new Point(355, 18);
            closeButton.Size = new Size(75, 30);
            closeButton.Text = "OK";
            closeButton.UseVisualStyleBackColor = true;

            footerPanel.Controls.Add(footerSeparator);
            footerPanel.Controls.Add(copyrightLabel);
            footerPanel.Controls.Add(closeButton);

            // AboutForm
            AcceptButton = closeButton;
            CancelButton = closeButton;
            AutoScaleDimensions = new SizeF(7F, 16F);
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(450, 430);
            Controls.Add(headerPanel);
            Controls.Add(headerSeparator);
            Controls.Add(applicationInformationLabel);
            Controls.Add(applicationVersionCaptionLabel);
            Controls.Add(applicationVersionLabel);
            Controls.Add(frameworkCaptionLabel);
            Controls.Add(frameworkVersionLabel);
            Controls.Add(componentSeparator);
            Controls.Add(componentsLabel);
            Controls.Add(componentsPanel);
            Controls.Add(footerPanel);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "AboutForm";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "About";

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
