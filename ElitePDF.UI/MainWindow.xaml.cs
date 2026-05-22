using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ElitePDF.UI
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private const string MenuTop = "top";
        private const string MenuBottom = "bottom";
        private const string MenuLeft = "left";
        private const string MenuRight = "right";

        public ObservableCollection<PageViewModel> Pages { get; set; } = new ObservableCollection<PageViewModel>();
        public bool HasSelection => Pages.Any(p => p.IsChecked);
        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private Dictionary<string, System.Windows.Media.Brush> pdfColors = new Dictionary<string, System.Windows.Media.Brush>();
        private static readonly System.Windows.Media.Brush[] colorPalette = new System.Windows.Media.Brush[]
        {
            System.Windows.Media.Brushes.Red, System.Windows.Media.Brushes.Green, System.Windows.Media.Brushes.Blue, System.Windows.Media.Brushes.Orange, System.Windows.Media.Brushes.Purple, System.Windows.Media.Brushes.Teal, System.Windows.Media.Brushes.Brown
        };
        private System.Windows.Point _dragStartPoint;
        private int colorIndex = 0;
        private PageViewModel _draggedPage;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            Pages.CollectionChanged += (s, e) => OnPropertyChanged(nameof(HasSelection));
        }

        // Window Drop eventinde dosya ekleme
        private void Window_Drop(object sender, System.Windows.DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(System.Windows.DataFormats.FileDrop);
                foreach (var file in files)
                {
                    if (file.ToLower().EndsWith(".pdf"))
                        AddPdfPagesAsync(file);
                    else if (file.ToLower().EndsWith(".jpg") || file.ToLower().EndsWith(".jpeg") || file.ToLower().EndsWith(".png") || file.ToLower().EndsWith(".bmp") || file.ToLower().EndsWith(".jfif"))
                        Pages.Add(new PageViewModel
                        {
                            DisplayName = System.IO.Path.GetFileName(file),
                            Thumbnail = new BitmapImage(new Uri(file)),
                            SourceFilePath = file,
                            PageNumber = 1,
                            PdfId = file,
                            FrameColor = GetOrAssignColor(file),
                            IsChecked = false
                        });
                }
            }
        }

        private System.Windows.Media.Brush GetOrAssignColor(string pdfId)
        {
            if (!pdfColors.ContainsKey(pdfId))
            {
                pdfColors[pdfId] = colorPalette[colorIndex % colorPalette.Length];
                colorIndex++;
            }
            return pdfColors[pdfId];
        }

        private async void AddPdfPagesAsync(string pdfPath)
        {
            string pdfId = pdfPath;
            System.Windows.Media.Brush frameColor = GetOrAssignColor(pdfId);
            await Task.Run(() =>
            {
                try
                {
                    // File validation
                    if (!File.Exists(pdfPath))
                    {
                        throw new FileNotFoundException($"PDF file not found: {pdfPath}");
                    }

                    // PDFtoImage: FileStream ile aç (Base64 hatası çözümü)
                    using (var fileStream = new FileStream(pdfPath, FileMode.Open, FileAccess.Read))
                    {
                        var images = PDFtoImage.Conversion.ToImages(fileStream);
                        int pageNumber = 1;

                        foreach (var image in images)
                        {
                            // image is SkiaSharp.SKBitmap
                            using (var memStream = new MemoryStream())
                            {
                                // Encode to PNG
                                using (var pngData = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100))
                                {
                                    pngData.SaveTo(memStream);
                                }
                                memStream.Position = 0;

                                using (var bitmap = new Bitmap(memStream))
                                {
                                    var thumb = BitmapToImageSource(bitmap);
                                    int currentPage = pageNumber;

                                    Application.Current.Dispatcher.Invoke(() =>
                                    {
                                        void Page_IsCheckedChanged(object sender, PropertyChangedEventArgs e)
                                        {
                                            if (e.PropertyName == nameof(PageViewModel.IsChecked))
                                                OnPropertyChanged(nameof(HasSelection));
                                        }

                                        var pageVm = new PageViewModel
                                        {
                                            DisplayName = System.IO.Path.GetFileName(pdfPath) + $" (Page {currentPage})",
                                            Thumbnail = thumb,
                                            SourceFilePath = pdfPath,
                                            PageNumber = currentPage,
                                            PdfId = pdfId,
                                            FrameColor = frameColor,
                                            IsChecked = false
                                        };
                                        pageVm.PropertyChanged += Page_IsCheckedChanged;
                                        Pages.Add(pageVm);
                                    });
                                }
                            }
                            image.Dispose();
                            pageNumber++;
                        }
                    }
                }
                catch (FileNotFoundException fnfEx)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        System.Windows.MessageBox.Show(
                            $"File not found:\n{fnfEx.Message}",
                            "File Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    });
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        System.Windows.MessageBox.Show(
                            $"Access denied to file:\n{pdfPath}\n\nDetails: {uaEx.Message}",
                            "Permission Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    });
                }
                catch (ArgumentException argEx)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        System.Windows.MessageBox.Show(
                            $"Invalid file path or character error:\n{pdfPath}\n\nDetails: {argEx.Message}\n\nStack Trace:\n{argEx.StackTrace}",
                            "Character Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    });
                }
                catch (FormatException fmtEx)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        System.Windows.MessageBox.Show(
                            $"Base64 or format error:\n\nFile: {pdfPath}\n\nDetails: {fmtEx.Message}\n\nSolution: PDFtoImage API incompatibility detected. Please contact the developer.",
                            "Format Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    });
                }
                catch (Exception ex)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        System.Windows.MessageBox.Show(
                            $"Error loading PDF:\n\nFile: {pdfPath}\n\nError Type: {ex.GetType().Name}\n\nDetails: {ex.Message}\n\nStack Trace:\n{ex.StackTrace}",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    });
                }
            });
        }

        private BitmapImage BitmapToImageSource(Bitmap bitmap)
        {
            using (var memory = new MemoryStream())
            {
                bitmap.Save(memory, ImageFormat.Png);
                memory.Position = 0;
                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.StreamSource = memory;
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.EndInit();
                bitmapImage.Freeze();
                return bitmapImage;
            }
        }

        private void DeletePage_Click(object sender, RoutedEventArgs e)
        {
            if (PagesListBox.SelectedItem is PageViewModel page)
            {
                Pages.Remove(page);
                OnPropertyChanged(nameof(HasSelection));
            }
        }

        private void DeleteSelectedPages_Click(object sender, RoutedEventArgs e)
        {
            var toDelete = Pages.Where(p => p.IsChecked).ToList();
            if (toDelete.Count == 0)
            {
                System.Windows.MessageBox.Show("Please select at least one page to delete.");
                return;
            }
            if (System.Windows.MessageBox.Show($"{toDelete.Count} page(s) will be deleted. Are you sure?", "Confirmation", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                foreach (var page in toDelete)
                    Pages.Remove(page);
                OnPropertyChanged(nameof(HasSelection));
            }
        }

        private void SaveSelectedAsPdf_Click(object sender, RoutedEventArgs e)
        {
            ShowSavePopup();
        }

        private void ShowSavePopup()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "PDF File|*.pdf",
                FileName = "SelectedPages"
            };
            if (dlg.ShowDialog() == true)
            {
                SaveSelectedPagesAsPdf(dlg.FileName);
            }
        }

        private void SaveSelectedPagesAsPdf(string filePath)
        {
            var selectedPages = Pages.Where(p => p.IsChecked).ToList();
            if (selectedPages.Count == 0)
            {
                System.Windows.MessageBox.Show("Please select at least one page to save as PDF.");
                return;
            }
            try
            {
                using (var outputDoc = new PdfSharp.Pdf.PdfDocument())
                {
                    foreach (var page in selectedPages)
                    {
                        if (page.SourceFilePath.ToLower().EndsWith(".pdf"))
                        {
                            using (var inputDoc = PdfSharp.Pdf.IO.PdfReader.Open(page.SourceFilePath, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
                            {
                                if (page.PageNumber - 1 < inputDoc.PageCount)
                                {
                                    outputDoc.AddPage(inputDoc.Pages[page.PageNumber - 1]);
                                }
                            }
                        }
                        else // if image
                        {
                            var pdfPage = outputDoc.AddPage();
                            using (var xgr = PdfSharp.Drawing.XGraphics.FromPdfPage(pdfPage))
                            using (var img = PdfSharp.Drawing.XImage.FromFile(page.SourceFilePath))
                            {
                                double width = img.PixelWidth * 72.0 / img.HorizontalResolution;
                                double height = img.PixelHeight * 72.0 / img.VerticalResolution;
                                double x = (pdfPage.Width - width) / 2;
                                double y = (pdfPage.Height - height) / 2;
                                xgr.DrawImage(img, x, y, width, height);
                            }
                        }
                    }
                    outputDoc.Save(filePath);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Error occurred while saving PDF: " + ex.Message);
            }
        }

        // ListBox KeyDown: Ctrl+A, Delete, Ctrl+S
        private void PagesListBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.A && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                foreach (var page in Pages)
                    page.IsChecked = true;
                OnPropertyChanged(nameof(HasSelection));
                e.Handled = true;
            }
            else if (e.Key == Key.Delete)
            {
                DeleteSelectedPages_Click(sender, e);
                e.Handled = true;
            }
            else if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                ShowSavePopup();
                e.Handled = true;
            }
        }

        // Ana pencere KeyDown: Ctrl+A, Ctrl+S (her yerde çalışsın)
        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.A && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                foreach (var page in Pages)
                    page.IsChecked = true;
                OnPropertyChanged(nameof(HasSelection));
                e.Handled = true;
            }
            else if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                ShowSavePopup();
                e.Handled = true;
            }
        }

        private void Window_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else
                e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "PDF and Images|*.pdf;*.jpg;*.jpeg;*.png;*.bmp;*.jfif",
                Multiselect = true
            };
            if (dlg.ShowDialog() == true)
            {
                foreach (var file in dlg.FileNames)
                {
                    if (file.ToLower().EndsWith(".pdf"))
                        AddPdfPagesAsync(file);
                    else if (file.ToLower().EndsWith(".jpg") || file.ToLower().EndsWith(".jpeg") || file.ToLower().EndsWith(".png") || file.ToLower().EndsWith(".bmp") || file.ToLower().EndsWith(".jfif"))
                        Pages.Add(new PageViewModel
                        {
                            DisplayName = System.IO.Path.GetFileName(file),
                            Thumbnail = new BitmapImage(new Uri(file)),
                            SourceFilePath = file,
                            PageNumber = 1,
                            PdfId = file,
                            FrameColor = GetOrAssignColor(file),
                            IsChecked = false
                        });
                }
            }
        }

        private void SelectAllInFileMenu_Click(object sender, RoutedEventArgs e)
        {
            if (PagesListBox.SelectedItem is PageViewModel page)
                SelectAllPagesInFile(page.SourceFilePath);
        }

        private void SelectAllPages_Click(object sender, RoutedEventArgs e)
        {
            foreach (var page in Pages)
                page.IsChecked = true;
            OnPropertyChanged(nameof(HasSelection));
        }

        private void SelectAllPagesInFile(string filePath)
        {
            foreach (var page in Pages.Where(p => p.SourceFilePath == filePath))
                page.IsChecked = true;
            OnPropertyChanged(nameof(HasSelection));
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            SetThemeBySystem();
        }

        private void SetThemeBySystem()
        {
            bool isDark = IsSystemInDarkMode();
            SetTheme(isDark ? "Dark" : "Light");
        }

        private bool IsSystemInDarkMode()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"))
                {
                    if (key != null)
                    {
                        object value = key.GetValue("AppsUseLightTheme");
                        if (value != null && value is int intValue)
                            return intValue == 0; // 0: dark, 1: light
                    }
                }
            }
            catch { }
            return false;
        }

        private void SetTheme(string theme)
        {
            if (theme == "Dark")
            {
                this.Background = System.Windows.Media.Brushes.Black;
                Foreground = System.Windows.Media.Brushes.White;
                LightThemeButton.Visibility = Visibility.Visible;
                DarkThemeButton.Visibility = Visibility.Collapsed;
                PagesListBox.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(170, 0, 0, 0));
                PagesListBox.Foreground = System.Windows.Media.Brushes.White;
                foreach (var item in PagesListBox.Items)
                {
                    var container = PagesListBox.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                    if (container != null)
                    {
                        var textBlock = FindVisualChild<TextBlock>(container);
                        if (textBlock != null)
                            textBlock.Background = System.Windows.Media.Brushes.Black;
                    }
                }
            }
            else
            {
                SetThemeBackground("logo_light.jpg");
                Foreground = System.Windows.Media.Brushes.Black;
                LightThemeButton.Visibility = Visibility.Collapsed;
                DarkThemeButton.Visibility = Visibility.Visible;
                PagesListBox.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(170, 255, 255, 255));
                PagesListBox.Foreground = System.Windows.Media.Brushes.Black;
                foreach (var item in PagesListBox.Items)
                {
                    var container = PagesListBox.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                    if (container != null)
                    {
                        var textBlock = FindVisualChild<TextBlock>(container);
                        if (textBlock != null)
                            textBlock.Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(170, 255, 255, 255));
                    }
                }
            }
        }

        private void SetThemeBackground(string fileName)
        {
            try
            {
                BitmapImage image = null;

                try
                {
                    // Project'te Resource olarak eklenen dosyalar için
                    image = new BitmapImage(new Uri($"pack://application:,,,/{fileName}", UriKind.Absolute));
                }
                catch
                {
                    // Çıktı klasöründeki dosyalar için fallback
                    var absolutePath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
                    if (File.Exists(absolutePath))
                    {
                        image = new BitmapImage(new Uri(absolutePath, UriKind.Absolute));
                    }
                }

                if (image != null)
                {
                    this.Background = new ImageBrush(image)
                    {
                        Stretch = Stretch.UniformToFill,
                        Opacity = 1.0
                    };
                    return;
                }
            }
            catch
            {
            }

            this.Background = System.Windows.Media.Brushes.White;
        }

        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T tChild)
                    return tChild;
                var result = FindVisualChild<T>(child);
                if (result != null)
                    return result;
            }
            return null;
        }

        private void SetLightTheme_Click(object sender, RoutedEventArgs e)
        {
            SetTheme("Light");
        }

        private void SetDarkTheme_Click(object sender, RoutedEventArgs e)
        {
            SetTheme("Dark");
        }

        private void MenuPositionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedTag = (MenuPositionComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? MenuTop;

            switch (selectedTag)
            {
                case MenuBottom:
                    DockPanel.SetDock(MenuBarPanel, Dock.Bottom);
                    MenuBarPanel.Orientation = Orientation.Horizontal;
                    MenuBarPanel.HorizontalAlignment = HorizontalAlignment.Center;
                    break;

                case MenuLeft:
                    DockPanel.SetDock(MenuBarPanel, Dock.Left);
                    MenuBarPanel.Orientation = Orientation.Vertical;
                    MenuBarPanel.HorizontalAlignment = HorizontalAlignment.Left;
                    break;

                case MenuRight:
                    DockPanel.SetDock(MenuBarPanel, Dock.Right);
                    MenuBarPanel.Orientation = Orientation.Vertical;
                    MenuBarPanel.HorizontalAlignment = HorizontalAlignment.Right;
                    break;

                case MenuTop:
                default:
                    DockPanel.SetDock(MenuBarPanel, Dock.Top);
                    MenuBarPanel.Orientation = Orientation.Horizontal;
                    MenuBarPanel.HorizontalAlignment = HorizontalAlignment.Center;
                    break;
            }
        }
    }
}
