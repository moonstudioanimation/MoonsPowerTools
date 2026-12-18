using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Moon_s_PowerTools
{
    public partial class imgClipboardDetection : Form
    {
        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attr,
            ref int attrValue,
            int attrSize
        );

        private const int DWMWA_SYSTEMBACKDROP_TYPE = 38;

        private const int DWMSBT_AUTO = 0;
        private const int DWMSBT_NONE = 1;
        private const int DWMSBT_MAINWINDOW = 2;
        private const int DWMSBT_TRANSIENTWINDOW = 3;
        private const int DWMSBT_TABBEDWINDOW = 4;

        Image image;
        string clipboardImageFormat;

        private void EnableAcrylic()
        {
            int backdropType = DWMSBT_TRANSIENTWINDOW;

            DwmSetWindowAttribute(
                this.Handle,
                DWMWA_SYSTEMBACKDROP_TYPE,
                ref backdropType,
                sizeof(int)
            );
        }

        public imgClipboardDetection()
        {
            InitializeComponent();

            if (!Clipboard.ContainsImage())
            {
                MessageBox.Show("No image found in clipboard.");
                closeButton.PerformClick();
                return;
            }

            image = Clipboard.GetImage();

            Console.WriteLine($"Image Format: {image.RawFormat}");

            if (image.RawFormat.Equals(ImageFormat.Png))
            {
                clipboardImageFormat = "PNG";
                detectedFormatLabel.Text = "Detected image format: PNG";
            }
            else if (image.RawFormat.Equals(ImageFormat.Jpeg))
            {
                clipboardImageFormat = "JPEG";
                detectedFormatLabel.Text = "Detected image format: JPEG";
            }
            else if (image.RawFormat.Equals(ImageFormat.Bmp))
            {
                clipboardImageFormat = "BMP";
                detectedFormatLabel.Text = "Detected image format: BMP";
            }
            else if (image.RawFormat.Equals(ImageFormat.MemoryBmp))
            {
                clipboardImageFormat = "BMP";
                detectedFormatLabel.Text = "Detected image format: BMP (memory)";
            }
            else if (image.RawFormat.Equals(ImageFormat.Gif))
            {
                clipboardImageFormat = "GIF";
                detectedFormatLabel.Text = "Detected image format: GIF";
            }
            else if (image.RawFormat.Equals(ImageFormat.Exif))
            {
                clipboardImageFormat = "EXIF";
                detectedFormatLabel.Text = "Detected image format: EXIF";
            }
            else if (image.RawFormat.Equals(ImageFormat.Tiff))
            {
                clipboardImageFormat = "TIFF";
                detectedFormatLabel.Text = "Detected image format: TIFF";
            }
            else
            {
                detectedFormatLabel.Text = "Detected image format: Unknown";
            }
        }

        private void imgClipboardDetection_Load(object sender, EventArgs e)
        {
            EnableAcrylic();
        }

        private void closeButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (Directory.Exists(Path.Combine(Application.StartupPath, "\\temp\\")))
                {
                    Directory.Delete(Path.Combine(Application.StartupPath, "\\temp\\"), true);
                }
            }
            catch(Exception error)
            {
                MessageBox.Show("Error deleting the temp clipboard image preview folder: "+error.Message);
                return;
            }
            Close();
        }

        private void saveButton_Click(object sender, EventArgs e)
        {
            if (!(clipboardImageFormat == ""))
            {
                saveFileDialog.Filter = $"{clipboardImageFormat} Image Format|*.{clipboardImageFormat}|Any Format|*.*";
            }
            else
            {
                MessageBox.Show("The image from the clipboard could not get it's image format, You'll have to specify it yourself.");
                saveFileDialog.Filter = $"Any Format|*.*";
            }
            saveFileDialog.ShowDialog();
        }

        private void viewCurrentSavedClipboardImageButton_Click(object sender, EventArgs e)
        {
            if (!(clipboardImageFormat == ""))
            {
                String tempPath = Path.Combine(Application.StartupPath, $"\\temp\\tmpImgPreview.{clipboardImageFormat}");
                try
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        image.Save(ms, ImageFormat.Png);
                        byte[] imageBytes = ms.ToArray();
                        if (!Directory.Exists(Path.Combine(Application.StartupPath, "\\temp\\")))
                        {
                            Directory.CreateDirectory(Path.Combine(Application.StartupPath, "\\temp\\"));
                        }
                        File.WriteAllBytes(tempPath, imageBytes);
                        Console.WriteLine($"Image bytes: {imageBytes.Length}");
                        Process.Start(tempPath);
                    }
                }
                catch (Exception error)
                {
                    Console.WriteLine($"Error while converting a clipboard image into an actual file: {error.Message}");
                }
            }
            else
            {
                MessageBox.Show("Cannot preview the image, If the image doesn't know it's format.");
            }
        }

        private void saveFileDialog_FileOk(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    image.Save(ms, ImageFormat.Png);
                    byte[] imageBytes = ms.ToArray();
                    File.WriteAllBytes(saveFileDialog.FileName, imageBytes);
                    Console.WriteLine($"Image bytes: {imageBytes.Length}");
                }
            }
            catch (Exception error)
            {
                Console.WriteLine($"Error while converting a clipboard image into an actual file: {error.Message}");
            }

            try
            {
                if (Directory.Exists(Path.Combine(Application.StartupPath, "\\temp\\")))
                {
                    Directory.Delete(Path.Combine(Application.StartupPath, "\\temp\\"), true);
                }
            }
            catch (Exception error)
            {
                MessageBox.Show("Error deleting the temp clipboard image preview folder: " + error.Message);
                return;
            }
            this.Close();
        }
    }
}
