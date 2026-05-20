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
    }
}
