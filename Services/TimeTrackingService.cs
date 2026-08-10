using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using Newtonsoft.Json;

public class TimeTrackingService
{
    private List<TimeEntry> timeEntries;

    public TimeTrackingService()
    {
        LoadTimeEntriesFromFile();
    }

    [MemberNotNull(nameof(timeEntries))]
    private void LoadTimeEntriesFromFile()
    {
        string filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "timeEntries.json");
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
        string filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "timeEntries.json");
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
        List<TimeEntry> result = new List<TimeEntry>();
        foreach (var entry in timeEntries)
        {
            if (entry.EmployeeId == employeeId)
            {
                result.Add(entry);
            }
        }
        List<TimeEntry> finalResult = new List<TimeEntry>();
        foreach (var entry in result)
        {
            finalResult.Add(entry);
        }
        return finalResult;
    }
}