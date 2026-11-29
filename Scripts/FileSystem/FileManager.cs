using System;
using System.IO;
using UnityEngine;


namespace ThiccTapeman.FileSystem
{
    public static class FileManager
    {
        /// <summary>
        /// Saves the file data to a file in the application data folder.
        /// </summary>
        /// <param name="fileData">The file data</param>
        /// <param name="fileName">The file name</param>
        /// <param name="location">The location inside AppData</param>
        public static void SaveToFile(FileData fileData, string fileName, string location)
        {
            if (fileData == null)
            {
                throw new ArgumentNullException(nameof(fileData));
            }

            string data = fileData.GetSaveableString();
            string file = GetFilePath(fileName, location);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            System.IO.File.WriteAllText(file, data);
        }

        /// <summary>
        /// Loads a file containing the saved state of its objects.
        /// Returns null if the file is missing.
        /// </summary>
        public static FileData LoadFromFile(string filename, string location)
        {
            return LoadFromFile<FileData>(filename, location);
        }

        /// <summary>
        /// Loads data and calls its Load hook. Returns null if the file is missing.
        /// </summary>
        public static T LoadFromFile<T>(string filename, string location) where T : FileData, new()
        {
            string file = GetFilePath(filename, location);

            if (!System.IO.File.Exists(file))
            {
                return default(T);
            }

            string data = System.IO.File.ReadAllText(file);

            T obj = JsonUtility.FromJson<T>(data);
            obj?.ValidateObjectIds();
            obj?.Load();

            return obj;
        }

        public static void DeleteFile(string filename, string location)
        {
            string file = GetFilePath(filename, location);

            if (System.IO.File.Exists(file))
            {
                System.IO.File.Delete(file);
            }
        }

        private static string GetFilePath(string filename, string location)
        {
            string appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appdata, location, filename);
        }
    }
}
