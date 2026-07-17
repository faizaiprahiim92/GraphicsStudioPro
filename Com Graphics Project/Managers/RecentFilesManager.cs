using System;
using System.Collections.Generic;
using System.IO;

namespace Com_Graphics_Project.Managers
{
    public class RecentFilesManager
    {
        private readonly List<string> _recentFiles;
        private readonly string _recentFilePath;
        private const int MaxFiles = 10;

        public event EventHandler RecentFilesChanged;

        public RecentFilesManager()
        {
            _recentFiles = new List<string>();
            _recentFilePath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                + "\\GraphicsStudioPro\\recent.txt";
        }

        public void AddFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;

            _recentFiles.Remove(path);
            _recentFiles.Insert(0, path);

            while (_recentFiles.Count > MaxFiles)
                _recentFiles.RemoveAt(_recentFiles.Count - 1);

            Save();
            RecentFilesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void RemoveFile(string path)
        {
            if (_recentFiles.Remove(path))
            {
                Save();
                RecentFilesChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public List<string> GetRecentFiles()
        {
            return new List<string>(_recentFiles);
        }

        public void Clear()
        {
            _recentFiles.Clear();
            Save();
            RecentFilesChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Load()
        {
            _recentFiles.Clear();

            if (!File.Exists(_recentFilePath)) return;

            var lines = File.ReadAllLines(_recentFilePath);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (_recentFiles.Contains(line)) continue;

                _recentFiles.Add(line);
                if (_recentFiles.Count >= MaxFiles) break;
            }
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(_recentFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllLines(_recentFilePath, _recentFiles);
        }
    }
}
