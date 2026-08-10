using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Newtonsoft.Json;

public class TimeTrackingService
{
    private List<TimeEntry> timeEntries;

    private static string GetFilePath() =>
        Path.Combine(Directory.GetCurrentDirectory(), "Data", "timeEntries.json");

    public TimeTrackingService()
    {
        LoadTimeEntriesFromFile();
    }

    [MemberNotNull(nameof(timeEntries))]
    private void LoadTimeEntriesFromFile()
    {
        string filePath = GetFilePath();
        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            timeEntries = JsonConvert.DeserializeObject<List<TimeEntry>>(json) ?? new List<TimeEntry>();
        }
        else
        {
            timeEntries = new List<TimeEntry>();
        }
    }

    public void AddTimeEntry(TimeEntry entry)
    {
        timeEntries.Add(entry);
        SaveTimeEntriesToFile();
    }

    public void DeleteTimeEntriesForEmployee(int employeeId)
    {
        int removed = timeEntries.RemoveAll(entry => entry.EmployeeId == employeeId);
        if (removed > 0)
        {
            SaveTimeEntriesToFile();
        }
    }

    private void SaveTimeEntriesToFile()
    {
        string filePath = GetFilePath();
        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }
        string json = JsonConvert.SerializeObject(timeEntries, Formatting.Indented);
        File.WriteAllText(filePath, json);
    }

    public IEnumerable<TimeEntry> GetTimeEntries(int employeeId)
    {
        return timeEntries.Where(entry => entry.EmployeeId == employeeId).ToList();
    }
}