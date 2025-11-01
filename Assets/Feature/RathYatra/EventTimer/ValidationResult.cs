using System.Collections.Generic;

namespace Nukebox.Games.EventSystem.Time
{
    /// <summary>
    /// Result of timer validation
    /// </summary>
    public class ValidationResult
    {
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
        public List<string> Info { get; } = new List<string>();

        public bool IsValid => Errors.Count == 0;
        public bool HasWarnings => Warnings.Count > 0;
        public bool HasInfo => Info.Count > 0;

        public void AddError(string message) => Errors.Add(message);
        public void AddWarning(string message) => Warnings.Add(message);
        public void AddInfo(string message) => Info.Add(message);

        public override string ToString()
        {
            var result = new System.Text.StringBuilder();

            if (Errors.Count > 0)
            {
                result.AppendLine("ERRORS:");
                foreach (var error in Errors)
                    result.AppendLine($"  • {error}");
            }

            if (Warnings.Count > 0)
            {
                result.AppendLine("WARNINGS:");
                foreach (var warning in Warnings)
                    result.AppendLine($"  • {warning}");
            }

            if (Info.Count > 0)
            {
                result.AppendLine("INFO:");
                foreach (var info in Info)
                    result.AppendLine($"  • {info}");
            }

            return result.ToString();
        }

    }
}
