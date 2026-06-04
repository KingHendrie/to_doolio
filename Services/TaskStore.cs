using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ToDoolio.Models;

namespace ToDoolio.Services
{
    public class TaskStore
    {
        private readonly string _dataDir;
        private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

        public TaskStore(string dataDirectory)
        {
            _dataDir = dataDirectory;
            Directory.CreateDirectory(_dataDir);
        }

        private string FileFor(DateOnly date) =>
            Path.Combine(_dataDir, $"tasks_{date:yyyy-MM-dd}.json");

        public List<TaskItem> GetForDate(DateOnly date)
        {
            var path = FileFor(date);
            if (!File.Exists(path))
            {
                LogService.Instance.Debug($"No task file for {date:yyyy-MM-dd}");
                return new List<TaskItem>();
            }
            try
            {
                var json = File.ReadAllText(path);
                var result = JsonSerializer.Deserialize<List<TaskItem>>(json) ?? new();
                LogService.Instance.Debug($"Loaded {result.Count} task(s) for {date:yyyy-MM-dd}");
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"Failed to read tasks for {date:yyyy-MM-dd}", ex);
                return new List<TaskItem>();
            }
        }

        public void SaveForDate(DateOnly date, List<TaskItem> tasks)
        {
            Directory.CreateDirectory(_dataDir);
            File.WriteAllText(FileFor(date), JsonSerializer.Serialize(tasks, _json));
            LogService.Instance.Debug($"Saved {tasks.Count} task(s) for {date:yyyy-MM-dd}");
        }

        public void AddTask(TaskItem task)
        {
            var list = GetForDate(task.ScheduledDate);
            list.Add(task);
            SaveForDate(task.ScheduledDate, list);
            LogService.Instance.Info($"Task added: \"{task.Title}\" scheduled {task.ScheduledDate:yyyy-MM-dd}");
        }

        public void UpdateTask(TaskItem updated)
        {
            var list = GetForDate(updated.ScheduledDate);
            var idx = list.FindIndex(t => t.Id == updated.Id);
            if (idx >= 0) list[idx] = updated;
            SaveForDate(updated.ScheduledDate, list);
            LogService.Instance.Info($"Task updated: \"{updated.Title}\" (completed={updated.IsCompleted})");
        }

        public void DeleteTask(Guid id, DateOnly date)
        {
            var list = GetForDate(date);
            list.RemoveAll(t => t.Id == id);
            SaveForDate(date, list);
            LogService.Instance.Info($"Task deleted: id={id} date={date:yyyy-MM-dd}");
        }

        public void AddFeedback(Guid taskId, DateOnly date, FeedbackEntry entry)
        {
            var list = GetForDate(date);
            var task = list.FirstOrDefault(t => t.Id == taskId);
            if (task == null)
            {
                LogService.Instance.Warning($"AddFeedback: task {taskId} not found for {date:yyyy-MM-dd}");
                return;
            }
            task.Feedback.Add(entry);
            SaveForDate(date, list);
            LogService.Instance.Info($"Feedback added to \"{task.Title}\"");
        }

        public List<DateOnly> GetDatesWithTasks()
        {
            return Directory.GetFiles(_dataDir, "tasks_*.json")
                .Select(f => Path.GetFileNameWithoutExtension(f).Replace("tasks_", ""))
                .Select(s => DateOnly.TryParse(s, out var d) ? (DateOnly?)d : null)
                .Where(d => d.HasValue)
                .Select(d => d!.Value)
                .OrderByDescending(d => d)
                .ToList();
        }
    }
}
