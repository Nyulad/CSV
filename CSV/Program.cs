using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CSV
{
    class Program
    {
        static void Main()
        {
            Console.WriteLine("=== БАЗА ДАННЫХ CSV/TSV ===");

            Console.Write("Введите путь к папке с таблицой: ");
            string directory = Console.ReadLine();

            Console.Write("Введите имя таблицы (без расширения!!!): ");
            string tableName = Console.ReadLine();

            // Находим файл
            string filePath = FindTableFile(directory, tableName);
            if (filePath == null)
            {
                Console.WriteLine("Таблица не найдена!");
                return;
            }

            Console.WriteLine($"Найден файл: {filePath}");

            char separator = GetSeparator(filePath);
            Console.WriteLine($"Формат: {(separator == '\t' ? "TSV" : "CSV")}");

            string[] allLines = File.ReadAllLines(filePath);
            if (allLines.Length == 0)
            {
                Console.WriteLine("Файл пустой!");
                return;
            }

            // Показываем заголовки
            string[] headers = allLines[0].Split(separator);
            Console.WriteLine($"Столбцы: {string.Join(", ", headers)}");

            // Выбираем столбцы
            Console.Write("Какие столбцы показать? (* для всех): ");
            string columnsInput = Console.ReadLine();

            // Пагинация
            Console.Write("Сколько строк пропустить? (0 если не нужно): ");
            int skip = int.TryParse(Console.ReadLine(), out int s) ? s : 0;

            Console.Write("Сколько строк показать? (0 если все): ");
            int take = int.TryParse(Console.ReadLine(), out int t) ? t : 0;

            // Обработка и вывод
            var result = ProcessData(allLines, separator, columnsInput, skip, take, headers);

            Console.WriteLine("\n--- РЕЗУЛЬТАТ ---");
            Console.WriteLine(result);
        }

        // Находит файл таблицы в папке
        static string FindTableFile(string directory, string tableName)
        {
            if (!Directory.Exists(directory))
                return null;

            var files = Directory.GetFiles(directory)
                .Where(f => f.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ||
                           f.EndsWith(".tsv", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(f => Path.GetFileNameWithoutExtension(f)
                                    .Equals(tableName, StringComparison.OrdinalIgnoreCase));

            return files;
        }

        // Определяет разделитель
        static char GetSeparator(string filePath)
        {
            string extension = Path.GetExtension(filePath).ToLower();
            return extension == ".tsv" ? '\t' : ';';
        }

        // Обрабатывает данные
        static string ProcessData(string[] allLines, char separator, string columnsInput,
                                 int skip, int take, string[] headers)
        {
            // Выбираем столбцы для показа
            int[] columnIndexes;
            if (columnsInput == "*")
            {
                columnIndexes = Enumerable.Range(0, headers.Length).ToArray();
            }
            else
            {
                var selectedColumns = columnsInput.Split(',').Select(c => c.Trim()).ToArray();
                columnIndexes = selectedColumns.Select(col => Array.IndexOf(headers, col)).ToArray();

                if (columnIndexes.Any(i => i == -1))
                {
                    return "❌ Ошибка: некоторые столбцы не найдены!";
                }
            }

            // Пагинация
            var dataLines = allLines.Skip(1);

            if (skip > 0)
                dataLines = dataLines.Skip(skip);

            if (take > 0)
                dataLines = dataLines.Take(take);

            // Вычисляем ширину столбцов
            int[] columnWidths = CalculateColumnWidths(allLines, separator, columnIndexes);

            // Форматируем как таблицу
            var resultLines = new List<string>();

            // Заголовок таблицы
            var selectedHeaders = columnIndexes.Select(i => headers[i]).ToArray();
            var formattedHeaders = selectedHeaders.Select((h, i) => h.PadRight(columnWidths[i])).ToArray();
            resultLines.Add(string.Join(" | ", formattedHeaders));

            // Разделительная линия
            string separatorLine = string.Join("-+-", columnWidths.Select(w => new string('-', w)));
            resultLines.Add(separatorLine);

            // Данные
            foreach (string line in dataLines)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string[] columns = line.Split(separator);

                // Берем данные из строки и выравниваем
                var selectedData = columnIndexes.Select((colIndex, i) =>
                    columns[colIndex].PadRight(columnWidths[i])).ToArray();
                resultLines.Add(string.Join(" | ", selectedData));
            }

            resultLines.Add($"");
            resultLines.Add($"Показано: {dataLines.Count()} строк");

            return string.Join(Environment.NewLine, resultLines);
        }

        // Вычисляет ширину столбцов для выравнивания
        static int[] CalculateColumnWidths(string[] allLines, char separator, int[] columnIndexes)
        {
            int[] widths = new int[columnIndexes.Length];

            // Проходим по всем строкам чтобы найти максимальную ширину
            foreach (string line in allLines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] columns = line.Split(separator);
                for (int i = 0; i < columnIndexes.Length; i++)
                {
                    int colIndex = columnIndexes[i];
                    if (colIndex < columns.Length)
                    {
                        int length = columns[colIndex].Length;
                        if (length > widths[i])
                        {
                            widths[i] = length;
                        }
                    }
                }
            }

            return widths;
        }
    }
}