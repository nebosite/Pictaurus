using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Pictaurus
{
    internal partial class SettingsForm : Form
    {
        readonly ISettingsStore _settings;
        readonly List<string> _folders;

        public SettingsForm(ISettingsStore settings)
        {
            InitializeComponent();
            _settings = settings;
            _folders = new List<string>(settings.LoadFolders());
            listBoxFolders.DataSource = _folders;
        }

        private void buttonOK_Click(object sender, EventArgs e)
        {
            _settings.SaveFolders(_folders);
            Close();
        }

        private void SettingsForm_Load(object sender, EventArgs e)
        {

        }

        private void buttonDeleteFolder_Click(object sender, EventArgs e)
        {
            int index = listBoxFolders.SelectedIndex;
            if (index < 0 || index >= _folders.Count) return;
            _folders.RemoveAt(index);
            RefreshFolderListBox();
        }

        private void RefreshFolderListBox()
        {
            listBoxFolders.DataSource = null;
            listBoxFolders.DataSource = _folders;
            listBoxFolders.Invalidate();   
        }

        string lastDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);

        private void buttonAddFolder_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog picker = new FolderBrowserDialog();
            picker.SelectedPath = lastDirectory;
            
            DialogResult result = picker.ShowDialog();
            if (result == System.Windows.Forms.DialogResult.OK)
            {
                _folders.Add(picker.SelectedPath);
                lastDirectory = picker.SelectedPath;
                RefreshFolderListBox();
            }

        }

        private void buttonCancel_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
