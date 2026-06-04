using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ToDoolio.Models;

namespace ToDoolio.Services
{
    public class TimeProjectStore
    {
        private readonly string _filePath;
        private static readonly JsonSerializerOptions _json = new() { WriteIndented = true };

        public TimeProjectStore(string dataDirectory)
        {
            Directory.CreateDirectory(dataDirectory);
            _filePath = Path.Combine(dataDirectory, "time_projects.json");
        }

        public List<TimeProject> GetAll()
        {
            if (!File.Exists(_filePath)) return new();
            try
            {
                return JsonSerializer.Deserialize<List<TimeProject>>(File.ReadAllText(_filePath)) ?? new();
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("Failed to load time projects", ex);
                return new();
            }
        }

        private void SaveAll(List<TimeProject> projects) =>
            File.WriteAllText(_filePath, JsonSerializer.Serialize(projects, _json));

        public void Add(TimeProject project)
        {
            var list = GetAll();
            list.Add(project);
            SaveAll(list);
            LogService.Instance.Info($"Time project added: {project.Name}");
        }

        public void Update(TimeProject updated)
        {
            var list = GetAll();
            var idx = list.FindIndex(p => p.Id == updated.Id);
            if (idx >= 0) list[idx] = updated;
            SaveAll(list);
            LogService.Instance.Info($"Time project updated: {updated.Name}");
        }

        public void Delete(Guid id)
        {
            var list = GetAll();
            list.RemoveAll(p => p.Id == id);
            SaveAll(list);
            LogService.Instance.Info($"Time project deleted: id={id}");
        }

        public TimeProject? GetById(Guid id) => GetAll().FirstOrDefault(p => p.Id == id);
    }
}
