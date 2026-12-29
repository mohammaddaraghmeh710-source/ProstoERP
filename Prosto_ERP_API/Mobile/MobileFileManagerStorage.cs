using System;
using System.Configuration;
using System.IO;

namespace Prosto_ERP_API.Mobile {
    internal static class MobileFileManagerStorage {
        private static string LegacyStorageRoot {
            get {
                string root=ConfigurationManager.AppSettings["MobileApi.FeedbackStoragePath"];
                if(string.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root)) throw new ConfigurationErrorsException("Configure MobileApi.FileManagerRoot.");
                return Path.GetFullPath(root);
            }
        }
        internal static string FileManagerPath(string area, string reference) {
            if (!System.Text.RegularExpressions.Regex.IsMatch(reference ?? "", @"\AFileManager/" + System.Text.RegularExpressions.Regex.Escape(area) + @"/[0-9a-f]{32}\.[a-z0-9]{1,5}\z")) return null;
            string root = ConfigurationManager.AppSettings["MobileApi.FileManagerRoot"];
            if (string.IsNullOrWhiteSpace(root)) {
                var appData = Directory.GetParent(LegacyStorageRoot);
                if (appData == null || !string.Equals(appData.Name, "App_Data", StringComparison.OrdinalIgnoreCase) || appData.Parent == null)
                    throw new ConfigurationErrorsException("Configure MobileApi.FileManagerRoot.");
                root = Path.Combine(appData.Parent.FullName, "FileManager");
            }
            if (!Path.IsPathRooted(root)) throw new ConfigurationErrorsException("Configure an absolute FileManager root.");
            return Path.Combine(root, area, Path.GetFileName(reference));
        }
    }
}
