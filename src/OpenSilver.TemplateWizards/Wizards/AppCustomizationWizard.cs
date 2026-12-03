using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.TemplateWizard;
using OpenSilver.TemplateWizards.AppCustomizationWindow;
using OpenSilver.TemplateWizards.AppCustomizationWindow.Models;
using OpenSilver.TemplateWizards.Shared;
using OpenSilver.TemplateWizards.Utils;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Xml.Linq;

namespace OpenSilver.TemplateWizards.Wizards
{
    class AppCustomizationWizard : IWizard
    {
        private const string NugetConfig = "NuGet.Config";
        private const string ClassicLoadingAnimation = @"
        <div class=""loading-indicator-wrapper"">
            <div class=""loading-indicator"">
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-ball""></div>
                <div class=""loading-indicator-text""></div>
            </div>
        </div>";
        private const string ModernLoadingAnimation = @"
        <div class=""opensilver-loading-indicator"">
            <div class=""opensilver-loader-container"">
                <div class=""opensilver-loader"">
                    <div class=""opensilver-loader-progress"">
                        <div class=""opensilver-loader-progress-bar""></div>
                    </div>
                </div>
                <div class=""opensilver-counter-container"">
                    <span class=""opensilver-odometer""></span>
                    <span class=""opensilver-odometer""></span>
                    <span class=""opensilver-odometer""></span>
                </div>
            </div>
        </div>";
        private const string ModernLightStyles = @"
    <style>
        :root {
            --opensilver-loading-background-color: #fff;
            --opensilver-loading-progress-bg: #f0f0f0;
            --opensilver-loading-progress-bar-color: #696969;
            --opensilver-loading-counter-color: #555;
            --opensilver-loading-progress-border-color: #c0c0c0;
        }
    </style>";
        private const string ModernDarkStyles = @"
    <style>
        :root {
            --opensilver-loading-background-color: #201f1f;
            --opensilver-loading-progress-bg: #505050;
            --opensilver-loading-progress-bar-color: #fff;
            --opensilver-loading-counter-color: #848181;
            --opensilver-loading-progress-border-color: #505050;
        }
    </style>";
        private const string ModernLoadingJs = @"
            const script = document.createElement('script');
            script.setAttribute('type', 'application/javascript');
            script.setAttribute('src', 'modern/loading-animation.js?date=' + new Date().toISOString());
            document.head.appendChild(script);";

        /// <summary>
        /// Fallback for <see cref="TemplateKindWizard"/> in case "$ext_templatekind$" is not passed to child templates.
        /// </summary>
        internal static TemplateKind LastSelectedTemplateKind { get; private set; }

        private Dictionary<string, string> _replacementsDictionary;
        private DTE _dte;

        private MauiHybridPlatform _mauiHybridPlatform;
        private bool _isPhotinoSelected;
        private DotNetVersion _dotNetVersion;
        private string _opensilverDialect;

        private static string GetVsixFullPath(string filename)
        {
            var vsixDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            if (string.IsNullOrEmpty(vsixDir))
            {
                return null;
            }

            return Path.Combine(
                vsixDir,
                filename
            );
        }

        private static bool IsProjectAndSolutionSameDir(Dictionary<string, string> replacementsDictionary)
        {
            var solutionNameKey = "$specifiedsolutionname$";
            var solutionName = replacementsDictionary.ContainsKey(solutionNameKey) ? replacementsDictionary[solutionNameKey] : null;
            return string.IsNullOrEmpty(solutionName);
        }

        private static void CopyNugetConfig(Dictionary<string, string> replacementsDictionary)
        {
            try
            {
                var directoryKey = IsProjectAndSolutionSameDir(replacementsDictionary) ? "$destinationdirectory$" : "$solutiondirectory$";
                var solutionDir = replacementsDictionary.ContainsKey(directoryKey) ? replacementsDictionary[directoryKey] : null;
                var vsixNugetConfig = GetVsixFullPath(NugetConfig);
                if (solutionDir != null && vsixNugetConfig != null)
                {
                    File.Copy(vsixNugetConfig, Path.Combine(solutionDir, NugetConfig));
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("NuGet.Config has not been created.\r\nError Message:\r\n" + ex.Message);
            }
        }

        public void BeforeOpeningFile(ProjectItem projectItem)
        {

        }

        public void ProjectFinishedGenerating(Project project)
        {
        }

        private string GetAppXamlTheme(ThemeOptions selectedTheme)
        {
            if (IsModern(selectedTheme))
            {
                return $"    <Application.Theme>{Environment.NewLine}        <mt:ModernTheme CurrentPalette=\"{selectedTheme.Name}\" xmlns:mt=\"http://opensilver.net/themes/modern\"/>{Environment.NewLine}    </Application.Theme>";
            }

            if (IsWpf(selectedTheme))
            {
                return $"    <Application.Theme>{Environment.NewLine}        <wt:WpfTheme xmlns:wt=\"http://opensilver.net/themes/wpf\"/>{Environment.NewLine}    </Application.Theme>";
            }

            return "";
        }

        private string GetThemesNugetPackageLine(ThemeOptions selectedTheme)
        {
            if (IsModern(selectedTheme))
            {
                return $"{Environment.NewLine}    <PackageReference Include=\"OpenSilver.Themes.Modern\" Version=\"{GlobalConstants.OpenSilverThemeModernPackageVersion}\" />";
            }

            if (IsWpf(selectedTheme))
            {
                return $"{Environment.NewLine}    <PackageReference Include=\"OpenSilver.Themes.Wpf\" Version=\"{GlobalConstants.OpenSilverThemeWpfPackageVersion}\" />";
            }

            return "";
        }

        private string GetLoadingColors(ThemeOptions selectedTheme)
        {
            if (selectedTheme == ThemeOptions.Light || IsWpf(selectedTheme))
            {
                return ModernLightStyles;
            }

            if (selectedTheme == ThemeOptions.Dark)
            {
                return ModernDarkStyles;
            }

            return "";
        }

        private string GetLoadingIndicatorCss(ThemeOptions selectedTheme)
        {
            if (IsClassic(selectedTheme))
            {
                return "loading-indicator.css";
            }

            return "modern/loading-indicator.css";
        }

        private string GetLoadingIndicatorJs(ThemeOptions selectedTheme)
        {
            if (IsClassic(selectedTheme))
            {
                return "";
            }

            return ModernLoadingJs;
        }

        private string GetLoadingIndicatorHtml(ThemeOptions selectedTheme)
        {
            if (IsClassic(selectedTheme))
            {
                return ClassicLoadingAnimation;
            }

            return ModernLoadingAnimation;
        }

        private void AddMauiHybrid()
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                var projectName = _replacementsDictionary["$safeprojectname$"];
                var destinationDirectory = _replacementsDictionary["$destinationdirectory$"];

                var templateName = "OpenSilverMauiHybridTemplate";
                var solution = (Solution2)_dte.Solution;

                var mauiHybridProjectName = projectName + ".MauiHybrid";
                var mauiHybridDestinationDirectory = Path.Combine(destinationDirectory, mauiHybridProjectName);

                var sharedDataStore = GlobalWizardDataStore.GetSharedData(mauiHybridDestinationDirectory);
                sharedDataStore[WizardKeys.MauiTargets] = _mauiHybridPlatform;
                sharedDataStore[WizardKeys.NetTarget] = _dotNetVersion;
                sharedDataStore[WizardKeys.Dialect] = _opensilverDialect;

                var prjTemplate = solution.GetProjectTemplate(templateName, "CSharp");
                solution.AddFromTemplate(prjTemplate, mauiHybridDestinationDirectory, mauiHybridProjectName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ex}");
            }
        }

        private void AddPhotino()
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                var projectName = _replacementsDictionary["$safeprojectname$"];
                var destinationDirectory = _replacementsDictionary["$destinationdirectory$"];

                var templateName = "OpenSilverPhotinoTemplate";
                var solution = (Solution2)_dte.Solution;

                var photinoProjectName = projectName + ".Photino";
                var photinoDestinationDirectory = Path.Combine(destinationDirectory, photinoProjectName);

                var sharedDataStore = GlobalWizardDataStore.GetSharedData(photinoDestinationDirectory);
                sharedDataStore[WizardKeys.NetTarget] = _dotNetVersion;
                sharedDataStore[WizardKeys.Dialect] = _opensilverDialect;

                var prjTemplate = solution.GetProjectTemplate(templateName, "CSharp");
                solution.AddFromTemplate(prjTemplate, photinoDestinationDirectory, photinoProjectName);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ex}");
            }
        }

        public void ProjectItemFinishedGenerating(ProjectItem projectItem)
        {

        }

        public void RunFinished()
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            if (_mauiHybridPlatform != MauiHybridPlatform.None)
            {
                AddMauiHybrid();
            }

            if (_isPhotinoSelected)
            {
                AddPhotino();
            }
        }

        public void RunStarted(object automationObject, Dictionary<string, string> replacementsDictionary,
            WizardRunKind runKind, object[] customParams)
        {
            Microsoft.VisualStudio.Shell.ThreadHelper.ThrowIfNotOnUIThread();

            _replacementsDictionary = replacementsDictionary;
            _dte = automationObject as DTE;

            var isBusiness = false;
            var wizardData = replacementsDictionary["$wizarddata$"];
            if (!string.IsNullOrWhiteSpace(wizardData))
            {
                XElement openSilverInfo = XElement.Parse(wizardData);
                XNamespace defaultNamespace = openSilverInfo.GetDefaultNamespace();
                isBusiness = openSilverInfo.Element(defaultNamespace + "IsBusiness")?.Value.Equals("true", StringComparison.OrdinalIgnoreCase) ?? false;
            }

            AppConfigurationWindow window = new AppConfigurationWindow(_dte, isBusiness);

            bool? result = window.ShowDialog();
            if (!result.HasValue || !result.Value)
            {
                throw new WizardBackoutException("OpenSilver project creation was cancelled by user");
            }

            replacementsDictionary.Add("$blazorpackagesversion$", WizardUtilities.GetBlazorPackagesVersion(window.DotNetVersion));

            CopyNugetConfig(replacementsDictionary);

            _mauiHybridPlatform = window.MauiHybridPlatform;
            _isPhotinoSelected = window.IsPhotinoSelected;
            _dotNetVersion = window.DotNetVersion;

            replacementsDictionary.Add("$targetframework$", EnumUtilities.GetEnumDescription(window.DotNetVersion));
            replacementsDictionary.Add("$opensilverpackageversion$", GlobalConstants.OpenSilverPackageVersion);
            replacementsDictionary.Add("$opensilversimulatorpackageversion$", GlobalConstants.OpenSilverSimulatorPackageVersion);
            replacementsDictionary.Add("$opensilverwebassemblypackageversion$", GlobalConstants.OpenSilverWebAssemblyPackageVersion);
            replacementsDictionary.Add("$openria46packageversion$", GlobalConstants.OpenRia46PackageVersion);
            replacementsDictionary.Add("$opensilverthememodern$", GlobalConstants.OpenSilverThemeModernPackageVersion);

            replacementsDictionary.Add("$pageforeground$", IsModern(window.SelectedTheme) ? "{DynamicResource Theme_TextBrush}" : "Black");
            replacementsDictionary.Add("$gridbackground$", IsModern(window.SelectedTheme) ? "{DynamicResource Theme_BackgroundBrush}" : "White");
            replacementsDictionary.Add("$appxamltheme$", GetAppXamlTheme(window.SelectedTheme));
            replacementsDictionary.Add("$themesnugetpackage$", GetThemesNugetPackageLine(window.SelectedTheme));

            replacementsDictionary.Add("$modernloadingcolors$", GetLoadingColors(window.SelectedTheme));
            replacementsDictionary.Add("$loadingindicatorcss$", GetLoadingIndicatorCss(window.SelectedTheme));
            replacementsDictionary.Add("$loadingindicatorjs$", GetLoadingIndicatorJs(window.SelectedTheme));
            replacementsDictionary.Add("$loadingindicatorhtml$", GetLoadingIndicatorHtml(window.SelectedTheme));

            var portNumberGenerator = new PortNumberGenerator();

            replacementsDictionary.Add("$httpport$", portNumberGenerator.AllocatePort(5000, 5300, 5000).ToString(CultureInfo.InvariantCulture));
            replacementsDictionary.Add("$httpsport$", portNumberGenerator.AllocatePort(7000, 7300, 7001).ToString(CultureInfo.InvariantCulture));

            LastSelectedTemplateKind = window.SelectedTemplateKind;
            var isWpf = window.SelectedTemplateKind == TemplateKind.Wpf;
            replacementsDictionary.Add("$templatekind$", window.SelectedTemplateKind.ToString());
            replacementsDictionary.Add("$mainviewname$", isWpf ? "MainWindow" : "MainPage");
            replacementsDictionary.Add("$startupuri$", isWpf ? $"{Environment.NewLine}             StartupUri=\"MainWindow.xaml\"" : "");
            _opensilverDialect = isWpf ? "Wpf" : "Silverlight";
            replacementsDictionary.Add("$opensilverdialect$", _opensilverDialect);
        }

        private bool IsClassic(ThemeOptions theme)
        {
            return theme == ThemeOptions.Classic;
        }

        private bool IsModern(ThemeOptions theme)
        {
            return theme == ThemeOptions.Light || theme == ThemeOptions.Dark;
        }

        private bool IsWpf(ThemeOptions theme)
        {
            return theme == ThemeOptions.Wpf;
        }

        public bool ShouldAddProjectItem(string filePath)
        {
            return true;
        }
    }
}
