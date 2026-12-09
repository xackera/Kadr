using WixToolset.Dtf.WindowsInstaller;

namespace Kadr.Installer.EmbedLanguages;

/// <summary>
/// Вкладывает языковые трансформы в базовый MSI, чтобы одного файла хватало на все языки окна установки.
///
/// Windows Installer выбирает язык сам: если в пакете есть трансформа с кодом языка системы,
/// применяется она, иначе остаётся базовый язык пакета. Поэтому базой идёт английский — он же
/// достаётся всем, для кого перевода нет. Принудительный выбор остаётся за командной строкой:
/// msiexec /i Kadr.msi TRANSFORMS=":1049"
///
/// Запуск: EmbedLanguages base.msi 1049=ru.msi [2052=zh.msi ...]
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Нужно: EmbedLanguages <базовый.msi> <код языка>=<пакет.msi> ...");
            return 2;
        }

        var basePath = Path.GetFullPath(args[0]);
        var languages = new List<(int Lcid, string Path)>();
        foreach (var pair in args.Skip(1))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length != 2 || !int.TryParse(parts[0], out var lcid))
            {
                Console.Error.WriteLine($"Непонятный аргумент: {pair}");
                return 2;
            }
            languages.Add((lcid, Path.GetFullPath(parts[1])));
        }

        var temp = Path.Combine(Path.GetTempPath(), "kadr-lang-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(temp);
        try
        {
            // Трансформы делаются до открытия базы на запись: иначе файл занят.
            var transforms = new List<(int Lcid, string Mst)>();
            foreach (var (lcid, path) in languages)
            {
                var mst = Path.Combine(temp, $"{lcid}.mst");
                using (var target = new Database(basePath, DatabaseOpenMode.ReadOnly))
                using (var updated = new Database(path, DatabaseOpenMode.ReadOnly))
                {
                    updated.GenerateTransform(target, mst);
                    // Пакеты различаются кодовой страницей, и без этого послабления трансформа не применится.
                    updated.CreateTransformSummaryInfo(target, mst, TransformErrors.ChangeCodePage, TransformValidations.None);
                }
                transforms.Add((lcid, mst));
                Console.WriteLine($"  трансформа {lcid}: {new FileInfo(mst).Length / 1024} КБ");
            }

            // База закрывается до правки сводки: один файл нельзя держать открытым дважды на запись.
            using (var db = new Database(basePath, DatabaseOpenMode.Direct))
            {
                foreach (var (lcid, mst) in transforms)
                {
                    // Таблица _Storages: имя подхранилища — код языка, данные — сама трансформа.
                    using var view = db.OpenView("SELECT `Name`,`Data` FROM _Storages");
                    view.Execute();
                    using var record = new Record(2);
                    record.SetString(1, lcid.ToString());
                    record.SetStream(2, mst);
                    view.Modify(ViewModifyMode.Assign, record);
                    Console.WriteLine($"  вложен язык {lcid}");
                }
            }

            // В Template перечисляются все языки пакета, иначе вложенные трансформы не ищутся.
            using (var summary = new SummaryInfo(basePath, enableWrite: true))
            {
                var template = summary.Template;                       // например «x64;1033»
                var platform = template.Split(';')[0];
                var listed = template.Split(';').ElementAtOrDefault(1) ?? "";
                var all = new[] { listed }.Concat(transforms.Select(t => t.Lcid.ToString()));
                var updatedTemplate = $"{platform};{string.Join(",", all.Where(s => s.Length > 0))}";
                summary.Template = updatedTemplate;
                summary.Persist();
                // Печатаем свою строку, а не свойство: оно отдаёт прежнее значение до перечитывания.
                Console.WriteLine($"  языки пакета: {updatedTemplate}");
            }
            return 0;
        }
        finally
        {
            try { Directory.Delete(temp, recursive: true); } catch { /* временная папка, не критично */ }
        }
    }
}
