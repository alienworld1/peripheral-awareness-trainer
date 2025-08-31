using UnityEngine;
using System;
using System.IO;
using System.Text;

public class LetterLogManager : MonoBehaviour
{
    public static LetterLogManager Instance;
    private string logFilePath;
    private string lastLoggedLetter = ""; // Track the last logged letter to prevent duplicates
    private float lastLogTime = 0f; // Track when the last log occurred
    private float duplicatePreventionWindow = 1f; // Minimum time between logging the same letter
    
    // Patient information
    private string patientName = "";
    private string patientPhone = "";
    private DateTime testStartTime;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            string fileName = "LetterLog_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".txt";
            logFilePath = Path.Combine(GetDownloadsPath(), fileName);

            // Ensure the directory exists
            string directory = Path.GetDirectoryName(logFilePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            testStartTime = DateTime.Now;

            // Create initial header (patient info will be added when SetPatientInfo is called)
            string header = "Patient Name: \n" +
                           "Patient Phone: \n\n\n" +
                           "Test Start Time Timestamp Letter Eccentricity (degrees) Meridian (degrees) Position X Position Y Position Z Font Size Scale Distance from Eye Spoken Letter Response Time (ms)\n";
            
            File.WriteAllText(logFilePath, header);
            Debug.Log($"Log file created at: {logFilePath}");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetPatientInfo(string name, string phone)
    {
        patientName = name;
        patientPhone = phone;
        Debug.Log($"Patient info set - Name: {patientName}, Phone: {patientPhone}");
        
        // Update the header with the patient information
        UpdateLogHeader();
    }

    private void UpdateLogHeader()
    {
        try
        {
            // Read existing content (if any) after the header
            string existingContent = "";
            if (File.Exists(logFilePath))
            {
                string[] lines = File.ReadAllLines(logFilePath);
                // Skip the header lines and keep only data lines
                bool foundDataStart = false;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains("Test Start Time Timestamp"))
                    {
                        foundDataStart = true;
                        continue;
                    }
                    if (foundDataStart && !string.IsNullOrWhiteSpace(lines[i]))
                    {
                        existingContent += lines[i] + "\n";
                    }
                }
            }

            // Create the new header with patient info
            string header = $"Patient Name: {patientName}\n" +
                           $"Patient Phone: {patientPhone}\n\n\n" +
                           "Test Start Time Timestamp Letter Eccentricity (degrees) Meridian (degrees) Position X Position Y Position Z Font Size Scale Distance from Eye Spoken Letter Response Time (ms)\n";
            
            // Write header + existing content
            File.WriteAllText(logFilePath, header + existingContent);
            Debug.Log("Log header updated with patient information");
        }
        catch (Exception e)
        {
            Debug.LogError($"Error updating log header: {e.Message}");
        }
    }

    public void LogDisplayedLetter(string letter)
    {
        // Backward compatibility - call enhanced method with default values
        LogDisplayedLetter(letter, 0, 0f, 0f, Vector3.zero, 0f, 1f, 0f);
    }

    public void LogDisplayedLetter(string letter, int letterIndex, float eccentricity, float meridian, 
                                 Vector3 position, float fontSize, float scale, float distanceFromEye)
    {
        float currentTime = Time.time;
        
        // Prevent logging the same letter within the duplicate prevention window
        if (letter == lastLoggedLetter && (currentTime - lastLogTime) < duplicatePreventionWindow)
        {
            Debug.Log($"Skipping duplicate log for letter: {letter} (within {duplicatePreventionWindow}s window)");
            return;
        }

        lastLoggedLetter = letter;
        lastLogTime = currentTime;

        // Create log entry in the requested format (space-separated)
        string entry = $"{testStartTime:yyyy-MM-dd HH:mm:ss} {GetTimestamp()} {letter} {eccentricity:F2} {meridian:F2} " +
                      $"{position.x:F3} {position.y:F3} {position.z:F3} {fontSize:F3} {scale:F3} {distanceFromEye:F3}  \n";

        File.AppendAllText(logFilePath, entry);
        Debug.Log($"Logged displayed letter: {letter} at position ({position.x:F2}, {position.y:F2}, {position.z:F2})");
        Debug.Log($"Log entry written to: {logFilePath}");
    }

    public void LogSpokenLetter(string spokenLetter)
    {
        try
        {
            string[] lines = File.ReadAllLines(logFilePath);
            if (lines.Length <= 4) // Account for header lines
            {
                Debug.LogWarning("No data lines found in log file");
                return;
            }

            // Find the last data line (after the header)
            int lastDataLineIndex = -1;
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]) && 
                    !lines[i].StartsWith("Patient") && 
                    !lines[i].StartsWith("Test Start Time") &&
                    !string.IsNullOrEmpty(lines[i].Trim()))
                {
                    lastDataLineIndex = i;
                    break;
                }
            }

            if (lastDataLineIndex == -1)
            {
                Debug.LogWarning("Could not find data line to update");
                return;
            }

            string lastLine = lines[lastDataLineIndex].Trim();
            
            // Check if the line already has spoken letter info (if it doesn't end with two spaces)
            if (!lastLine.EndsWith("  "))
            {
                Debug.LogWarning("Last line already appears to have spoken letter data");
                return;
            }

            // Parse the displayed letter from the line
            string[] parts = lastLine.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3)
            {
                string displayedLetter = parts[2]; // The letter is the 3rd column
                
                // Determine if it's correct
                bool isCorrect = string.Equals(displayedLetter, spokenLetter, StringComparison.OrdinalIgnoreCase);
                string result = isCorrect ? "Correct" : "Incorrect";
                
                // Update the line by removing the trailing spaces and adding spoken letter and result
                string updatedLine = lastLine.TrimEnd() + $" {spokenLetter} {result}";
                lines[lastDataLineIndex] = updatedLine;
                
                File.WriteAllLines(logFilePath, lines);
                Debug.Log($"Updated log with spoken letter: {spokenLetter} - {result}");
            }
            else
            {
                Debug.LogError("Could not parse displayed letter from log line");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error logging spoken letter: {e.Message}");
            Debug.LogError($"Stack trace: {e.StackTrace}");
        }
    }

    public string GetLogContent()
    {
        try
        {
            if (File.Exists(logFilePath))
            {
                return File.ReadAllText(logFilePath);
            }
            else
            {
                Debug.LogError($"Log file does not exist at: {logFilePath}");
                return "Log file not found";
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error reading log file: {e.Message}");
            return $"Error reading log: {e.Message}";
        }
    }

    public string GetLogFilePath()
    {
        return logFilePath;
    }

    // Add method to verify file exists and get file info
    [ContextMenu("Check Log File Status")]
    public void CheckLogFileStatus()
    {
        Debug.Log($"Log file path: {logFilePath}");
        Debug.Log($"File exists: {File.Exists(logFilePath)}");
        Debug.Log($"Downloads path: {GetDownloadsPath()}");
        
        if (File.Exists(logFilePath))
        {
            FileInfo fileInfo = new FileInfo(logFilePath);
            Debug.Log($"File size: {fileInfo.Length} bytes");
            Debug.Log($"Last modified: {fileInfo.LastWriteTime}");
            
            string content = File.ReadAllText(logFilePath);
            Debug.Log($"File content preview:\n{content.Substring(0, Math.Min(1000, content.Length))}");
            
            // Count data lines
            string[] lines = File.ReadAllLines(logFilePath);
            int dataLines = 0;
            bool pastHeader = false;
            foreach (string line in lines)
            {
                if (line.Contains("Test Start Time Timestamp"))
                {
                    pastHeader = true;
                    continue;
                }
                if (pastHeader && !string.IsNullOrWhiteSpace(line))
                {
                    dataLines++;
                }
            }
            Debug.Log($"Number of data lines: {dataLines}");
        }
    }

    public string GetTimestamp()
    {
        return DateTime.Now.ToString("HH:mm:ss.fff");
    }

    private string GetDownloadsPath()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // On Android, use the Downloads directory
        AndroidJavaClass environment = new AndroidJavaClass("android.os.Environment");
        AndroidJavaObject downloadDir = environment.CallStatic<AndroidJavaObject>("getExternalStoragePublicDirectory", 
            environment.GetStatic<string>("DIRECTORY_DOWNLOADS"));
        return downloadDir.Call<string>("getAbsolutePath");
#elif UNITY_EDITOR || UNITY_STANDALONE_WIN
        // On Windows (Editor or Standalone), use the user's Downloads folder
        return Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile), "Downloads");
#else
        // Fallback for other platforms
        return Application.persistentDataPath;
#endif
    }

    // Used by UnitySendMessage from Android
    public void OnSpeechRecognized(string spokenText)
    {
        LogSpokenLetter(spokenText);
        Debug.Log($"🗣️ Received spoken letter: {spokenText}");
    }

    public void OnRequestLog()
    {
        Debug.Log("📜 Log Content:\n" + GetLogContent());
    }
}
