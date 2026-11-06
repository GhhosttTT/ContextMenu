using BluePointLilac.Controls;
using BluePointLilac.Methods;
using ContextMenuManager.Controls.Interfaces;
using ContextMenuManager.Methods;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ContextMenuManager.Controls
{
    interface IMenuOriginItem
    {
        int OriginRank { get; }
    }

    class ShellItem : MyListItem, IChkVisibleItem, IBtnShowMenuItem, ITsiTextItem, ITsiCommandItem, IProtectOpenItem,
        ITsiIconItem, ITsiWebSearchItem, ITsiFilePathItem, ITsiRegPathItem, ITsiRegDeleteItem, ITsiRegExportItem,
        IMenuOriginItem
    {
        /// <summary>Shell公共引用子菜单注册表项路径</summary>
        public const string CommandStorePath = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\CommandStore\shell";

        private const string OpenInNewWindowPath = @"HKEY_CLASSES_ROOT\Folder\shell\opennewwindow";

        /// <summary>Shell类型菜单特殊注册表项名默认名称</summary>
        /// <remarks>字符串资源在windows.storage.dll里面</remarks>
        private static readonly Dictionary<string, int> DefaultNameIndexs
            = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "open", 8496 }, { "edit", 8516 }, { "print", 8497 }, { "find", 8503 },
                { "play", 8498 }, { "runas", 8505 }, { "explore", 8502 }, { "preview", 8499 }
            };

        // Windows 自带但不一定位于 CommandStore 的常见右键项目。
        private static readonly HashSet<string> SystemMenuKeyNames
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "pintostartscreen", "unpinfromstart", "pintohome", "unpinfromhome",
                "opennewwindow", "share", "copyaspath", "restorepreviousversions",
                "previousversions", "openinnewwindow"
            };

        private static readonly HashSet<string> SystemCommandNames
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "explorer.exe", "rundll32.exe", "regsvr32.exe", "control.exe",
                "systemsettings.exe", "openwith.exe", "shell32.dll", "shlwapi.dll",
                "windows.storage.dll"
            };

        private static readonly string[] KnownSoftwareTokens =
        {
            "wps", "kingsoft", "winrar", "7-zip", "7zip", "onedrive", "notepad++",
            "adobe", "foxit", "bandizip", "peazip", "tortoise", "contextmenu"
        };

        public static bool IsKnownSoftwareText(string value)
        {
            if(string.IsNullOrWhiteSpace(value)) return false;
            return KnownSoftwareTokens.Any(token => value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private enum MenuOrigin { System, Software, Unknown }
        private MenuOrigin menuOrigin;
        public int OriginRank => menuOrigin == MenuOrigin.Software ? 0 :
            menuOrigin == MenuOrigin.Unknown ? 1 : 2;

        private readonly Label originBadge = new Label
        {
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(2, 0, 2, 0),
            Font = new Font(SystemFonts.StatusFont.FontFamily, 8F),
            Size = new Size(42, 22).DpiZoom(),
            Margin = new Padding(0),
        };

        /// <summary>菜单项目在菜单中出现的位置</summary>
        enum Positions { Default, Top, Bottom }

        public ShellItem(string regPath)
        {
            InitializeComponents();
            this.RegPath = regPath;
        }

        private string regPath;
        public string RegPath
        {
            get => regPath;
            set
            {
                regPath = value;
                this.Text = this.ItemText;
                using(Icon icon = this.ItemIcon)
                    this.Image = icon?.ToBitmap() ?? AppImage.NotFound;
                if(!HasIcon) this.Image = Image.ToTransparent();
                UpdateOriginBadge();
                BtnSubItems.Visible = IsMultiItem;
            }
        }

        public string ValueName => null;
        public string SearchText => Text;
        private string CommandPath => $@"{RegPath}\command";
        public string KeyName => RegistryEx.GetKeyName(RegPath);
        protected virtual bool IsSubItem => false;
        private bool IsOpenItem => KeyName.ToLower() == "open";
        public string ItemFilePath => GuidInfo.GetFilePath(Guid) ?? ObjectPath.ExtractFilePath(ItemCommand);
        private bool HasIcon => !IconLocation.IsNullOrWhiteSpace() || HasLUAShield;

        private void UpdateOriginBadge()
        {
            menuOrigin = DetectMenuOrigin();
            switch(menuOrigin)
            {
                case MenuOrigin.System:
                    originBadge.Text = "系统";
                    originBadge.BackColor = Color.FromArgb(231, 241, 255);
                    originBadge.ForeColor = Color.FromArgb(39, 106, 165);
                    originBadge.AccessibleDescription = "系统自带菜单";
                    break;
                case MenuOrigin.Software:
                    originBadge.Text = "软件";
                    originBadge.BackColor = Color.FromArgb(232, 247, 238);
                    originBadge.ForeColor = Color.FromArgb(35, 122, 59);
                    originBadge.AccessibleDescription = "软件插入菜单";
                    break;
                default:
                    originBadge.Text = "未知";
                    originBadge.BackColor = Color.FromArgb(241, 241, 241);
                    originBadge.ForeColor = Color.FromArgb(105, 105, 105);
                    originBadge.AccessibleDescription = "来源未知";
                    break;
            }
            ToolTipBox.SetToolTip(originBadge, originBadge.AccessibleDescription);
            this.AccessibleDescription = originBadge.AccessibleDescription;
        }

        private MenuOrigin DetectMenuOrigin()
        {
            string command = null;
            string filePath = null;
            try
            {
                command = ItemCommand;
                filePath = ItemFilePath;
            }
            catch { }

            if(IsSoftwarePath(command) || IsSoftwarePath(filePath) || IsSoftwarePath(IconLocation))
                return MenuOrigin.Software;
            if(IsKnownSoftwareText(Text) || IsKnownSoftwareText(KeyName) || IsKnownSoftwareText(IconLocation))
                return MenuOrigin.Software;
            if(IsSystemPath(command) || IsSystemPath(filePath) || IsSystemPath(IconLocation) ||
                IsSystemCommand(command) || IsSystemCommand(filePath) || IsSystemCommand(IconLocation))
                return MenuOrigin.System;
            if(DefaultNameIndexs.ContainsKey(KeyName) || SystemMenuKeyNames.Contains(KeyName) ||
                RegPath.StartsWith(CommandStorePath, StringComparison.OrdinalIgnoreCase))
                return MenuOrigin.System;
            return MenuOrigin.Unknown;
        }

        private static bool IsSystemCommand(string value)
        {
            if(string.IsNullOrWhiteSpace(value)) return false;
            try
            {
                string path = ObjectPath.ExtractFilePath(value);
                string name = Path.GetFileName(path ?? value.Trim().Trim('"'));
                return SystemCommandNames.Contains(name);
            }
            catch { return false; }
        }

        private static bool IsSystemPath(string value)
        {
            string path = NormalizePath(value);
            if(string.IsNullOrEmpty(path)) return false;
            string windows = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            string system = NormalizePath(Environment.SystemDirectory);
            return IsUnderPath(path, windows) || IsUnderPath(path, system);
        }

        private static bool IsSoftwarePath(string value)
        {
            string path = NormalizePath(value);
            if(string.IsNullOrEmpty(path)) return false;
            string programFiles = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
            string programFilesX86 = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
            string appData = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            string localAppData = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            return IsUnderPath(path, programFiles) || IsUnderPath(path, programFilesX86) ||
                IsUnderPath(path, appData) || IsUnderPath(path, localAppData);
        }

        private static string NormalizePath(string value)
        {
            if(string.IsNullOrWhiteSpace(value)) return null;
            try
            {
                value = Environment.ExpandEnvironmentVariables(value).Trim().Trim('"');
                string path = ObjectPath.ExtractFilePath(value);
                if(!string.IsNullOrWhiteSpace(path)) value = path;
                return Path.GetFullPath(value).TrimEnd('\\');
            }
            catch { return null; }
        }

        private static bool IsUnderPath(string path, string root)
        {
            if(string.IsNullOrEmpty(path) || string.IsNullOrEmpty(root)) return false;
            return path.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase);
        }

        private bool IsMultiItem
        {
            get
            {
                object value = Registry.GetValue(RegPath, "SubCommands", null);
                if(value != null) return true;
                value = Registry.GetValue(RegPath, "ExtendedSubCommandsKey", null);
                if(!string.IsNullOrEmpty(value?.ToString())) return true;
                return false;
            }
        }

        private bool OnlyInExplorer
        {
            get => Registry.GetValue(RegPath, "OnlyInBrowserWindow", null) != null;
            set
            {
                if(value)
                {
                    if(!TryProtectOpenItem()) return;
                    Registry.SetValue(RegPath, "OnlyInBrowserWindow", "");
                }
                else RegistryEx.DeleteValue(RegPath, "OnlyInBrowserWindow");
            }
        }

        private bool OnlyWithShift
        {
            get => Registry.GetValue(RegPath, "Extended", null) != null;
            set
            {
                if(value)
                {
                    if(!TryProtectOpenItem()) return;
                    Registry.SetValue(RegPath, "Extended", "");
                }
                else RegistryEx.DeleteValue(RegPath, "Extended");
            }
        }

        private bool NoWorkingDirectory
        {
            get => Registry.GetValue(RegPath, "NoWorkingDirectory", null) != null;
            set
            {
                if(!TryProtectOpenItem()) return;
                if(value) Registry.SetValue(RegPath, "NoWorkingDirectory", "");
                else RegistryEx.DeleteValue(RegPath, "NoWorkingDirectory");
            }
        }

        private bool NeverDefault
        {
            get => Registry.GetValue(RegPath, "NeverDefault", null) != null;
            set
            {
                if(!TryProtectOpenItem()) return;
                if(value) Registry.SetValue(RegPath, "NeverDefault", "");
                else RegistryEx.DeleteValue(RegPath, "NeverDefault");
            }
        }

        private bool ShowAsDisabledIfHidden
        {
            get => Registry.GetValue(RegPath, "ShowAsDisabledIfHidden", null) != null;
            set
            {
                if(!TryProtectOpenItem()) return;
                if(value) Registry.SetValue(RegPath, "ShowAsDisabledIfHidden", "");
                else RegistryEx.DeleteValue(RegPath, "ShowAsDisabledIfHidden");
                if(value && !ItemVisible) ItemVisible = false;
            }
        }

        private Positions ItemPosition
        {
            get
            {
                string value = Registry.GetValue(RegPath, "Position", null)?.ToString()?.ToLower();
                switch(value)
                {
                    case "top":
                        return Positions.Top;
                    case "bottom":
                        return Positions.Bottom;
                    default:
                        return Positions.Default;
                }
            }
            set
            {
                switch(value)
                {
                    case Positions.Top:
                        Registry.SetValue(RegPath, "Position", "top");
                        break;
                    case Positions.Bottom:
                        Registry.SetValue(RegPath, "Position", "bottom");
                        break;
                    case Positions.Default:
                        RegistryEx.DeleteValue(RegPath, "Position");
                        break;
                }
            }
        }

        public bool ItemVisible
        {
            get
            {
                if(WinOsVersion.Current >= WinOsVersion.Win10_1703)
                {
                    //HideBasedOnVelocityId键值仅适用于Win10系统1703以上版本
                    if(Convert.ToInt32(Registry.GetValue(RegPath, "HideBasedOnVelocityId", 0)) == 0x639bc8) return false;
                }
                if(!IsSubItem)
                {
                    //LegacyDisable和ProgrammaticAccessOnly键值不适用于子菜单
                    if(Registry.GetValue(RegPath, "LegacyDisable", null) != null) return false;
                    if(Registry.GetValue(RegPath, "ProgrammaticAccessOnly", null) != null) return false;
                    //CommandFlags键值不适用于Vista系统，子菜单中该键值我用来做分割线键值
                    if(WinOsVersion.Current > WinOsVersion.Vista && Convert.ToInt32(Registry.GetValue(RegPath, "CommandFlags", 0)) % 16 >= 8) return false;
                }
                return true;
            }
            set
            {
                try
                {
                    void DeleteSomeValues()
                    {
                        RegistryEx.DeleteValue(RegPath, "LegacyDisable");
                        RegistryEx.DeleteValue(RegPath, "ProgrammaticAccessOnly");
                        if(WinOsVersion.Current > WinOsVersion.Vista && Convert.ToInt32(Registry.GetValue(RegPath, "CommandFlags", 0)) % 16 >= 8)
                        {
                            RegistryEx.DeleteValue(RegPath, "CommandFlags");
                        }
                    };

                    if(value)
                    {
                        RegistryEx.DeleteValue(RegPath, "HideBasedOnVelocityId");
                        DeleteSomeValues();
                    }
                    else
                    {
                        if(WinOsVersion.Current >= WinOsVersion.Win10_1703)
                        {
                            Registry.SetValue(RegPath, "HideBasedOnVelocityId", 0x639bc8);
                        }
                        else
                        {
                            if(IsSubItem)
                            {
                                AppMessageBox.Show(AppString.Message.CannotHideSubItem);
                                return;
                            }
                        }
                        if(!IsSubItem)
                        {
                            //当LegaryDisable键值作用于文件夹-"在新窗口中打开"时
                            //会导致点击任务栏explorer图标和 Win+E 快捷键错误访问
                            if(!RegPath.StartsWith(OpenInNewWindowPath, StringComparison.OrdinalIgnoreCase))
                            {
                                Registry.SetValue(RegPath, "LegacyDisable", "");
                            }
                            Registry.SetValue(RegPath, "ProgrammaticAccessOnly", "");
                        }
                        if(ShowAsDisabledIfHidden) DeleteSomeValues();
                    }
                }
                catch
                {
                    AppMessageBox.Show(AppString.Message.AuthorityProtection);
                }
            }
        }

        public string ItemText
        {
            get
            {
                string name;
                //菜单名称优先级别：MUIVerb > 默认值 > 特殊键值名 > 项名
                List<string> valueNames = new List<string> { "MUIVerb" };
                if(!IsMultiItem) valueNames.Add("");//多级母菜单不支持使用默认值作为名称
                foreach(string valueName in valueNames)
                {
                    name = Registry.GetValue(RegPath, valueName, null)?.ToString();
                    name = ResourceString.GetDirectString(name);
                    if(!string.IsNullOrEmpty(name)) return name;
                }
                if(DefaultNameIndexs.TryGetValue(KeyName, out int index))
                {
                    name = $"@windows.storage.dll,-{index}";
                    name = ResourceString.GetDirectString(name);
                    if(!string.IsNullOrEmpty(name)) return name;
                }
                return KeyName;
            }
            set
            {
                //MUIVerb长度不可超过80,超过80系统会隐藏该菜单项目
                if(ResourceString.GetDirectString(value).Length >= 80)
                {
                    AppMessageBox.Show(AppString.Message.TextLengthCannotExceed80);
                }
                else
                {
                    Registry.SetValue(RegPath, "MUIVerb", value);
                    this.Text = ResourceString.GetDirectString(value);
                }
            }
        }

        public string ItemCommand
        {
            get
            {
                if(IsMultiItem) return null;
                else return Registry.GetValue(CommandPath, "", null)?.ToString();
            }
            set
            {
                if(!TryProtectOpenItem()) return;
                Registry.SetValue(CommandPath, "", value);
                if(!this.HasIcon)
                {
                    using(Icon icon = this.ItemIcon)
                    {
                        Image sourceImage = icon?.ToBitmap() ?? AppImage.NotFound;
                        try
                        {
                            this.Image = sourceImage.ToTransparent();
                        }
                        finally
                        {
                            if(!ReferenceEquals(sourceImage, AppImage.NotFound)) sourceImage.Dispose();
                        }
                    }
                }
            }
        }

        private bool HasLUAShield
        {
            get => Registry.GetValue(RegPath, "HasLUAShield", null) != null;
            set
            {
                if(value) Registry.SetValue(RegPath, "HasLUAShield", "");
                else RegistryEx.DeleteValue(RegPath, "HasLUAShield");
            }
        }

        public string IconLocation
        {
            get => Registry.GetValue(RegPath, "Icon", null)?.ToString();
            set
            {
                if(value != null) Registry.SetValue(RegPath, "Icon", value);
                else RegistryEx.DeleteValue(RegPath, "Icon");
            }
        }

        public string IconPath { get; set; }
        public int IconIndex { get; set; }
        public Icon ItemIcon
        {
            get
            {
                //菜单图标优先级别：Icon > HasLUAShield
                //只要有Icon键值，不论数据是否为空，HasLUAShield键值就不起作用
                Icon icon;
                string iconPath;
                int iconIndex;
                if(IconLocation != null)
                {
                    icon = ResourceIcon.GetIcon(IconLocation, out iconPath, out iconIndex);
                    if(icon == null && Path.GetExtension(iconPath)?.ToLower() == ".exe")//文件不存在，或为没有图标的exe文件
                        icon = ResourceIcon.GetIcon(iconPath = "imageres.dll", iconIndex = -15);//不含图标的默认exe图标
                }
                else if(HasLUAShield)
                    icon = ResourceIcon.GetIcon(iconPath = "imageres.dll", iconIndex = -78);//管理员小盾牌图标
                else icon = ResourceIcon.GetIcon(iconPath = ItemFilePath, iconIndex = 0);//文件第一个图标
                if(icon == null) icon = ResourceIcon.GetExtensionIcon(iconPath = ItemFilePath)//文件类型图标
                        ?? ResourceIcon.GetIcon(iconPath = "imageres.dll", iconIndex = -2);//图标资源不存在，白纸图标
                IconPath = iconPath;
                IconIndex = iconIndex;
                return icon;
            }
        }

        private Guid Guid
        {
            get
            {
                Dictionary<string, string> keyValues = new Dictionary<string, string>
                {
                    { CommandPath , "DelegateExecute" },
                    { $@"{RegPath}\DropTarget" , "CLSID" },
                    { RegPath , "ExplorerCommandHandler" },
                };
                foreach(var item in keyValues)
                {
                    string value = Registry.GetValue(item.Key, item.Value, null)?.ToString();
                    if(GuidEx.TryParse(value, out Guid guid)) return guid;
                }
                return Guid.Empty;
            }
        }

        public VisibleCheckBox ChkVisible { get; set; }
        public MenuButton BtnShowMenu { get; set; }
        public ChangeTextMenuItem TsiChangeText { get; set; }
        public ChangeIconMenuItem TsiChangeIcon { get; set; }
        public ChangeCommandMenuItem TsiChangeCommand { get; set; }
        public WebSearchMenuItem TsiSearch { get; set; }
        public FilePropertiesMenuItem TsiFileProperties { get; set; }
        public FileLocationMenuItem TsiFileLocation { get; set; }
        public RegLocationMenuItem TsiRegLocation { get; set; }
        public DeleteMeMenuItem TsiDeleteMe { get; set; }
        public RegExportMenuItem TsiRegExport { get; set; }

        protected readonly PictureButton BtnSubItems = new PictureButton(AppImage.SubItems);
        protected readonly ToolStripMenuItem TsiOtherAttributes = new ToolStripMenuItem(AppString.Menu.OtherAttributes);
        readonly ToolStripMenuItem TsiItemIcon = new ToolStripMenuItem(AppString.Menu.ItemIcon);
        readonly ToolStripMenuItem TsiDeleteIcon = new ToolStripMenuItem(AppString.Menu.DeleteIcon);
        readonly ToolStripMenuItem TsiShieldIcon = new ToolStripMenuItem(AppString.Menu.ShieldIcon);
        readonly ToolStripMenuItem TsiPosition = new ToolStripMenuItem(AppString.Menu.ItemPosition);
        readonly ToolStripMenuItem TsiDefault = new ToolStripMenuItem(AppString.Menu.SetDefault);
        readonly ToolStripMenuItem TsiSetTop = new ToolStripMenuItem(AppString.Menu.SetTop);
        readonly ToolStripMenuItem TsiSetBottom = new ToolStripMenuItem(AppString.Menu.SetBottom);
        readonly ToolStripMenuItem TsiOnlyWithShift = new ToolStripMenuItem(AppString.Menu.OnlyWithShift);
        readonly ToolStripMenuItem TsiOnlyInExplorer = new ToolStripMenuItem(AppString.Menu.OnlyInExplorer);
        readonly ToolStripMenuItem TsiNoWorkDir = new ToolStripMenuItem(AppString.Menu.NoWorkingDirectory);
        readonly ToolStripMenuItem TsiNeverDefault = new ToolStripMenuItem(AppString.Menu.NeverDefault);
        readonly ToolStripMenuItem TsiDetails = new ToolStripMenuItem(AppString.Menu.Details);
        readonly ToolStripMenuItem TsiShowAsDisabled = new ToolStripMenuItem(AppString.Menu.ShowAsDisabledIfHidden);
        readonly ToolStripMenuItem TsiClsidLocation = new ToolStripMenuItem(AppString.Menu.ClsidLocation);

        private void InitializeComponents()
        {
            BtnShowMenu = new MenuButton(this);
            ChkVisible = new VisibleCheckBox(this);
            TsiChangeText = new ChangeTextMenuItem(this);
            TsiChangeCommand = new ChangeCommandMenuItem(this);
            TsiChangeIcon = new ChangeIconMenuItem(this);
            TsiSearch = new WebSearchMenuItem(this);
            TsiFileLocation = new FileLocationMenuItem(this);
            TsiFileProperties = new FilePropertiesMenuItem(this);
            TsiRegLocation = new RegLocationMenuItem(this);
            TsiRegExport = new RegExportMenuItem(this);
            TsiDeleteMe = new DeleteMeMenuItem(this);

            ContextMenuStrip.Items.AddRange(new ToolStripItem[] { TsiChangeText, new ToolStripSeparator(), TsiItemIcon,
                TsiPosition, TsiOtherAttributes, new ToolStripSeparator(), TsiDetails, new ToolStripSeparator(), TsiDeleteMe});

            TsiItemIcon.DropDownItems.AddRange(new ToolStripItem[] { TsiChangeIcon, TsiDeleteIcon, TsiShieldIcon });

            TsiPosition.DropDownItems.AddRange(new ToolStripItem[] { TsiDefault, TsiSetTop, TsiSetBottom });

            TsiOtherAttributes.DropDownItems.AddRange(new ToolStripItem[] { TsiOnlyWithShift, TsiOnlyInExplorer,
                TsiNoWorkDir, TsiNeverDefault, TsiShowAsDisabled });

            TsiDetails.DropDownItems.AddRange(new ToolStripItem[] { TsiSearch, new ToolStripSeparator(),
                TsiChangeCommand, TsiFileProperties, TsiFileLocation, TsiRegLocation, TsiRegExport, TsiClsidLocation});

            TsiDeleteIcon.Click += (sender, e) => DeleteIcon();
            TsiSetTop.Click += (sender, e) => this.ItemPosition = Positions.Top;
            TsiSetBottom.Click += (sender, e) => this.ItemPosition = Positions.Bottom;
            TsiDefault.Click += (sender, e) => this.ItemPosition = Positions.Default;
            TsiOnlyInExplorer.Click += (sender, e) => this.OnlyInExplorer = !TsiOnlyInExplorer.Checked;
            TsiOnlyWithShift.Click += (sender, e) => this.OnlyWithShift = !TsiOnlyWithShift.Checked;
            TsiNoWorkDir.Click += (sender, e) => this.NoWorkingDirectory = !TsiNoWorkDir.Checked;
            TsiNeverDefault.Click += (sender, e) => this.NeverDefault = !TsiNeverDefault.Checked;
            TsiShowAsDisabled.Click += (sender, e) => this.ShowAsDisabledIfHidden = !TsiShowAsDisabled.Checked;
            TsiClsidLocation.Click += (sender, e) => ExternalProgram.JumpRegEdit(GuidInfo.GetClsidPath(Guid), null, AppConfig.OpenMoreRegedit);
            ChkVisible.PreCheckChanging += () => !ChkVisible.Checked || TryProtectOpenItem();
            ContextMenuStrip.Opening += (sender, e) => RefreshMenuItem();
            BtnSubItems.MouseDown += (sender, e) => ShowSubItems();
            TsiShieldIcon.Click += (sender, e) => UseShieldIcon();
            ToolTipBox.SetToolTip(BtnSubItems, AppString.Tip.EditSubItems);
            this.AddCtr(originBadge);
            this.AddCtr(BtnSubItems);
            originBadge.BringToFront();
        }

        private void DeleteIcon()
        {
            this.IconLocation = null;
            this.HasLUAShield = false;
            this.Image = this.Image.ToTransparent();
        }

        private void UseShieldIcon()
        {
            bool flag = this.HasLUAShield = TsiShieldIcon.Checked = !TsiShieldIcon.Checked;
            if(IconLocation == null)
            {
                if(flag)
                {
                    this.Image = AppImage.Shield;
                    this.IconPath = "imageres.dll";
                    this.IconIndex = -78;
                }
                else
                {
                    this.Image = this.Image.ToTransparent();
                }
            }
        }

        private void RefreshMenuItem()
        {
            TsiOnlyWithShift.Visible = !IsSubItem;
            TsiDeleteMe.Enabled = !(IsOpenItem && AppConfig.ProtectOpenItem);
            TsiNoWorkDir.Checked = this.NoWorkingDirectory;
            TsiShowAsDisabled.Visible = WinOsVersion.Current >= WinOsVersion.Win10_1703;
            TsiShowAsDisabled.Checked = this.ShowAsDisabledIfHidden;
            TsiChangeCommand.Visible = !IsMultiItem && Guid.Equals(Guid.Empty);
            TsiClsidLocation.Visible = GuidInfo.GetClsidPath(Guid) != null;
            if(!this.IsSubItem) TsiOnlyWithShift.Checked = this.OnlyWithShift;

            if(WinOsVersion.Current >= WinOsVersion.Vista)
            {
                TsiItemIcon.Visible = true;
                TsiPosition.Visible = !IsSubItem;
                TsiOnlyInExplorer.Visible = !IsSubItem;
                TsiNeverDefault.Visible = !IsSubItem;
                if(this.HasIcon)
                {
                    TsiChangeIcon.Text = AppString.Menu.ChangeIcon;
                    TsiDeleteIcon.Visible = true;
                }
                else
                {
                    TsiChangeIcon.Text = AppString.Menu.AddIcon;
                    TsiDeleteIcon.Visible = false;
                }
                TsiShieldIcon.Checked = HasLUAShield;

                if(!IsSubItem)
                {
                    TsiOnlyInExplorer.Checked = this.OnlyInExplorer;
                    TsiNeverDefault.Checked = this.NeverDefault;
                    TsiDefault.Checked = TsiSetTop.Checked = TsiSetBottom.Checked = false;
                    switch(this.ItemPosition)
                    {
                        case Positions.Default:
                            TsiDefault.Checked = true;
                            break;
                        case Positions.Top:
                            TsiSetTop.Checked = true;
                            break;
                        case Positions.Bottom:
                            TsiSetBottom.Checked = true;
                            break;
                    }
                }
            }
            else
            {
                TsiItemIcon.Visible = false;
                TsiPosition.Visible = false;
                TsiOnlyInExplorer.Visible = false;
                TsiNeverDefault.Visible = false;
            }
        }

        private void ShowSubItems()
        {
            if(WinOsVersion.Current == WinOsVersion.Vista)
            {
                AppMessageBox.Show(AppString.Message.VistaUnsupportedMulti);
                return;
            }
            using(ShellSubMenuDialog dlg = new ShellSubMenuDialog())
            {
                dlg.Text = AppString.Dialog.EditSubItems.Replace("%s", this.Text);
                dlg.Icon = ResourceIcon.GetIcon(IconPath, IconIndex);
                dlg.ParentPath = this.RegPath;
                dlg.ShowDialog();
            }
        }

        public bool TryProtectOpenItem()
        {
            if(!IsOpenItem) return true;
            if(!AppConfig.ProtectOpenItem) return true;
            return AppMessageBox.Show(AppString.Message.PromptIsOpenItem, MessageBoxButtons.YesNo) == DialogResult.Yes;
        }

        public virtual void DeleteMe()
        {
            RegistryEx.DeleteKeyTree(this.RegPath, true);
        }
    }
}
