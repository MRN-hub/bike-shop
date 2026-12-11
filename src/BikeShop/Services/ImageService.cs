using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BikeShop.Services;

/// <summary>Загрузка, уменьшение и удаление фотографий товаров.</summary>
public static class ImageService
{
    public const int MaxWidth = 300;
    public const int MaxHeight = 200;

    private const string ProductImagesFolder = "Images\\Products";
    private const string PlaceholderUri = "pack://application:,,,/Resources/picture.png";

    private static string ProductImagesDirectory =>
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ProductImagesFolder);

    /// <summary>Фото товара; при отсутствии или ошибке чтения возвращается заглушка picture.png.</summary>
    public static ImageSource LoadImage(string? relativePath)
    {
        if (!string.IsNullOrWhiteSpace(relativePath))
        {
            var fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
            if (File.Exists(fullPath))
            {
                try
                {
                    return LoadFromFile(fullPath);
                }
                catch (Exception)
                {
                    // Повреждённый файл не должен ронять приложение — показываем заглушку.
                }
            }
        }

        return new BitmapImage(new Uri(PlaceholderUri, UriKind.Absolute));
    }

    /// <summary>
    /// Копирует выбранное изображение в папку приложения, уменьшая его до 300x200 (с сохранением пропорций).
    /// Возвращает относительный путь для записи в БД.
    /// </summary>
    public static string SaveProductImage(string sourcePath)
    {
        var source = LoadFromFile(sourcePath);

        BitmapSource result = source;
        if (source.PixelWidth > MaxWidth || source.PixelHeight > MaxHeight)
        {
            var scale = Math.Min((double)MaxWidth / source.PixelWidth, (double)MaxHeight / source.PixelHeight);
            result = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        }

        Directory.CreateDirectory(ProductImagesDirectory);
        var fileName = Guid.NewGuid().ToString("N") + ".png";
        var fullPath = Path.Combine(ProductImagesDirectory, fileName);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(result));
        using (var stream = File.Create(fullPath))
        {
            encoder.Save(stream);
        }

        return Path.Combine(ProductImagesFolder, fileName);
    }

    /// <summary>Удаляет файл фото из папки приложения (только из каталога Images\Products).</summary>
    public static void DeleteProductImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        var fullPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath));
        var allowedRoot = Path.GetFullPath(ProductImagesDirectory) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException)
        {
            // Файл занят другим процессом: запись в БД важнее, лишний файл не критичен.
        }
    }

    // CacheOption.OnLoad читает файл целиком и сразу освобождает его — иначе файл нельзя будет удалить.
    private static BitmapImage LoadFromFile(string fullPath)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(fullPath, UriKind.Absolute);
        image.EndInit();
        image.Freeze();
        return image;
    }
}
