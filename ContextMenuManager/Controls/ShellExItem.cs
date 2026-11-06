using BluePointLilac.Methods;
using ContextMenuManager.Controls.Interfaces;
using ContextMenuManager.Methods;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ContextMenuManager.Controls
{
    sealed class ShellExItem : FoldSubItem, IChkVisibleItem, IBtnShowMenuItem, ITsiGuidItem,
        ITsiWebSearchItem, ITsiFilePathItem, ITsiRegPathItem, ITsiRegDeleteItem, ITsiRegExportItem, IProtectOpenItem,
        IMenuOriginItem
    {
        public static Dictionary<string, Guid> GetPathAndGuids(string shellExPath, bool isDragDrop = false)
        {
            Dictionary<string, Guid> dic = new Dictionary<string, Guid>();
            string[] parts = isDragDrop ? DdhParts : CmhParts;
            foreach(string part in parts)
            {
                using(RegistryKey cmKey = RegistryEx.GetRegistryKey($@"{shellExPath}\{part}"))
                {
                    if(cmKey == null) continue;
                    foreach(string keyName in cmKey.GetSubKeyNames())
                    {
                        try
                        {
                            using(RegistryKey key = cmKey.OpenSubKey(keyName))
                            {
                                if(!GuidEx.TryParse(key.GetValue("")?.ToString(), out Guid guid))
                                    GuidEx.TryParse(keyName, out guid);
                                if(!guid.Equals(Guid.Empty))
                                    dic.Add(key.Name, guid);
                            }
                        }
                        catch { continue; }
                    }
                }
            }
            return dic;
        }

        public static readonly string[] DdhParts = { "DragDropHandlers", "-DragDropHandlers" };
        public static readonly string[] CmhParts = { "ContextMenuHandlers", "-ContextMenuHandlers" };
        public static readonly Guid LnkOpenGuid = new Guid("00021401-0000-0000-c000-000000000046");

        public ShellExItem(Guid guid, string regPath)
        {
            InitializeComponents();
            this.Guid = guid;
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
                this.Image = GuidInfo.GetImage(Guid);
                UpdateOriginBadge();
            }
        }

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

        private void UpdateOriginBadge()
        {
            string path = null;
            try { path = GuidInfo.GetFilePath(Guid); } catch { }
            string normalized = NormalizePath(path);
            string windows = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            string programFiles = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
            string programFilesX86 = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
            string appData = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
            string localAppData = NormalizePath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
            if(ShellItem.IsKnownSoftwareText(ItemText))
            {
                originRank = 0;
                originBadge.Text = "软件";
                originBadge.BackColor = Color.FromArgb(232, 247, 238);
                originBadge.ForeColor = Color.FromArgb(35, 122, 59);
                originBadge.AccessibleDescription = "软件插入菜单";
            }
            else if(IsUnderPath(normalized, windows))
            {
                originRank = 2;
                originBadge.Text = "系统";
                originBadge.BackColor = Color.FromArgb(231, 241, 255);
                originBadge.ForeColor = Color.FromArgb(39, 106, 165);
                originBadge.AccessibleDescription = "系统自带菜单";
            }
            else if(IsUnderPath(normalized, programFiles) || IsUnderPath(normalized, programFilesX86) ||
                IsUnderPath(normalized, appData) || IsUnderPath(normalized, localAppData))
            {
                originRank = 0;
                originBadge.Text = "软件";
                originBadge.BackColor = Color.FromArgb(232, 247, 238);
                originBadge.ForeColor = Color.FromArgb(35, 122, 59);
                originBadge.AccessibleDescription = "软件插入菜单";
            }
            else
            {
                originRank = 1;
                originBadge.Text = "未知";
                originBadge.BackColor = Color.FromArgb(241, 241, 241);
                originBadge.ForeColor = Color.FromArgb(105, 105, 105);
                originBadge.AccessibleDescription = "来源未知";
            }
            ToolTipBox.SetToolTip(originBadge, originBadge.AccessibleDescription);
            this.AccessibleDescription = originBadge.AccessibleDescription;
        }

        private static string NormalizePath(string value)
        {
            if(string.IsNullOrWhiteSpace(value)) return null;
            try { return Path.GetFullPath(value.Trim().Trim('"')).TrimEnd('\\'); }
            catch { return null; }
        }

        private static bool IsUnderPath(string path, string root)
        {
            return !string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(root) &&
                (path.Equals(root, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(root + "\\", StringComparison.OrdinalIgnoreCase));
        }

        public Guid Guid { get; set; }
        private int originRank = 1;
        public int OriginRank => originRank;
        public string ValueName => null;
        public string SearchText => Text;
        public string ItemFilePath => GuidInfo.GetFilePath(Guid);
        private string KeyName => RegistryEx.GetKeyName(RegPath);
        private string ParentPath => RegistryEx.GetParentPath(RegPath);
        private string ShellExPath => RegistryEx.GetParentPath(ParentPath);
        private string ParentKeyName => RegistryEx.GetKeyName(ParentPath);
        private string DefaultValue => Registry.GetValue(RegPath, "", null)?.ToString();
        public string ItemText => GuidInfo.GetText(Guid) ?? (KeyName.Equals(Guid.ToString("B"), StringComparison.OrdinalIgnoreCase) ? DefaultValue : KeyName);
        public bool IsDragDropItem => ParentKeyName.EndsWith(DdhParts[0], StringComparison.OrdinalIgnoreCase);

        private string BackupPath
        {
            get
            {
                string[] parts = IsDragDropItem ? DdhParts : CmhParts;
                return $@"{ShellExPath}\{(ItemVisible ? parts[1] : parts[0])}\{KeyName}";
            }
        }

        public bool ItemVisible
        {
            get
            {
                string[] parts = IsDragDropItem ? DdhParts : CmhParts;
                return ParentKeyName.Equals(parts[0], StringComparison.OrdinalIgnoreCase);
            }
            set
            {
                try
                {
                    RegistryEx.MoveTo(RegPath, BackupPath);
                }
                catch
                {
                    AppMessageBox.Show(AppString.Message.AuthorityProtection);
                    return;
                }
                RegPath = BackupPath;
            }
        }

        public MenuButton BtnShowMenu { get; set; }
        public VisibleCheckBox ChkVisible { get; set; }
        public DetailedEditButton BtnDetailedEdit { get; set; }
        public WebSearchMenuItem TsiSearch { get; set; }
        public FilePropertiesMenuItem TsiFileProperties { get; set; }
        public FileLocationMenuItem TsiFileLocation { get; set; }
        public RegLocationMenuItem TsiRegLocation { get; set; }
        public DeleteMeMenuItem TsiDeleteMe { get; set; }
        public RegExportMenuItem TsiRegExport { get; set; }
        public HandleGuidMenuItem TsiHandleGuid { get; set; }

        readonly ToolStripMenuItem TsiDetails = new ToolStripMenuItem(AppString.Menu.Details);

        private void InitializeComponents()
        {
            BtnShowMenu = new MenuButton(this);
            ChkVisible = new VisibleCheckBox(this);
            BtnDetailedEdit = new DetailedEditButton(this);
            TsiHandleGuid = new HandleGuidMenuItem(this);
            TsiSearch = new WebSearchMenuItem(this);
            TsiFileLocation = new FileLocationMenuItem(this);
            TsiFileProperties = new FilePropertiesMenuItem(this);
            TsiRegLocation = new RegLocationMenuItem(this);
            TsiRegExport = new RegExportMenuItem(this);
            TsiDeleteMe = new DeleteMeMenuItem(this);

            ContextMenuStrip.Items.AddRange(new ToolStripItem[] { TsiHandleGuid, new ToolStripSeparator(),
                TsiDetails, new ToolStripSeparator(), TsiDeleteMe });

            TsiDetails.DropDownItems.AddRange(new ToolStripItem[] { TsiSearch, new ToolStripSeparator(),
                TsiFileProperties, TsiFileLocation, TsiRegLocation, TsiRegExport});

            ContextMenuStrip.Opening += (sender, e) => TsiDeleteMe.Enabled = !(Guid.Equals(LnkOpenGuid) && AppConfig.ProtectOpenItem);
            ChkVisible.PreCheckChanging += TryProtectOpenItem;
            this.AddCtr(originBadge);
            originBadge.BringToFront();
        }

        public bool TryProtectOpenItem()
        {
            if(!ChkVisible.Checked || !Guid.Equals(LnkOpenGuid) || !AppConfig.ProtectOpenItem) return true;
            return AppMessageBox.Show(AppString.Message.PromptIsOpenItem, MessageBoxButtons.YesNo) == DialogResult.Yes;
        }

        public void DeleteMe()
        {
            RegistryEx.DeleteKeyTree(this.RegPath, true);
            RegistryEx.DeleteKeyTree(this.BackupPath);
        }
    }
}
