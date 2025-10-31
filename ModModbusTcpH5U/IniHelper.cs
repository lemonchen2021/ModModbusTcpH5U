using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ModModbusTcpH5U
{
  
    /// <summary>
    /// INI文件操作帮助类
    /// </summary>
    public static class IniHelper
    {
        #region Windows API声明
        /// <summary>
        /// 写入INI文件
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="value">值</param>
        /// <param name="filePath">INI文件路径</param>
        /// <returns>是否写入成功</returns>
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern int WritePrivateProfileString(
            string section,
            string key,
            string value,
            string filePath);

        /// <summary>
        /// 读取INI文件
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <param name="buffer">缓冲区</param>
        /// <param name="bufferSize">缓冲区大小</param>
        /// <param name="filePath">INI文件路径</param>
        /// <returns>读取到的字节数</returns>
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern int GetPrivateProfileString(
            string section,
            string key,
            string defaultValue,
            StringBuilder buffer,
            int bufferSize,
            string filePath);

        /// <summary>
        /// 获取所有节名
        /// </summary>
        /// <param name="buffer">缓冲区</param>
        /// <param name="bufferSize">缓冲区大小</param>
        /// <param name="filePath">INI文件路径</param>
        /// <returns>读取到的字节数</returns>
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern int GetPrivateProfileSectionNames(
            byte[] buffer,
            int bufferSize,
            string filePath);

        /// <summary>
        /// 获取指定节下的所有键值对
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="buffer">缓冲区</param>
        /// <param name="bufferSize">缓冲区大小</param>
        /// <param name="filePath">INI文件路径</param>
        /// <returns>读取到的字节数</returns>
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern int GetPrivateProfileSection(
            string section,
            byte[] buffer,
            int bufferSize,
            string filePath);
        #endregion

        #region 基础读写方法
        /// <summary>
        /// 读取字符串
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>读取到的值</returns>
        public static string ReadString(string filePath, string section, string key, string defaultValue = "")
        {
            if (!File.Exists(filePath))
                return defaultValue;

            var buffer = new StringBuilder(1024);
            GetPrivateProfileString(section, key, defaultValue, buffer, buffer.Capacity, filePath);
            return buffer.ToString();
        }
        /// <summary>
        /// 读取INI文件中所有的节名
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <returns>节名列表（若文件不存在或无节名，返回空列表）</returns>
        public static List<string> ReadSectionNames(string filePath)
        {
            var sectionNames = new List<string>();

            // 检查文件是否存在
            if (!File.Exists(filePath))
                return sectionNames;

            // 定义缓冲区（初始大小4096字节，可根据实际需求调整）
            const int initialBufferSize = 4096;
            byte[] buffer = new byte[initialBufferSize];

            // 调用API获取节名（返回实际读取的字节数）
            int bytesRead = GetPrivateProfileSectionNames(buffer, buffer.Length, filePath);

            // 处理缓冲区结果：
            // 1. 若读取字节数为0，说明无节名
            // 2. 若读取字节数等于缓冲区大小-2，说明缓冲区不足（可扩展缓冲区重试，此处简化处理）
            if (bytesRead <= 0 || bytesRead >= initialBufferSize - 1)
                return sectionNames;

            // 将字节数组转换为字符串（INI默认使用ANSI编码，对应Encoding.Default）
            string sectionsRaw = Encoding.Default.GetString(buffer, 0, bytesRead);

            // 节名以空字符（\0）分隔，分割后过滤空项
            string[] sections = sectionsRaw.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);

            sectionNames.AddRange(sections);
            return sectionNames;
        }
        /// <summary>
        /// 写入字符串
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="value">值</param>
        public static void WriteString(string filePath, string section, string key, string value)
        {
            // 确保目录存在
            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            WritePrivateProfileString(section, key, value, filePath);
        }
        #endregion

        #region 扩展类型读写
        /// <summary>
        /// 读取整数
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>读取到的整数</returns>
        public static int ReadInt32(string filePath, string section, string key, int defaultValue = 0)
        {
            var value = ReadString(filePath, section, key, defaultValue.ToString());
            return int.TryParse(value, out int result) ? result : defaultValue;
        }

        /// <summary>
        /// 写入整数
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="value">值</param>
        public static void WriteInt32(string filePath, string section, string key, int value)
        {
            WriteString(filePath, section, key, value.ToString());
        }

        /// <summary>
        /// 读取布尔值
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="defaultValue">默认值</param>
        /// <returns>读取到的布尔值</returns>
        public static bool ReadBoolean(string filePath, string section, string key, bool defaultValue = false)
        {
            var value = ReadString(filePath, section, key, defaultValue.ToString().ToLower());
            return bool.TryParse(value, out bool result) ? result : defaultValue;
        }

        /// <summary>
        /// 写入布尔值
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="value">值</param>
        public static void WriteBoolean(string filePath, string section, string key, bool value)
        {
            WriteString(filePath, section, key, value.ToString().ToLower());
        }
        #endregion

        #region 节和键管理
        /// <summary>
        /// 获取所有节名
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <returns>节名列表</returns>
        public static List<string> GetAllSections(string filePath)
        {
            var result = new List<string>();
            if (!File.Exists(filePath))
                return result;

            // 初始缓冲区大小
            const int bufferSize = 4096;
            var buffer = new byte[bufferSize];
            var bytesRead = GetPrivateProfileSectionNames(buffer, bufferSize, filePath);

            // 检查缓冲区是否足够
            if (bytesRead == 0 || bytesRead == bufferSize - 2)
                return result;

            // 转换为字符串并分割
            var sections = Encoding.Default.GetString(buffer, 0, bytesRead).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            result.AddRange(sections);
            return result;
        }

        /// <summary>
        /// 获取指定节下的所有键值对
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <returns>键值对字典</returns>
        public static Dictionary<string, string> GetAllKeys(string filePath, string section)
        {
            var result = new Dictionary<string, string>();
            if (!File.Exists(filePath))
                return result;

            const int bufferSize = 4096;
            var buffer = new byte[bufferSize];
            var bytesRead = GetPrivateProfileSection(section, buffer, bufferSize, filePath);

            if (bytesRead == 0 || bytesRead == bufferSize - 2)
                return result;

            var keyValues = Encoding.Default.GetString(buffer, 0, bytesRead).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var keyValue in keyValues)
            {
                var parts = keyValue.Split(new[] { '=' }, 2);
                if (parts.Length == 2)
                {
                    result[parts[0]] = parts[1];
                }
            }
            return result;
        }

        /// <summary>
        /// 删除指定键
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        public static void DeleteKey(string filePath, string section, string key)
        {
            if (File.Exists(filePath))
            {
                WritePrivateProfileString(section, key, null, filePath);
            }
        }

        /// <summary>
        /// 删除指定节
        /// </summary>
        /// <param name="filePath">INI文件路径</param>
        /// <param name="section">节名</param>
        public static void DeleteSection(string filePath, string section)
        {
            if (File.Exists(filePath))
            {
                WritePrivateProfileString(section, null, null, filePath);
            }
        }
        #endregion
    }
}
