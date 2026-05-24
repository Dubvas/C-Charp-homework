using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TaskHub
{
    public enum Priority { Low, Medium, High }
    public enum TaskStatus { New, InProgress, Done }

    public class TaskItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public Priority Priority { get; set; }
        public DateTime Deadline { get; set; }
        public TaskStatus Status { get; set; }

        public override string ToString()
        {
            return $"[{Id}] {Title} | {Priority} | {Status} | Deadline: {Deadline:dd.MM.yyyy HH:mm}";
        }
    }

    public delegate bool TaskFilterPredicate<T>(T task);

    public static class InputHelper
    {
        private static readonly object _consoleLock = new();

        public static string ReadString(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine()?.Trim() ?? "";
        }

        public static T ReadEnum<T>(string prompt) where T : struct, Enum
        {
            while (true)
            {
                Console.Write(prompt);
                if (Enum.TryParse<T>(Console.ReadLine(), true, out var result))
                    return result;
                Console.WriteLine("Incorrect input. Try again");
            }
        }

        public static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt + " (dd.MM.yyyy HH:mm): ");
                if (DateTime.TryParseExact(Console.ReadLine(),"dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
                    return result;
                Console.WriteLine("Incorrect input. Try again");
            }
        }

        public static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out var result))
                    return result;
                Console.WriteLine("Incorrect input. Try again");
            }
        }

        public static void WriteColored(string message, ConsoleColor color)
        {
            lock (_consoleLock)
            {
                Console.ForegroundColor = color;
                Console.WriteLine(message);
                Console.ResetColor();
            }
        }
    }

    public class GenericRepository<T> where T : class
    {
        private readonly List<T> _items = new();
        private readonly Dictionary<int, T> _idLookup = new();
        private int _nextId = 1;

        public IEnumerable<T> GetAll() => _items.AsReadOnly();

        public T GetById(int id) => _idLookup.TryGetValue(id, out var item) ? item : null;

        public void Add(T item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _items.Add(item);
        }

        public void Update(T item)
        {
            var index = _items.IndexOf(item);
            if (index != -1) _items[index] = item;
        }

        public bool Remove(T item)
        {
            if (_items.Remove(item))
            {
                _idLookup.Remove(item.GetHashCode());
                return true;
            }
            return false;
        }


        public IEnumerable<T> Find(TaskFilterPredicate<T> predicate)
        {
            return _items.Where(x => predicate(x));
        }

        public void Clear()
        {
            _items.Clear();
            _idLookup.Clear();
            _nextId = 1;
        }
    }

    public class FileService
    {
        private readonly string _filePath;
        private readonly JsonSerializerOptions _options;

        public FileService(string filePath)
        {
            _filePath = filePath;
            _options = new JsonSerializerOptions { WriteIndented = true };
        }

        public async Task SaveAsync(List<TaskItem> tasks)
        {
            try
            {
                var json = JsonSerializer.Serialize(tasks, _options);
                await File.WriteAllTextAsync(_filePath, json);
                Console.WriteLine("Tasks saved succesfully");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Saving error: {ex.Message}");
            }
        }

        public async Task<List<TaskItem>> LoadAsync()
        {
            if (!File.Exists(_filePath)) return new List<TaskItem>();

            try
            {
                var json = await File.ReadAllTextAsync(_filePath);
                var tasks = JsonSerializer.Deserialize<List<TaskItem>>(json);
                return tasks ?? new List<TaskItem>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Loading error: {ex.Message}");
                return new List<TaskItem>();
            }
        }
    }

    public class DeadlineChecker : IDisposable
    {
        private readonly CancellationTokenSource _cts = new();
        private readonly GenericRepository<TaskItem> _repository;
        private readonly int _checkIntervalMs;

        public DeadlineChecker(GenericRepository<TaskItem> repository, int checkIntervalMs = 10000)
        {
            _repository = repository;
            _checkIntervalMs = checkIntervalMs;
        }

        public void Start()
        {

            Task.Run(async () =>
            {
                while (!_cts.Token.IsCancellationRequested)
                {
                    var now = DateTime.Now;
                    var overdue = _repository.Find(t => t.Deadline < now && t.Status != TaskStatus.Done);

                    if (overdue.Any())
                    {
                        InputHelper.WriteColored($"ALERT!!! ACHTUNG!!!: {overdue.Count()} tasks over deadline!", ConsoleColor.Red);
                        foreach (var t in overdue)
                            InputHelper.WriteColored($"   -> {t.Title} (Deadline: {t.Deadline})", ConsoleColor.Yellow);
                    }

                    try
                    {
                        await Task.Delay(_checkIntervalMs, _cts.Token);
                    }
                    catch (OperationCanceledException) { break; }
                }
            }, _cts.Token);
        }

        public void Dispose()
        {
            _cts.Cancel();
            _cts.Dispose();
        }
    }

    public class TaskHubApp : IDisposable
    {
        private readonly GenericRepository<TaskItem> _repository = new();
        private readonly FileService _fileService;
        private readonly DeadlineChecker _checker;
        private bool _running = true;

        public TaskHubApp()
        {
            _fileService = new FileService("tasks.json");
            _checker = new DeadlineChecker(_repository, 15000);
        }

        public async Task RunAsync()
        {
            await LoadTasks();
            _checker.Start();

            while (_running)
            {
                Console.Clear();
                Console.WriteLine("+--=== TASK HUB ===--+");
                Console.WriteLine("|1. Create task      |");
                Console.WriteLine("|2. View tasks       |");
                Console.WriteLine("|3. Edit task        |");
                Console.WriteLine("|4. Remove task      |");
                Console.WriteLine("|5. Search tasks     |");
                Console.WriteLine("|6. Statistics       |");
                Console.WriteLine("|7. Export to file   |");
                Console.WriteLine("|8. Import from file |");
                Console.WriteLine("|0. Exit             |");
                Console.WriteLine("+--=== 1337 228 ===--+");
                Console.Write("Choice: ");

                var choice = Console.ReadLine();
                try
                {
                    switch (choice)
                    {
                        case "1": CreateTask(); break;
                        case "2": ViewTasks(); break;
                        case "3": EditTask(); break;
                        case "4": DeleteTask(); break;
                        case "5": SearchTasks(); break;
                        case "6": ShowStatistics(); break;
                        case "7": await _fileService.SaveAsync(_repository.GetAll().ToList()); break;
                        case "8": await LoadTasks(); break;
                        case "0": _running = false; break;
                        default: Console.WriteLine("Incorrect option"); break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occured: {ex.Message}");
                }
            }
        }

        private async Task LoadTasks()
        {
            var loaded = await _fileService.LoadAsync();
            _repository.Clear();
            foreach (var t in loaded) _repository.Add(t);
            Console.WriteLine($"Loaded {loaded.Count} tasks");
        }

        private void CreateTask()
        {
            var title = InputHelper.ReadString("Name: ");
            var desc = InputHelper.ReadString("Description: ");
            var priority = InputHelper.ReadEnum<Priority>("Priority (Low/Medium/High): ");
            var deadline = InputHelper.ReadDate("Deadline: ");
            var status = InputHelper.ReadEnum<TaskStatus>("Status (New/InProgress/Done): ");

            var task = new TaskItem
            {
                Id = _repository.GetAll().Count() + 1,
                Title = title,
                Description = desc,
                Priority = priority,
                Deadline = deadline,
                Status = status
            };

            _repository.Add(task);
            Console.WriteLine("Task created");
        }

        private void ViewTasks()
        {
            Console.WriteLine("1. All | 2. Done | 3. Not Done | 4. High priority");
            var mode = Console.ReadLine();
            IEnumerable<TaskItem> result = _repository.GetAll();

            result = mode switch
            {
                "2" => _repository.Find(t => t.Status == TaskStatus.Done),
                "3" => _repository.Find(t => t.Status != TaskStatus.Done),
                "4" => _repository.Find(t => t.Priority == Priority.High),
                _ => result
            };

            PrintTasks(result);
        }

        private void EditTask()
        {
            var id = InputHelper.ReadInt("Task ID: ");
            var task = _repository.GetById(id);
            if (task == null) { Console.WriteLine("Task not found"); return; }

            Console.WriteLine($"Current: {task}");
            task.Title = InputHelper.ReadString($"Name ({task.Title}): ") ?? task.Title;
            task.Description = InputHelper.ReadString($"Description ({task.Description}): ") ?? task.Description;
            task.Priority = InputHelper.ReadEnum<Priority>($"Priority ({task.Priority}): ");
            task.Status = InputHelper.ReadEnum<TaskStatus>($"Status ({task.Status}): ");
            
            Console.WriteLine("Task updated");
        }

        private void DeleteTask()
        {
            var id = InputHelper.ReadInt("Task ID: ");
            var task = _repository.GetById(id);
            if (task != null && _repository.Remove(task))
                Console.WriteLine("Task removed");
            else
                Console.WriteLine("Task not found");
        }

        private void SearchTasks()
        {
            Console.WriteLine("1. By name | 2. By status | 3. By priority");
            var type = Console.ReadLine();

            IEnumerable<TaskItem> found = type switch
            {
                "1" => _repository.Find(t => t.Title.Contains(InputHelper.ReadString("**Name**: "), StringComparison.OrdinalIgnoreCase)),
                "2" => _repository.Find(t => t.Status == InputHelper.ReadEnum<TaskStatus>("Status=: ")),
                "3" => _repository.Find(t => t.Priority == InputHelper.ReadEnum<Priority>("Priority=: ")),
                _ => Array.Empty<TaskItem>()
            };

            PrintTasks(found);
        }

        private void ShowStatistics()
        {
            var all = _repository.GetAll().ToList();
            var now = DateTime.Now;

            var priorityStats = new Dictionary<Priority, int>
            {
                { Priority.Low, 0 },
                { Priority.Medium, 0 },
                { Priority.High, 0 }
            };

            foreach (var t in all) priorityStats[t.Priority]++;

            Console.WriteLine("\nStatistics:");
            Console.WriteLine($"Tasks total: {all.Count}");
            Console.WriteLine($"Done: {all.Count(t => t.Status == TaskStatus.Done)}");
            Console.WriteLine($"Overdue: {all.Count(t => t.Deadline < now && t.Status != TaskStatus.Done)}");
            foreach (var p in priorityStats)
                Console.WriteLine($"  {p.Key}: {p.Value}");
        }

        private void PrintTasks(IEnumerable<TaskItem> tasks)
        {
            if (!tasks.Any()) { Console.WriteLine("Tasks not found"); return; }
            foreach (var t in tasks) Console.WriteLine(t);
        }

        public void Dispose()
        {
            _checker.Dispose();
        }
    }

    class Program
    {
        static async Task Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            using var app = new TaskHubApp();
            await app.RunAsync();
        }
    }
}