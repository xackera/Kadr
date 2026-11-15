using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Kadr.App.Localization;

namespace Kadr.Tools.UiShots;

/// <summary>
/// Рисует окна Kadr в PNG без экрана: XAML берётся из исходников, разбирается XamlReader
/// и рисуется в RenderTargetBitmap. Привязок к модели нет, поэтому видно именно подписи —
/// то, что меняется при переводе. Вкладки настроек снимаются по очереди.
/// </summary>
internal static class Program
{
    // bin\Release\<tfm> внутри tools\i18n\UiShots — до корня репозитория шесть уровней вверх.
    private const string Repo = @"..\..\..\..\..\..";

    [STAThread]
    private static int Main(string[] args)
    {
        var language = args.Length > 0 ? args[0] : "ru";
        var outDir = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "kadr-ui");
        Directory.CreateDirectory(outDir);

        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Repo));
        var app = new Application();
        app.Resources.MergedDictionaries.Add(LoadTheme(root));
        app.Resources["BoolToVisibility"] = new Kadr.App.BoolToVisibilityConverter();

        Loc.Apply(language);

        var made = new List<string>();
        made.AddRange(ShootSettings(root, outDir, language));
        made.Add(Shoot(root, @"src\Kadr.App\Views\UpdateWindow.xaml", outDir, $"update-{language}.png", 600, 520));

        foreach (var file in made)
            if (file is not null) Console.WriteLine(file);
        return 0;
    }

    private static ResourceDictionary LoadTheme(string root)
    {
        var xaml = File.ReadAllText(Path.Combine(root, @"src\Kadr.App\Themes\Kadr.xaml"));
        return (ResourceDictionary)XamlReader.Parse(xaml);
    }

    /// <summary>Снимает каждую вкладку настроек отдельным файлом.</summary>
    private static IEnumerable<string> ShootSettings(string root, string outDir, string language)
    {
        var window = (Window)Parse(root, @"src\Kadr.App\Views\SettingsWindow.xaml");
        var tabs = (TabControl)window.Content;
        var files = new List<string>();
        for (var i = 0; i < tabs.Items.Count; i++)
        {
            tabs.SelectedIndex = i;
            var file = Path.Combine(outDir, $"settings-{i}-{language}.png");
            Render(window, 960, 660, file);
            files.Add(file);
        }
        return files;
    }

    private static string Shoot(string root, string relative, string outDir, string name, int width, int height)
    {
        var window = (Window)Parse(root, relative);
        var file = Path.Combine(outDir, name);
        Render(window, width, height, file);
        return file;
    }

    /// <summary>
    /// Разбирает XAML окна: убирает x:Class и обработчики (кода за разметкой здесь нет)
    /// и дописывает имя сборки к своим пространствам имён, иначе типы не найдутся.
    /// </summary>
    private static object Parse(string root, string relative)
    {
        var xaml = File.ReadAllText(Path.Combine(root, relative));
        xaml = Regex.Replace(xaml, "\\s+x:Class=\"[^\"]*\"", "");
        xaml = Regex.Replace(xaml, "\\s+(Click|Checked|Unchecked|DragDelta|SelectionChanged)=\"[^\"]*\"", "");
        xaml = Regex.Replace(xaml, "\\s+d:DataContext=\"[^\"]*\"", "");
        // Ресурсы приложения (иконки, логотип) лежат в сборке Kadr: дописываем её в pack-адрес.
        xaml = xaml.Replace("pack://application:,,,/Assets/", "pack://application:,,,/Kadr;component/Assets/");
        xaml = Regex.Replace(xaml, "clr-namespace:(Kadr\\.App(\\.[A-Za-z]+)*)\"", "clr-namespace:$1;assembly=Kadr\"");
        return XamlReader.Parse(xaml);
    }

    private static void Render(Window window, int width, int height, string file)
    {
        window.Width = width;
        window.Height = height;
        var root = (FrameworkElement)window.Content;
        root.Measure(new Size(width, height));
        root.Arrange(new Rect(0, 0, width, height));
        root.UpdateLayout();

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
            context.DrawRectangle(new VisualBrush(root), null, new Rect(0, 0, width, height));
        }

        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(file);
        encoder.Save(stream);
    }
}
