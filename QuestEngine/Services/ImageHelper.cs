using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Controls;

namespace QuestEngine.Services
{
    public static class ImageHelper
    {
        public static Bitmap? LoadFromDisk(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
            string absolutePath = Path.Combine(baseDirectory, path);

            if (!File.Exists(absolutePath))
            {
                return null;
            }

            try
            {
                Bitmap background = new Bitmap(absolutePath);
                return background;
            }

            catch
            {
                return null;
            }
        }

        public static string? CopyImageToAssets(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }

                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string assetsDir = Path.Combine(baseDir, "Assets");

                if (!Directory.Exists(assetsDir))
                {
                    Directory.CreateDirectory(assetsDir);
                }

                string extension = Path.GetExtension(path);
                string newFileName = "bg_" + DateTime.Now.Ticks + extension;
                string destinationPath = Path.Combine(assetsDir, newFileName);

                File.Copy(path, destinationPath, true);

                return $"Assets/{newFileName}";
            }

            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка копирования: {ex.Message}");
                return null;
            }
        }
    }
}
