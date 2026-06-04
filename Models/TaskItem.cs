using System;
using System.Collections.Generic;

namespace ToDoolio.Models
{
    public class TaskItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateOnly ScheduledDate { get; set; }
        public bool IsCompleted { get; set; }
        public List<FeedbackEntry> Feedback { get; set; } = new();
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Time tracking
        public bool IsTimeTracked { get; set; }
        public Guid? TimeProjectId { get; set; }
        public Guid? TimeCategoryId { get; set; }
        public List<TimeEntry> TimeEntries { get; set; } = new();

        // Runtime-only: stamped by MainWindow before binding, not persisted
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsTimerRunning { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public string TimeTrackedDisplay { get; set; } = string.Empty;
        [System.Text.Json.Serialization.JsonIgnore]
        public bool IsFeedbackExpanded { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public string FeedbackLabel => Feedback.Count == 1 ? "1 note" : $"{Feedback.Count} notes";
    }

    public class FeedbackEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class TimeEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public DateTime StartedAt { get; set; }
        public DateTime StoppedAt { get; set; }
        /// <summary>Exact elapsed minutes (not rounded). Use this for task-level display.</summary>
        public int ExactMinutes { get; set; }
        /// <summary>Legacy field kept for JSON deserialisation of old records.</summary>
        [System.Text.Json.Serialization.JsonPropertyName("RoundedMinutes")]
        public int LegacyRoundedMinutes { get; set; }
        /// <summary>Rounded minutes for billing — stamped at load time, not persisted.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int RoundedMinutes { get; set; }

        /// <summary>Returns ExactMinutes, falling back to LegacyRoundedMinutes for pre-migration records.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public int EffectiveExactMinutes => ExactMinutes > 0 ? ExactMinutes : LegacyRoundedMinutes;
    }

    public class TimeCategory
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
    }

    public class TimeProject
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        /// <summary>Accent colour as #RRGGBB, shared by all categories in the project.</summary>
        public string Colour { get; set; } = "#89B4FA";
        public List<TimeCategory> Categories { get; set; } = new();

        public string DisplayLabel(Guid? categoryId)
        {
            var cat = Categories.Find(c => c.Id == categoryId);
            return cat == null ? Name : $"{Name} — {cat.Name}";
        }
    }
}
