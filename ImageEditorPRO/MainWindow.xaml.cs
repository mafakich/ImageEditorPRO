using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageEditorPro
{
    public partial class MainWindow : Window
    {
        private BitmapImage originalImage;
        private WriteableBitmap processedBitmap;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void LoadButton_Click(object sender, RoutedEventArgs e)
        {
            var open = new OpenFileDialog();
            open.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";
            if (open.ShowDialog() == true)
            {
                originalImage = new BitmapImage(new Uri(open.FileName));
                originalImage.CacheOption = BitmapCacheOption.OnLoad;

                Preview.Source = originalImage;
                SaveButton.IsEnabled = true;
                ApplyProcessing();
            }
        }

        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => ApplyProcessing();
        private void Slider_ValueChanged(object sender, RoutedEventArgs e) => ApplyProcessing();

        private void ApplyProcessing()
        {
            if (originalImage == null) return;

            double scale = SizeSlider.Value;
            int newWidth = (int)Math.Max(1, originalImage.PixelWidth * scale);
            int newHeight = (int)Math.Max(1, originalImage.PixelHeight * scale);

            var scaledBitmap = new TransformedBitmap(originalImage, new ScaleTransform(scale, scale));

            int stride = newWidth * 4;
            byte[] pixels = new byte[newHeight * stride];
            scaledBitmap.CopyPixels(new Int32Rect(0, 0, newWidth, newHeight), pixels, stride, 0);

            double contrast = ContrastSlider.Value;
            double saturation = SaturationSlider.Value;
            double sepiaIntensity = SepiaSlider.Value;

            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte b = pixels[i];
                byte g = pixels[i + 1];
                byte r = pixels[i + 2];

                r = Clamp((r - 128) * contrast + 128);
                g = Clamp((g - 128) * contrast + 128);
                b = Clamp((b - 128) * contrast + 128);

                double gray = 0.3 * r + 0.59 * g + 0.11 * b;
                r = Clamp(gray + (r - gray) * saturation);
                g = Clamp(gray + (g - gray) * saturation);
                b = Clamp(gray + (b - gray) * saturation);

                if (sepiaIntensity > 0)
                {
                    double sepiaR = r * 0.393 + g * 0.769 + b * 0.189;
                    double sepiaG = r * 0.349 + g * 0.686 + b * 0.168;
                    double sepiaB = r * 0.272 + g * 0.534 + b * 0.131;

                    r = Clamp(r + (sepiaR - r) * sepiaIntensity);
                    g = Clamp(g + (sepiaG - g) * sepiaIntensity);
                    b = Clamp(b + (sepiaB - b) * sepiaIntensity);
                }

                pixels[i] = b;
                pixels[i + 1] = g;
                pixels[i + 2] = r;
            }

            processedBitmap = new WriteableBitmap(newWidth, newHeight, 96, 96, PixelFormats.Bgr32, null);
            processedBitmap.WritePixels(new Int32Rect(0, 0, newWidth, newHeight), pixels, stride, 0);
            Preview.Source = processedBitmap;
        }

        private byte Clamp(double value) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(value)));

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (processedBitmap == null) return;

            var save = new SaveFileDialog();
            save.Filter = "PNG Image|*.png";
            if (save.ShowDialog() == true)
            {
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(processedBitmap));
                using (var file = File.OpenWrite(save.FileName))
                    encoder.Save(file);

                MessageBox.Show("Изображение сохранено!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}