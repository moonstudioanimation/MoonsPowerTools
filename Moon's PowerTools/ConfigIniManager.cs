using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Moon_s_PowerTools
{
    class ConfigIniManager
    {
        private readonly string path;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern long WritePrivateProfileString(
            string section,
            string key,
            string value,
            string filePath
        );

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetPrivateProfileString(
            string section,
            string key,
            string defaultValue,
            StringBuilder returnValue,
            int size,
            string filePath
        );

        public ConfigIniManager(string filePath)
        {
            path = filePath;

            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "");
            }
        }

        public void Write(string section, string key, string value)
        {
            WritePrivateProfileString(section, key, value, path);
        }

        public string Read(string section, string key, string defaultValue = "")
        {
            StringBuilder result = new StringBuilder(255);

            GetPrivateProfileString(
                section,
                key,
                defaultValue,
                result,
                result.Capacity,
                path
            );

            return result.ToString();
        }

        public int ReadInt(string section, string key, int defaultValue = 0)
        {
            int result;

            if (int.TryParse(Read(section, key), out result))
                return result;

            return defaultValue;
        }

        public bool ReadBool(string section, string key, bool defaultValue = false)
        {
            bool result;

            if (bool.TryParse(Read(section, key), out result))
                return result;

            return defaultValue;
        }
    }
}
